using UnityEngine;

[RequireComponent(typeof(PlayerInventory), typeof(PlayerStats))]
public sealed class ChestItemRuntime : MonoBehaviour
{
    private PlayerInventory inventory;
    private PlayerStats stats;
    private Health health;
    private PlayerExperience experience;
    private float dodgeSpeedUntil;
    private float levelCriticalUntil;
    private StatModifier dodgeSpeed, levelCritical;
    private float fatalInvulnerableUntil;
    private RunStats run;
    private int lastKills = -1;
    private StatModifier killDamage;

    private void Awake()
    {
        inventory = GetComponent<PlayerInventory>(); stats = GetComponent<PlayerStats>();
        health = GetComponent<Health>(); experience = GetComponent<PlayerExperience>();
    }
    private void Start() => run = FindAnyObjectByType<RunStats>();
    private void OnEnable()
    {
        if (experience != null) experience.OnLevelUp += OnLevelUp;
        if (inventory != null) inventory.OnInventoryChanged += Invalidate;
    }
    private void OnDisable()
    {
        if (experience != null) experience.OnLevelUp -= OnLevelUp;
        if (inventory != null) inventory.OnInventoryChanged -= Invalidate;
        if (dodgeSpeed != null) stats.RemoveModifier(dodgeSpeed);
        if (levelCritical != null) stats.RemoveModifier(levelCritical);
    }
    private void Invalidate() { lastKills = -1; }
    public int Count(ChestItemEffect effect)
    {
        int count = 0;
        foreach (var entry in inventory.ChestItems)
            if (entry.data != null && entry.data.effect == effect) count += entry.count;
        return count;
    }
    public float ChestDiscount => Mathf.Min(.4f, .08f * Count(ChestItemEffect.ChestDiscount));
    public float ExecuteThreshold => Count(ChestItemEffect.Execute) == 0 ? 0f : .08f + .04f * (Count(ChestItemEffect.Execute) - 1);
    public int ExtraTenthShots => Count(ChestItemEffect.EveryTenthShot);
    public float SpendDamageMultiplier => Count(ChestItemEffect.SpendDamage) > 0
        ? Mathf.Min(Mathf.Pow(1.01f, GameSession.Ensure().MoneySpent / 300), 1.30f) : 1f;
    public bool TryPreventFatal()
    {
        int copies = Count(ChestItemEffect.FatalSave);
        if (copies == 0 || GameSession.Ensure().FatalSavesUsed >= copies) return false;
        GameSession.Ensure().FatalSavesUsed++; fatalInvulnerableUntil = Time.time + 3f;
        health.RestoreCurrent(health.Max * .6f);
        return true;
    }
    public bool Invulnerable => Time.time < fatalInvulnerableUntil;
    public void OnDodged()
    {
        if (Count(ChestItemEffect.DodgeSpeed) == 0) return;
        if (dodgeSpeed == null) { dodgeSpeed = new StatModifier(StatType.MoveSpeed, StatModifierType.Percent, .15f); stats.AddModifier(dodgeSpeed); }
        dodgeSpeedUntil = Time.time + 1.5f;
    }
    private void OnLevelUp(int level)
    {
        int copies = Count(ChestItemEffect.LevelCritical);
        if (copies <= 0) return;
        if (levelCritical != null) stats.RemoveModifier(levelCritical);
        levelCritical = new StatModifier(StatType.CriticalChance, StatModifierType.Flat, .08f * copies);
        stats.AddModifier(levelCritical);
        levelCriticalUntil = Time.time + 6f;
    }
    private void Update()
    {
        if (dodgeSpeed != null && Time.time >= dodgeSpeedUntil) { stats.RemoveModifier(dodgeSpeed); dodgeSpeed = null; }
        if (levelCritical != null && Time.time >= levelCriticalUntil) { stats.RemoveModifier(levelCritical); levelCritical = null; }
        int regen = Count(ChestItemEffect.PercentMaxRegen);
        if (regen > 0 && !PauseManager.IsPaused) health.Heal(health.Max * .0015f * regen * Time.deltaTime);
        int kills = run != null ? run.Kills : 0;
        if (kills != lastKills)
        {
            lastKills = kills;
            if (killDamage != null) stats.RemoveModifier(killDamage);
            int copies = Count(ChestItemEffect.KillDamage);
            killDamage = copies > 0 ? new StatModifier(StatType.Damage, StatModifierType.Percent, Mathf.Min(kills / 100 * .01f, .3f * copies)) : null;
            if (killDamage != null) stats.AddModifier(killDamage);
        }
    }
}
