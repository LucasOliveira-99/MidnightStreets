namespace MidnightStreets.Rendering;

internal enum UnitSystem
{
    Metric,
    Imperial
}

internal static class SpeedDisplay
{
    private const double KilometersPerMile = 1.609344;

    public static double MphToKmh(double mph) => mph * KilometersPerMile;

    public static string Speedometer(float metersPerSecond, UnitSystem units)
    {
        double kmh = metersPerSecond * 3.6;
        return units == UnitSystem.Metric ? $"{kmh:F1} km/h" : $"{kmh / KilometersPerMile:F1} mph";
    }

    // O tempo medido continua associado à mesma velocidade de chegada.
    public static string AccelerationRange(int targetMph, UnitSystem units)
        => units == UnitSystem.Metric ? $"0-{MphToKmh(targetMph):F2} km/h" : $"0-{targetMph} mph";
}
