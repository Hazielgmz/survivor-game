using System;
using UnityEngine;

public class Health : MonoBehaviour, IDamageable
{
    [SerializeField] private float current = 100f;
    [SerializeField, Min(0f)] private float max = 100f;
    private bool initialized;

    public float Current => current;
    public float CurrentHealth => current;
    public float Max => max;
    public bool IsDead => current <= 0f;
    public event Action<float, float> OnHealthChanged;
    public event Action OnDied;

    private void Awake()
    {
        if (!initialized) Initialize(max);
    }

    public void Initialize(float nuevoMax)
    {
        initialized = true;
        max = Mathf.Max(0f, nuevoMax);
        current = max;
        OnHealthChanged?.Invoke(current, max);
    }

    public void SetMax(float nuevoMax, bool curarLaDiferencia)
    {
        if (!initialized) { Initialize(nuevoMax); return; }
        float previousMax = max;
        bool wasDead = IsDead;
        max = Mathf.Max(0f, nuevoMax);
        float extra = curarLaDiferencia && !wasDead ? Mathf.Max(0f, max - previousMax) : 0f;
        current = Mathf.Clamp(current + extra, 0f, max);
        OnHealthChanged?.Invoke(current, max);
        if (!wasDead && IsDead) OnDied?.Invoke();
    }

    public void RestoreCurrent(float value)
    {
        current = Mathf.Clamp(value, 0f, max);
        OnHealthChanged?.Invoke(current, max);
    }

    public void TakeDamage(float amount) => TakeDamageFrom(amount, null);

    public void TakeDamageFrom(float amount, IDamageable attacker)
    {
        if (IsDead || amount <= 0f) return;
        var stats=GetComponent<PlayerStats>();
        var chestRuntime=GetComponent<ChestItemRuntime>();
        if (chestRuntime != null && chestRuntime.Invulnerable) return;
        if(stats != null) {
            if(UnityEngine.Random.value < stats.Get(StatType.Evasion)) { chestRuntime?.OnDodged(); return; }
            float armorScale=GameSession.Instance.Balance != null ? GameSession.Instance.Balance.armorScale : 100f;
            amount *= armorScale / (armorScale + Mathf.Max(0,stats.Get(StatType.Armor)));
        }
        if (current - amount <= 0f && chestRuntime != null && chestRuntime.TryPreventFatal()) return;
        current = Mathf.Clamp(current - amount, 0f, max);
        if (!IsDead && CompareTag("Player")) AudioManager.PlayUi(SoundCue.Hurt, .82f);
        if(stats != null && attacker != null && !attacker.IsDead) attacker.TakeDamage(stats.Get(StatType.Thorns));
        OnHealthChanged?.Invoke(current, max);
        if (IsDead) OnDied?.Invoke();
    }

    public void Heal(float amount)
    {
        if (IsDead || amount <= 0f || current >= max) return;
        current = Mathf.Clamp(current + amount, 0f, max);
        OnHealthChanged?.Invoke(current, max);
    }

    [ContextMenu("Probar daño 10")]
    private void TestDamage() => TakeDamage(10f);

    [ContextMenu("Probar curar 10")]
    private void TestHeal() => Heal(10f);
}
