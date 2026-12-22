using System.Numerics;
using MidnightStreets.Vehicles;

namespace MidnightStreets.Physics;

internal static class CollisionSystem
{
    // Margem para o arredondamento de float ao projetar pontos nas diagonais da pista.
    private const float ToleranceMeters = 0.00002f;
    private const int MaxContactPasses = 4;
    // O pior caso do grid é uma fila de quatro carros comprimida contra o muro.
    private const int MaxCarPasses = 64;
    // Inclui as emendas de até 5° dos arcos da pista e exclui quinas fechadas.
    private const float SmoothJoinMinDot = 0.99f;

    public static bool TryGetContact(OrientedBox first, OrientedBox second,
        out Vector2 normal, out float penetration)
    {
        // Os quatro eixos das carrocerias cobrem também contatos de canto.
        // A normal aponta do primeiro carro para o segundo.
        ReadOnlySpan<Vector2> axes = [first.Forward, first.Right, second.Forward, second.Right];
        Vector2 offset = second.Center - first.Center;
        normal = Vector2.Zero;
        penetration = float.PositiveInfinity;
        foreach (Vector2 axis in axes)
        {
            float distance = Vector2.Dot(offset, axis);
            float overlap = first.HalfExtent(axis) + second.HalfExtent(axis) - MathF.Abs(distance);
            if (overlap < -ToleranceMeters)
            {
                normal = Vector2.Zero;
                penetration = 0f;
                return false;
            }

            if (overlap < penetration)
            {
                normal = distance < 0f ? -axis : axis;
                penetration = MathF.Max(0f, overlap);
            }
        }

        return true;
    }

    public static void ResolveCars(ReadOnlySpan<TestCar> cars)
    {
        // Uma separação pode esbarrar em outro carro ou ser bloqueada por uma
        // parede. Repete os pares até estabilizar, com limite por passo de física.
        for (int pass = 0; pass < MaxCarPasses; pass++)
        {
            bool changed = false;
            for (int i = 0; i < cars.Length; i++)
            {
                TestCar first = cars[i];
                if (!first.IsActive)
                {
                    continue;
                }

                for (int j = i + 1; j < cars.Length; j++)
                {
                    TestCar second = cars[j];
                    if (!second.IsActive || !TryGetContact(first.Hitbox, second.Hitbox, out var normal, out float depth))
                    {
                        continue;
                    }

                    // Massas iguais, sem rebote. Só a aproximação na normal gera
                    // impulso. O deslizamento tangencial de cada carro é preservado.
                    float closing = Vector2.Dot(first.VelocityMetersPerSecond - second.VelocityMetersPerSecond, normal);
                    // Em fila os resíduos de velocidade se somam de um par ao outro.
                    if (depth <= ToleranceMeters && closing <= VehiclePhysics.StopThresholdMetersPerSecond / cars.Length)
                    {
                        continue;
                    }

                    Vector2 impulse = normal * (MathF.Max(0f, closing) * 0.5f);
                    // Limita cada correção para não levar o centro além de um
                    // muro mesmo se dois carros começarem na mesma posição.
                    Vector2 separation = normal * MathF.Min(depth * 0.5f, TestCar.SizeMeters.Y * 0.25f);
                    first.ApplyImpact(-separation, -impulse);
                    second.ApplyImpact(separation, impulse);
                    changed = true;
                }
            }

            if (!changed)
            {
                break;
            }
        }
    }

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

    public static (Vector2 Position, Vector2 Velocity, Vector2 BlockingNormal) ResolveWalls(
        OrientedBox box, Vector2 velocity, ReadOnlySpan<Wall> walls)
    {
        // Nas curvas, a mesma face do carro pode tocar vários segmentos curtos.
        // Corrige o contato mais profundo e reavalia os vizinhos após cada deslocamento.
        Vector2 blockingNormal = Vector2.Zero;
        float strongestImpact = 0f;
        bool wasReversing = Vector2.Dot(velocity, box.Forward) < 0f;
        int previous = -1;
        for (int pass = 0; pass < MaxContactPasses; pass++)
        {
            int closest = -1;
            float depth = 0f;
            Vector2 separation = Vector2.Zero;
            Vector2 surfaceNormal = Vector2.Zero;
            for (int i = 0; i < walls.Length; i++)
            {
                if (i == previous || !TryGetContact(walls[i], box,
                    out Vector2 candidateNormal, out float penetration))
                {
                    continue;
                }

                if (closest >= 0 && penetration <= depth)
                {
                    continue;
                }

                Vector2 surface = GetSurfaceNormal(walls, i, candidateNormal, box.Center);
                if (penetration == 0f && Vector2.Dot(velocity, surface) >= 0f)
                {
                    continue;
                }

                closest = i;
                depth = penetration;
                separation = candidateNormal;
                surfaceNormal = surface;
            }

            if (closest < 0)
            {
                break;
            }

            box = box with { Center = box.Center + separation * depth };
            float incomingSpeed = -Vector2.Dot(velocity, surfaceNormal);
            if (incomingSpeed > 0f)
            {
                if (incomingSpeed > strongestImpact)
                {
                    strongestImpact = incomingSpeed;
                    blockingNormal = surfaceNormal;
                }

                // Impacto inelástico. Preserva o deslizamento, mas uma mudança
                // de normal na curva não deve engatar a ré nem inverter a tração.
                velocity += surfaceNormal * incomingSpeed;
                if (velocity.Length() < VehiclePhysics.StopThresholdMetersPerSecond
                    || (Vector2.Dot(velocity, box.Forward) < 0f) != wasReversing)
                {
                    velocity = Vector2.Zero;
                }
            }

            previous = closest;
        }

        return (box.Center, velocity, blockingNormal);
    }

    private static Vector2 GetSurfaceNormal(ReadOnlySpan<Wall> walls, int index, Vector2 separation, Vector2 center)
    {
        // Na emenda de dois segmentos quase alinhados, o eixo de menor penetração
        // pode ser a frente do carro. Usá-lo como freio interromperia o deslizamento.
        Wall wall = walls[index];
        if (separation == wall.Normal || separation == -wall.Normal || wall.Normal == Vector2.Zero)
        {
            return separation;
        }

        Vector2 end = Vector2.Dot(separation, wall.HalfEdge) < 0f ? wall.Start : wall.End;
        for (int i = 0; i < walls.Length; i++)
        {
            Wall neighbor = walls[i];
            if (i != index && (neighbor.Start == end || neighbor.End == end)
                && Vector2.Dot(wall.Normal, neighbor.Normal) >= SmoothJoinMinDot)
            {
                Vector2 normal = Vector2.Normalize(wall.Normal + neighbor.Normal);
                return Vector2.Dot(center - end, normal) < 0f ? -normal : normal;
            }
        }

        return separation;
    }
}
