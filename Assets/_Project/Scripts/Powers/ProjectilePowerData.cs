using UnityEngine;
[CreateAssetMenu(menuName = "Data/Powers/Projectile Power")]
public class ProjectilePowerData : PowerData
{
    [System.Serializable] public struct Level
    {
        public float damage, cooldown;
        public int projectileCount;
    }
    public ProjectileData projectile;
    public LayerMask targetLayers;
    public float targetingRange = 12, spreadAngle = 8;
    [Min(0f)] public float projectileSpacing;
    public bool randomUpgrades;
    public bool guaranteedDamagePerLevel;
    public Level[] levels = new Level[ProgressionBalance.PowerLevelLimit];
    public Level GetLevel(int level)
    {
        if (levels == null || levels.Length == 0) return default;
        var result = levels[Mathf.Clamp(level-1, 0, levels.Length-1)];
        if (level > levels.Length && guaranteedDamagePerLevel && levels.Length > 1)
            result.damage += (level - levels.Length) * (levels[levels.Length-1].damage - levels[levels.Length-2].damage);
        if (randomUpgrades) {
            if (!guaranteedDamagePerLevel) result.damage=levels[0].damage;
            result.cooldown=levels[0].cooldown;
            result.projectileCount=levels[0].projectileCount;
        }
        return result;
    }
    private void OnValidate()
    {
        maxLevel = LevelLimit;
        if (levels == null || levels.Length != maxLevel) System.Array.Resize(ref levels, maxLevel);
    }
}
