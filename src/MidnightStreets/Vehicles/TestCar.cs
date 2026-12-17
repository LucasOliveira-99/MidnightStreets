using System.Numerics;
using MidnightStreets.Core;
using MidnightStreets.Physics;
using MidnightStreets.Rendering;

namespace MidnightStreets.Vehicles;

internal sealed class TestCar : GameObject
{
    private bool accelerate;
    private bool brakeOrReverse;
    private float steering;

    public Vector2 VelocityMetersPerSecond { get; private set; }
    public float SpeedMetersPerSecond => VelocityMetersPerSecond.Length();
    public bool IsReversing => VehiclePhysics.IsReversing(VelocityMetersPerSecond, AngleRadians);

    public void SetControls(bool accelerate, bool brakeOrReverse, float steering)
    {
        this.accelerate = accelerate;
        this.brakeOrReverse = brakeOrReverse;
        this.steering = steering;
    }

    public override void Update(float deltaSeconds)
    {
        var (velocity, angle, displacement) = VehiclePhysics.Advance(
            VelocityMetersPerSecond, AngleRadians, accelerate, brakeOrReverse, steering, deltaSeconds);
        VelocityMetersPerSecond = velocity;
        AngleRadians = angle;
        PositionMeters += displacement;
    }

    public override void Draw(Vector2 centerPixels, float pixelsPerMeter)
    {
        VehicleRenderer.Draw(centerPixels, AngleRadians, pixelsPerMeter);
    }
}
