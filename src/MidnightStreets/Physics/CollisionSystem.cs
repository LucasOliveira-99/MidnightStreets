using System.Numerics;

namespace MidnightStreets.Physics;

internal static class CollisionSystem
{
    // Margem para o arredondamento de float ao projetar pontos nas diagonais da pista.
    private const float ToleranceMeters = 0.00002f;

    public static bool TryGetContact(Wall wall, Vector2 center, float radius,
        out Vector2 normal, out float penetration)
    {
        Vector2 offset = center - wall.ClosestPoint(center);
        float distanceSquared = offset.LengthSquared();
        float contactDistance = radius + ToleranceMeters;
        if (distanceSquared > contactDistance * contactDistance)
        {
            normal = Vector2.Zero;
            penetration = 0f;
            return false;
        }

        float distance = MathF.Sqrt(distanceSquared);
        penetration = MathF.Max(0f, radius - distance);
        if (distance > ToleranceMeters)
        {
            normal = offset / distance;
        }
        else
        {
            // Centro sobre a parede. A pista orienta cada segmento com a via à direita.
            Vector2 edge = wall.End - wall.Start;
            normal = edge.LengthSquared() > 0f
                ? Vector2.Normalize(new Vector2(-edge.Y, edge.X))
                : Vector2.UnitX;
        }

        return true;
    }

    public static (Vector2 Position, Vector2 Velocity) ResolveWalls(
        Vector2 position, Vector2 velocity, float radius, ReadOnlySpan<Wall> walls)
    {
        // Nas junções, corrige primeiro o contato mais profundo. Só então verifica
        // se a parede vizinha também precisa de correção.
        int previous = -1;
        for (int pass = 0; pass < 2; pass++)
        {
            int closest = -1;
            float depth = 0f;
            Vector2 normal = Vector2.Zero;
            for (int i = 0; i < walls.Length; i++)
            {
                if (i == previous || !TryGetContact(walls[i], position, radius,
                    out Vector2 candidateNormal, out float penetration))
                {
                    continue;
                }

                if (closest < 0 || penetration > depth)
                {
                    closest = i;
                    depth = penetration;
                    normal = candidateNormal;
                }
            }

            if (closest < 0)
            {
                break;
            }

            position += normal * depth;
            float normalSpeed = Vector2.Dot(velocity, normal);
            if (normalSpeed < 0f)
            {
                velocity -= normal * normalSpeed;
                // Um resíduo numérico após um choque frontal pode indicar ré no painel.
                if (velocity.Length() < VehiclePhysics.StopThresholdMetersPerSecond)
                {
                    velocity = Vector2.Zero;
                }
            }

            previous = closest;
        }

        return (position, velocity);
    }
}
