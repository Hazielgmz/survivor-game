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
        var current = settings.levels[Mathf.Clamp(level - 1, 0, settings.levels.Length - 1)];
        float damage = current.damage * (stats != null ? stats.Get(StatType.Damage) : 1);
        remaining = Mathf.Max(0.01f, current.cooldown / Mathf.Max(0.1f, stats != null ? stats.Get(StatType.AttackSpeed) : 1));
        Vector3 direction = (target.bounds.center - owner.position).normalized;
        for (int i = 0; i < current.projectileCount; i++)
        {
            float angle = (i - (current.projectileCount - 1) * 0.5f) * settings.spreadAngle;
            var instance = PoolManager.Instance.Get(projectilePrefab, owner.position, Quaternion.identity, container);
            instance.GetComponent<Projectile>().Launch(settings.projectile, Quaternion.AngleAxis(angle, Vector3.up) * direction,
                damage, settings.targetLayers, target.transform);
        }
    }
}
