using System.Numerics;
using MidnightStreets.Core;
using MidnightStreets.Physics;
using MidnightStreets.Racing;
using MidnightStreets.Rendering;
using MidnightStreets.Vehicles;

if (args is ["--assets"])
{
    AssetPreview.Run(AssetChecks.Load());
    return;
}

if (args is ["--sprites"])
{
    SpriteChecks.Run(AssetChecks.Load());
    return;
}

static void Check(bool condition, string message)
{
    if (!condition)
    {
        throw new InvalidOperationException(message);
    }
}

CoreChecks.CheckWorld();
CoreChecks.CheckPedals();
CoreChecks.CheckDrift();
Console.WriteLine("Coleção de objetos, pedais e ré verificados. Drift comparado a 30, 60 e 120 FPS simulados.");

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

static void Cross(RaceProgress race, Checkpoint gate, bool reversing = false)
{
    Vector2 heading = reversing ? -gate.Direction : gate.Direction;
    race.Update(gate.Center - gate.Direction, gate.Center + gate.Direction, heading, 0.1);
}

var line = new Checkpoint(new(0, -2), new(0, 2));
Check(line.TryCross(new(-1, -2), new(3, 2), out float fraction) && fraction == 0.25f,
    "A passagem entre dois passos não foi interpolada");
Check(line.TryCross(new(-1, 2), new(0, 2), out _), "A extremidade da faixa foi ignorada");
Check(!line.TryCross(new(-1, 2.1f), new(1, 2.1f), out _), "Passagem por fora da pista");
Check(!line.TryCross(new(1, 0), new(-1, 0), out _), "Passagem na contramão");
Check(!line.TryCross(Vector2.Zero, Vector2.Zero, out _)
    && !line.TryCross(Vector2.Zero, Vector2.UnitX, out _), "Passagem repetida sobre a linha");

var race = new RaceProgress(track);
var startLine = track.StartLine;
var gates = track.Checkpoints;
Check(gates.Count == 8, "O Drift Yard deve ter um checkpoint por curva");
Cross(race, gates[0]);
Cross(race, startLine, reversing: true);
race.Update(startLine.Center + startLine.Direction, startLine.Center - startLine.Direction, -startLine.Direction, 0.1);
Check(!race.HasStarted && race.ElapsedSeconds == 0 && race.PassedCheckpoints == 0,
    "A prova começou antes de uma largada válida");

Cross(race, startLine);
Check(race.HasStarted && race.CompletedLaps == 0 && Math.Abs(race.ElapsedSeconds - 0.05) < 0.00001,
    "A largada contou uma volta ou incluiu o tempo de aproximação");
Cross(race, gates[1]);
Cross(race, gates[0], reversing: true);
Check(race.PassedCheckpoints == 0, "Um checkpoint fora de ordem ou em ré foi aceito");
Cross(race, gates[0]);
Cross(race, gates[0]);
Check(race.PassedCheckpoints == 1, "O mesmo checkpoint foi contado duas vezes");
foreach (Checkpoint gate in gates.Skip(2))
{
    Cross(race, gate);
}
Cross(race, startLine);
Check(race.CompletedLaps == 0 && race.PassedCheckpoints == 0, "Um atalho validou a volta ou parte dela");

foreach (Checkpoint gate in gates)
{
    Cross(race, gate);
}
Cross(race, startLine, reversing: true);
race.Update(startLine.Center + startLine.Direction, startLine.Center - startLine.Direction, -startLine.Direction, 0.1);
Check(race.CompletedLaps == 0, "A chegada em ré ou na contramão completou a volta");
race.Reset();
Check(!race.HasStarted && race.PassedCheckpoints == 0 && race.ElapsedSeconds == 0,
    "O reinício durante a corrida preservou progresso");

