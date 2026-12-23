using System.Text.Json;
using MidnightStreets.Rendering;
using Raylib_cs;

internal sealed record StockCar(string Id, string Reference, string Sprite, double ZeroTo60MphSeconds,
    double ZeroTo100MphSeconds, int TopSpeedMph, int TopSpeedKmh)
{
    public string TopSpeed(UnitSystem units)
        => units == UnitSystem.Metric ? $"{TopSpeedKmh} km/h" : $"{TopSpeedMph} mph";
}

internal sealed record StockSheet(int SchemaVersion, int CanvasWidth, int CanvasHeight,
    int PivotX, int PivotY, int RotationOffsetDegrees, StockCar[] Cars);

internal static class AssetChecks
{
    public static readonly (string File, string Label, bool Loop)[] Audio =
    [
        ("engine_loop", "Motor", true), ("skid_loop", "Derrapagem", true),
        ("impact", "Impacto", false), ("countdown", "Contagem", false),
        ("go", "Largada", false), ("night_shift", "Música", true)
    ];

    public static string FilePath(string relative)
    {
        string path = Path.Combine(AppContext.BaseDirectory, "assets", relative);
        return File.Exists(path) ? path : throw new FileNotFoundException($"Recurso ausente: {relative}", path);
    }

    public static StockSheet Load()
    {
        Raylib.SetTraceLogLevel(TraceLogLevel.Warning);
        string data = File.ReadAllText(FilePath("cars/stock.json"));
        var sheet = JsonSerializer.Deserialize<StockSheet>(data, JsonSerializerOptions.Web);
        if (sheet is not
            {
                SchemaVersion: 1, CanvasWidth: 64, CanvasHeight: 128, PivotX: 32, PivotY: 64,
                RotationOffsetDegrees: 90, Cars.Length: 4
            })
        {
            throw new InvalidDataException("Ficha ou pivô dos carros incompatível com a A14.");
        }

        var ids = new HashSet<string>();
        foreach (StockCar car in sheet.Cars)
        {
            if (!ids.Add(car.Id) || string.IsNullOrWhiteSpace(car.Reference) || car.Sprite != $"cars/{car.Id}/top/stock.png"
                || car.ZeroTo60MphSeconds <= 0 || car.ZeroTo100MphSeconds <= car.ZeroTo60MphSeconds
                || car.TopSpeedMph < 100 || Math.Round(SpeedDisplay.MphToKmh(car.TopSpeedMph)) != car.TopSpeedKmh)
            {
                throw new InvalidDataException($"Ficha de série inválida para {car.Id}.");
            }

            Image image = LoadImage(car.Sprite, sheet.CanvasWidth, sheet.CanvasHeight);
            try
            {
                for (int angle = 0; angle < 360; angle += 90)
                {
                    CheckPivot(image, car.Id, angle);
                    Raylib.ImageRotateCW(ref image);
                }
            }
            finally
            {
                Raylib.UnloadImage(image);
            }
        }

        CheckFrames("effects/tire_smoke.png", 32, 32, 8);
        CheckFrames("effects/impact.png", 32, 32, 6);
        CheckFrames("effects/skid.png", 8, 16, 1);
        foreach (var clip in Audio)
        {
            Wave wave = Raylib.LoadWave(FilePath($"audio/{clip.File}.wav"));
            try
            {
                if (!Raylib.IsWaveValid(wave) || wave.SampleRate != 32000 || wave.SampleSize != 16
                    || wave.Channels != (clip.File == "night_shift" ? 2 : 1) || wave.FrameCount == 0)
                {
                    throw new InvalidDataException($"Áudio inválido: {clip.File}.");
                }
            }
            finally
            {
                Raylib.UnloadWave(wave);
            }
        }
        return sheet;
    }

    private static Image LoadImage(string path, int width, int height)
    {
        Image image = Raylib.LoadImage(FilePath(path));
        if (!Raylib.IsImageValid(image) || image.Width != width || image.Height != height
            || image.Format != PixelFormat.UncompressedR8G8B8A8)
        {
            Raylib.UnloadImage(image);
            throw new InvalidDataException($"Esperado PNG RGBA de {width} × {height} em {path}.");
        }
        return image;
    }

    private static void CheckPivot(Image image, string id, int angle)
    {
        // Ignora a sombra translúcida e verifica os limites reais da carroceria.
        int left = image.Width, top = image.Height, right = -1, bottom = -1;
        for (int y = 0; y < image.Height; y++)
        {
            for (int x = 0; x < image.Width; x++)
            {
                byte alpha = Raylib.GetImageColor(image, x, y).A;
                if (alpha != 0 && (x == 0 || y == 0 || x == image.Width - 1 || y == image.Height - 1))
                {
                    throw new InvalidDataException($"Margem transparente ausente em {id}.");
                }
                if (alpha == 255)
                {
                    left = Math.Min(left, x);
                    top = Math.Min(top, y);
                    right = Math.Max(right, x);
                    bottom = Math.Max(bottom, y);
                }
            }
        }

        int length = angle % 180 == 0 ? bottom - top + 1 : right - left + 1;
        if (length != 122 || left + right + 1 != image.Width || top + bottom + 1 != image.Height)
        {
            throw new InvalidDataException($"Carroceria de {id} fora do pivô a {angle}°.");
        }
    }

    private static void CheckFrames(string path, int width, int height, int frames)
    {
        Image image = LoadImage(path, width * frames, height);
        try
        {
            for (int frame = 0; frame < frames; frame++)
            {
                int visible = 0;
                for (int i = 0; i < width * height; i++)
                {
                    if (Raylib.GetImageColor(image, frame * width + i % width, i / width).A > 0)
                    {
                        visible++;
                    }
                }
                if (visible == 0 || visible == width * height)
                {
                    throw new InvalidDataException($"Verifique a transparência do quadro {frame} de {path}.");
                }
            }
        }
        finally
        {
            Raylib.UnloadImage(image);
        }
    }
}
