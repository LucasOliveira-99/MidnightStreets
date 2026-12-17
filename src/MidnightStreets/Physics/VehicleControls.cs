namespace MidnightStreets.Physics;

internal readonly record struct VehicleControls(
    bool Accelerate, bool BrakeOrReverse, float Steering, bool Handbrake);