// Segue o centro da pista na ordem da geometria, independente da lista de checkpoints.
int sections = track.InnerBoundary.Count;
Vector2 Middle(int index) => (track.InnerBoundary[index % sections] + track.OuterBoundary[index % sections]) / 2f;
int startSection = Enumerable.Range(0, sections).Single(i => startLine.TryCross(Middle(i), Middle(i + 1), out _));
for (int i = 0; i <= 3 * sections; i++)
{
    Vector2 previous = Middle(startSection + i);
    Vector2 current = Middle(startSection + i + 1);
    race.Update(previous, current, Vector2.Normalize(current - previous), 0.1);
    Check(race.CompletedLaps == i / sections, "Contagem de voltas incorreta no trajeto do Drift Yard");
    Check(race.IsFinished == (i == 3 * sections), "Fim da corrida fora da terceira chegada");
}

double finalTime = race.ElapsedSeconds;
Check(race.CurrentLap == 3 && Math.Abs(finalTime - 3 * sections * 0.1) < 0.00001,
    "O tempo final incluiu a fração do passo após a chegada");
Cross(race, startLine);
Cross(race, gates[0]);
Check(race.CompletedLaps == 3 && race.ElapsedSeconds == finalTime, "A chegada foi registrada mais de uma vez");
race.Reset();
Check(!race.IsFinished && !race.HasStarted && race.CompletedLaps == 0 && race.CurrentLap == 1
    && race.PassedCheckpoints == 0 && race.ElapsedSeconds == 0, "O reinício após a chegada deixou estado residual");
Console.WriteLine("Largada, checkpoints, três voltas, chegada e reinício verificados.");

static void CheckOpponent(Track circuit)
{
    var route = circuit.Waypoints;
    Check(route.Count > 1, "Traçado do rival vazio");
    for (int i = 0; i < route.Count; i++)
    {
        float spacing = Vector2.Distance(route[i], route[(i + 1) % route.Count]);
        Check(spacing is > 0f and <= 4.0001f, $"Espaçamento incorreto após o waypoint {i}");
    }

    const float dt = 1f / 60f;
    var rival = new TestCar(circuit.Walls);
    var pilot = new OpponentDriver(circuit);
    var progress = new RaceProgress(circuit);
    Vector2 grid = circuit.GridPosition(1);
    Check(Vector2.Dot(grid - circuit.SpawnPosition, circuit.StartDirection) < -TestCar.SizeMeters.X,
        "A segunda vaga deve ficar atrás da primeira");
    rival.PlaceAt(grid, circuit.SpawnAngleRadians);
    pilot.Reset(grid);
    Vector2 firstTarget = pilot.Target;
    int crossings = 0;
    bool braked = false;
    for (int step = 0; step < 90 * 60 && !progress.IsFinished; step++)
    {
        Vector2 previous = rival.PositionMeters;
        pilot.UpdateControls(rival, dt);
        Check(rival.PositionMeters == previous, "O rival precisou de reposicionamento durante a corrida");
        braked |= rival.Controls.BrakeOrReverse;
        rival.Update(dt);
        Check(!rival.IsReversing && rival.SpeedMetersPerSecond <= VehiclePhysics.MaxSpeedMetersPerSecond + 0.0001f,
            "O rival deu ré ou excedeu o limite de velocidade durante a corrida");
        int passed = progress.PassedCheckpoints;
        progress.Update(previous, rival.PositionMeters, rival.Hitbox.Forward, dt);
        if (progress.PassedCheckpoints > passed)
        {
            crossings++;
        }
    }
    Check(progress.IsFinished && crossings == circuit.Checkpoints.Count * RaceManager.TotalLaps && braked,
        "O rival deve frear nas curvas e completar todas as voltas com os checkpoints em ordem");

    // Simula um bloqueio mantendo o carro imóvel enquanto o piloto tenta sair.
    rival.PlaceAt(grid, circuit.SpawnAngleRadians);
    pilot.Reset(grid);
    Check(pilot.Target == firstTarget, "O reinício não restaurou o alvo do rival");
    int reverseSteps = 0;
    for (int step = 0; step < 4 * 60; step++)
    {
        pilot.UpdateControls(rival, dt);
        if (rival.Controls.BrakeOrReverse)
        {
            reverseSteps++;
        }
    }
    Check(reverseSteps == 45 && rival.Controls.Accelerate && rival.PositionMeters == grid,
        "O rival deve tentar 0,75 s de ré e voltar a acelerar antes de ser reposicionado");
    for (int step = 0; step < 60; step++)
    {
        pilot.UpdateControls(rival, dt);
    }
    Check(route.Contains(rival.PositionMeters) && Vector2.Dot(rival.PositionMeters - grid, circuit.StartDirection) <= 0f,
        "A recuperação deve usar o último waypoint sem adiantar o carro");
    foreach (Wall wall in circuit.Walls.Span)
    {
        Check(!CollisionSystem.TryGetContact(wall, rival.Hitbox, out _, out _), "Rival reposicionado em uma parede");
    }

    var blocker = new TestCar(circuit.Walls);
    blocker.PlaceAt(rival.PositionMeters, rival.AngleRadians);
    rival.PlaceAt(grid, circuit.SpawnAngleRadians);
    pilot.Reset(grid);
    TestCar[] traffic = [blocker, rival];
    for (int step = 0; step < 5 * 60; step++)
    {
        pilot.UpdateControls(rival, dt, traffic);
    }
    Check(rival.PositionMeters != grid
        && !CollisionSystem.TryGetContact(rival.Hitbox, blocker.Hitbox, out _, out _)
        && MathF.Abs(Vector2.Dot(rival.PositionMeters - blocker.PositionMeters, circuit.StartDirection)) < 0.001f,
        "Com o waypoint ocupado, o rival deve encontrar espaço na mesma seção");
}

