using System.Numerics;
using System.Text.Json;
using MidnightStreets.Core;
using MidnightStreets.Physics;
using MidnightStreets.Racing;
using MidnightStreets.Rendering;
using MidnightStreets.Vehicles;
using Raylib_cs;

namespace MidnightStreets.Scenes;

internal sealed class TestScene : GameScene
{
    private const float PixelsPerMeter = 12f;
    private static readonly Color Midnight = new(12, 14, 28, 255);
    private static readonly Color Cyan = new(86, 235, 241, 255);
    private static readonly Color Pink = new(255, 95, 153, 255);
    private static readonly Color Violet = new(188, 137, 255, 255);
    private static readonly Color White = new(240, 243, 255, 255);

    // A vaga define o visual até a seleção de modelos. Os atributos permanecem iguais.
    internal static IReadOnlyList<string> GridSprites { get; } = ["hatch_03", "coupe_01", "hatch_02", "hatch_01"];

    private sealed record Rival(TestCar Car, OpponentDriver Driver);

    private readonly TestCar car;
    private readonly Track track = new();
    private readonly RaceManager race;
    private readonly Rival[] rivals;
    private readonly CameraController camera = new();
    private readonly GameWorld world;
    private bool showDebug;
    private double accumulatorSeconds;
    private float lastDeltaSeconds;

    public TestScene()
    {
        car = new TestCar(track.Walls);
        Rival CreateRival(Color paint, float pace, float offset) => new(
            new TestCar(track.Walls) { Paint = paint },
            new OpponentDriver(track, pace, offset));

        rivals =
        [
            CreateRival(new Color(140, 164, 255, 255), 1f, 0f),
            CreateRival(new Color(117, 203, 249, 255), 0.96f, 1.6f),
            CreateRival(new Color(253, 134, 92, 255), 0.92f, -1.6f)
        ];
        world = new GameWorld([car, .. rivals.Select(r => r.Car)]);
        race = new RaceManager(track, world.Cars.Length);
        ReturnToStart();
    }

    public override void LoadAssets(AssetManager assets)
    {
        // Uma cena reaberta não pode conservar texturas da janela anterior.
        foreach (TestCar vehicle in world.Cars)
        {
            vehicle.Sprite = null;
        }

        StockSheet sheet;
        try
        {
            sheet = StockSheet.Load();
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or InvalidDataException or JsonException)
        {
            Console.Error.WriteLine($"Falha ao ler cars/stock.json. Usando carros geométricos. {error.Message}");
            return;
        }

        for (int i = 0; i < world.Cars.Length; i++)
        {
            try
            {
                world.Cars[i].Sprite = VehicleSprite.Load(assets, sheet, GridSprites[i]);
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException or InvalidDataException)
            {
                Console.Error.WriteLine($"Usando carro geométrico para {GridSprites[i]}. {error.Message}");
            }
        }
    }

    private void ReturnToStart()
    {
        accumulatorSeconds = 0;
        lastDeltaSeconds = 0f;
        race.Reset();
        car.PlaceAt(track.SpawnPosition, track.SpawnAngleRadians);
        for (int i = 0; i < rivals.Length; i++)
        {
            Rival rival = rivals[i];
            rival.Car.PlaceAt(track.GridPosition(i + 1), track.SpawnAngleRadians);
            rival.Driver.Reset(rival.Car.PositionMeters);
        }
        camera.SnapTo(car.PositionMeters);
    }

