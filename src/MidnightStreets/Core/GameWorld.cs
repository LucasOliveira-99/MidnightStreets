using System.Numerics;

namespace MidnightStreets.Core;

internal sealed class GameWorld(params GameObject[] objects)
{
    public void Update(float deltaSeconds)
    {
        foreach (GameObject item in objects)
        {
            item.Update(deltaSeconds);
        }
    }

    public void Draw(Vector2 originPixels, float pixelsPerMeter)
    {
        foreach (GameObject item in objects)
        {
            Vector2 centerPixels = originPixels + item.PositionMeters * pixelsPerMeter;
            item.Draw(centerPixels, pixelsPerMeter);
        }
    }
}
