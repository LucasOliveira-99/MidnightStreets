using System.Numerics;

namespace MidnightStreets.Physics;

internal readonly record struct Wall(Vector2 Start, Vector2 End)
{
    public Vector2 ClosestPoint(Vector2 center)
    {
        Vector2 edge = End - Start;
        float lengthSquared = edge.LengthSquared();
        if (lengthSquared == 0f)
        {
            return Start;
        }

        float t = Math.Clamp(Vector2.Dot(center - Start, edge) / lengthSquared, 0f, 1f);
        return Start + edge * t;
    }
}
