using System.Numerics;
using MidnightStreets.Core;
using MidnightStreets.Physics;
using MidnightStreets.Rendering;

namespace MidnightStreets.Vehicles;

internal sealed class TestCar : GameObject
{
    public static readonly Vector2 SizeMeters = new(4f, 1.8f);
    public OrientedBox Hitbox => new(PositionMeters, SizeMeters, AngleRadians);

    public VehicleControls Controls { get; set; }
    public float GripLoss { get; private set; }
    public Vector2 VelocityMetersPerSecond { get; private set; }
    public float SpeedMetersPerSecond => VelocityMetersPerSecond.Length();
    public bool IsReversing => VehiclePhysics.IsReversing(VelocityMetersPerSecond, AngleRadians);
    public float SlipAngleRadians => VehiclePhysics.SlipAngleRadians(VelocityMetersPerSecond, AngleRadians);

    public void PlaceAt(Vector2 positionMeters, float angleRadians)
    {
        PositionMeters = positionMeters;
        AngleRadians = angleRadians;
        VelocityMetersPerSecond = Vector2.Zero;
        Controls = default;
        GripLoss = 0f;
    }

    public override void Update(float deltaSeconds)
    {
        var (velocity, angle, displacement, gripLoss) = VehiclePhysics.Advance(
            VelocityMetersPerSecond, AngleRadians, GripLoss, Controls, deltaSeconds);
        GripLoss = gripLoss;
        VelocityMetersPerSecond = velocity;
        AngleRadians = angle;
        PositionMeters += displacement;
    }

    public void ResolveWallCollisions(ReadOnlySpan<Wall> walls)
    {
        (PositionMeters, VelocityMetersPerSecond) = CollisionSystem.ResolveWalls(
            Hitbox, VelocityMetersPerSecond, walls);
    }

    public override void Draw(Vector2 centerPixels, float pixelsPerMeter)
    {
        VehicleRenderer.Draw(centerPixels, SizeMeters, AngleRadians, pixelsPerMeter);
    }
}
