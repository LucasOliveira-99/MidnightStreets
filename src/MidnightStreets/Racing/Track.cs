using System.Numerics;
using MidnightStreets.Physics;

namespace MidnightStreets.Racing;

internal sealed class Track
{
    public const float WidthMeters = 12f;
    private const float MaxArcStepRadians = MathF.PI / 36f;
    private const float MaxWaypointSpacingMeters = 4f;

    private readonly List<Vector2> innerBoundary = [];
    private readonly List<Vector2> outerBoundary = [];
    private readonly List<Vector2> waypoints = [];
    private readonly Wall[] walls;

    // Os pontos de mesmo índice formam uma seção transversal da pista em metros.
    // Cada contorno fecha ligando o último ponto ao primeiro.
    public IReadOnlyList<Vector2> InnerBoundary => innerBoundary;
    public IReadOnlyList<Vector2> OuterBoundary => outerBoundary;
    public IReadOnlyList<Vector2> Waypoints => waypoints;
    public ReadOnlyMemory<Wall> Walls => walls;
    public IReadOnlyList<Checkpoint> Checkpoints { get; }
    public Checkpoint StartLine { get; }
    public Vector2 StartLineCenter => StartLine.Center;
    public Vector2 StartDirection => StartLine.Direction;
    public Vector2 StartRight => new(-StartDirection.Y, StartDirection.X);
    public Vector2 SpawnPosition => GridPosition(0);
    public float SpawnAngleRadians => MathF.Atan2(StartDirection.Y, StartDirection.X);

    public Vector2 GridPosition(int slot)
    {
        float lateral = (slot % 2 == 0 ? 1f : -1f) * (WidthMeters / 4f);
        return StartLineCenter - StartDirection * (6f + slot * 7f) + StartRight * lateral;
    }

    public Track()
    {
        // Drift Yard, em sentido anti-horário. Cada vértice indica o encontro
        // de duas retas e o raio da curva que as une pelo centro da pista.
        (Vector2 Point, float Radius)[] corners =
        [
            (new(-36, 20), 24f),
            (new(36, -20), 23f),
            (new(57, -55), 14f),
            (new(35, -78), 13f),
            (new(4, -68), 17f),
            (new(-42, -115), 14f),
            (new(-104, -32), 24f),
            (new(-96, 20), 14f)
        ];

        Vector2 center = (corners[0].Point + corners[1].Point) * 0.5f;
        Vector2 direction = Vector2.Normalize(corners[1].Point - corners[0].Point);
        Vector2 halfWidth = new Vector2(-direction.Y, direction.X) * (WidthMeters * 0.5f);
        StartLine = new Checkpoint(center - halfWidth, center + halfWidth);

        var checkpoints = new Checkpoint[corners.Length];
        for (int i = 0; i < corners.Length; i++)
        {
            Vector2 previous = corners[(i + corners.Length - 1) % corners.Length].Point;
            Vector2 next = corners[(i + 1) % corners.Length].Point;
            int first = innerBoundary.Count;
            AddCorner(previous, corners[i].Point, next, corners[i].Radius);

            // Usa a seção central de cada arco. A curva 0 fica antes da largada,
            // portanto é o último checkpoint da volta.
            int middle = (first + innerBoundary.Count - 1) / 2;
            int order = (i + corners.Length - 1) % corners.Length;
            checkpoints[order] = new Checkpoint(innerBoundary[middle], outerBoundary[middle]);
        }
        Checkpoints = checkpoints;

        // A borda externa é percorrida ao contrário para que ambas tenham a via à direita.
        walls = new Wall[innerBoundary.Count * 2];
        for (int i = 0; i < innerBoundary.Count; i++)
        {
            int next = (i + 1) % innerBoundary.Count;
            walls[2 * i] = new Wall(innerBoundary[i], innerBoundary[next]);
            walls[2 * i + 1] = new Wall(outerBoundary[next], outerBoundary[i]);

            // Preserva as seções das curvas e divide as retas longas. O fim de
            // cada trecho já é o início do próximo, inclusive no fechamento.
            Vector2 from = (innerBoundary[i] + outerBoundary[i]) * 0.5f;
            Vector2 to = (innerBoundary[next] + outerBoundary[next]) * 0.5f;
            int parts = (int)MathF.Ceiling(Vector2.Distance(from, to) / MaxWaypointSpacingMeters);
            for (int part = 0; part < parts; part++)
            {
                waypoints.Add(Vector2.Lerp(from, to, (float)part / parts));
            }
        }
    }

    private void AddCorner(Vector2 previous, Vector2 point, Vector2 next, float radius)
    {
        Vector2 incoming = Vector2.Normalize(point - previous);
        Vector2 outgoing = Vector2.Normalize(next - point);
        Vector2 right = new(-incoming.Y, incoming.X);
        float turn = MathF.Atan2(Vector2.Dot(right, outgoing), Vector2.Dot(incoming, outgoing));

        // O ponto de tangência fica a r × tan(|giro| / 2) do vértice.
        // O sinal do giro troca o lado do centro na curva para dentro.
        float trim = radius * MathF.Tan(MathF.Abs(turn) * 0.5f);
        float signedRadius = MathF.Sign(turn) * radius;
        Vector2 center = point - incoming * trim + right * signedRadius;
        int steps = (int)MathF.Ceiling(MathF.Abs(turn) / MaxArcStepRadians);
        for (int i = 0; i <= steps; i++)
        {
            var (sin, cos) = MathF.SinCos(turn * i / steps);
            Vector2 normal = right * cos - incoming * sin;
            Vector2 middle = center - normal * signedRadius;
            innerBoundary.Add(middle - normal * (WidthMeters * 0.5f));
            outerBoundary.Add(middle + normal * (WidthMeters * 0.5f));
        }
    }
}
