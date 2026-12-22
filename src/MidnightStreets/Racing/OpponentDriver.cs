using System.Numerics;
using MidnightStreets.Physics;
using MidnightStreets.Vehicles;

namespace MidnightStreets.Racing;

internal sealed class OpponentDriver(Track track, float pace = 1f, float lineOffsetMeters = 0f)
{
    private const float BaseLookAheadMeters = 6f;
    private const float LookAheadSeconds = 0.18f;
    private const float FullSteeringRadians = 0.42f;
    private const float TightBendRadians = 0.8f;
    private const float TightBendSpeed = 15f;
    private const float TrafficLookAheadMeters = 16f;
    private const float PassingOffsetMeters = 3f;
    private const float StuckSeconds = 2f;
    private const float ReverseSeconds = 0.75f;
    private readonly IReadOnlyList<Vector2> route = track.Waypoints;
    private int segment;
    private float secondsWithoutProgress;

    public Vector2 Target { get; private set; }

    public void Reset(Vector2 position)
    {
        // Localiza o trecho do grid uma vez. Durante a corrida, segue a ordem
        // da pista para não trocar de trecho quando duas curvas se aproximam.
        float bestDistance = float.PositiveInfinity;
        for (int i = 0; i < route.Count; i++)
        {
            float distance = Vector2.DistanceSquared(position, Project(position, i));
            if (distance < bestDistance)
            {
                segment = i;
                bestDistance = distance;
            }
        }

        secondsWithoutProgress = 0f;
        Vector2 forward = Vector2.Normalize(route[(segment + 1) % route.Count] - route[segment]);
        Target = PointAhead(Project(position, segment), BaseLookAheadMeters)
            + new Vector2(-forward.Y, forward.X) * lineOffsetMeters;
    }

    public void UpdateControls(TestCar car, float deltaSeconds, ReadOnlySpan<TestCar> traffic = default)
    {
        secondsWithoutProgress += deltaSeconds;
        int next = (segment + 1) % route.Count;
        while (Vector2.Dot(car.PositionMeters - route[next], route[next] - route[segment]) >= 0f)
        {
            segment = next;
            next = (segment + 1) % route.Count;
            secondsWithoutProgress = 0f;
        }

        // Se a ré e uma nova tentativa de arrancada falharem, retorna ao
        // último ponto alcançado antes de medir o deslocamento da corrida.
        if (secondsWithoutProgress >= StuckSeconds * 2f + ReverseSeconds)
        {
            TryRecover(car, traffic, next);
        }

        Vector2 onRoute = Project(car.PositionMeters, segment);
        float speed = car.SpeedMetersPerSecond;
        float lookAhead = BaseLookAheadMeters + speed * LookAheadSeconds;
        Vector2 middle = PointAhead(onRoute, lookAhead);
        Vector2 beyond = PointAhead(onRoute, lookAhead + 10f);
        Vector2 approach = Vector2.Normalize(middle - onRoute);
        Vector2 exit = Vector2.Normalize(beyond - middle);
        Vector2 tangent = Vector2.Normalize(beyond - onRoute);
        float offset = ChooseLine(car, traffic, onRoute, approach);
        Target = middle + new Vector2(-tangent.Y, tangent.X) * offset;
        Vector2 aim = Target - car.PositionMeters;
        float error = MathF.IEEERemainder(MathF.Atan2(aim.Y, aim.X) - car.AngleRadians, MathF.Tau);
        float steering = Math.Clamp(error / FullSteeringRadians, -1f, 1f);

        if (secondsWithoutProgress >= StuckSeconds && secondsWithoutProgress < StuckSeconds + ReverseSeconds)
        {
            car.Controls = new VehicleControls(false, true, -steering, false);
            return;
        }

        // A mudança de direção entre dois trechos adiante antecipa a frenagem
        // antes da curva. Uma margem entre os pedais evita alterná-los a cada passo.
        float bend = MathF.Acos(Math.Clamp(Vector2.Dot(approach, exit), -1f, 1f));
        float severity = Math.Clamp(MathF.Max(bend, MathF.Abs(error)) / TightBendRadians, 0f, 1f);
        float targetSpeed = float.Lerp(VehiclePhysics.MaxSpeedMetersPerSecond, TightBendSpeed, severity) * pace;
        car.Controls = new VehicleControls(speed < targetSpeed - 0.2f, speed > targetSpeed + 0.5f, steering, false);
    }

