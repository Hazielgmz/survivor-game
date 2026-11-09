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
    public Level[] levels = new Level[10];
    private void OnValidate()
    {
        maxLevel = Mathf.Max(1, maxLevel);
        if (levels == null || levels.Length != maxLevel) System.Array.Resize(ref levels, maxLevel);
    }
}
