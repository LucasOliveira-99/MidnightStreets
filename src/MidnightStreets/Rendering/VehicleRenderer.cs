using System.Numerics;
using MidnightStreets.Vehicles;
using Raylib_cs;

namespace MidnightStreets.Rendering;

internal sealed record VehicleSprite(Texture2D Texture, Vector2 Pivot, float RotationOffsetDegrees)
{
    // O PNG de 128 px tem três pixels transparentes em cada ponta.
    public const int BodyLengthPixels = 122;

    public static VehicleSprite Load(AssetManager assets, StockSheet sheet, string id)
    {
        StockCar? car = Array.Find(sheet.Cars, item => item?.Id == id);
        if (car == null || car.Sprite != $"cars/{id}/top/stock.png")
        {
            throw new InvalidDataException($"Sprite de {id} ausente ou inválido em cars/stock.json.");
        }

        Texture2D texture = assets.LoadTexture(car.Sprite);
        if (texture.Width != sheet.CanvasWidth || texture.Height != sheet.CanvasHeight)
        {
            throw new InvalidDataException($"Dimensões incorretas em {car.Sprite}.");
        }
        return new VehicleSprite(texture, new Vector2(sheet.PivotX, sheet.PivotY), sheet.RotationOffsetDegrees);
    }

    public void Draw(Vector2 centerPixels, float lengthPixels, float angleDegrees)
    {
        float scale = lengthPixels / BodyLengthPixels;
        var source = new Rectangle(0, 0, Texture.Width, Texture.Height);
        var destination = new Rectangle(centerPixels, new Vector2(Texture.Width, Texture.Height) * scale);
        Raylib.DrawTexturePro(Texture, source, destination, Pivot * scale, angleDegrees + RotationOffsetDegrees, Color.White);
    }
}

internal static class VehicleRenderer
{
    public static void Draw(Vector2 centerPixels, Vector2 sizeMeters, float angleRadians, float pixelsPerMeter,
        Color body, VehicleSprite? sprite)
    {
        float degrees = float.RadiansToDegrees(angleRadians);
        if (sprite != null)
        {
            sprite.Draw(centerPixels, sizeMeters.X * pixelsPerMeter, degrees);
            return;
        }

        // Mantém o carro visível mesmo se o PNG estiver ausente ou inválido.
        var glass = new Color(30, 40, 67, 255);

        // Cada retângulo usa o mesmo pivô. As medidas locais partem do centro do carro.
        void DrawPart(float x, float y, float length, float width, Color color)
        {
            var rectangle = new Rectangle(centerPixels.X, centerPixels.Y,
                length * pixelsPerMeter, width * pixelsPerMeter);
            var pivot = new Vector2(-x, -y) * pixelsPerMeter;
            Raylib.DrawRectanglePro(rectangle, pivot, degrees, color);
        }

        DrawPart(-sizeMeters.X / 2f, -sizeMeters.Y / 2f, sizeMeters.X, sizeMeters.Y, new Color(9, 11, 25, 255));
        DrawPart(-1.9f, -0.8f, 3.8f, 1.6f, body);
        DrawPart(-1.3f, -0.65f, 2.25f, 1.3f, glass);
        DrawPart(-0.9f, -0.55f, 1.25f, 1.1f, body);

        // A frente aponta para +X quando o ângulo é zero.
        DrawPart(1.7f, -0.7f, 0.3f, 0.45f, Color.White);
        DrawPart(1.7f, 0.25f, 0.3f, 0.45f, Color.White);
        DrawPart(-2f, -0.7f, 0.2f, 0.45f, Color.Red);
        DrawPart(-2f, 0.25f, 0.2f, 0.45f, Color.Red);
    }
}