    public override void Update(float deltaSeconds)
    {
        if (Raylib.IsKeyPressed(KeyboardKey.F3))
        {
            showDebug = !showDebug;
        }

        if (Raylib.IsKeyPressed(KeyboardKey.R))
        {
            ReturnToStart();
            return;
        }

        lastDeltaSeconds = deltaSeconds;
        if (race.Phase is RacePhase.Finished or RacePhase.Aborted)
        {
            return;
        }

        if (race.Phase == RacePhase.Ready)
        {
            if (!Raylib.IsKeyPressed(KeyboardKey.Enter) && !Raylib.IsKeyPressed(KeyboardKey.W)
                && !Raylib.IsKeyPressed(KeyboardKey.Up))
            {
                return;
            }
            race.StartCountdown();
        }

        if (Raylib.IsKeyPressed(KeyboardKey.Backspace))
        {
            race.Abort();
            StopCars();
            return;
        }

        bool accelerate = Raylib.IsKeyDown(KeyboardKey.W) || Raylib.IsKeyDown(KeyboardKey.Up);
        bool brakeOrReverse = Raylib.IsKeyDown(KeyboardKey.S) || Raylib.IsKeyDown(KeyboardKey.Down);
        bool left = Raylib.IsKeyDown(KeyboardKey.A) || Raylib.IsKeyDown(KeyboardKey.Left);
        bool right = Raylib.IsKeyDown(KeyboardKey.D) || Raylib.IsKeyDown(KeyboardKey.Right);
        bool handbrake = Raylib.IsKeyDown(KeyboardKey.Space);
        float steering = (right ? 1f : 0f) - (left ? 1f : 0f);
        var controls = new VehicleControls(accelerate, brakeOrReverse, steering, handbrake);

        accumulatorSeconds += deltaSeconds;
        while (accumulatorSeconds >= RaceManager.StepSeconds)
        {
            accumulatorSeconds -= RaceManager.StepSeconds;
            if (race.Phase == RacePhase.Countdown)
            {
                race.AdvanceCountdown();
                continue;
            }

            car.Controls = controls;
            SimulateStep();
            if (race.Phase == RacePhase.Finished)
            {
                StopCars();
                break;
            }
        }
    }

    private void StopCars()
    {
        accumulatorSeconds = 0;
        foreach (TestCar vehicle in world.Cars)
        {
            vehicle.Stop();
        }
    }

    private void SimulateStep()
    {
        const float dt = (float)RaceManager.StepSeconds;
        foreach (Rival rival in rivals)
        {
            if (rival.Car.IsActive)
            {
                rival.Driver.UpdateControls(rival.Car, dt, world.Cars);
            }
        }

        // O salto de uma recuperação não pode validar checkpoints.
        Span<Vector2> previous = stackalloc Vector2[world.Cars.Length];
        for (int i = 0; i < previous.Length; i++)
        {
            previous[i] = world.Cars[i].PositionMeters;
        }

        world.Update(dt);
        race.Update(previous, world.Cars);
        camera.Update(car.PositionMeters, car.VelocityMetersPerSecond, dt);
    }

