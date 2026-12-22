using System.Numerics;

namespace MidnightStreets.Racing;

internal readonly struct Checkpoint
{
    public Vector2 Inner { get; }
    public Vector2 Outer { get; }
    public Vector2 Center => (Inner + Outer) * 0.5f;
    public Vector2 Direction { get; }

    public Checkpoint(Vector2 inner, Vector2 outer)
    {
        Inner = inner;
        Outer = outer;
        Vector2 across = outer - inner;
        Direction = across.LengthSquared() > 0f
            ? Vector2.Normalize(new Vector2(across.Y, -across.X))
            : Vector2.Zero;
    }

    public bool TryCross(Vector2 previous, Vector2 current, out float fraction)
    {
        // Conta ao chegar à linha, nunca ao partir dela ou permanecer sobre ela.
        float before = Vector2.Dot(previous - Center, Direction);
        float after = Vector2.Dot(current - Center, Direction);
        if (before >= 0f || after < 0f)
        {
            fraction = 0f;
            return false;
        }

        fraction = -before / (after - before);
        Vector2 hit = Vector2.Lerp(previous, current, fraction);
        // A extensão da reta fora das bordas não faz parte do checkpoint.
        Vector2 across = Outer - Inner;
        float along = Vector2.Dot(hit - Inner, across);
        return along >= 0f && along <= across.LengthSquared();
    }
}
