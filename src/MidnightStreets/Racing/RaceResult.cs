namespace MidnightStreets.Racing;

internal sealed record RaceResult(int Position, double TotalSeconds, IReadOnlyList<RaceStanding> Standings);

internal readonly record struct RaceStanding(int GridIndex, int CompletedLaps, int PassedCheckpoints,
    int SectorMillimeters, double? FinishSeconds) : IComparable<RaceStanding>
{
    public int CurrentLap => Math.Min(CompletedLaps + 1, RaceManager.TotalLaps);

    public int CompareTo(RaceStanding other)
    {
        // Quem já terminou fica à frente e só depende do tempo de chegada.
        // Em igualdade, a vaga inicial mantém a ordem determinística.
        if (FinishSeconds.HasValue || other.FinishSeconds.HasValue)
        {
            int time = (FinishSeconds ?? double.PositiveInfinity).CompareTo(other.FinishSeconds ?? double.PositiveInfinity);
            return time != 0 ? time : GridIndex.CompareTo(other.GridIndex);
        }

        int laps = other.CompletedLaps.CompareTo(CompletedLaps);
        if (laps != 0)
        {
            return laps;
        }

        int gates = other.PassedCheckpoints.CompareTo(PassedCheckpoints);
        if (gates != 0)
        {
            return gates;
        }

        int distance = other.SectorMillimeters.CompareTo(SectorMillimeters);
        return distance != 0 ? distance : GridIndex.CompareTo(other.GridIndex);
    }
}
