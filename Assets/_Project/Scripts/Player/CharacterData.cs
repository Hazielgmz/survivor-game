using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

[Serializable]
public struct StatBlock
{
    public float MaxHealth;
    public float HealthRegen;
    public float MoveSpeed;
    public float Damage;
    public float AttackSpeed;
    public float PickupRange;
    public float ExperienceGain;
    public float ExtraProjectiles, Armor, LifeSteal, Area, Evasion, SpawnRate, Thorns;
    // CriticalChance stores the bonus over the 100% display baseline, in normalized units.
    public float CriticalChance, ProjectileSpeed, Luck, MoneyGain, CriticalDamage;

    public static StatBlock Default => new StatBlock
    {
        MaxHealth = 100f, HealthRegen = 0.5f, MoveSpeed = 3.696f,
        Damage = 1f, AttackSpeed = 1f, PickupRange = 2f, ExperienceGain = 1f
    };

    // Cada entrada del enum corresponde a un campo base con el mismo nombre.
    private static readonly Dictionary<StatType, FieldInfo> Fields = BuildFields();

    private static Dictionary<StatType, FieldInfo> BuildFields()
    {
        var fields = new Dictionary<StatType, FieldInfo>();
        foreach (StatType stat in Enum.GetValues(typeof(StatType)))
            fields.Add(stat, typeof(StatBlock).GetField(stat.ToString()));
        return fields;
    }

    public float Get(StatType stat)
    {
        if (!Fields.TryGetValue(stat, out var field) || field == null)
            throw new InvalidOperationException($"Falta el campo base de {stat} en StatBlock.");
        return (float)field.GetValue(this);
    }
}

[CreateAssetMenu(fileName = "Character", menuName = "Data/Character")]
public class CharacterData : ScriptableObject
{
    public ElementData element;
    public PowerData startingPower;
    public RuntimeAnimatorController animationController;
    public Sprite portrait;
    public string displayName = "MaleAdventurer";
    public StatBlock baseStats = StatBlock.Default;
}
