namespace MidnightStreets.Physics;

internal static class VehiclePhysics
{
    public const float MaxSpeedMetersPerSecond = 24f;

    // Taxas de variação da velocidade em m/s².
    private const float Acceleration = 8f;
    private const float Braking = 12f;
    private const float RollingResistance = 2f;

    public static (float Speed, float Distance) AdvanceStraight(
        float speed, bool accelerate, bool brake, float deltaSeconds)
    {
        float acceleration = accelerate ? Acceleration : -RollingResistance;
        if (brake)
        {
            acceleration = -Braking;
        }

        float nextSpeed = Math.Clamp(speed + acceleration * deltaSeconds, 0f, MaxSpeedMetersPerSecond);

        // Ao atingir o limite ou parar no meio do quadro, a velocidade fica
        // constante pelo restante do tempo.
        float changingSeconds = (nextSpeed - speed) / acceleration;
        float distance = (speed + nextSpeed) * 0.5f * changingSeconds
            + nextSpeed * (deltaSeconds - changingSeconds);
        return (nextSpeed, distance);
    }
}
