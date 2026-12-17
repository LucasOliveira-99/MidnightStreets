using System.Numerics;

namespace MidnightStreets.Physics;

internal readonly record struct OrientedBox
{
    public Vector2 Center { get; init; }
    public Vector2 HalfSize { get; }
    public Vector2 Forward { get; }
    public Vector2 Right => new(-Forward.Y, Forward.X);

    public OrientedBox(Vector2 center, Vector2 size, float angleRadians)
    {
        Center = center;
        HalfSize = size * 0.5f;
        var (sin, cos) = MathF.SinCos(angleRadians);
        Forward = new Vector2(cos, sin);
    }

    public float HalfExtent(Vector2 axis)
        => HalfSize.X * MathF.Abs(Vector2.Dot(Forward, axis))
         + HalfSize.Y * MathF.Abs(Vector2.Dot(Right, axis));
}
