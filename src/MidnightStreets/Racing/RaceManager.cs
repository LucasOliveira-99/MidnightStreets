using System.Numerics;
using MidnightStreets.Vehicles;

namespace MidnightStreets.Racing;

internal enum RacePhase { Ready, Countdown, Racing, Finished, Aborted }

internal sealed class RaceManager
{
    public const int TotalLaps = 3;
    private const int StepsPerSecond = 60;
    public const double StepSeconds = 1.0 / StepsPerSecond;
    private readonly Track track;
    private readonly RaceProgress[] progress;
    private readonly RaceStanding[] standings;
    private int countdownSteps;

    public RacePhase Phase { get; private set; }
    public int Countdown => (countdownSteps + StepsPerSecond - 1) / StepsPerSecond;
    public RaceProgress Player => progress[0];
    public int PlayerPosition { get; private set; }
    public ReadOnlySpan<RaceStanding> Standings => standings;
    public RaceResult? Result { get; private set; }

    public RaceManager(Track track, int carCount)
    {
        this.track = track;
        progress = new RaceProgress[carCount];
        standings = new RaceStanding[carCount];
        for (int i = 0; i < carCount; i++)
        {
            progress[i] = new RaceProgress(track);
        }
        Reset();
    }

    public void Reset()
    {
        Phase = RacePhase.Ready;
        countdownSteps = 0;
        PlayerPosition = 1;
        Result = null;
        for (int i = 0; i < progress.Length; i++)
        {
            progress[i].Reset();
            standings[i] = GetStanding(i, track.GridPosition(i));
        }
    }

    public void StartCountdown()
    {
        if (Phase == RacePhase.Ready)
        {
            Phase = RacePhase.Countdown;
            countdownSteps = 3 * StepsPerSecond;
        }
    }

    public void AdvanceCountdown()
    {
        if (Phase != RacePhase.Countdown)
        {
            return;
        }

        countdownSteps--;
        if (countdownSteps == 0)
        {
            Phase = RacePhase.Racing;
        }
    }

    public void Abort()
    {
        if (Phase is RacePhase.Countdown or RacePhase.Racing)
        {
            Phase = RacePhase.Aborted;
            countdownSteps = 0;
        }
    }

    // Recebe as posições já corrigidas pela física, na ordem das vagas.
    public void Update(ReadOnlySpan<Vector2> previous, ReadOnlySpan<TestCar> cars)
    {
        if (Phase != RacePhase.Racing)
        {
            return;
        }

        for (int i = 0; i < progress.Length; i++)
        {
            TestCar car = cars[i];
            RaceProgress driver = progress[i];
            if (!driver.IsFinished)
            {
                driver.Update(previous[i], car.PositionMeters, car.Hitbox.Forward, StepSeconds);
                if (i != 0 && driver.IsFinished)
                {
                    car.LeaveTrack();
                }
            }
            standings[i] = GetStanding(i, car.PositionMeters);
        }

        // Processa todos antes de fechar o resultado. Duas chegadas no mesmo
        // passo podem ocorrer em ordem diferente daquela das vagas.
        Array.Sort(standings);
        PlayerPosition = Array.FindIndex(standings, static entry => entry.GridIndex == 0) + 1;

        if (Player.IsFinished)
        {
            Phase = RacePhase.Finished;
            Result = new RaceResult(PlayerPosition, Player.TotalSeconds, Array.AsReadOnly(standings.ToArray()));
        }
    }

    private RaceStanding GetStanding(int index, Vector2 position)
    {
        RaceProgress driver = progress[index];
        // Antes da primeira passagem, a distância negativa ordena as vagas
        // e mantém qualquer piloto com largada validada à frente.
        float distance = driver.HasStarted
            ? track.SectorDistance(driver.PassedCheckpoints, position)
            : MathF.Min(-0.001f, Vector2.Dot(position - track.StartLineCenter, track.StartDirection));
        return new RaceStanding(index, driver.CompletedLaps, driver.PassedCheckpoints,
            (int)MathF.Round(distance * 1000f), driver.IsFinished ? driver.TotalSeconds : null);
    }
}