CheckOpponent(track);
Console.WriteLine("Waypoints, três voltas do rival e recuperação em caso de bloqueio verificados.");

static void CheckCarImpacts()
{
    var box = CarAt(0, 0);
    Check(!CollisionSystem.TryGetContact(box, CarAt(0, 1.81f), out _, out _),
        "Carrocerias com 1 cm de folga não devem colidir");
    Check(CollisionSystem.TryGetContact(box, CarAt(4, 0), out var normal, out float depth)
        && normal == Vector2.UnitX && depth == 0f, "Tangência entre frente e traseira");
    Check(CollisionSystem.TryGetContact(box, CarAt(2.8f, 0, MathF.PI / 2), out _, out depth)
        && MathF.Abs(depth - 0.1f) < 0.0001f, "Penetração perpendicular incorreta");
    Check(!CollisionSystem.TryGetContact(box, CarAt(3.8f, 2.5f, -MathF.PI / 4f), out _, out _),
        "O eixo do carro girado deve separar os cantos");

    var a = new TestCar();
    var b = new TestCar();
    TestCar[] pair = [a, b];
    a.ApplyImpact(Vector2.Zero, new(18, 2));
    b.PlaceAt(new(3.8f, 0), 0);
    b.ApplyImpact(Vector2.Zero, new(6, -1));
    CollisionSystem.ResolveCars(pair);
    Check(a.VelocityMetersPerSecond == new Vector2(12, 2) && b.VelocityMetersPerSecond == new Vector2(12, -1),
        "A batida traseira deve dividir a velocidade normal e preservar as componentes laterais");
    Check(MathF.Abs(b.PositionMeters.X - a.PositionMeters.X - 4f) < 0.0001f,
        "A colisão traseira deixou os carros sobrepostos");
    b.ApplyImpact(Vector2.Zero, new(2, 0));
    CollisionSystem.ResolveCars(pair);
    Check(b.VelocityMetersPerSecond.X == 14f, "O contato freou um carro que já se afastava");

    a.PlaceAt(new(-2.1f, 0), 0);
    b.PlaceAt(new(2.1f, 0), MathF.PI);
    a.ApplyImpact(Vector2.Zero, new(24, 0));
    b.ApplyImpact(Vector2.Zero, new(-24, 0));
    new GameWorld(a, b).Update(1f / 60f);
    Check(b.PositionMeters.X - a.PositionMeters.X >= 3.9999f
        && a.SpeedMetersPerSecond < 0.001f && b.SpeedMetersPerSecond < 0.001f,
        "A batida frontal a 48 m/s de aproximação deve parar os dois carros");

    a.PlaceAt(Vector2.Zero, 0);
    b.PlaceAt(Vector2.Zero, 0);
    CollisionSystem.ResolveCars(pair);
    Check(Vector2.Distance(a.PositionMeters, b.PositionMeters) >= 1.7999f,
        "A separação falhou com os centros coincidentes");
}

