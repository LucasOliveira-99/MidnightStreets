using System.Numerics;
using MidnightStreets.Core;
using MidnightStreets.Physics;
using MidnightStreets.Rendering;
using Raylib_cs;

namespace MidnightStreets.Vehicles;

internal sealed class TestCar(ReadOnlyMemory<Wall> walls = default) : GameObject
{
    public static readonly Vector2 SizeMeters = new(4f, 1.8f);
    private Vector2 blockingNormal;

    public Color Paint { get; init; } = new(255, 193, 67, 255);
    public VehicleSprite? Sprite { get; set; }
    public OrientedBox Hitbox => new(PositionMeters, SizeMeters, AngleRadians);
    public VehicleControls Controls { get; set; }
    public float GripLoss { get; private set; }
    public Vector2 VelocityMetersPerSecond { get; private set; }
    public float SpeedMetersPerSecond => VelocityMetersPerSecond.Length();
    public bool IsReversing => VehiclePhysics.IsReversing(VelocityMetersPerSecond, AngleRadians);
    public float SlipAngleRadians => VehiclePhysics.SlipAngleRadians(VelocityMetersPerSecond, AngleRadians);

    public void PlaceAt(Vector2 positionMeters, float angleRadians)
    {
        IsActive = true;
        PositionMeters = positionMeters;
        AngleRadians = angleRadians;
        Stop();
    }

    public void LeaveTrack()
    {
        Stop();
        IsActive = false;
    }

    public void ApplyImpact(Vector2 separation, Vector2 impulse)
    {
        PositionMeters += separation;
        Vector2 velocity = VelocityMetersPerSecond + impulse;
        float limit = VehiclePhysics.IsReversing(velocity, AngleRadians)
            ? VehiclePhysics.MaxReverseSpeedMetersPerSecond
            : VehiclePhysics.MaxSpeedMetersPerSecond;
        float speed = velocity.Length();
        if (speed < VehiclePhysics.StopThresholdMetersPerSecond)
        {
            velocity = Vector2.Zero;
        }
        else if (speed > limit)
        {
            velocity *= limit / speed;
        }

        // Uma batida lateral pode comprimir este carro contra o muro.
        (PositionMeters, VelocityMetersPerSecond, Vector2 wallNormal) = CollisionSystem.ResolveWalls(
            Hitbox, velocity, walls.Span);
        if (wallNormal != Vector2.Zero)
        {
            blockingNormal = wallNormal;
        }
        else if (VelocityMetersPerSecond == Vector2.Zero && impulse != Vector2.Zero)
        {
            // Permite esterçar para sair de uma fila parada, como no contato com o muro.
            blockingNormal = Vector2.Normalize(impulse);
        }
    }

    public void Stop()
    {
        VelocityMetersPerSecond = Vector2.Zero;
        blockingNormal = Vector2.Zero;
        Controls = default;
        GripLoss = 0f;
    }

    public override void Update(float deltaSeconds)
    {
        if (deltaSeconds <= 0f)
        {
            return;
        }

        // Usa 1/8 da largura como referência para subdividir o deslocamento.
        // A 24 m/s são dois subpassos de 0,20 m por atualização de 1/60 s.
        float maxTravel = SizeMeters.Y / 8f;
        int steps = walls.IsEmpty
            ? 1
            : Math.Max(1, (int)MathF.Ceiling(SpeedMetersPerSecond * deltaSeconds / maxTravel));
        float stepSeconds = deltaSeconds / steps;
        for (int i = 0; i < steps; i++)
        {
            var (velocity, angle, displacement, gripLoss) = VehiclePhysics.Advance(
                VelocityMetersPerSecond, AngleRadians, GripLoss, Controls, stepSeconds, blockingNormal);
            GripLoss = gripLoss;
            AngleRadians = angle;
            PositionMeters += displacement;
            (PositionMeters, VelocityMetersPerSecond, blockingNormal) = CollisionSystem.ResolveWalls(
                Hitbox, velocity, walls.Span);
        }
    }

    public override void Draw(Vector2 centerPixels, float pixelsPerMeter)
    {
        VehicleRenderer.Draw(centerPixels, SizeMeters, AngleRadians, pixelsPerMeter, Paint, Sprite);
    }

    public void DrawIcon(Vector2 centerPixels, float pixelsPerMeter)
    {
        VehicleRenderer.Draw(centerPixels, SizeMeters, 0f, pixelsPerMeter, Paint, Sprite);
    }
}
