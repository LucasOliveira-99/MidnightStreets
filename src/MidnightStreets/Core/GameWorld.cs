using System.Numerics;
using MidnightStreets.Physics;
using MidnightStreets.Vehicles;

namespace MidnightStreets.Core;

internal sealed class GameWorld(params GameObject[] objects)
{
    private readonly TestCar[] cars = objects.OfType<TestCar>().ToArray();
    public ReadOnlySpan<TestCar> Cars => cars;

    public void Update(float deltaSeconds)
    {
        if (deltaSeconds <= 0f)
        {
            return;
        }

        foreach (GameObject item in objects)
        {
            if (item.IsActive)
            {
                item.Update(deltaSeconds);
            }
        }

        CollisionSystem.ResolveCars(cars);
    }

    public void Draw(Vector2 originPixels, float pixelsPerMeter)
    {
        foreach (GameObject item in objects)
        {
            if (!item.IsActive)
            {
                continue;
            }

            Vector2 centerPixels = originPixels + item.PositionMeters * pixelsPerMeter;
            item.Draw(centerPixels, pixelsPerMeter);
        }
    }
}
