using System;
using UnityEngine;

public enum ChestItemEffect
{
    None, DodgeSpeed, ChestDiscount, PercentMaxRegen, LevelCritical, AltarCharge,
    SpendDamage, Execute, ToolLevels, KillDamage, EveryTenthShot, PowerLevels,
    InstantLevels, FatalSave, Unspecified
}

[CreateAssetMenu(menuName = "Data/Objeto de cofre")]
public sealed class ChestItemData : ScriptableObject
{
    public string displayName;
    [TextArea] public string description;
    public Sprite icon;
    public UpgradeRarity rarity;
    [Min(1)] public int maxCopies = 1;
    public StatModifier[] modifiers = Array.Empty<StatModifier>();
    public ChestItemEffect effect;
}

[Serializable]
public sealed class ChestItemEntry
{
    public ChestItemData data;
    public int count;
}
