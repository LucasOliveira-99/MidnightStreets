using System.Numerics;

namespace MidnightStreets.Physics;

internal static class VehiclePhysics
{
    public const float MaxSpeedMetersPerSecond = 24f;
    public const float MaxReverseSpeedMetersPerSecond = 6f;
    public const float StopThresholdMetersPerSecond = 0.001f;
    private const float MaxStepSeconds = 1f / 120f;

    // Taxas de variação da velocidade em m/s².
    private const float Acceleration = 8f;
    private const float ReverseAcceleration = 4f;
    private const float Braking = 12f;
    private const float HandbrakeDeceleration = 5f;
    private const float RollingResistance = 2f;

    private const float TurnRadiusMeters = 8f;
    private const float MaxTurnRadiansPerSecond = 2.5f;
    private const float WallExitTurnRadiansPerSecond = MaxTurnRadiansPerSecond / 2f;
    private const float NormalGripPerSecond = 12f;
    private const float DriftGripPerSecond = 3f;
    private const float GripResponsePerSecond = 8f;
    private const float DriftStartMetersPerSecond = 3f;
    private const float FullDriftMetersPerSecond = 8f;
    private const float DriftSteeringBoost = 0.12f;

    public static bool IsReversing(Vector2 velocity, float angle)
        => Vector2.Dot(velocity, Forward(angle)) < 0f;

    public static float SlipAngleRadians(Vector2 velocity, float angle)
    {
        Vector2 forward = Forward(angle);
        Vector2 right = new(-forward.Y, forward.X);
        float lateral = Vector2.Dot(velocity, right);
        float longitudinal = Vector2.Dot(velocity, forward);

        // Em ré, a referência é a traseira. Recuar em linha reta dá desvio zero.
        return MathF.Atan2(MathF.Abs(lateral), MathF.Abs(longitudinal));
    }

    public static (Vector2 Velocity, float Angle, Vector2 Displacement, float GripLoss) Advance(
        Vector2 velocity, float angle, float gripLoss, VehicleControls controls, float deltaSeconds,
        Vector2 blockingNormal = default)
    {
        if (deltaSeconds <= 0f)
        {
            return (velocity, angle, Vector2.Zero, gripLoss);
        }

        // Atualiza o giro e a aderência em intervalos curtos, mantendo os
        // comandos do quadro e aproveitando todo o tempo recebido.
        int steps = (int)MathF.Ceiling(deltaSeconds / MaxStepSeconds);
        float stepSeconds = deltaSeconds / steps;
        Vector2 displacement = Vector2.Zero;
        for (int i = 0; i < steps; i++)
        {
            var step = AdvanceStep(velocity, angle, gripLoss, controls, stepSeconds, blockingNormal);
            velocity = step.Velocity;
            angle = step.Angle;
            gripLoss = step.GripLoss;
            displacement += step.Displacement;
        }

        return (velocity, angle, displacement, gripLoss);
    }

