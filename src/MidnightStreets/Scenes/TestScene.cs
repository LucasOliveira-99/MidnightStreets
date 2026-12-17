using System.Numerics;
using MidnightStreets.Core;
using MidnightStreets.Physics;
using MidnightStreets.Vehicles;
using Raylib_cs;

namespace MidnightStreets.Scenes;

internal sealed class TestScene : GameScene
{
    private const float PixelsPerMeter = 20f;
    private static readonly Color Midnight = new(12, 14, 28, 255);
    private static readonly Color Cyan = new(86, 235, 241, 255);
    private static readonly Color Pink = new(255, 95, 153, 255);
    private static readonly Color White = new(240, 243, 255, 255);

    private readonly TestCar car = new();
    private readonly GameWorld world;
    private double elapsedSeconds;
    private float lastDeltaSeconds;

    public TestScene()
    {
        world = new GameWorld(car);
    }

    public override void Update(float deltaSeconds)
    {
        bool accelerate = Raylib.IsKeyDown(KeyboardKey.W) || Raylib.IsKeyDown(KeyboardKey.Up);
        bool brakeOrReverse = Raylib.IsKeyDown(KeyboardKey.S) || Raylib.IsKeyDown(KeyboardKey.Down);
        bool left = Raylib.IsKeyDown(KeyboardKey.A) || Raylib.IsKeyDown(KeyboardKey.Left);
        bool right = Raylib.IsKeyDown(KeyboardKey.D) || Raylib.IsKeyDown(KeyboardKey.Right);
        bool handbrake = Raylib.IsKeyDown(KeyboardKey.Space);
        float steering = (right ? 1f : 0f) - (left ? 1f : 0f);
        car.Controls = new VehicleControls(accelerate, brakeOrReverse, steering, handbrake);
        world.Update(deltaSeconds);
        lastDeltaSeconds = deltaSeconds;
        elapsedSeconds += deltaSeconds;
    }

    public override void Draw()
    {
        int width = Raylib.GetScreenWidth();
        int centerX = width / 2;
        const int top = 120;
        int bottom = Raylib.GetScreenHeight() - 160;
        var center = new Vector2(centerX, (top + bottom) / 2);

        Raylib.ClearBackground(Midnight);
        DrawSkyline(width, top);
        DrawCentered("TESTE DE DRIFT", centerX, 16, 20, Cyan);
        DrawCentered("MIDNIGHT STREETS", centerX + 3, 51, 50, Pink);
        DrawCentered("MIDNIGHT STREETS", centerX, 48, 50, White);

        // O piso e os objetos usam a mesma origem, inclusive em coordenadas negativas.
        Vector2 origin = center - car.PositionMeters * PixelsPerMeter;
        DrawTestArea(width, top, bottom, origin);
        DrawGripIndicator(top + 20);
        world.Draw(origin, PixelsPerMeter);
        DrawVelocity(center, car.VelocityMetersPerSecond);

        int metricsY = bottom + 18;
        DrawMetric(centerX - 525, metricsY, "POS X", $"{car.PositionMeters.X:F2} m");
        DrawMetric(centerX - 350, metricsY, "POS Y", $"{car.PositionMeters.Y:F2} m");
        DrawMetric(centerX - 175, metricsY, "ÂNGULO", $"{float.RadiansToDegrees(car.AngleRadians):F1}°");
        DrawSpeedometer(centerX, metricsY, car.SpeedMetersPerSecond, car.IsReversing);
        DrawMetric(centerX + 175, metricsY, "TEMPO", $"{elapsedSeconds:F2} s");
        DrawMetric(centerX + 350, metricsY, "DELTA", $"{lastDeltaSeconds:F4} s");
        DrawMetric(centerX + 525, metricsY, "FPS", Raylib.GetFPS().ToString());

        DrawCentered("W / CIMA  Acelerar    S / BAIXO  Frear e dar ré    A/D ou SETAS  Virar    ESPAÇO  Freio de mão    ESC  Sair",
            centerX, bottom + 120, 20, new Color(155, 162, 194, 255));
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

    private static void DrawTestArea(int width, int top, int bottom, Vector2 origin)
    {
        const int spacing = (int)(8f * PixelsPerMeter);
        int startX = (int)MathF.Round(origin.X + spacing / 2) % spacing - spacing;
        int startY = (int)MathF.Round(origin.Y + spacing / 2) % spacing;
        var line = new Color(47, 50, 75, 255);
        var marking = new Color(99, 107, 137, 255);

        Raylib.BeginScissorMode(0, top, width, bottom - top);
        Raylib.DrawRectangle(0, top, width, bottom - top, new Color(36, 38, 62, 255));
        for (int x = startX; x < width + spacing; x += spacing)
        {
            Raylib.DrawRectangle(x - 1, top, 2, bottom - top, line);
        }
        for (int y = startY; y < bottom + spacing; y += spacing)
        {
            Raylib.DrawRectangle(0, y - 1, width, 2, line);
            for (int x = startX; x < width + spacing; x += spacing)
            {
                Raylib.DrawRectangle(x - 14, y - 2, 28, 4, marking);
                Raylib.DrawRectangle(x - 2, y - 14, 4, 28, marking);
            }
        }
        Raylib.EndScissorMode();
        Raylib.DrawRectangle(0, top, width, 4, Pink);
        Raylib.DrawRectangle(0, bottom - 4, width, 4, Cyan);
    }

    private static void DrawVelocity(Vector2 center, Vector2 velocity)
    {
        if (velocity.LengthSquared() < 0.01f)
        {
            return;
        }

        // A seta começa fora da carroceria e mostra o sentido real do movimento.
        Vector2 direction = Vector2.Normalize(velocity);
        Vector2 start = center + direction * 48f;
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
