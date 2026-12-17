using System.Numerics;

namespace MidnightStreets.Physics;

internal static class VehiclePhysics
{
    public const float MaxSpeedMetersPerSecond = 24f;
    public const float MaxReverseSpeedMetersPerSecond = 6f;
    private const float StopThresholdMetersPerSecond = 0.001f;

    // Taxas de variação da velocidade em m/s².
    private const float Acceleration = 8f;
    private const float ReverseAcceleration = 4f;
    private const float Braking = 12f;
    private const float RollingResistance = 2f;

    private const float TurnRadiusMeters = 8f;
    private const float MaxTurnRadiansPerSecond = 2.5f;
    private const float DirectionResponsePerSecond = 12f;

    public static bool IsReversing(Vector2 velocity, float angle)
        => Vector2.Dot(velocity, Forward(angle)) < 0f;

    public static (Vector2 Velocity, float Angle, Vector2 Displacement) Advance(
        Vector2 velocity, float angle, bool accelerate, bool brakeOrReverse, float steering, float deltaSeconds)
    {
        if (deltaSeconds <= 0f)
        {
            return (velocity, angle, Vector2.Zero);
        }

        float speed = velocity.Length();
        if (IsReversing(velocity, angle))
        {
            speed = -speed;
        }

        var (nextSpeed, distance) = AdvanceSpeed(speed, accelerate, brakeOrReverse, deltaSeconds);

        // Evita que o arredondamento na parada indique ré por uma fração de mm/s.
        if (MathF.Abs(nextSpeed) < StopThresholdMetersPerSecond && MathF.Abs(nextSpeed) < MathF.Abs(speed))
        {
            nextSpeed = 0f;
        }

        // A distância assinada inverte o giro em ré e impede girar parado.
        steering = Math.Clamp(steering, -1f, 1f);
        float maxTurn = MaxTurnRadiansPerSecond * deltaSeconds;
        float turn = steering * Math.Clamp(distance / TurnRadiusMeters, -maxTurn, maxTurn);
        float nextAngle = MathF.IEEERemainder(angle + turn, MathF.Tau);

        // O sinal da velocidade já representa a ré. Os dois eixos abaixo
        // apontam para a frente para que a interpolação não inverta o carro.
        bool starting = MathF.Abs(speed) < StopThresholdMetersPerSecond || speed * nextSpeed < 0f;
        Vector2 direction = starting ? Forward(angle) : velocity / speed;
        Vector2 target = Forward(angle + turn * 0.5f);
        float response = 1f - MathF.Exp(-DirectionResponsePerSecond * deltaSeconds);
        Vector2 nextDirection = Vector2.Normalize(Vector2.Lerp(direction, target, response));
        Vector2 displacement = (direction + nextDirection) * (0.5f * distance);
        return (nextDirection * nextSpeed, nextAngle, displacement);
    }

    private static Vector2 Forward(float angle) => new(MathF.Cos(angle), MathF.Sin(angle));

    private static (float Speed, float Distance) AdvanceSpeed(
        float speed, bool accelerate, bool brakeOrReverse, float deltaSeconds)
    {
        if (accelerate == brakeOrReverse)
        {
            // Os dois pedais juntos freiam até parar. Sem pedais, só há resistência.
            return ApproachSpeed(speed, 0f, accelerate ? Braking : RollingResistance, deltaSeconds);
        }

        float target = accelerate ? MaxSpeedMetersPerSecond : -MaxReverseSpeedMetersPerSecond;
        float rate = accelerate ? Acceleration : ReverseAcceleration;
        float brakingDistance = 0f;
        if (speed * target < 0f)
        {
            // Só o tempo que sobra após a parada pode acelerar no sentido oposto.
            float stopSeconds = MathF.Abs(speed) / Braking;
            if (stopSeconds >= deltaSeconds)
            {
                return ApproachSpeed(speed, 0f, Braking, deltaSeconds);
            }

            brakingDistance = speed * 0.5f * stopSeconds;
            deltaSeconds -= stopSeconds;
            speed = 0f;
        }

        var (nextSpeed, distance) = ApproachSpeed(speed, target, rate, deltaSeconds);
        return (nextSpeed, brakingDistance + distance);
    }

    private static (float Speed, float Distance) ApproachSpeed(
        float speed, float target, float rate, float deltaSeconds)
    {
        float change = target - speed;
        float changingSeconds = MathF.Min(deltaSeconds, MathF.Abs(change) / rate);
        float nextSpeed = speed + Math.Clamp(change, -rate * deltaSeconds, rate * deltaSeconds);
        float distance = (speed + nextSpeed) * 0.5f * changingSeconds
            + nextSpeed * (deltaSeconds - changingSeconds);
        return (nextSpeed, distance);
    }
}