    private float ChooseLine(TestCar car, ReadOnlySpan<TestCar> traffic, Vector2 onRoute, Vector2 forward)
    {
        // Considera o carro mais próximo que ocupa a trajetória preferida,
        // inclusive enquanto a traseira ainda está passando por ele.
        Vector2 right = new(-forward.Y, forward.X);
        float nearest = TrafficLookAheadMeters;
        float offset = lineOffsetMeters;
        foreach (TestCar other in traffic)
        {
            if (!other.IsActive || other == car)
            {
                continue;
            }

            float gap = Vector2.Dot(other.PositionMeters - car.PositionMeters, forward);
            float forwardSpeed = Vector2.Dot(other.VelocityMetersPerSecond, forward);
            if (gap < -TestCar.SizeMeters.X || gap >= nearest
                || forwardSpeed >= MathF.Max(1f, car.SpeedMetersPerSecond - 1f))
            {
                continue;
            }

            float side = Vector2.Dot(other.PositionMeters - onRoute, right);
            float clearance = other.Hitbox.HalfExtent(right) + TestCar.SizeMeters.Y * 0.5f + 0.5f;
            if (MathF.Abs(side - lineOffsetMeters) > clearance)
            {
                continue;
            }

            nearest = gap;
            float ownSide = Vector2.Dot(car.PositionMeters - onRoute, right);
            bool passLeft = side > 1f || (side >= -1f && ownSide < side);
            offset = passLeft ? -PassingOffsetMeters : PassingOffsetMeters;
        }

        return offset;
    }

    private void TryRecover(TestCar car, ReadOnlySpan<TestCar> traffic, int next)
    {
        Vector2 direction = route[next] - route[segment];
        float angle = MathF.Atan2(direction.Y, direction.X);
        var center = new OrientedBox(route[segment], TestCar.SizeMeters, angle);
        // Tenta o centro e as laterais da mesma seção, sem avançar na rota.
        ReadOnlySpan<float> offsets = [0f, -PassingOffsetMeters, PassingOffsetMeters];
        foreach (float offset in offsets)
        {
            var box = center with { Center = center.Center + center.Right * offset };
            if (IsFree(box, car, traffic))
            {
                car.PlaceAt(box.Center, angle);
                secondsWithoutProgress = 0f;
                return;
            }
        }

        // Com toda a seção ocupada, tenta novamente a manobra de ré.
        secondsWithoutProgress = StuckSeconds;
    }

    private bool IsFree(OrientedBox box, TestCar car, ReadOnlySpan<TestCar> traffic)
    {
        foreach (TestCar other in traffic)
        {
            if (other != car && other.IsActive && CollisionSystem.TryGetContact(box, other.Hitbox, out _, out _))
            {
                return false;
            }
        }

        foreach (Wall wall in track.Walls.Span)
        {
            if (CollisionSystem.TryGetContact(wall, box, out _, out _))
            {
                return false;
            }
        }

        return true;
    }

    private Vector2 Project(Vector2 position, int index)
    {
        Vector2 edge = route[(index + 1) % route.Count] - route[index];
        float t = Vector2.Dot(position - route[index], edge) / edge.LengthSquared();
        return route[index] + edge * Math.Clamp(t, 0f, 1f);
    }

    private Vector2 PointAhead(Vector2 point, float meters)
    {
        for (int i = 1; i <= route.Count; i++)
        {
            Vector2 next = route[(segment + i) % route.Count];
            float length = Vector2.Distance(point, next);
            if (length >= meters)
            {
                return Vector2.Lerp(point, next, meters / length);
            }
            meters -= length;
            point = next;
        }

        return point;
    }
}
