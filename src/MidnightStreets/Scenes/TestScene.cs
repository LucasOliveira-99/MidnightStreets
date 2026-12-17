using System.Numerics;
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
    private const double SimulationStepSeconds = 1.0 / 60.0;
    private static readonly Color Midnight = new(12, 14, 28, 255);
    private static readonly Color Cyan = new(86, 235, 241, 255);
    private static readonly Color Pink = new(255, 95, 153, 255);
    private static readonly Color White = new(240, 243, 255, 255);

    private readonly TestCar car = new();
    private readonly Track track = new();
    private readonly CameraController camera = new();
    private readonly GameWorld world;
    private bool showCollisions;
    private double accumulatorSeconds;
    private double elapsedSeconds;
    private float lastDeltaSeconds;

    public TestScene()
    {
        world = new GameWorld(car);
        ReturnToStart();
    }

    private void ReturnToStart()
    {
        accumulatorSeconds = 0;
        car.PlaceAt(track.SpawnPosition, track.SpawnAngleRadians);
        camera.SnapTo(car.PositionMeters);
    }

    public override void Update(float deltaSeconds)
    {
        if (Raylib.IsKeyPressed(KeyboardKey.F3))
        {
            showCollisions = !showCollisions;
        }

        if (Raylib.IsKeyPressed(KeyboardKey.R))
        {
            ReturnToStart();
            return;
        }

        bool accelerate = Raylib.IsKeyDown(KeyboardKey.W) || Raylib.IsKeyDown(KeyboardKey.Up);
        bool brakeOrReverse = Raylib.IsKeyDown(KeyboardKey.S) || Raylib.IsKeyDown(KeyboardKey.Down);
        bool left = Raylib.IsKeyDown(KeyboardKey.A) || Raylib.IsKeyDown(KeyboardKey.Left);
        bool right = Raylib.IsKeyDown(KeyboardKey.D) || Raylib.IsKeyDown(KeyboardKey.Right);
        bool handbrake = Raylib.IsKeyDown(KeyboardKey.Space);
        float steering = (right ? 1f : 0f) - (left ? 1f : 0f);
        car.Controls = new VehicleControls(accelerate, brakeOrReverse, steering, handbrake);

        // Na velocidade máxima de 24 m/s, o carro percorre até 0,4 m entre contatos.
        accumulatorSeconds += deltaSeconds;
        while (accumulatorSeconds >= SimulationStepSeconds)
        {
            world.Update((float)SimulationStepSeconds);
            car.ResolveWallCollisions(track.Walls);
            camera.Update(car.PositionMeters, car.VelocityMetersPerSecond, (float)SimulationStepSeconds);
            accumulatorSeconds -= SimulationStepSeconds;
        }

        lastDeltaSeconds = deltaSeconds;
        elapsedSeconds += deltaSeconds;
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
        world.Draw(origin, PixelsPerMeter);
        if (showCollisions)
        {
            DrawCollisions(origin);
        }
        DrawVelocity(origin + car.PositionMeters * PixelsPerMeter, car.VelocityMetersPerSecond);
        Raylib.EndScissorMode();
        Raylib.DrawRectangle(0, top, width, 3, Pink);
        Raylib.DrawRectangle(0, bottom - 3, width, 3, Cyan);
        DrawGripIndicator(top + 16);

        int metricsY = bottom + 12;
        DrawMetric(centerX - 525, metricsY, "POS X", $"{car.PositionMeters.X:F2} m");
        DrawMetric(centerX - 350, metricsY, "POS Y", $"{car.PositionMeters.Y:F2} m");
        DrawMetric(centerX - 175, metricsY, "ÂNGULO", $"{float.RadiansToDegrees(car.AngleRadians):F1}°");
        DrawSpeedometer(centerX, metricsY, car.SpeedMetersPerSecond, car.IsReversing);
        DrawMetric(centerX + 175, metricsY, "TEMPO", $"{elapsedSeconds:F2} s");
        DrawMetric(centerX + 350, metricsY, "DELTA", $"{lastDeltaSeconds:F4} s");
        DrawMetric(centerX + 525, metricsY, "FPS", Raylib.GetFPS().ToString());

        DrawCentered("W  Acelerar    S  Frear e dar ré    A/D  Virar    ESPAÇO  Freio de mão    F3  Colisões    R  Largada    ESC  Sair",
            centerX, bottom + 106, 20, new Color(155, 162, 194, 255));
    }

    private void DrawCollisions(Vector2 origin)
    {
        var color = new Color(160, 255, 102, 255);
        foreach (Wall wall in track.Walls)
        {
            Vector2 start = origin + wall.Start * PixelsPerMeter;
            Vector2 end = origin + wall.End * PixelsPerMeter;
            Raylib.DrawLineEx(start, end, 2f, color);
            Raylib.DrawCircleV(start, 3f, color);
        }

        OrientedBox box = car.Hitbox;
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
        DrawMetric(x, y, reversing ? "RÉ" : "VELOCIDADE", $"{speedMetersPerSecond * 3.6f:F1} km/h");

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
