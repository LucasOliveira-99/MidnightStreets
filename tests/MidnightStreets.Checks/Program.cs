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

static OrientedBox CarAt(float x, float y, float angle = 0f)
    => new(new Vector2(x, y), TestCar.SizeMeters, angle);

static void CheckContact(Wall wall, OrientedBox box, Vector2 expectedNormal, float expectedDepth)
{
    Check(CollisionSystem.TryGetContact(wall, box, out var normal, out float depth),
        $"Contato ausente em {box.Center}");
    Check(Vector2.Distance(normal, expectedNormal) < 0.0001f, $"Normal incorreta em {box.Center}");
    Check(MathF.Abs(depth - expectedDepth) < 0.0001f, $"Penetração incorreta em {box.Center}");
}

var horizontal = new Wall(Vector2.Zero, new Vector2(4, 0));
Check(!CollisionSystem.TryGetContact(horizontal, CarAt(2, 0.91f), out _, out _),
    "Contato lateral com 1 cm de espaço livre");
CheckContact(horizontal, CarAt(2, 0.9f), Vector2.UnitY, 0f);
CheckContact(horizontal, CarAt(2, -0.75f), -Vector2.UnitY, 0.15f);
CheckContact(horizontal, CarAt(2, 0), Vector2.UnitY, 0.9f);
CheckContact(horizontal, CarAt(2, 2, MathF.PI / 2), Vector2.UnitY, 0f);
CheckContact(horizontal, CarAt(2, 2, -MathF.PI / 2), Vector2.UnitY, 0f);
CheckContact(horizontal, CarAt(2, 2.9f / MathF.Sqrt(2), MathF.PI / 4), Vector2.UnitY, 0f);
CheckContact(horizontal, CarAt(-1.9f, 0.4f), -Vector2.UnitX, 0.1f);
CheckContact(horizontal, CarAt(6, 0), Vector2.UnitX, 0f);
Check(!CollisionSystem.TryGetContact(horizontal, CarAt(6.1f, 0), out _, out _),
    "A parede se estendeu além da ponta");

var point = new Wall(new(3, 2), new(3, 2));
CheckContact(point, CarAt(3, 2.5f), Vector2.UnitY, 0.4f);
CheckContact(point, CarAt(3, 2), Vector2.UnitY, 0.9f);

var slide = CollisionSystem.ResolveWalls(CarAt(2, 0.5f), new(3, -4), [horizontal]);
Check(slide.Position == new Vector2(2, 0.9f) && slide.Velocity == new Vector2(3, 0),
    "O impacto deve preservar a velocidade tangencial");
var escape = CollisionSystem.ResolveWalls(CarAt(2, 0.9f), new(0, 2), [horizontal]);
Check(escape.Velocity == new Vector2(0, 2), "A parede bloqueou o afastamento");
var vertical = new Wall(new(0, 4), Vector2.Zero);
var corner = CollisionSystem.ResolveWalls(CarAt(0.5f, 0.5f), new(-3, -4), [horizontal, vertical]);
Check(corner.Position == new Vector2(2, 0.9f) && corner.Velocity == Vector2.Zero, "Falha na quina");
var atCorner = CollisionSystem.ResolveWalls(CarAt(2, 0.9f), new(-3, 0), [horizontal, vertical]);
Check(atCorner.Velocity == Vector2.Zero, "A tangência ocultou o contato com a outra parede");

// A frente do veículo abrange três segmentos de uma curva curta.
Wall[] bend =
[
    new(new(-2, 0.12f), new(-0.8f, 0)),
    new(new(-0.8f, 0), new(0.8f, 0)),
    new(new(0.8f, 0), new(2, 0.12f))
];
var impact = CollisionSystem.ResolveWalls(CarAt(0, 1.6f, -MathF.PI / 2), new(0, -24), bend);
Check(impact.Position.Y >= 2.01f - 0.00002f, "Um canto do carro atravessou a curva");

var track = new Track();
Check(track.Walls.Length == track.InnerBoundary.Count + track.OuterBoundary.Count,
    "Contornos incompletos");
foreach (Wall wall in track.Walls.Span)
{
    Vector2 edge = wall.End - wall.Start;
    Vector2 right = Vector2.Normalize(new Vector2(-edge.Y, edge.X));
    float angle = MathF.Atan2(edge.Y, edge.X);
    foreach (float t in new[] { 0f, 0.25f, 0.5f, 0.75f, 1f })
    {
        Vector2 at = Vector2.Lerp(wall.Start, wall.End, t);
        var box = new OrientedBox(at, TestCar.SizeMeters, angle);
        CheckContact(wall, box with { Center = at + right * 0.9f }, right, 0f);
        CheckContact(wall, box, right, 0.9f);
    }
}

