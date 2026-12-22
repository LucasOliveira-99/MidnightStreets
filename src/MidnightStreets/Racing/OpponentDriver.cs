using System.Numerics;
using MidnightStreets.Physics;
using MidnightStreets.Vehicles;

namespace MidnightStreets.Racing;

internal sealed class OpponentDriver(Track track)
{
    private const float BaseLookAheadMeters = 6f;
    private const float LookAheadSeconds = 0.18f;
    private const float FullSteeringRadians = 0.42f;
    private const float TightBendRadians = 0.8f;
    private const float TightBendSpeed = 15f;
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
        Target = PointAhead(Project(position, segment), BaseLookAheadMeters);
    }

    public void UpdateControls(TestCar car, float deltaSeconds)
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
            Vector2 direction = route[next] - route[segment];
            car.PlaceAt(route[segment], MathF.Atan2(direction.Y, direction.X));
            secondsWithoutProgress = 0f;
        }

        Vector2 onRoute = Project(car.PositionMeters, segment);
        float speed = car.SpeedMetersPerSecond;
        float lookAhead = BaseLookAheadMeters + speed * LookAheadSeconds;
        Target = PointAhead(onRoute, lookAhead);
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
        Vector2 beyond = PointAhead(onRoute, lookAhead + 10f);
        Vector2 approach = Vector2.Normalize(Target - onRoute);
        Vector2 exit = Vector2.Normalize(beyond - Target);
        float bend = MathF.Acos(Math.Clamp(Vector2.Dot(approach, exit), -1f, 1f));
        float severity = Math.Clamp(MathF.Max(bend, MathF.Abs(error)) / TightBendRadians, 0f, 1f);
        float targetSpeed = float.Lerp(VehiclePhysics.MaxSpeedMetersPerSecond, TightBendSpeed, severity);
        car.Controls = new VehicleControls(speed < targetSpeed - 0.2f, speed > targetSpeed + 0.5f, steering, false);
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
