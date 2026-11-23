using System.Collections.Generic;
using UnityEngine;
public sealed class ProjectilePower : Power
{
    [SerializeField] private GameObject projectilePrefab;
    private readonly Collider[] hits = new Collider[64];
    private readonly List<(Collider collider, float distance)> strikeTargets = new();
    private readonly HashSet<IDamageable> uniqueTargets = new();
    private Transform container;
    private float remaining;
    private int automaticShots;
    public override void Initialize(PowerData value, int initialLevel, PlayerStats playerStats, Transform player)
    {
        base.Initialize(value, initialLevel, playerStats, player);
        var root = GameObject.Find("Projectiles");
        container = root != null ? root.transform : null;
        remaining = 0;
        automaticShots = 0;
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
        bool targetedStrike = settings.projectile.targetedStrike;
        strikeTargets.Clear();
        uniqueTargets.Clear();
        Collider target = null;
        float nearest = float.PositiveInfinity;
        for (int i = 0; i < count; i++)
        {
            var health = hits[i].GetComponentInParent<IDamageable>();
            if (health == null || health.IsDead) continue;
            Vector3 offset = hits[i].bounds.center - owner.position;
            offset.y = 0;
            if (targetedStrike && uniqueTargets.Add(health))
                strikeTargets.Add((hits[i], offset.sqrMagnitude));
            if (offset.sqrMagnitude < nearest) { nearest = offset.sqrMagnitude; target = hits[i]; }
        }
        if (target == null) return;
        if (targetedStrike)
            strikeTargets.Sort((first, second) => first.distance.CompareTo(second.distance));
        var current = settings.GetLevel(level);
        var bonuses = owner.GetComponent<PlayerInventory>().FindPower(data)?.bonuses ?? new PowerBonuses();
        var balance = GameSession.Instance.Balance;
        int projectileCount = Mathf.Max(1, current.projectileCount + bonuses.projectiles + Mathf.RoundToInt(stats.Get(StatType.ExtraProjectiles)));
        automaticShots++;
        if (automaticShots % 10 == 0) projectileCount += owner.GetComponent<ChestItemRuntime>()?.ExtraTenthShots ?? 0;
        if (settings.projectile.fixedProjectileCount) projectileCount = current.projectileCount;
        float damage = current.damage * (1+bonuses.damage) * (stats != null ? stats.Get(StatType.Damage) : 1);
        remaining = Mathf.Max(0.01f, current.cooldown * (1-Mathf.Clamp(bonuses.cooldown,0,balance != null ? balance.maxCooldownReduction : .8f))
            / Mathf.Max(.1f, stats.Get(StatType.AttackSpeed) + bonuses.attackSpeed));
        Vector3 direction = (target.bounds.center - owner.position).normalized;
        if (settings.projectile.piercing)
            direction = Vector3.ProjectOnPlane(direction, Vector3.up).normalized;
        float area = stats.Get(StatType.Area) * (1 + bonuses.area);
        float crit = Mathf.Clamp01(stats.EffectiveCriticalChance + data.intrinsicCriticalChance + bonuses.criticalChance);
        AudioManager.PlayAt(data.castSound, owner.position, .86f);
        if (settings.projectile.streamLength > 0f)
        {
            var stream = PoolManager.Instance.Get(projectilePrefab, owner.position, Quaternion.identity, container)
                .GetComponent<Projectile>();
            stream.LaunchStream(settings.projectile, owner, target, direction, damage, settings.targetLayers, stats, crit, area);
            remaining = Mathf.Max(remaining, settings.projectile.lifetime);
            return;
        }
        Vector3 radialForward = Vector3.ProjectOnPlane(direction, Vector3.up).normalized;
        if (radialForward == Vector3.zero) radialForward = owner.forward;
        for (int i = 0; i < projectileCount; i++)
        {
            var instance = PoolManager.Instance.Get(projectilePrefab, owner.position, Quaternion.identity, container);
            var projectile = instance.GetComponent<Projectile>();
            if (targetedStrike)
            {
                var enemy = strikeTargets[i % strikeTargets.Count].collider;
                Vector3 point = enemy.bounds.center;
                point.y = enemy.bounds.min.y;
                if (BossGround.TrySample(point, out var ground)) point = ground;
                projectile.LaunchStrike(settings.projectile, point, damage, settings.targetLayers, stats, crit, area, i / strikeTargets.Count * 0.18f);
                continue;
            }
            // Keep the first shot aimed at the enemy and space the rest evenly around the player.
            Vector3 heading = i == 0 ? direction : Quaternion.AngleAxis(360f * i / projectileCount, Vector3.up) * radialForward;
            projectile.Launch(settings.projectile, heading,
                damage, settings.targetLayers, i == 0 ? target.transform : null, stats,
                crit, area, stats.Get(StatType.ProjectileSpeed));
        }
    }
}