CheckCarImpacts();
Console.WriteLine("Contato entre carrocerias, separação e transferência de velocidade verificados.");

static void CheckSeparation(ReadOnlySpan<TestCar> cars)
{
    for (int i = 0; i < cars.Length; i++)
    {
        for (int j = i + 1; j < cars.Length; j++)
        {
            if (cars[i].IsActive && cars[j].IsActive
                && CollisionSystem.TryGetContact(cars[i].Hitbox, cars[j].Hitbox, out _, out float depth))
            {
                Check(depth < 0.0001f, $"Sobreposição de {depth} m entre os carros {i} e {j}");
            }
        }
    }
}

// Quatro carros em fila atingem a parede juntos e continuam acelerando.
var queue = new GameWorld(new TestCar(straight), new TestCar(straight), new TestCar(straight), new TestCar(straight));
for (int i = 0; i < queue.Cars.Length; i++)
{
    TestCar vehicle = queue.Cars[i];
    vehicle.PlaceAt(new(0, 38.05f + TestCar.SizeMeters.X * i), -MathF.PI / 2f);
    vehicle.Controls = new VehicleControls(true, false, 0, false);
}
for (int step = 0; step < 300; step++)
{
    queue.Update(1f / 60f);
    CheckSeparation(queue.Cars);
    Check(queue.Cars[0].PositionMeters.Y >= 1.9999f, "Os demais carros empurraram o primeiro através do muro");
}
Check(queue.Cars[0].PositionMeters.Y < 2.001f, "A fila não chegou ao muro");
foreach (TestCar vehicle in queue.Cars)
{
    Check(vehicle.SpeedMetersPerSecond == 0f && MathF.Abs(vehicle.PositionMeters.X) < 0.0001f,
        "A fila parada acumulou velocidade ou deslizou de lado sem esterço");
}
queue.Cars[3].Controls = new VehicleControls(true, false, 1, false);
for (int step = 0; step < 180; step++)
{
    queue.Update(1f / 60f);
    CheckSeparation(queue.Cars);
}
Check(queue.Cars[3].PositionMeters.X > 4f, "O último carro não conseguiu esterçar para sair da fila");

static void StartRace(RaceManager session)
{
    Check(session.Phase == RacePhase.Ready && session.Result == null && session.Player.TotalSeconds == 0,
        "A corrida deve iniciar no grid com o tempo zerado");
    session.StartCountdown();
    for (int i = 0; i < 180; i++)
    {
        Check(session.Phase == RacePhase.Countdown && session.Countdown == 3 - i / 60,
            "A contagem deve exibir cada número por um segundo");
        session.AdvanceCountdown();
    }
    Check(session.Phase == RacePhase.Racing && session.Countdown == 0 && session.Player.TotalSeconds == 0,
        "O relógio da corrida incluiu a contagem regressiva");
}

