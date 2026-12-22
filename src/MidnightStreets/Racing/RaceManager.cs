using System.Numerics;

namespace MidnightStreets.Racing;

internal sealed class RaceManager(Track track)
{
    public const int TotalLaps = 3;

    public bool HasStarted { get; private set; }
    public int CompletedLaps { get; private set; }
    public int PassedCheckpoints { get; private set; }
    public double ElapsedSeconds { get; private set; }
    public bool IsFinished => CompletedLaps == TotalLaps;
    public int CurrentLap => Math.Min(CompletedLaps + 1, TotalLaps);

    public void Reset()
    {
        HasStarted = false;
        CompletedLaps = 0;
        PassedCheckpoints = 0;
        ElapsedSeconds = 0;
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
                HasStarted = true;
                ElapsedSeconds = (1.0 - fraction) * deltaSeconds;
                return;
            }

            if (PassedCheckpoints == track.Checkpoints.Count)
            {
                CompletedLaps++;
                if (IsFinished)
                {
                    ElapsedSeconds += fraction * deltaSeconds;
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

        if (HasStarted)
        {
            ElapsedSeconds += deltaSeconds;
        }
    }
}
