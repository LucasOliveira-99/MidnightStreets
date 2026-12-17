using System.Numerics;

namespace MidnightStreets.Rendering;

internal sealed class CameraController
{
    private const float LookAheadSeconds = 0.45f;
    private const float FollowRatePerSecond = 7f;

    public Vector2 CenterMeters { get; private set; }

    public void SnapTo(Vector2 positionMeters) => CenterMeters = positionMeters;

    public void Update(Vector2 positionMeters, Vector2 velocityMetersPerSecond, float deltaSeconds)
    {
        // O carro já avançou. Estimar o alvo a partir do meio do quadro reduz
        // a diferença de antecipação entre taxas de atualização.
        float leadSeconds = LookAheadSeconds - deltaSeconds * 0.5f;
        Vector2 target = positionMeters + velocityMetersPerSecond * leadSeconds;
        float weight = 1f - MathF.Exp(-FollowRatePerSecond * deltaSeconds);
        CenterMeters = Vector2.Lerp(CenterMeters, target, weight);
    }
}