static void CheckTraffic(Track circuit, bool drivePlayer)
{
    const float dt = (float)RaceManager.StepSeconds;
    var cars = Enumerable.Range(0, 4).Select(_ => new TestCar(circuit.Walls)).ToArray();
    var world = new GameWorld(cars);
    // Na corrida completa, um piloto de teste fornece apenas os comandos da vaga zero.
    OpponentDriver[] pilots = [new(circuit), new(circuit), new(circuit, 0.96f, 1.6f), new(circuit, 0.92f, -1.6f)];
    int firstDriver = drivePlayer ? 0 : 1;
    var session = new RaceManager(circuit, cars.Length);
    for (int i = 0; i < cars.Length; i++)
    {
        cars[i].PlaceAt(circuit.GridPosition(i), circuit.SpawnAngleRadians);
        foreach (Wall wall in circuit.Walls.Span)
        {
            Check(!CollisionSystem.TryGetContact(wall, cars[i].Hitbox, out _, out _), "Vaga sobre uma parede");
        }
    }
    CheckSeparation(cars);
    for (int i = firstDriver; i < pilots.Length; i++)
    {
        pilots[i].Reset(cars[i].PositionMeters);
    }

    StartRace(session);
    Vector2 obstacle = circuit.StartLineCenter + circuit.StartDirection * 14f;
    if (!drivePlayer)
    {
        cars[0].PlaceAt(obstacle, circuit.SpawnAngleRadians);
    }
    var previous = new Vector2[cars.Length];
    int crossings = 0;
    for (int step = 0; step < 90 * 60; step++)
    {
        for (int i = 0; i < cars.Length; i++)
        {
            previous[i] = cars[i].PositionMeters;
            if (i >= firstDriver && cars[i].IsActive)
            {
                pilots[i].UpdateControls(cars[i], dt, world.Cars);
                Check(previous[i] == cars[i].PositionMeters, $"O piloto da vaga {i} precisou de reposicionamento");
            }
        }
        world.Update(dt);
        CheckSeparation(world.Cars);
        int passed = session.Player.PassedCheckpoints;
        session.Update(previous, world.Cars);
        if (session.Player.PassedCheckpoints > passed)
        {
            crossings++;
        }
        if (session.Result != null || (!drivePlayer && session.Standings[2].FinishSeconds.HasValue))
        {
            break;
        }
    }

    if (drivePlayer)
    {
        RaceResult result = session.Result ?? throw new InvalidOperationException("O jogador não completou a corrida");
        Check(session.Phase == RacePhase.Finished && session.Player.CompletedLaps == RaceManager.TotalLaps
            && crossings == circuit.Checkpoints.Count * RaceManager.TotalLaps, "Chegada sem todos os checkpoints");
        Check(result.TotalSeconds > 0 && result.Standings.Count == cars.Length
            && result.Standings[result.Position - 1].GridIndex == 0
            && result.Standings[result.Position - 1].FinishSeconds == result.TotalSeconds,
            "A posição ou o tempo do jogador diverge da classificação");
        Console.WriteLine($"Corrida simulada com {cars.Length} carros, {crossings} checkpoints e chegada em {result.TotalSeconds:F3} s.");
        return;
    }

    Check(cars.Skip(1).All(c => !c.IsActive) && session.Standings[2].FinishSeconds.HasValue,
        "Os três rivais devem completar três voltas com o jogador parado na reta");
    Check(session.PlayerPosition == 4 && session.Result == null && session.Phase == RacePhase.Racing,
        "A chegada dos rivais deve manter o jogador na prova em quarto lugar");
    Check(cars[0].PositionMeters == obstacle, "O jogador parado foi arrastado pelos rivais");

    cars[0].PlaceAt(cars[1].PositionMeters, cars[1].AngleRadians);
    world.Update(dt);
    Check(cars[0].PositionMeters == cars[1].PositionMeters, "Um rival que já chegou bloqueou a passagem");
    for (int i = 0; i < cars.Length; i++)
    {
        cars[i].PlaceAt(circuit.GridPosition(i), circuit.SpawnAngleRadians);
        Check(cars[i].IsActive && cars[i].Controls == default, "O reset não reativou o carro no grid");
    }
}

