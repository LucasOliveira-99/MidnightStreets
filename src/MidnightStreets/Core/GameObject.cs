using System.Numerics;

namespace MidnightStreets.Core;

internal abstract class GameObject
{
    public bool IsActive { get; protected set; } = true;
    public Vector2 PositionMeters { get; protected set; }
    public float AngleRadians { get; protected set; }

    public abstract void Update(float deltaSeconds);
    public abstract void Draw(Vector2 centerPixels, float pixelsPerMeter);
}
