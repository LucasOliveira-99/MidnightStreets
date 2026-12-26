using System.Numerics;
using MidnightStreets.Racing;
using MidnightStreets.Rendering;
using MidnightStreets.Scenes;
using MidnightStreets.Vehicles;
using Raylib_cs;

internal static class AssetPreview
{
    private const float PixelsPerMeter = 12f;
    private static readonly float RoadLengthPixels = TestCar.SizeMeters.X * PixelsPerMeter;
    private static readonly Color Midnight = new(12, 14, 28, 255);
    private static readonly Color Cyan = new(86, 235, 241, 255);
    private static readonly Color Muted = new(165, 174, 207, 255);
    private static readonly Color[] Accents =
    [
        new(253, 134, 92, 255), new(117, 203, 249, 255),
        new(255, 222, 60, 255), new(140, 164, 255, 255)
    ];

    public static void Run(StockSheet sheet)
    {
        int playing = -1;
        Music audio = default;
        Raylib.InitWindow(1280, 720, "Midnight Streets - A14");
        try
        {
            Raylib.SetTargetFPS(60);
            var track = new Track();
            using var assets = new AssetManager();
            var cars = sheet.Cars.Select(c => VehicleSprite.Load(assets, sheet, c.Id)).ToArray();
            var gridCars = TestScene.GridSprites.Select(id => VehicleSprite.Load(assets, sheet, id)).ToArray();
            Texture2D smoke = assets.LoadTexture("effects/tire_smoke.png");
            Texture2D impact = assets.LoadTexture("effects/impact.png");
            Texture2D skid = assets.LoadTexture("effects/skid.png");
            Raylib.InitAudioDevice();
            bool hasAudio = Raylib.IsAudioDeviceReady();
            bool spin = false, grid = false;
            UnitSystem units = UnitSystem.Metric;
            float angle = 0f;
            while (!Raylib.WindowShouldClose())
            {
                if (Raylib.IsKeyPressed(KeyboardKey.Tab))
                {
                    grid = !grid;
                    spin = false;
                    angle = 0f;
                }
                if (Raylib.IsKeyPressed(KeyboardKey.Space))
                {
                    spin = !spin;
                }
                if (Raylib.IsKeyPressed(KeyboardKey.U))
                {
                    units = units == UnitSystem.Metric ? UnitSystem.Imperial : UnitSystem.Metric;
                }
                if (spin)
                {
                    angle = (angle + Raylib.GetFrameTime() * 60f) % 360f;
                }
                int turn = (Raylib.IsKeyPressed(KeyboardKey.D) ? 1 : 0) - (Raylib.IsKeyPressed(KeyboardKey.A) ? 1 : 0);
                if (turn != 0)
                {
                    spin = false;
                    angle = (MathF.Round(angle / 90f) + turn) * 90f;
                }
                if (hasAudio)
                {
                    UpdateAudio(ref audio, ref playing);
                }

                Raylib.BeginDrawing();
                Raylib.ClearBackground(Midnight);
                Raylib.DrawText("MIDNIGHT STREETS", 24, 20, 30, Cyan);
                Raylib.DrawText(grid ? "DRIFT YARD" : "CARROS DE SÉRIE", 372, 27, 20, Color.White);
                string view = grid ? "Fichas" : "Pista";
                Right($"TAB {view}   U Unidades   A/D Girar   ESPAÇO Auto   ESC Sair", 1256, 27, Muted);
                if (grid)
                {
                    DrawGrid(track, gridCars, angle);
                }
                else
                {
                    for (int i = 0; i < cars.Length; i++)
                    {
                        DrawCard(sheet, i, cars[i], angle - sheet.RotationOffsetDegrees, units);
                    }
                }
                DrawRoad(cars, smoke, impact, skid);
                DrawAudioMenu(hasAudio, playing);
                Raylib.EndDrawing();
            }
        }
        finally
        {
            if (playing >= 0)
            {
                Raylib.UnloadMusicStream(audio);
            }
            if (Raylib.IsAudioDeviceReady())
            {
                Raylib.CloseAudioDevice();
            }
            Raylib.CloseWindow();
        }
    }

    private static void UpdateAudio(ref Music audio, ref int playing)
    {
        int key = (int)Raylib.GetKeyPressed() - '1';
        if (key >= 0 && key < AssetChecks.Audio.Length)
        {
            bool repeat = key == playing;
            if (playing >= 0)
            {
                Raylib.UnloadMusicStream(audio);
                playing = -1;
            }
            if (!repeat)
            {
                var clip = AssetChecks.Audio[key];
                audio = Raylib.LoadMusicStream(AssetManager.FilePath($"audio/{clip.File}.wav"));
                if (!Raylib.IsMusicValid(audio))
                {
                    throw new InvalidDataException($"Falha ao abrir {clip.File}.");
                }
                playing = key;
                audio.Looping = clip.Loop;
                Raylib.SetMusicVolume(audio, 0.4f);
                Raylib.PlayMusicStream(audio);
            }
        }

        if (playing >= 0)
        {
            Raylib.UpdateMusicStream(audio);
            if (!Raylib.IsMusicStreamPlaying(audio))
            {
                Raylib.UnloadMusicStream(audio);
                playing = -1;
            }
        }
    }