    public override void Draw()
    {
        int width = Raylib.GetScreenWidth();
        int centerX = width / 2;
        const int top = 84;
        int bottom = Raylib.GetScreenHeight() - 140;
        var center = new Vector2(centerX, (top + bottom) / 2);

        Raylib.ClearBackground(Midnight);
        DrawSkyline(width, top);
        DrawCentered("DRIFT YARD", centerX, 6, 20, Cyan);
        DrawCentered("MIDNIGHT STREETS", centerX + 3, 36, 40, Pink);
        DrawCentered("MIDNIGHT STREETS", centerX, 33, 40, White);

        // A câmera só desloca a origem. O carro, a pista e o piso usam a mesma escala.
        Vector2 origin = center - camera.CenterMeters * PixelsPerMeter;
        Raylib.BeginScissorMode(0, top, width, bottom - top);
        DrawPavement(width, top, bottom, origin);
        TrackRenderer.Draw(track, origin, PixelsPerMeter);
        if (showDebug)
        {
            DrawWaypoints(origin);
            DrawCheckpoints(origin);
        }
        world.Draw(origin, PixelsPerMeter);
        if (showDebug)
        {
            DrawCollisions(origin);
        }
        DrawVelocity(origin + car.PositionMeters * PixelsPerMeter, car.VelocityMetersPerSecond);
        Raylib.EndScissorMode();
        Raylib.DrawRectangle(0, top, width, 3, Pink);
        Raylib.DrawRectangle(0, bottom - 3, width, 3, Cyan);
        if (race.Result is { } result)
        {
            Raylib.DrawRectangle(0, top + 3, width, bottom - top - 6, new Color(6, 8, 20, 188));
            DrawFinish(result, centerX, (top + bottom) / 2);
        }
        else if (race.Phase == RacePhase.Aborted)
        {
            DrawBanner(centerX, (top + bottom) / 2, "CORRIDA ABANDONADA", "R  Reiniciar       ESC  Sair", Pink);
        }
        else
        {
            DrawGripIndicator(top + 16);
            DrawStandings(width - 270, top + 16);
            DrawStart(centerX, top + 24);
        }

        int metricsY = bottom + 12;
        string time = FormatTime(race.Player.TotalSeconds);
        if (showDebug)
        {
            DrawMetric(centerX - 525, metricsY, "POS X", $"{car.PositionMeters.X:F2} m");
            DrawMetric(centerX - 350, metricsY, "POS Y", $"{car.PositionMeters.Y:F2} m");
            DrawMetric(centerX - 175, metricsY, "ÂNGULO", $"{float.RadiansToDegrees(car.AngleRadians):F1}°");
            DrawMetric(centerX + 175, metricsY, "TEMPO", time);
            DrawMetric(centerX + 350, metricsY, "DELTA", $"{lastDeltaSeconds:F4} s");
            DrawMetric(centerX + 525, metricsY, "FPS", Raylib.GetFPS().ToString());
        }
        else
        {
            DrawMetric(centerX - 460, metricsY, "POSIÇÃO", $"{race.PlayerPosition} / {world.Cars.Length}");
            DrawMetric(centerX - 230, metricsY, "VOLTA", $"{race.Player.CurrentLap} / {RaceManager.TotalLaps}");
            DrawMetric(centerX + 230, metricsY, "TEMPO", time);
            string gateLabel = race.Phase != RacePhase.Racing ? "CHECKPOINTS"
                : !race.Player.HasStarted ? "CRUZE A LARGADA"
                : race.Player.PassedCheckpoints == track.Checkpoints.Count ? "CRUZE A FAIXA" : "CHECKPOINTS";
            DrawMetric(centerX + 460, metricsY, gateLabel, $"{race.Player.PassedCheckpoints} / {track.Checkpoints.Count}");
            DrawCheckpointBar(centerX + 460, metricsY + 80);
        }
        DrawSpeedometer(centerX, metricsY, car.SpeedMetersPerSecond, car.IsReversing);

        string controls = race.Phase is RacePhase.Finished or RacePhase.Aborted
            ? "R  Reiniciar       F3  Guias       ESC  Sair"
            : "W Acelerar  S Frear/Ré  A/D Virar  ESPAÇO Freio de mão  F3 Guias  BACKSPACE Abandonar  R Reiniciar  ESC Sair";
        DrawCentered(controls, centerX, bottom + 106, 20, new Color(155, 162, 194, 255));
    }

    private void DrawWaypoints(Vector2 origin)
    {
        foreach (Vector2 waypoint in track.Waypoints)
        {
            Raylib.DrawCircleV(origin + waypoint * PixelsPerMeter, 2.5f, Violet);
        }

        foreach (Rival rival in rivals)
        {
            if (race.Phase is RacePhase.Finished or RacePhase.Aborted || !rival.Car.IsActive)
            {
                continue;
            }

            Vector2 target = origin + rival.Driver.Target * PixelsPerMeter;
            Raylib.DrawLineEx(origin + rival.Car.PositionMeters * PixelsPerMeter, target, 2f, rival.Car.Paint);
            Raylib.DrawCircleLinesV(target, 7f, rival.Car.Paint);
        }
    }

    private void DrawCheckpoints(Vector2 origin)
    {
        for (int i = 0; i < track.Checkpoints.Count; i++)
        {
            Checkpoint checkpoint = track.Checkpoints[i];
            Vector2 inner = origin + checkpoint.Inner * PixelsPerMeter;
            Vector2 outer = origin + checkpoint.Outer * PixelsPerMeter;
            bool next = race.Player.HasStarted && i == race.Player.PassedCheckpoints;
            Color color = next ? Pink : Cyan;
            Raylib.DrawLineEx(inner, outer, next ? 4f : 2f, color);
            Vector2 label = outer + Vector2.Normalize(outer - inner) * 28f;
            Raylib.DrawRectangle((int)label.X - 14, (int)label.Y - 14, 28, 28, Midnight);
            DrawCentered((i + 1).ToString(), (int)label.X, (int)label.Y - 10, 20, color);
        }
    }

