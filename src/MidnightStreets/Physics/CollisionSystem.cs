using System.Numerics;

namespace MidnightStreets.Physics;

internal static class CollisionSystem
{
    // Margem para o arredondamento de float ao projetar pontos nas diagonais da pista.
    private const float ToleranceMeters = 0.00002f;
    private const int MaxContactPasses = 4;

    public static bool TryGetContact(Wall wall, OrientedBox box,
        out Vector2 normal, out float penetration)
    {
        // Teorema do eixo separador. A normal da parede testa a face e os eixos
        // do carro limitam o contato às extremidades reais do segmento.
        ReadOnlySpan<Vector2> axes = [wall.Normal, box.Forward, box.Right];
        Vector2 offset = box.Center - wall.Center;
        bool overFace = MathF.Abs(Vector2.Dot(offset, wall.HalfEdge)) < wall.HalfEdge.LengthSquared();
        Vector2 faceNormal = Vector2.Dot(offset, wall.Normal) < -ToleranceMeters ? -wall.Normal : wall.Normal;
        normal = Vector2.Zero;
        penetration = float.PositiveInfinity;
        foreach (Vector2 axis in axes)
        {
            if (axis == Vector2.Zero)
            {
                // Segmento de comprimento zero. Os dois eixos do carro bastam.
                continue;
            }

            float distance = Vector2.Dot(offset, axis);
            float wallExtent = MathF.Abs(Vector2.Dot(wall.HalfEdge, axis));
            float overlap = box.HalfExtent(axis) + wallExtent - MathF.Abs(distance);
            if (overlap < -ToleranceMeters)
            {
                normal = Vector2.Zero;
                penetration = 0f;
                return false;
            }

            // Com o centro sobre a face, a correção precisa afastá-lo dela.
            // Sair pela ponta em uma quina pode empurrar o carro através da outra parede.
            Vector2 direction = distance < -ToleranceMeters ? -axis : axis;
            if (overFace && Vector2.Dot(direction, faceNormal) <= 0.000001f)
            {
                continue;
            }

            if (overlap < penetration - ToleranceMeters)
            {
                penetration = MathF.Max(0f, overlap);
                normal = direction;
            }
        }

        return true;
    }

    public static (Vector2 Position, Vector2 Velocity) ResolveWalls(
        OrientedBox box, Vector2 velocity, ReadOnlySpan<Wall> walls)
    {
        // Nas curvas, a mesma face do carro pode tocar vários segmentos curtos.
        // Corrige o contato mais profundo e reavalia os vizinhos após cada deslocamento.
        int previous = -1;
        for (int pass = 0; pass < MaxContactPasses; pass++)
        {
            int closest = -1;
            float depth = 0f;
            Vector2 normal = Vector2.Zero;
            for (int i = 0; i < walls.Length; i++)
            {
                if (i == previous || !TryGetContact(walls[i], box,
                    out Vector2 candidateNormal, out float penetration))
                {
                    continue;
                }

                if (penetration == 0f && Vector2.Dot(velocity, candidateNormal) >= 0f)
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

            box = box with { Center = box.Center + normal * depth };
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

        return (box.Center, velocity);
    }
}
