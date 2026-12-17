using System.Numerics;
using MidnightStreets.Physics;
using MidnightStreets.Racing;
using MidnightStreets.Vehicles;

static void Check(bool condition, string message)
{
    if (!condition)
    {
        throw new InvalidOperationException(message);
    }
}

static void CheckContact(Wall wall, Vector2 center, Vector2 expectedNormal, float expectedDepth)
{
    Check(CollisionSystem.TryGetContact(wall, center, 1f, out var normal, out float depth),
        $"Contato ausente em {center}");
    Check(Vector2.Distance(normal, expectedNormal) < 0.0001f, $"Normal incorreta em {center}");
    Check(MathF.Abs(depth - expectedDepth) < 0.0001f, $"Penetração incorreta em {center}");
}

var horizontal = new Wall(Vector2.Zero, new Vector2(4, 0));
CheckContact(horizontal, new(2, 0.75f), Vector2.UnitY, 0.25f);
CheckContact(horizontal, new(2, -1), -Vector2.UnitY, 0f);
CheckContact(horizontal, new(2, 0), Vector2.UnitY, 1f);
CheckContact(horizontal, new(-0.3f, 0.4f), new(-0.6f, 0.8f), 0.5f);
CheckContact(horizontal, new(5, 0), Vector2.UnitX, 0f);
Check(!CollisionSystem.TryGetContact(horizontal, new(5.1f, 0), 1f, out _, out _),
    "A parede se estendeu além da ponta");

var point = new Wall(new(3, 2), new(3, 2));
CheckContact(point, new(3, 2.5f), Vector2.UnitY, 0.5f);
CheckContact(point, point.Start, Vector2.UnitX, 1f);

var slide = CollisionSystem.ResolveWalls(new(2, 0.5f), new(3, -4), 1f, [horizontal]);
Check(slide.Position == new Vector2(2, 1) && slide.Velocity == new Vector2(3, 0),
    "O impacto deve preservar a velocidade tangencial");
var escape = CollisionSystem.ResolveWalls(new(2, 1), new(0, 2), 1f, [horizontal]);
Check(escape.Velocity == new Vector2(0, 2), "A parede bloqueou o afastamento");
var vertical = new Wall(new(0, 4), Vector2.Zero);
var corner = CollisionSystem.ResolveWalls(new(0.5f, 0.5f), new(-3, -4), 1f, [horizontal, vertical]);
Check(corner.Position == Vector2.One && corner.Velocity == Vector2.Zero, "Falha na quina");

var track = new Track();
const float radius = TestCar.CollisionRadiusMeters;
Check(track.Walls.Length == track.InnerBoundary.Count + track.OuterBoundary.Count,
    "Contornos incompletos");
foreach (Wall wall in track.Walls)
{
    Vector2 edge = wall.End - wall.Start;
    Vector2 right = Vector2.Normalize(new Vector2(-edge.Y, edge.X));
    foreach (float t in new[] { 0f, 0.25f, 0.5f, 0.75f, 1f })
    {
        Vector2 at = Vector2.Lerp(wall.Start, wall.End, t);
        Vector2 tangent = at + right * radius;
        Check(CollisionSystem.TryGetContact(wall, tangent, radius, out _, out float depth)
            && depth < 0.0001f, $"Tangência perdida em {at}");
        Check(CollisionSystem.TryGetContact(wall, at, radius, out var normal, out _)
            && Vector2.Dot(normal, right) > 0.999f, $"Normal invertida em {at}");
    }
}

// Na reta da largada, bate de frente em cada borda e recua após o contato.
foreach (int side in new[] { -1, 1 })
{
    var car = new TestCar();
    car.PlaceAt(track.StartLineCenter, track.SpawnAngleRadians + side * MathF.PI / 2f);
    Vector2 direction = track.StartRight * side;
    float limit = Track.WidthMeters * 0.5f - radius;
    for (int i = 0; i < 150; i++)
    {
        car.Controls = new VehicleControls(i < 120, i >= 120, 0f, false);
        car.Update(1f / 60f);
        car.ResolveWallCollisions(track.Walls);
        float offset = Vector2.Dot(car.PositionMeters - track.StartLineCenter, direction);
        Check(offset <= limit + 0.0001f, "O carro atravessou a parede");
        if (i == 119)
        {
            Check(MathF.Abs(offset - limit) < 0.0001f, "O carro não chegou à parede");
            Check(car.VelocityMetersPerSecond == Vector2.Zero && !car.IsReversing,
                "O impacto frontal deixou velocidade residual");
        }
    }

    Check(car.IsReversing && Vector2.Dot(car.VelocityMetersPerSecond, direction) < 0f,
        "Não foi possível recuar após o impacto");
}

Console.WriteLine($"Colisões verificadas nas {track.Walls.Length} paredes do circuito.");
