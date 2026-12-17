using System.Numerics;
using MidnightStreets.Core;
using MidnightStreets.Physics;
using MidnightStreets.Rendering;

namespace MidnightStreets.Vehicles;

internal sealed class TestCar : GameObject
{
    private const float LaneOffsetMeters = 2f;
    private bool accelerate;
    private bool brake;

    public float SpeedMetersPerSecond { get; private set; }

    public TestCar()
    {
        PositionMeters = new Vector2(0f, LaneOffsetMeters);
    }

    public void SetPedals(bool accelerate, bool brake)
    {
        this.accelerate = accelerate;
        this.brake = brake;
    }

    public override void Update(float deltaSeconds)
    {
        var (speed, distance) = VehiclePhysics.AdvanceStraight(
            SpeedMetersPerSecond, accelerate, brake, deltaSeconds);
        SpeedMetersPerSecond = speed;
        PositionMeters += new Vector2(distance, 0f);
    }

    public override void Draw(Vector2 centerPixels, float pixelsPerMeter)
    {
        VehicleRenderer.Draw(centerPixels, AngleRadians, pixelsPerMeter);
    }
}
