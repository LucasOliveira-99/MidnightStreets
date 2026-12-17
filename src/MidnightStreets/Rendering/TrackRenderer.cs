using System.Numerics;
using MidnightStreets.Racing;
using Raylib_cs;

namespace MidnightStreets.Rendering;

internal static class TrackRenderer
{
    private static readonly Color Asphalt = new(53, 55, 76, 255);
    private static readonly Color Edge = new(44, 46, 68, 255);
    private static readonly Color Shoulder = new(27, 28, 46, 255);
    private static readonly Color Paint = new(219, 225, 241, 255);
    private static readonly Color Pink = new(255, 95, 153, 255);
    private static readonly Color Cyan = new(86, 235, 241, 255);

    public static void Draw(Track track, Vector2 origin, float scale)
    {
        int count = track.InnerBoundary.Count;
        for (int i = 0; i < count; i++)
        {
            int next = (i + 1) % count;
            Vector2 a = origin + track.InnerBoundary[i] * scale;
            Vector2 b = origin + track.OuterBoundary[i] * scale;
            Vector2 c = origin + track.InnerBoundary[next] * scale;
            Vector2 d = origin + track.OuterBoundary[next] * scale;

            // Todas as faixas partem das mesmas duas seções do traçado.
            void Band(float fromMeters, float toMeters, Color color)
            {
                float from = fromMeters / Track.WidthMeters;
                float to = toMeters / Track.WidthMeters;
                Vector2 p = Vector2.Lerp(a, b, from);
                Vector2 q = Vector2.Lerp(c, d, to);
                Raylib.DrawTriangle(p, Vector2.Lerp(a, b, to), q, color);
                Raylib.DrawTriangle(p, q, Vector2.Lerp(c, d, from), color);
            }

            const float width = Track.WidthMeters;
            Band(-1.2f, width + 1.2f, Shoulder);
            Band(0f, width, Edge);
            Band(0.8f, width - 0.8f, Asphalt);
            Band(0f, 0.16f, Paint);
            Band(width - 0.16f, width, Paint);

            Vector2 start = (a + b) * 0.5f;
            Vector2 end = (c + d) * 0.5f;
            float length = Vector2.Distance(start, end) / scale;
            // Somente os segmentos longos das retas têm espaço para as setas.
            bool hasRoomForArrows = length > 5f;
            bool stripe = hasRoomForArrows || i % 4 < 2;
            Band(-0.78f, -0.18f, stripe ? Pink : Paint);
            Band(width + 0.18f, width + 0.78f, stripe ? Cyan : Paint);
            if (hasRoomForArrows)
            {
                DrawStraight(start, end, length, scale);
            }
        }

        DrawStartingGrid(track, origin, scale);
    }

    private static void DrawStraight(Vector2 start, Vector2 end, float length, float scale)
    {
        Vector2 forward = Vector2.Normalize(end - start);
        Vector2 right = new(-forward.Y, forward.X);
        int count = (int)MathF.Round(length / 6f);
        for (int i = 0; i < count; i++)
        {
            Vector2 middle = Vector2.Lerp(start, end, (i + 0.5f) / count);
            Vector2 dash = forward * (1.2f * scale);
            Raylib.DrawLineEx(middle - dash, middle + dash, 0.16f * scale, new Color(138, 143, 166, 255));
        }

        // Setas de aproximação antes da próxima curva, uma por faixa.
        for (int side = -1; side <= 1; side += 2)
        {
            Vector2 tip = end + (right * (side * 3f) - forward * 4f) * scale;
            Vector2 back = tip - forward * (1.25f * scale);
            Raylib.DrawLineEx(back + right * scale, tip, 0.32f * scale, Paint);
            Raylib.DrawLineEx(back - right * scale, tip, 0.32f * scale, Paint);
        }
    }

    private static void DrawStartingGrid(Track track, Vector2 origin, float scale)
    {
        Vector2 center = origin + track.StartLineCenter * scale;
        Vector2 forward = track.StartDirection;
        Vector2 right = track.StartRight;
        const int columns = 24;
        float cell = Track.WidthMeters * scale / columns;
        for (int column = 0; column < columns; column++)
        {
            Vector2 middle = center + right * ((column + 0.5f - columns / 2) * cell);
            for (int row = -1; row <= 1; row++)
            {
                Vector2 point = middle + forward * (row * cell);
                Color color = (column + row) % 2 == 0 ? Paint : Shoulder;
                Raylib.DrawLineEx(point - forward * (cell / 2), point + forward * (cell / 2), cell, color);
            }
        }

        // A primeira marca enquadra o carro na posição inicial.
        Vector2 first = origin + track.SpawnPosition * scale;
        for (int i = 0; i < 4; i++)
        {
            Vector2 slot = first - forward * (i * 7f * scale) - right * (i % 2 * Track.WidthMeters / 2f * scale);
            Vector2 front = slot + forward * (2.6f * scale);
            Vector2 side = right * (1.65f * scale);
            Vector2 arm = forward * (1.6f * scale);
            Raylib.DrawLineEx(front - side, front + side, 0.2f * scale, Paint);
            Raylib.DrawLineEx(front - side, front - side - arm, 0.2f * scale, Paint);
            Raylib.DrawLineEx(front + side, front + side - arm, 0.2f * scale, Paint);
        }
    }
}
