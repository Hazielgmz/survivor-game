using UnityEngine;
[CreateAssetMenu(menuName = "Data/Herramienta")]
public class ItemData : ScriptableObject
{
    public string displayName;
    [TextArea] public string description;
    public Sprite icon;
    [Min(1)] public int maxStacks = 1;
    [System.Serializable] public class Rank { public StatModifier[] modifiers = new StatModifier[0]; }
    public Rank[] ranks = new Rank[5];
    public StatModifier[] GetModifiers(UpgradeRarity rarity)
    {
        int index=(int)rarity;
        return ranks != null && index < ranks.Length && ranks[index] != null
            ? ranks[index].modifiers : new StatModifier[0];
    }
    public void Apply(PlayerStats stats, UpgradeRarity rarity)
    {
        if(stats == null) return;
        foreach(var modifier in GetModifiers(rarity))
            stats.AddModifier(new StatModifier(modifier.stat, modifier.type, modifier.value));
    }
    public bool HasBenefit(PlayerStats stats, ProgressionBalance balance)
    {
        foreach(var modifier in GetModifiers(UpgradeRarity.Common)) {
            if(modifier.value <= 0) continue;
            if(modifier.stat == StatType.Evasion && stats.Get(modifier.stat) >= balance.maxEvasion) continue;
            if(modifier.stat == StatType.CriticalChance && stats.Get(modifier.stat) >= balance.maxCriticalDisplay) continue;
            return true;
        }
        return false;
    }
}
