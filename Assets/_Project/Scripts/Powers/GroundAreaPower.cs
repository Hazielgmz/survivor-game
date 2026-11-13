using UnityEngine;

public sealed class GroundAreaPower : Power
{
    private GroundAreaEffect activeEffect;

    private void Update()
    {
        if (owner == null || !(data is GroundAreaPowerData settings) ||
            settings.effect == null || PoolManager.Instance == null) return;
        if (owner.TryGetComponent<Health>(out var health) && health.IsDead)
        {
            ReleaseEffect();
            return;
        }
        if (activeEffect != null) return;

        var instance = PoolManager.Instance.Get(settings.effect.gameObject, owner.position, Quaternion.identity);
        activeEffect = instance.GetComponent<GroundAreaEffect>();
        activeEffect.Follow(settings, stats, owner);
    }

    private void OnDisable() => ReleaseEffect();

    private void ReleaseEffect()
    {
        if (activeEffect != null && PoolManager.Instance != null)
            PoolManager.Instance.Release(activeEffect.gameObject);
        activeEffect = null;
    }
}
