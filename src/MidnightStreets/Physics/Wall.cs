using System.Numerics;

namespace MidnightStreets.Physics;

internal readonly struct Wall
{
    public Vector2 Start { get; }
    public Vector2 End { get; }
    public Vector2 Center { get; }
    public Vector2 HalfEdge { get; }
    public Vector2 Normal { get; }

    public Wall(Vector2 start, Vector2 end)
    {
        Start = start;
        End = end;
        Center = (start + end) * 0.5f;
        HalfEdge = (end - start) * 0.5f;
        Normal = HalfEdge.LengthSquared() > 0f
            ? Vector2.Normalize(new Vector2(-HalfEdge.Y, HalfEdge.X))
            : Vector2.Zero;
    }
}
