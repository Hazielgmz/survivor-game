using UnityEngine;
[CreateAssetMenu(menuName = "Data/Power")]
public class PowerData : ScriptableObject
{
    public ElementData element;
    public GameObject powerPrefab;
    public string displayName;
    [TextArea] public string description;
    public Sprite icon;
    [Min(1)] public int maxLevel = ProgressionBalance.PowerLevelLimit;
    public int LevelLimit => Mathf.Clamp(maxLevel, 1, ProgressionBalance.PowerLevelLimit);
    [Range(0,1)] public float intrinsicCriticalChance;
    public PowerStat[] upgradeStats = { PowerStat.Projectiles, PowerStat.Cooldown, PowerStat.Damage, PowerStat.CriticalChance, PowerStat.AttackSpeed };
}