foreach (int side in new[] { -1, 1 })
{
    var car = new TestCar(track.Walls);
    Vector2 direction = track.StartRight * side;

    // Percorre a reta encostado de lado, sem perder velocidade nem ser empurrado.
    Vector2 start = track.StartLineCenter + direction * (Track.WidthMeters * 0.5f - 0.9f);
    car.PlaceAt(start, track.SpawnAngleRadians);
    car.Controls = new VehicleControls(true, false, 0f, false);
    for (int i = 0; i < 90; i++)
    {
        car.Update(1f / 60f);
        Check(MathF.Abs(Vector2.Dot(car.PositionMeters - start, direction)) < 0.0001f,
            "A parede deslocou o carro em movimento paralelo");
    }
    Check(MathF.Abs(car.SpeedMetersPerSecond - 12f) < 0.001f, "A lateral prendeu na parede");

    // Bate de frente e recua após o contato.
    car.PlaceAt(track.StartLineCenter, track.SpawnAngleRadians + side * MathF.PI / 2f);
    float limit = Track.WidthMeters * 0.5f - 2f;
    for (int i = 0; i < 150; i++)
    {
        car.Controls = new VehicleControls(i < 120, i >= 120, 0f, false);
        car.Update(1f / 60f);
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

// O canto dianteiro toca os dois segmentos. A separação pode usar os eixos
// do carro, mas o deslizamento deve seguir a curva sem bloquear o avanço.
Vector2 joint = new(1.98f, 0.885f);
Wall[] curve = [new(joint, joint + new Vector2(-1.68f, 1.08f)), new(joint + new Vector2(1.6f, -1.2f), joint)];
Vector2 incoming = new(20, -10);
var glancing = CollisionSystem.ResolveWalls(CarAt(0, 0), incoming, curve);
Check(glancing.Velocity.X > 17f && glancing.Velocity.Length() < incoming.Length(),
    "A junção interrompeu o deslizamento ou acrescentou energia");

// Depois de 3 s, o carro percorreu 36 m e atingiu 24 m/s. Um salto de
// 0,1 s sem subpassos levaria o centro 0,35 m para o outro lado da parede.
Wall[] straight = [new(new(-100, 0), new(100, 0))];
foreach (int turn in new[] { -1, 1 })
{
    var car = new TestCar(straight);
    car.PlaceAt(new(0, 38.05f), -MathF.PI / 2f);
    car.Controls = new VehicleControls(true, false, 0f, false);
    for (int i = 0; i < 180; i++)
    {
        car.Update(1f / 60f);
    }
    Check(MathF.Abs(car.SpeedMetersPerSecond - VehiclePhysics.MaxSpeedMetersPerSecond) < 0.001f,
        "O teste de impacto não chegou à velocidade máxima");
    car.Update(0.1f);
    Check(MathF.Abs(car.PositionMeters.Y - 2f) < 0.0001f && car.VelocityMetersPerSecond == Vector2.Zero,
        "O impacto em velocidade máxima atravessou a parede ou gerou rebote");

    car.Controls = new VehicleControls(true, false, turn, false);
    for (int i = 0; i < 150; i++)
    {
        car.Update(1f / 60f);
        Check(car.PositionMeters.Y >= car.Hitbox.HalfExtent(Vector2.UnitY) - 0.0001f,
            "Um canto atravessou a parede ao esterçar");
    }
    Check(car.PositionMeters.X * turn > 5f && car.VelocityMetersPerSecond.Y > 0f,
        "O carro ficou preso após o impacto frontal");
}

// O carro deve deslizar pela emenda da primeira curva e só parar quando
// a parede estiver de frente para ele. A colisão não pode engatar a ré.
var driver = new TestCar(track.Walls);
driver.PlaceAt(track.SpawnPosition, track.SpawnAngleRadians);
driver.Controls = new VehicleControls(true, false, 0f, false);
for (int i = 0; i < 900; i++)
{
    driver.Update(1f / 60f);
    Check(!driver.IsReversing, "A parede inverteu o sentido da marcha");
    Check(driver.SpeedMetersPerSecond <= VehiclePhysics.MaxSpeedMetersPerSecond + 0.0001f,
        "O impacto aumentou a velocidade além do limite");
    if (i == 299)
    {
        Check(driver.SpeedMetersPerSecond > 18f, "A emenda da curva interrompeu o deslizamento");
    }
}
Check(driver.VelocityMetersPerSecond == Vector2.Zero, "O carro oscilou contra a parede");
float stoppedAngle = driver.AngleRadians;
driver.Controls = new VehicleControls(true, false, -1f, true);
driver.Update(1f / 60f);
Check(driver.AngleRadians == stoppedAngle, "O carro girou parado com o freio de mão");

// O reset não pode manter a assistência de esterço da última colisão.
var reset = new TestCar(straight);
reset.PlaceAt(new(0, 2), -MathF.PI / 2f);
reset.Controls = new VehicleControls(true, false, 0f, false);
reset.Update(1f / 60f);
reset.PlaceAt(new(0, 10), -MathF.PI / 2f);
reset.Controls = new VehicleControls(true, false, -1f, false);
reset.Update(1f / 60f);
Check(MathF.Abs(reset.AngleRadians + MathF.PI / 2f) < 0.001f,
    "O contato com a parede persistiu depois do reset");

Console.WriteLine($"Colisões e resposta a impactos verificadas nas {track.Walls.Length} paredes do circuito.");
