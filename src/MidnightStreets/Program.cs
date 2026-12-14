using Raylib_cs;

namespace MidnightStreets;

internal static class Program
{
    private static void Main()
    {
        Raylib.InitWindow(1280, 720, "Midnight Streets");
        try
        {
            Raylib.SetTargetFPS(60);
            var background = new Color(12, 14, 28, 255);

            while (!Raylib.WindowShouldClose())
            {
                Raylib.BeginDrawing();
                Raylib.ClearBackground(background);
                Raylib.EndDrawing();
            }
        }
        finally
        {
            Raylib.CloseWindow();
        }
    }
}
