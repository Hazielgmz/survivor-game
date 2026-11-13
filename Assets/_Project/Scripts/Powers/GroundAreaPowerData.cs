using UnityEngine;

public sealed class GroundAreaPowerData : PowerData
{
    public GroundAreaEffect effect;
    public LayerMask targetLayers;
    [Min(0.1f)] public float radius = 1.8f;
    [Min(0.1f)] public float tickInterval = 0.5f;
    [Min(0f)] public float damage = 6f;
}