CheckTraffic(track, drivePlayer: false);
CheckTraffic(track, drivePlayer: true);
Console.WriteLine("Impacto em fila, grid, três rivais em pista, chegada e retorno dos carros verificados.");

static void CheckRaceOrder(Track circuit)
{
    var cars = Enumerable.Range(0, 4).Select(_ => new TestCar()).ToArray();
    var session = new RaceManager(circuit, cars.Length);
    var previous = new Vector2[cars.Length];
    Checkpoint start = circuit.StartLine;

    // Isola a cronometragem da física para controlar a fração exata do cruzamento.
    void Pass(int slot, Checkpoint gate, float fraction = 0.5f)
    {
        previous[slot] = gate.Center - gate.Direction * fraction;
        cars[slot].PlaceAt(gate.Center + gate.Direction * (1f - fraction),
            MathF.Atan2(gate.Direction.Y, gate.Direction.X));
    }

    void PassTogether(Checkpoint gate)
    {
        for (int i = 0; i < cars.Length; i++)
        {
            Pass(i, gate);
        }
        session.Update(previous, cars);
    }

    PassTogether(start);
    session.StartCountdown();
    PassTogether(start);
    Check(!session.Player.HasStarted && session.Player.TotalSeconds == 0, "A passagem antes do sinal foi aceita");
    session.Abort();
    PassTogether(start);
    Check(session.Phase == RacePhase.Aborted && session.Result == null, "O abandono gerou resultado");
    session.Reset();
    StartRace(session);

    PassTogether(start);
    Check(session.PlayerPosition == 1 && session.Standings[3].GridIndex == 3,
        "Um empate antes da chegada deve respeitar a ordem do grid");
    for (int i = 0; i < cars.Length; i++)
    {
        previous[i] = cars[i].PositionMeters;
        cars[i].PlaceAt(start.Center + (i + 1) * 3f * start.Direction, circuit.SpawnAngleRadians);
    }
    session.Update(previous, cars);
    Check(session.PlayerPosition == 4 && session.Standings[0].GridIndex == 3,
        "A ultrapassagem dentro do mesmo trecho não mudou a classificação");
    for (int i = 0; i < cars.Length; i++)
    {
        previous[i] = cars[i].PositionMeters;
    }
    Pass(0, circuit.Checkpoints[0]);
    Pass(3, circuit.Checkpoints[1]);
    session.Update(previous, cars);
    Check(session.PlayerPosition == 1 && session.Player.PassedCheckpoints == 1,
        "O checkpoint ignorado pelo rival valeu mais que a sequência válida");
    session.Abort();
    double stopped = session.Player.TotalSeconds;
    PassTogether(start);
    Check(session.Result == null && session.Player.TotalSeconds == stopped, "A corrida continuou após o abandono");

    session.Reset();
    StartRace(session);
    Pass(0, start, 0.9f);
    Pass(1, start, 0.1f);
    Pass(2, start);
    Pass(3, start);
    session.Update(previous, cars);
    for (int lap = 1; lap <= RaceManager.TotalLaps; lap++)
    {
        foreach (Checkpoint checkpoint in circuit.Checkpoints)
        {
            PassTogether(checkpoint);
        }
        if (lap < RaceManager.TotalLaps)
        {
            PassTogether(start);
        }
    }

    // O jogador foi o último a sair da faixa e fez voltas mais rápidas,
    // mas o rival 1 chegou primeiro. Os rivais 1 e 2 empatam no sinal final.
    Pass(0, start, 0.75f);
    Pass(1, start, 0.25f);
    Pass(2, start, 0.25f);
    previous[3] = cars[3].PositionMeters;
    double before = session.Player.TotalSeconds;
    session.Update(previous, cars);
    RaceResult snapshot = session.Result ?? throw new InvalidOperationException("A chegada não gerou resultado");
    Check(session.Phase == RacePhase.Finished && snapshot.Position == 3
        && snapshot.Standings.Select(s => s.GridIndex).SequenceEqual(new[] { 1, 2, 0, 3 })
        && snapshot.Standings[3].FinishSeconds == null, "Ordem de chegada, empate ou tempo pendente incorreto");
    Check(Math.Abs(snapshot.TotalSeconds - before - 0.75 * RaceManager.StepSeconds) < 0.000001,
        "A classificação usou o tempo desde a faixa ou arredondou a chegada");
    PassTogether(start);
    session.Abort();
    Check(ReferenceEquals(snapshot, session.Result), "O resultado foi emitido duas vezes ou apagado após a chegada");
    session.Reset();
    Check(session.Phase == RacePhase.Ready && session.Result == null && session.PlayerPosition == 1
        && session.Player.TotalSeconds == 0 && session.Player.PassedCheckpoints == 0
        && session.Standings.ToArray().All(s => s.FinishSeconds == null && s.CompletedLaps == 0)
        && snapshot.Standings[0].FinishSeconds.HasValue, "O reset preservou progresso ou alterou o resultado anterior");
}