    private static void DrawAudioMenu(bool hasAudio, int playing)
    {
        string hint = hasAudio ? "ÁUDIO   /   Repita a tecla para parar" : "ÁUDIO INDISPONÍVEL";
        Raylib.DrawText(hint, 24, 605, 20, Muted);
        Right("ESCALA DE CORRIDA   /   12 px por metro", 1256, 605, Muted);
        for (int i = 0; i < AssetChecks.Audio.Length; i++)
        {
            int x = 24 + 208 * i;
            Color color = !hasAudio ? Muted : i == playing ? Midnight : Color.White;
            Raylib.DrawRectangle(x, 642, 192, 52, i == playing ? Cyan : new Color(29, 33, 58, 255));
            Raylib.DrawText($"{i + 1}  {AssetChecks.Audio[i].Label}", x + 12, 658, 20, color);
        }
    }

    private static void DrawCard(StockSheet sheet, int index, VehicleSprite sprite, float angle, UnitSystem units)
    {
        StockCar car = sheet.Cars[index];
        int x = 24 + 312 * index;
        Color accent = Accents[index];
        Raylib.DrawRectangle(x, 72, 296, 396, new Color(26, 29, 51, 255));
        Raylib.DrawRectangle(x, 72, 296, 4, accent);
        Raylib.DrawText(car.Reference, x + 16, 90, 20, accent);
        Raylib.DrawRectangle(x + 16, 244, 264, 1, new Color(53, 55, 76, 255));
        Raylib.DrawRectangle(x + 147, 120, 1, 250, new Color(53, 55, 76, 255));
        sprite.Draw(new(x + 148, 244), VehicleSprite.BodyLengthPixels * 2f, angle);
        Raylib.DrawText(SpeedDisplay.AccelerationRange(60, units), x + 16, 380, 20, Muted);
        Raylib.DrawText(SpeedDisplay.AccelerationRange(100, units), x + 16, 408, 20, Muted);
        Raylib.DrawText("Máxima", x + 16, 436, 20, Muted);
        Right($"{car.ZeroTo60MphSeconds:F2} s", x + 280, 380, Color.White);
        Right($"{car.ZeroTo100MphSeconds:F2} s", x + 280, 408, Color.White);
        Right(car.TopSpeed(units), x + 280, 436, Color.White);
    }

    private static void DrawGrid(Track track, VehicleSprite[] cars, float angle)
    {
        Raylib.BeginScissorMode(24, 72, 1232, 396);
        Raylib.DrawRectangle(24, 72, 1232, 396, new Color(23, 25, 41, 255));
        var origin = new Vector2(640, 244) - track.SpawnPosition * PixelsPerMeter;
        TrackRenderer.Draw(track, origin, PixelsPerMeter);
        for (int i = 0; i < cars.Length; i++)
        {
            Vector2 point = origin + track.GridPosition(i) * PixelsPerMeter;
            cars[i].Draw(point, RoadLengthPixels, angle + float.RadiansToDegrees(track.SpawnAngleRadians));
        }
        Raylib.EndScissorMode();
    }

    private static void DrawRoad(VehicleSprite[] cars, Texture2D smoke, Texture2D impact, Texture2D skid)
    {
        Raylib.DrawRectangle(0, 486, 1280, 98, new Color(53, 55, 76, 255));
        Raylib.DrawRectangle(0, 486, 1280, 3, new Color(255, 95, 153, 255));
        Raylib.DrawRectangle(0, 581, 1280, 3, Cyan);
        int tick = (int)(Raylib.GetTime() * 12);
        for (int i = 0; i < cars.Length; i++)
        {
            int x = 172 + 312 * i;
            for (int side = -1; side <= 1; side += 2)
            {
                int y = 535 + side * 8;
                for (int j = 0; j < 7; j++)
                {
                    Raylib.DrawTexturePro(skid, new(0, 0, 8, 16), new(x - 25 - j * 16, y, 5, 16),
                        new(2.5f, 8), 90f, Color.White);
                }
                for (int j = 0; j < 2; j++)
                {
                    int frame = (tick + j * 4 + i) % 8;
                    Raylib.DrawTextureRec(smoke, new(frame * 32, 0, 32, 32), new(x - 38 - 12 * frame, y - 16), Color.White);
                }
            }
            cars[i].Draw(new(x, 535), RoadLengthPixels, 0f);
            int spark = (tick + i * 6) % 24;
            if (spark < 6)
            {
                Raylib.DrawTextureRec(impact, new(spark * 32, 0, 32, 32), new(x + 10, 519), Color.White);
            }
        }
    }

    private static void Right(string text, int x, int y, Color color)
        => Raylib.DrawText(text, x - Raylib.MeasureText(text, 20), y, 20, color);
}
