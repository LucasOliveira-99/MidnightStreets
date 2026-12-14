using MidnightStreets.Core;
using MidnightStreets.Vehicles;
using Raylib_cs;

namespace MidnightStreets.Scenes;

internal sealed class TestScene : GameScene
{
    private const int StripeSpacing = 160;
    private const float PixelsPerSecond = 240f;
    private const float PixelsPerMeter = 20f;
    private static readonly Color Midnight = new(12, 14, 28, 255);
    private static readonly Color Cyan = new(86, 235, 241, 255);
    private static readonly Color Pink = new(255, 95, 153, 255);
    private static readonly Color White = new(240, 243, 255, 255);

    private readonly TestCar car = new();
    private readonly GameWorld world;
    private double elapsedSeconds;
    private float lastDeltaSeconds;
    private float stripeOffset;

    public TestScene()
    {
        world = new GameWorld(car);
    }

    public override void Update(float deltaSeconds)
    {
        world.Update(deltaSeconds);
        lastDeltaSeconds = deltaSeconds;
        elapsedSeconds += deltaSeconds;
        stripeOffset = (stripeOffset + PixelsPerSecond * deltaSeconds) % StripeSpacing;
    }

    public override void Draw()
    {
        int width = Raylib.GetScreenWidth();
        int centerX = width / 2;
        int centerY = Raylib.GetScreenHeight() / 2;

        Raylib.ClearBackground(Midnight);
        DrawSkyline(width, centerY - 88);
        DrawCentered("CENA DE TESTE", centerX, centerY - 280, 20, Cyan);
        DrawCentered("MIDNIGHT STREETS", centerX + 5, centerY - 220, 70, Pink);
        DrawCentered("MIDNIGHT STREETS", centerX, centerY - 225, 70, White);

        DrawStrip(width, centerY);
        world.Draw(new(centerX, centerY), PixelsPerMeter);

        int metricsY = centerY + 150;
        DrawMetric(centerX - 500, metricsY, "POS X", $"{car.PositionMeters.X:F2} m");
        DrawMetric(centerX - 300, metricsY, "POS Y", $"{car.PositionMeters.Y:F2} m");
        DrawMetric(centerX - 100, metricsY, "ÂNGULO", $"{float.RadiansToDegrees(car.AngleRadians):F1}°");
        DrawMetric(centerX + 100, metricsY, "TEMPO", $"{elapsedSeconds:F2} s");
        DrawMetric(centerX + 300, metricsY, "DELTA", $"{lastDeltaSeconds:F4} s");
        DrawMetric(centerX + 500, metricsY, "FPS", Raylib.GetFPS().ToString());
        DrawCentered("ESC  /  Sair", centerX, centerY + 290, 20, new Color(155, 162, 194, 255));
    }

    private static void DrawSkyline(int width, int horizon)
    {
        Raylib.DrawRectangleGradientV(0, 0, width, horizon, Midnight, new Color(75, 42, 102, 255));
        ReadOnlySpan<int> heights = [112, 72, 140, 96, 56, 88, 48, 60, 32, 48, 68, 40, 24, 36, 16, 32,
                                     20, 48, 36, 60, 28, 52, 40, 64, 48, 72, 108, 76, 128, 160, 88, 112];
        for (int i = 0; i < heights.Length; i++)
        {
            int x = i * width / heights.Length;
            int top = horizon - heights[i];
            Raylib.DrawRectangle(x, top, width / heights.Length + 1, heights[i], Midnight);
            if (heights[i] >= 80)
            {
                Raylib.DrawRectangle(x + 8, top + 8, 16, 4, i % 2 == 0 ? Pink : Cyan);
            }
        }
    }

    private void DrawStrip(int width, int centerY)
    {
        Raylib.DrawRectangle(0, centerY - 88, width, 176, new Color(36, 38, 62, 255));
        Raylib.DrawRectangle(0, centerY - 88, width, 6, Pink);
        Raylib.DrawRectangle(0, centerY + 82, width, 6, Cyan);

        for (int x = -(int)stripeOffset; x < width; x += StripeSpacing)
        {
            Raylib.DrawRectangle(x, centerY - 4, 88, 8, White);
        }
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