CheckRaceOrder(track);
Console.WriteLine("Contagem, ultrapassagem, abandono, desempate, resultado único e reinício verificados.");

// Compara a projeção usada pela classificação com o comprimento percorrido
// pelo centro de cada curva, sem calcular os trechos a partir dos próprios resultados.
int sector = 0;
float along = 0f;
Vector2 lastPoint = startLine.Center;
for (int i = 1; i <= sections; i++)
{
    Vector2 pointOnTrack = Middle(startSection + i);
    along += Vector2.Distance(lastPoint, pointOnTrack);
    Check(MathF.Abs(track.SectorDistance(sector, pointOnTrack) - along) < 0.001f,
        $"Distância incorreta na curva do trecho {sector}");
    if (sector < gates.Count && pointOnTrack == gates[sector].Center)
    {
        sector++;
        along = 0f;
    }
    lastPoint = pointOnTrack;
}
along += Vector2.Distance(lastPoint, startLine.Center);
Check(sector == gates.Count && MathF.Abs(track.SectorDistance(sector, startLine.Center) - along) < 0.001f,
    "O trecho final não termina na faixa de chegada");

Check(SpeedDisplay.Speedometer(24f, UnitSystem.Metric) == $"{86.4:F1} km/h"
    && SpeedDisplay.Speedometer(24f, UnitSystem.Imperial) == $"{53.7:F1} mph",
    "Conversão incorreta da velocidade em m/s no velocímetro");
Check(SpeedDisplay.AccelerationRange(60, UnitSystem.Metric) == $"0-{96.56:F2} km/h"
    && SpeedDisplay.AccelerationRange(100, UnitSystem.Metric) == $"0-{160.93:F2} km/h"
    && SpeedDisplay.AccelerationRange(60, UnitSystem.Imperial) == "0-60 mph"
    && SpeedDisplay.AccelerationRange(100, UnitSystem.Imperial) == "0-100 mph",
    "Os intervalos de aceleração devem preservar as velocidades de referência");
var stock = AssetChecks.Load();
foreach (var car in stock.Cars)
{
    Check(car.TopSpeed(UnitSystem.Metric) == $"{car.TopSpeedKmh} km/h"
        && car.TopSpeed(UnitSystem.Imperial) == $"{car.TopSpeedMph} mph",
        $"Velocidade máxima incorreta na ficha de {car.Id}");
}
Console.WriteLine("Velocímetro, aceleração e velocidade máxima verificados em km/h e mph.");
Console.WriteLine("Fichas dos quatro carros, transparência, pivôs, animações e arquivos de áudio verificados.");
