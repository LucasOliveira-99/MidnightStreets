using System.Numerics;
using MidnightStreets.Rendering;
using MidnightStreets.Vehicles;
using Raylib_cs;

internal static class SpriteChecks
{
    private const int Center = 96;

    public static void Run(StockSheet sheet)
    {
        Raylib.SetConfigFlags(ConfigFlags.HiddenWindow);
        Raylib.InitWindow(Center * 2, Center * 2, "Midnight Streets - Teste de sprites");
        try
        {
            using var assets = new AssetManager();
            var ids = new HashSet<uint>();
            foreach (StockCar stock in sheet.Cars)
            {
                var sprite = VehicleSprite.Load(assets, sheet, stock.Id);
                if (!ids.Add(sprite.Texture.Id) || assets.LoadTexture(stock.Sprite).Id != sprite.Texture.Id)
                {
                    throw new InvalidOperationException($"Falha ao reutilizar a textura de {stock.Id}.");
                }

                var car = new TestCar { Sprite = sprite };
                Image expected = Raylib.LoadImage(AssetManager.FilePath(stock.Sprite));
                try
                {
                    for (int degrees = 0; degrees < 360; degrees += 90)
                    {
                        // O PNG aponta para cima. A zero graus, a frente deve apontar para a direita.
                        Raylib.ImageRotateCW(ref expected);
                        car.PlaceAt(Vector2.Zero, float.DegreesToRadians(degrees));
                        CheckDrawing(car, expected, stock.Id, degrees);
                    }
                }
                finally
                {
                    Raylib.UnloadImage(expected);
                }
            }
        }
        finally
        {
            Raylib.CloseWindow();
        }
        Console.WriteLine("Texturas reutilizadas e quatro sprites verificados a 0°, 90°, 180° e 270°.");
    }

    private static void CheckDrawing(TestCar car, Image expected, string id, int degrees)
    {
        // Desenha em escala 1:1 para comparar o resultado da GPU com o PNG rotacionado na CPU.
        Raylib.BeginDrawing();
        Raylib.ClearBackground(Color.Magenta);
        car.Draw(new Vector2(Center), VehicleSprite.BodyLengthPixels / TestCar.SizeMeters.X);
        Rlgl.DrawRenderBatchActive();
        Image actual = Raylib.LoadImageFromScreen();
        Raylib.EndDrawing();
        try
        {
            for (int y = 0; y < expected.Height; y++)
            {
                for (int x = 0; x < expected.Width; x++)
                {
                    Color pixel = Raylib.GetImageColor(expected, x, y);
                    if (pixel.A != 255)
                    {
                        continue;
                    }
                    int screenX = Center - expected.Width / 2 + x;
                    int screenY = Center - expected.Height / 2 + y;
                    if (!Raylib.GetImageColor(actual, screenX, screenY).Equals(pixel))
                    {
                        throw new InvalidOperationException($"Cor ou posição incorreta em {id} a {degrees}° no pixel ({x}, {y}).");
                    }
                }
            }
        }
        finally
        {
            Raylib.UnloadImage(actual);
        }
    }
}
