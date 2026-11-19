using UnityEngine;
[CreateAssetMenu(menuName = "Data/Power")]
public class PowerData : ScriptableObject
{
    public ElementData element;
    public GameObject powerPrefab;
    public string displayName;
    [TextArea] public string description;
    public Sprite icon;
    public SoundCue castSound;
    [Min(1)] public int maxLevel = ProgressionBalance.PowerLevelLimit;
    public int LevelLimit => Mathf.Clamp(maxLevel + (GameSession.Instance != null && GameSession.Instance.ChestItems.Exists(e => e.data != null && e.data.effect == ChestItemEffect.PowerLevels) ? 2 : 0), 1, ProgressionBalance.PowerLevelLimit + 2);
    [Range(0,1)] public float intrinsicCriticalChance;
    public PowerStat[] upgradeStats = { PowerStat.Projectiles, PowerStat.Cooldown, PowerStat.Damage, PowerStat.CriticalChance, PowerStat.AttackSpeed };
}
