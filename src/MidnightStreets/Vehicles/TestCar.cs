using System.Numerics;
using MidnightStreets.Core;
using MidnightStreets.Rendering;

namespace MidnightStreets.Vehicles;

internal sealed class TestCar : GameObject
{
    private const float CycleSeconds = 8f;
    private const float LaneOffsetMeters = 2f;
    private double elapsedSeconds;

    public TestCar()
    {
        PositionMeters = new Vector2(0f, LaneOffsetMeters);
    }

    public override void Update(float deltaSeconds)
    {
        // Trajetória de demonstração para verificar a posição e o giro do retângulo.
        elapsedSeconds = (elapsedSeconds + deltaSeconds) % CycleSeconds;
        float phase = MathF.Tau * (float)elapsedSeconds / CycleSeconds;
        float swing = MathF.Sin(phase);
        PositionMeters = new Vector2(4f * swing, LaneOffsetMeters * MathF.Cos(phase));
        AngleRadians = -MathF.PI / 24f * swing;
    }

    public override void Draw(Vector2 centerPixels, float pixelsPerMeter)
    {
        VehicleRenderer.Draw(centerPixels, AngleRadians, pixelsPerMeter);
    }
}
