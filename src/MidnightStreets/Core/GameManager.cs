using MidnightStreets.Rendering;
using Raylib_cs;

namespace MidnightStreets.Core;

internal static class GameManager
{
    // Evita um salto na simulação ao retomar depois de uma pausa longa.
    private const float MaxDeltaSeconds = 0.1f;

    public static void Run(GameScene scene)
    {
        Raylib.InitWindow(1280, 720, "Midnight Streets");
        try
        {
            Raylib.SetTargetFPS(60);
            // As texturas só existem enquanto o contexto gráfico está aberto.
            using var assets = new AssetManager();
            scene.LoadAssets(assets);

            while (!Raylib.WindowShouldClose())
            {
                float deltaSeconds = Math.Clamp(Raylib.GetFrameTime(), 0f, MaxDeltaSeconds);
                scene.Update(deltaSeconds);

                Raylib.BeginDrawing();
                scene.Draw();
                Raylib.EndDrawing();
            }
        }
        finally
        {
            Raylib.CloseWindow();
        }
    }
}
