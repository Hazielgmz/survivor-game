using UnityEngine;
public sealed class ProjectilePower : Power
{
    [SerializeField] private GameObject projectilePrefab;
    private readonly Collider[] hits = new Collider[64];
    private Transform container;
    private float remaining;
    public override void Initialize(PowerData value, int initialLevel, PlayerStats playerStats, Transform player)
    {
        base.Initialize(value, initialLevel, playerStats, player);
        var root = GameObject.Find("Projectiles");
        container = root != null ? root.transform : null;
        remaining = 0;
    }
    private void Update()
    {
        if (Time.timeScale <= 0 || Time.deltaTime <= 0 || owner == null || !(data is ProjectilePowerData settings)) return;
        remaining -= Time.deltaTime;
        if (remaining > 0) return;
        remaining = 0.15f;
        if (PoolManager.Instance == null || projectilePrefab == null || settings.projectile == null ||
            settings.levels == null || settings.levels.Length == 0) return;
        int count = Physics.OverlapSphereNonAlloc(owner.position, settings.targetingRange, hits,
            settings.targetLayers, QueryTriggerInteraction.Ignore);
        Collider target = null;
        float nearest = float.PositiveInfinity;
        for (int i = 0; i < count; i++)
        {
            var health = hits[i].GetComponentInParent<IDamageable>();
            if (health == null || health.IsDead) continue;
            Vector3 offset = hits[i].bounds.center - owner.position;
            offset.y = 0;
            if (offset.sqrMagnitude < nearest) { nearest = offset.sqrMagnitude; target = hits[i]; }
        }
        if (target == null) return;
        var current = settings.GetLevel(level);
        var bonuses = owner.GetComponent<PlayerInventory>().FindPower(data)?.bonuses ?? new PowerBonuses();
        var balance = GameSession.Instance.Balance;
        int projectileCount = Mathf.Max(1, current.projectileCount + bonuses.projectiles + Mathf.RoundToInt(stats.Get(StatType.ExtraProjectiles)));
        float damage = current.damage * (1+bonuses.damage) * (stats != null ? stats.Get(StatType.Damage) : 1);
        remaining = Mathf.Max(0.01f, current.cooldown * (1-Mathf.Clamp(bonuses.cooldown,0,balance != null ? balance.maxCooldownReduction : .8f))
            / Mathf.Max(.1f, stats.Get(StatType.AttackSpeed) + bonuses.attackSpeed));
        Vector3 direction = (target.bounds.center - owner.position).normalized;
        for (int i = 0; i < projectileCount; i++)
        {
            float angle = (i - (projectileCount - 1) * 0.5f) * settings.spreadAngle;
            var instance = PoolManager.Instance.Get(projectilePrefab, owner.position, Quaternion.identity, container);
            instance.GetComponent<Projectile>().Launch(settings.projectile, Quaternion.AngleAxis(angle, Vector3.up) * direction,
                damage, settings.targetLayers, target.transform, stats,
                Mathf.Clamp01(stats.EffectiveCriticalChance + data.intrinsicCriticalChance + bonuses.criticalChance),
                stats.Get(StatType.Area)*(1+bonuses.area), stats.Get(StatType.ProjectileSpeed));
        }
    }
}