    private static string FormatTime(double seconds)
    {
        long ms = (long)Math.Round(seconds * 1000);
        return $"{ms / 60000:00}:{ms / 1000 % 60:00}.{ms % 1000:000}";
    }

    private static string DriverName(int gridIndex) => gridIndex == 0 ? "VOCÊ" : $"RIVAL {gridIndex}";

    private void DrawStart(int x, int y)
    {
        if (race.Phase == RacePhase.Ready)
        {
            DrawBanner(x, y + 52, "PREPARE-SE", "ENTER, W ou seta para cima para iniciar", Cyan);
        }
        else if (race.Phase == RacePhase.Countdown || race.Player.TotalSeconds < 0.8)
        {
            bool go = race.Phase == RacePhase.Racing;
            Color signal = go ? new Color(160, 255, 102, 255) : Pink;
            Raylib.DrawRectangle(x - 94, y, 188, 108, Midnight);
            Raylib.DrawRectangle(x - 94, y, 188, 4, signal);
            DrawCentered(go ? "VAI!" : race.Countdown.ToString(), x, y + 12, 60, signal);
            for (int i = 0; i < 3; i++)
            {
                bool lit = go || i <= 3 - race.Countdown;
                Raylib.DrawCircle(x + (i - 1) * 42, y + 87, 9, lit ? signal : new Color(47, 50, 75, 255));
            }
        }
    }

    private static void DrawBanner(int x, int y, string title, string hint, Color accent)
    {
        Raylib.DrawRectangle(x - 276, y - 52, 552, 104, Midnight);
        Raylib.DrawRectangle(x - 276, y - 52, 552, 4, accent);
        DrawCentered(title, x, y - 34, 40, accent);
        DrawCentered(hint, x, y + 16, 20, White);
    }

    private void DrawStandings(int x, int y)
    {
        Raylib.DrawRectangle(x, y, 250, 182, Midnight);
        Raylib.DrawText("POS", x + 12, y + 12, 20, Cyan);
        Raylib.DrawText("PILOTO", x + 72, y + 12, 20, Cyan);
        DrawCentered("VOLTA", x + 204, y + 12, 20, Cyan);
        for (int i = 0; i < race.Standings.Length; i++)
        {
            RaceStanding entry = race.Standings[i];
            int row = y + 48 + 34 * i;
            TestCar vehicle = world.Cars[entry.GridIndex];
            Color paint = vehicle.Paint;
            if (entry.GridIndex == 0)
            {
                Raylib.DrawRectangle(x, row - 6, 250, 32, new Color(56, 43, 39, 255));
                Raylib.DrawRectangle(x, row - 6, 4, 32, paint);
            }
            Raylib.DrawText((i + 1).ToString(), x + 16, row, 20, White);
            vehicle.DrawIcon(new(x + 51, row + 10), 7f);
            Raylib.DrawText(DriverName(entry.GridIndex), x + 76, row, 20, paint);
            string status = entry.FinishSeconds.HasValue ? "FIM" : $"{entry.CurrentLap}/{RaceManager.TotalLaps}";
            DrawCentered(status, x + 204, row, 20, White);
        }

        if (showDebug)
        {
            Raylib.DrawRectangle(x, y + 186, 250, 54, Midnight);
            DrawCentered($"CHECKPOINTS  {race.Player.PassedCheckpoints}/{track.Checkpoints.Count}", x + 125, y + 194, 20, White);
            DrawCheckpointBar(x + 125, y + 224);
        }
    }

    private void DrawCheckpointBar(int centerX, int y)
    {
        int count = track.Checkpoints.Count;
        for (int i = 0; i < count; i++)
        {
            int left = centerX - 80 + 164 * i / count;
            int right = centerX - 80 + 164 * (i + 1) / count - 4;
            Color color = i < race.Player.PassedCheckpoints ? Cyan
                : race.Player.HasStarted && i == race.Player.PassedCheckpoints ? Pink : new Color(47, 50, 75, 255);
            Raylib.DrawRectangle(left, y, right - left, 6, color);
        }
    }

