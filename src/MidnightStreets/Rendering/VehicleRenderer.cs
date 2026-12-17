using System.Numerics;
using Raylib_cs;

namespace MidnightStreets.Rendering;

internal static class VehicleRenderer
{
    public static void Draw(Vector2 centerPixels, Vector2 sizeMeters, float angleRadians, float pixelsPerMeter)
    {
        float degrees = float.RadiansToDegrees(angleRadians);
        var body = new Color(255, 193, 67, 255);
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
