using System;
using UnityEngine;

// All player power mechanics report damage here; targets remain IDamageable.
public static class PlayerDamage
{
    public static event Action<Vector3, float, bool> EnemyHit;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Reset() => EnemyHit = null;
    public static void Deal(IDamageable target, Collider collider, float amount, PlayerStats source, float criticalChance)
    {
        if (target == null || target.IsDead || amount <= 0) return;
        var chestRuntime = source != null ? source.GetComponent<ChestItemRuntime>() : null;
        if (chestRuntime != null) amount *= chestRuntime.SpendDamageMultiplier;
        bool isCritical = source != null && UnityEngine.Random.value < criticalChance;
        if (isCritical)
        {
            var balance = GameSession.Instance != null ? GameSession.Instance.Balance : null;
            amount *= (balance != null ? balance.criticalMultiplier : 1.75f) + source.Get(StatType.CriticalDamage);
        }
        // Capture bounds before TakeDamage can disable the collider or recycle the target.
        bool enemy = collider != null && collider.gameObject.layer == LayerMask.NameToLayer("Enemy");
        Vector3 point = collider != null ? collider.bounds.center + Vector3.up * collider.bounds.extents.y : Vector3.zero;
        float before = target.CurrentHealth;
        if (chestRuntime != null && !(target is MinotaurBoss) && chestRuntime.ExecuteThreshold > 0f)
        {
            if (target is GolemController golem && golem.CurrentHealth / Mathf.Max(1f, golem.MaxHealth) <= chestRuntime.ExecuteThreshold)
                amount = Mathf.Max(amount, target.CurrentHealth);
        }
        target.TakeDamage(amount);
        float actual = Mathf.Max(0, before - target.CurrentHealth);
        if (source != null)
        {
            source.GetComponent<Health>()?.Heal(actual * Mathf.Max(0, source.Get(StatType.LifeSteal)));
            if (enemy && source.CompareTag("Player") && actual > 0) EnemyHit?.Invoke(point, amount, isCritical);
        }
    }
}