    private void DrawFinish(RaceResult result, int x, int y)
    {
        int left = x - 276;
        Raylib.DrawRectangle(left, y - 190, 552, 380, Midnight);
        Raylib.DrawRectangle(left, y - 190, 552, 4, Pink);
        Raylib.DrawRectangle(left, y + 186, 552, 4, Cyan);
        DrawCentered(result.Position == 1 ? "VITÓRIA!" : $"{result.Position}º LUGAR", x, y - 166, 50, car.Paint);
        DrawCentered($"DRIFT YARD    {RaceManager.TotalLaps} VOLTAS    {FormatTime(result.TotalSeconds)}", x, y - 102, 20, White);
        DrawCentered("CLASSIFICAÇÃO PROVISÓRIA", x, y - 58, 20, Cyan);

        for (int i = 0; i < result.Standings.Count; i++)
        {
            RaceStanding entry = result.Standings[i];
            int row = y - 20 + 42 * i;
            TestCar vehicle = world.Cars[entry.GridIndex];
            Color paint = vehicle.Paint;
            if (entry.GridIndex == 0)
            {
                Raylib.DrawRectangle(left + 20, row - 8, 512, 36, new Color(56, 43, 39, 255));
                Raylib.DrawRectangle(left + 20, row - 8, 4, 36, paint);
            }

            Raylib.DrawText((i + 1).ToString(), left + 42, row, 20, White);
            vehicle.DrawIcon(new(left + 98, row + 10), 10f);
            Raylib.DrawText(DriverName(entry.GridIndex), left + 148, row, 20, paint);
            string status = entry.FinishSeconds is double time ? FormatTime(time) : $"VOLTA {entry.CurrentLap}/{RaceManager.TotalLaps}";
            Raylib.DrawText(status, x + 232 - Raylib.MeasureText(status, 20), row, 20, White);
        }
        DrawCentered("R  Reiniciar       ESC  Sair", x, y + 146, 20, Cyan);
    }

    private void DrawCollisions(Vector2 origin)
    {
        var color = new Color(160, 255, 102, 255);
        foreach (Wall wall in track.Walls.Span)
        {
            Vector2 start = origin + wall.Start * PixelsPerMeter;
            Vector2 end = origin + wall.End * PixelsPerMeter;
            Raylib.DrawLineEx(start, end, 2f, color);
            Raylib.DrawCircleV(start, 3f, color);
        }

        foreach (Rival rival in rivals)
        {
            if (rival.Car.IsActive)
            {
                DrawHitbox(origin, rival.Car.Hitbox, rival.Car.Paint);
            }
        }
        DrawHitbox(origin, car.Hitbox, color);
    }

    private static void DrawHitbox(Vector2 origin, OrientedBox box, Color color)
    {
        Vector2 center = origin + box.Center * PixelsPerMeter;
        Vector2 front = box.Forward * (box.HalfSize.X * PixelsPerMeter);
        Vector2 side = box.Right * (box.HalfSize.Y * PixelsPerMeter);
        Raylib.DrawLineEx(center + front - side, center + front + side, 2f, color);
        Raylib.DrawLineEx(center - front - side, center - front + side, 2f, color);
        Raylib.DrawLineEx(center - front - side, center + front - side, 2f, color);
        Raylib.DrawLineEx(center - front + side, center + front + side, 2f, color);
    }

    private void DrawGripIndicator(int y)
    {
        bool handbrake = car.Controls.Handbrake;
        string slip = $"{float.RadiansToDegrees(car.SlipAngleRadians):F1}°";
        Raylib.DrawRectangle(20, y, 244, 90, Midnight);
        Raylib.DrawText("DESVIO", 36, y + 12, 20, White);
        Raylib.DrawText(slip, 248 - Raylib.MeasureText(slip, 20), y + 12, 20, White);
        DrawCentered(handbrake ? "> FREIO DE MÃO <" : "FREIO DE MÃO", 142, y + 42, 20, handbrake ? Pink : Cyan);
        Raylib.DrawRectangle(36, y + 72, 212, 6, new Color(47, 50, 75, 255));
        Raylib.DrawRectangle(36, y + 72, (int)MathF.Round(212 * car.GripLoss), 6, Pink);
    }

