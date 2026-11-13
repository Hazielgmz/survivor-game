using System;
using System.Collections.Generic;
using UnityEngine;

[DefaultExecutionOrder(-50)]
[RequireComponent(typeof(Health))]
public class PlayerStats : MonoBehaviour
{
    [SerializeField] private CharacterData characterData;
    [SerializeField] private List<StatModifier> modifiers = new List<StatModifier>();
    private readonly Dictionary<StatType, float> values = new Dictionary<StatType, float>();
    private readonly List<StatModifier> testModifiers = new List<StatModifier>();
    private Health health;
    private bool initialized;

    public event Action OnStatsChanged;
    public CharacterData CharacterData => characterData;

    private void Awake()
    {
        var session = GameSession.Ensure();
        modifiers = session.Modifiers;
        if (session.Character != null) characterData = session.Character;
        else session.Character = characterData;
        if (!initialized) Initialize(characterData);
        if (session.HasMapProgress) health.RestoreCurrent(session.SavedHealth);
    }

    public void Initialize(CharacterData data)
    {
        characterData = data;
        health = GetComponent<Health>();
        Recalculate();
        if (!initialized) health.Initialize(Get(StatType.MaxHealth));
        else health.SetMax(Get(StatType.MaxHealth), curarLaDiferencia: true);
        initialized = true;
        OnStatsChanged?.Invoke();
    }

    public float Get(StatType stat)
    {
        if (values.Count == 0) Recalculate();
        return values[stat];
    }

    public float EffectiveCriticalChance => Mathf.Clamp01(Get(StatType.CriticalChance) - 1f);

    public void AddModifier(StatModifier modifier)
    {
        if (modifier == null) return;
        modifiers.Add(modifier);
        RefreshStats();
    }

    public void RemoveModifier(StatModifier modifier)
    {
        if (modifiers.Remove(modifier)) RefreshStats();
    }

    private void Recalculate()
    {
        StatBlock bases = characterData != null ? characterData.baseStats : StatBlock.Default;
        foreach (StatType stat in Enum.GetValues(typeof(StatType)))
        {
            float flat = 0f, percent = 0f;
            foreach (var modifier in modifiers)
            {
                if (modifier == null || modifier.stat != stat) continue;
                if (modifier.type == StatModifierType.Flat) flat += modifier.value;
                else percent += modifier.value;
            }
            float baseline = bases.Get(stat);
            if (stat == StatType.Area || stat == StatType.SpawnRate || stat == StatType.ProjectileSpeed ||
                stat == StatType.MoneyGain || stat == StatType.CriticalChance) baseline += 1f;
            values[stat] = (baseline + flat) * (1f + percent);
            var balance = GameSession.Instance != null ? GameSession.Instance.Balance : null;
            if (stat == StatType.CriticalChance) values[stat] = Mathf.Min(values[stat], balance != null ? balance.maxCriticalDisplay : 2f);
            if (stat == StatType.Evasion) values[stat] = Mathf.Clamp(values[stat], 0, balance != null ? balance.maxEvasion : .6f);
        }
    }

    private void RefreshStats()
    {
        float previousMax = Get(StatType.MaxHealth);
        Recalculate();
        if (health != null && previousMax != Get(StatType.MaxHealth))
            health.SetMax(Get(StatType.MaxHealth), curarLaDiferencia: true);
        OnStatsChanged?.Invoke();
    }

    private void Update()
    {
        if (health != null && !health.IsDead)
            health.Heal(Get(StatType.HealthRegen) * Time.deltaTime);
    }

    [ContextMenu("Imprimir stats")]
    private void PrintStats()
    {
        foreach (StatType stat in Enum.GetValues(typeof(StatType)))
            Debug.Log($"{stat}: {Get(stat)}", this);
    }

    [ContextMenu("Probar +50% velocidad")]
    private void TestSpeed()
    {
        var modifier = new StatModifier(StatType.MoveSpeed, StatModifierType.Percent, 0.5f);
        testModifiers.Add(modifier);
        AddModifier(modifier);
    }

    [ContextMenu("Quitar modificadores de prueba")]
    private void ClearTestModifiers()
    {
        foreach (var modifier in testModifiers) modifiers.Remove(modifier);
        testModifiers.Clear();
        RefreshStats();
    }
}
