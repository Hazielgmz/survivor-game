using System;
using UnityEngine;

public enum UpgradeRarity { Common, Uncommon, Rare, Epic, Legendary }
public enum PowerStat { Projectiles, Cooldown, Area, Damage, CriticalChance, AttackSpeed }

[Serializable]
public class RarityBalance
{
    public string label;
    public Color color;
    public float weight;
    public float luckWeightGrowth;
    public int projectiles;
    public float cooldown, area, damage, criticalChance, attackSpeed;
    public float Get(PowerStat stat)
    {
        switch (stat)
        {
            case PowerStat.Projectiles: return projectiles;
            case PowerStat.Cooldown: return cooldown;
            case PowerStat.Area: return area;
            case PowerStat.Damage: return damage;
            case PowerStat.CriticalChance: return criticalChance;
            default: return attackSpeed;
        }
    }
}

[CreateAssetMenu(menuName = "Data/Progression Balance")]
public class ProgressionBalance : ScriptableObject
{
    public const int PowerLevelLimit = 10;
    public int refreshUses = 5, skipUses = 4, banishUses = 5;
    [Range(0, .95f)] public float maxCooldownReduction = .8f;
    public float criticalMultiplier = 1.75f;
    public float armorScale = 100f;
    public float maxEvasion = .6f;
    public float maxCriticalDisplay = 2f;
    public RarityBalance[] rarities = {
        new RarityBalance { label="Común", color=new Color(.65f,.65f,.65f), weight=55, luckWeightGrowth=0, projectiles=1, cooldown=.08f, area=.15f, damage=.22f, criticalChance=.05f, attackSpeed=.15f },
        new RarityBalance { label="Poco común", color=new Color(.3f,.85f,.4f), weight=28, luckWeightGrowth=.3f, projectiles=1, cooldown=.10f, area=.18f, damage=.26f, criticalChance=.06f, attackSpeed=.18f },
        new RarityBalance { label="Raro", color=new Color(.3f,.6f,1), weight=12, luckWeightGrowth=2, projectiles=1, cooldown=.12f, area=.22f, damage=.32f, criticalChance=.07f, attackSpeed=.22f },
        new RarityBalance { label="Épico", color=new Color(.75f,.4f,1), weight=4, luckWeightGrowth=3, projectiles=2, cooldown=.14f, area=.26f, damage=.39f, criticalChance=.09f, attackSpeed=.26f },
        new RarityBalance { label="Legendario", color=new Color(1,.55f,.15f), weight=1, luckWeightGrowth=5, projectiles=2, cooldown=.17f, area=.32f, damage=.46f, criticalChance=.11f, attackSpeed=.32f }
    };
    public PowerData[] powers;
    public ItemData[] items;
    public ItemData[] reserveRewards;
    public UpgradeRarity Roll(float luck)
    {
        float total=0;
        foreach (var row in rarities) total += Weight(row, luck);
        float choice=UnityEngine.Random.value * total;
        for (int i=0;i<rarities.Length;i++) { choice-=Weight(rarities[i],luck); if(choice<0) return (UpgradeRarity)i; }
        return UpgradeRarity.Common;
    }
    internal float Weight(RarityBalance row,float luck) => Mathf.Max(0,row.weight)*(1+Mathf.Max(0,luck)/100*Mathf.Max(0,row.luckWeightGrowth));
}

[Serializable]
public class PowerBonuses
{
    public int projectiles;
    public float cooldown, area, damage, criticalChance, attackSpeed;
    public void Add(PowerStat stat,float value)
    {
        switch(stat) {
            case PowerStat.Projectiles: projectiles+=Mathf.RoundToInt(value); break;
            case PowerStat.Cooldown: cooldown+=value; break;
            case PowerStat.Area: area+=value; break;
            case PowerStat.Damage: damage+=value; break;
            case PowerStat.CriticalChance: criticalChance+=value; break;
            case PowerStat.AttackSpeed: attackSpeed+=value; break;
        }
    }
}
