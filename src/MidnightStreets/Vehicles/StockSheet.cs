using System.Text.Json;
using MidnightStreets.Rendering;

namespace MidnightStreets.Vehicles;

internal sealed record StockCar(string Id, string Reference, string Sprite, double ZeroTo60MphSeconds,
    double ZeroTo100MphSeconds, int TopSpeedMph, int TopSpeedKmh)
{
    public string TopSpeed(UnitSystem units)
        => units == UnitSystem.Metric ? $"{TopSpeedKmh} km/h" : $"{TopSpeedMph} mph";
}

internal sealed record StockSheet(int SchemaVersion, int CanvasWidth, int CanvasHeight,
    int PivotX, int PivotY, int RotationOffsetDegrees, StockCar[] Cars)
{
    public static StockSheet Load()
    {
        string data = File.ReadAllText(AssetManager.FilePath("cars/stock.json"));
        var sheet = JsonSerializer.Deserialize<StockSheet>(data, JsonSerializerOptions.Web);
        if (sheet is not
            {
                SchemaVersion: 1, CanvasWidth: 64, CanvasHeight: 128, PivotX: 32, PivotY: 64,
                RotationOffsetDegrees: 90, Cars.Length: > 0
            })
        {
            throw new InvalidDataException("Formato ou pivô inválido em cars/stock.json.");
        }
        return sheet;
    }
}
