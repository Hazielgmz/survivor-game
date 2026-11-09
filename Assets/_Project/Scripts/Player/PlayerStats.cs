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
        if (!initialized) Initialize(characterData);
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
            values[stat] = (bases.Get(stat) + flat) * (1f + percent);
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
