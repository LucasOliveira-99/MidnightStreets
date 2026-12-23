using System.Numerics;

namespace MidnightStreets.Racing;

internal sealed class RaceProgress(Track track)
{
    private double? firstCrossing;

    public bool HasStarted => firstCrossing.HasValue;
    public int CompletedLaps { get; private set; }
    public int PassedCheckpoints { get; private set; }
    public double TotalSeconds { get; private set; }
    public double ElapsedSeconds => firstCrossing.HasValue ? TotalSeconds - firstCrossing.Value : 0;
    public bool IsFinished => CompletedLaps == RaceManager.TotalLaps;
    public int CurrentLap => Math.Min(CompletedLaps + 1, RaceManager.TotalLaps);

    public void Reset()
    {
        firstCrossing = null;
        CompletedLaps = 0;
        PassedCheckpoints = 0;
        TotalSeconds = 0;
    }

    public void Update(Vector2 previous, Vector2 current, Vector2 carForward, double deltaSeconds)
    {
        if (IsFinished || deltaSeconds <= 0)
        {
            return;
        }

        // O deslocamento identifica uma passagem de ré mesmo que o carro
        // termine a frenagem com velocidade zero no mesmo passo.
        bool movingForward = Vector2.Dot(current - previous, carForward) > 0f;
        if (movingForward && track.StartLine.TryCross(previous, current, out float fraction))
        {
            if (!HasStarted)
            {
                // A prova é cronometrada desde o sinal comum. Só o tempo das
                // três voltas desconta a distância entre a vaga e a faixa.
                firstCrossing = TotalSeconds + fraction * deltaSeconds;
            }
            else if (PassedCheckpoints == track.Checkpoints.Count)
            {
                CompletedLaps++;
                if (IsFinished)
                {
                    TotalSeconds += fraction * deltaSeconds;
                    return;
                }
            }

            // Uma passagem antecipada pela largada descarta a sequência incompleta.
            PassedCheckpoints = 0;
        }
        else if (HasStarted && movingForward && PassedCheckpoints < track.Checkpoints.Count
            && track.Checkpoints[PassedCheckpoints].TryCross(previous, current, out _))
        {
            PassedCheckpoints++;
        }

        TotalSeconds += deltaSeconds;
    }
}