    private static (Vector2 Velocity, float Angle, Vector2 Displacement, float GripLoss) AdvanceStep(
        Vector2 velocity, float angle, float gripLoss, VehicleControls controls, float deltaSeconds,
        Vector2 blockingNormal)
    {
        float speed = velocity.Length();
        if (IsReversing(velocity, angle))
        {
            speed = -speed;
        }

        var (nextSpeed, distance) = AdvanceSpeed(speed, controls, deltaSeconds);

        // Evita que o arredondamento na parada indique ré por uma fração de mm/s.
        if (MathF.Abs(nextSpeed) < StopThresholdMetersPerSecond && MathF.Abs(nextSpeed) < MathF.Abs(speed))
        {
            nextSpeed = 0f;
        }

        float nextLoss = UpdateGripLoss(gripLoss, controls.Handbrake, speed, nextSpeed, deltaSeconds);
        float averageLoss = (gripLoss + nextLoss) * 0.5f;

        // A distância assinada inverte o giro em ré e impede girar parado.
        float steering = Math.Clamp(controls.Steering, -1f, 1f) * (1f + DriftSteeringBoost * averageLoss);
        float maxTurn = MaxTurnRadiansPerSecond * deltaSeconds;
        float turn = Math.Clamp(distance / TurnRadiusMeters, -maxTurn, maxTurn);

        // Contra a parede, a distância percorrida pode ser quase zero.
        if (CanSteerOffWall(blockingNormal, angle, nextSpeed, controls))
        {
            float minTurn = WallExitTurnRadiansPerSecond * deltaSeconds;
            turn = MathF.CopySign(MathF.Max(MathF.Abs(turn), minTurn), nextSpeed);
        }

        turn *= steering;
        float nextAngle = MathF.IEEERemainder(angle + turn, MathF.Tau);

        // Na ré, o sinal da velocidade já inverte o movimento.
        bool starting = MathF.Abs(speed) < StopThresholdMetersPerSecond || speed * nextSpeed < 0f;
        Vector2 direction = starting ? Forward(angle) : velocity / speed;
        Vector2 forward = Forward(angle + turn * 0.5f);
        Vector2 right = new(-forward.Y, forward.X);
        float grip = float.Lerp(NormalGripPerSecond, DriftGripPerSecond, averageLoss);

        // Amortece a componente lateral no meio da curva. O eixo unitário
        // mantém a velocidade total sob controle dos pedais e da resistência.
        float lateral = Vector2.Dot(direction, right) * MathF.Exp(-grip * deltaSeconds);
        float longitudinal = MathF.Sqrt(MathF.Max(0f, 1f - lateral * lateral));
        Vector2 nextDirection = forward * longitudinal + right * lateral;
        Vector2 displacement = (direction + nextDirection) * (0.5f * distance);
        return (nextDirection * nextSpeed, nextAngle, displacement, nextLoss);
    }

    private static Vector2 Forward(float angle) => new(MathF.Cos(angle), MathF.Sin(angle));

    private static bool CanSteerOffWall(Vector2 normal, float angle, float speed, VehicleControls controls)
    {
        if (normal == Vector2.Zero || controls.Steering == 0f || controls.Handbrake
            || controls.Accelerate == controls.BrakeOrReverse)
        {
            return false;
        }

        float drive = controls.Accelerate ? 1f : -1f;
        Vector2 heading = Forward(angle);
        if (drive * speed <= 0f || drive * Vector2.Dot(heading, normal) >= 0f)
        {
            return false;
        }

        // Em um impacto quase frontal, os dois lados servem para sair.
        // Nos demais casos, ajuda somente a curva que afasta o carro da parede.
        float side = Vector2.Dot(new Vector2(-heading.Y, heading.X), normal);
        return MathF.Abs(side) < 0.1f || controls.Steering * side > 0f;
    }

    private static float UpdateGripLoss(float loss, bool handbrake, float speed, float nextSpeed, float deltaSeconds)
    {
        if (nextSpeed <= 0f)
        {
            return 0f;
        }

        float averageSpeed = (speed + nextSpeed) * 0.5f;
        float range = FullDriftMetersPerSecond - DriftStartMetersPerSecond;
        float target = handbrake ? Math.Clamp((averageSpeed - DriftStartMetersPerSecond) / range, 0f, 1f) : 0f;
        return float.Lerp(loss, target, 1f - MathF.Exp(-GripResponsePerSecond * deltaSeconds));
    }

    private static (float Speed, float Distance) AdvanceSpeed(
        float speed, VehicleControls controls, float deltaSeconds)
    {
        if (controls.Handbrake)
        {
            // Com o freio de mão puxado, o acelerador atenua a frenagem em
            // movimento, mas nenhum pedal faz o carro arrancar ou inverter o sentido.
            float deceleration = controls.Accelerate ? RollingResistance : HandbrakeDeceleration;
            if (controls.BrakeOrReverse || (controls.Accelerate && speed < 0f))
            {
                deceleration = Braking;
            }

            return ApproachSpeed(speed, 0f, deceleration, deltaSeconds);
        }

        if (controls.Accelerate == controls.BrakeOrReverse)
        {
            // Os dois pedais juntos freiam até parar. Sem pedais, só há resistência.
            return ApproachSpeed(speed, 0f, controls.Accelerate ? Braking : RollingResistance, deltaSeconds);
        }

        float target = controls.Accelerate ? MaxSpeedMetersPerSecond : -MaxReverseSpeedMetersPerSecond;
        float rate = controls.Accelerate ? Acceleration : ReverseAcceleration;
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