    private static void DrawSkyline(int width, int horizon)
    {
        Raylib.DrawRectangleGradientV(0, 0, width, horizon, Midnight, new Color(75, 42, 102, 255));
        ReadOnlySpan<int> heights = [112, 72, 140, 96, 56, 88, 48, 60, 32, 48, 68, 40, 24, 36, 16, 32,
                                     20, 48, 36, 60, 28, 52, 40, 64, 48, 72, 108, 76, 128, 160, 88, 112];
        for (int i = 0; i < heights.Length; i++)
        {
            int x = i * width / heights.Length;
            int height = heights[i] / 2;
            int top = horizon - height;
            Raylib.DrawRectangle(x, top, width / heights.Length + 1, height, Midnight);
            if (height >= 40)
            {
                Raylib.DrawRectangle(x + 8, top + 8, 16, 4, i % 2 == 0 ? Pink : Cyan);
            }
        }
    }

    private static void DrawPavement(int width, int top, int bottom, Vector2 origin)
    {
        const int spacing = (int)(8f * PixelsPerMeter);
        int startX = (int)MathF.Round(origin.X + spacing / 2) % spacing - spacing;
        int startY = (int)MathF.Round(origin.Y + spacing / 2) % spacing;
        var line = new Color(31, 34, 53, 255);
        var marking = new Color(53, 57, 81, 255);

        Raylib.DrawRectangle(0, top, width, bottom - top, new Color(23, 25, 41, 255));
        for (int x = startX; x < width + spacing; x += spacing)
        {
            Raylib.DrawRectangle(x - 1, top, 2, bottom - top, line);
        }
        for (int y = startY; y < bottom + spacing; y += spacing)
        {
            Raylib.DrawRectangle(0, y - 1, width, 2, line);
            for (int x = startX; x < width + spacing; x += spacing)
            {
                Raylib.DrawRectangle(x - 5, y - 1, 10, 2, marking);
                Raylib.DrawRectangle(x - 1, y - 5, 2, 10, marking);
            }
        }
    }

    private static void DrawVelocity(Vector2 center, Vector2 velocity)
    {
        if (velocity.LengthSquared() < 0.01f)
        {
            return;
        }

        // A seta começa fora da carroceria e mostra o sentido real do movimento.
        Vector2 direction = Vector2.Normalize(velocity);
        Vector2 start = center + direction * (2.4f * PixelsPerMeter);
        Vector2 end = start + velocity * (0.2f * PixelsPerMeter);
        Vector2 side = new Vector2(-direction.Y, direction.X) * 7f;
        Vector2 tip = end + direction * 8f;
        Raylib.DrawLineEx(start, tip, 3f, Cyan);
        Raylib.DrawLineEx(end + side, tip, 3f, Cyan);
        Raylib.DrawLineEx(end - side, tip, 3f, Cyan);
    }

    private static void DrawSpeedometer(int x, int y, float speedMetersPerSecond, bool reversing)
    {
        DrawMetric(x, y, reversing ? "RÉ" : "VELOCIDADE", SpeedDisplay.Speedometer(speedMetersPerSecond, UnitSystem.Metric));

        const int barWidth = 160;
        int left = x - barWidth / 2;
        float limit = reversing
            ? VehiclePhysics.MaxReverseSpeedMetersPerSecond
            : VehiclePhysics.MaxSpeedMetersPerSecond;
        float ratio = speedMetersPerSecond / limit;
        Raylib.DrawRectangle(left, y + 80, barWidth, 6, new Color(36, 38, 62, 255));
        Raylib.DrawRectangle(left, y + 80, (int)MathF.Round(barWidth * ratio), 6, Pink);
    }

    private static void DrawMetric(int x, int y, string label, string value)
    {
        DrawCentered(label, x, y, 20, Cyan);

        // A fonte é proporcional. Cada dígito ocupa uma célula para evitar oscilações.
        const int size = 30;
        const int cellWidth = 18;
        var font = Raylib.GetFontDefault();
        int cellX = x - (value.Length - 1) * cellWidth / 2;
        foreach (char symbol in value)
        {
            float width = Raylib.GetGlyphAtlasRec(font, symbol).Width * size / font.BaseSize;
            Raylib.DrawTextCodepoint(font, symbol, new(cellX - width / 2, y + 36), size, White);
            cellX += cellWidth;
        }
    }

    private static void DrawCentered(string text, int x, int y, int size, Color color)
    {
        int left = x - Raylib.MeasureText(text, size) / 2;
        Raylib.DrawText(text, left, y, size, color);
    }
}
