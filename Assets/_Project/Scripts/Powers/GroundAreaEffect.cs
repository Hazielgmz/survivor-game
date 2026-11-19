using System.Collections.Generic;
using UnityEngine;

public sealed class GroundAreaEffect : MonoBehaviour
{
    [SerializeField] private SpriteRenderer artwork;
    [SerializeField] private Sprite[] frames;
    [SerializeField, Min(0f)] private float framesPerSecond = 8f;
    [SerializeField] private float swirlDegreesPerSecond = 48f;
    private readonly Collider[] hits = new Collider[96];
    private readonly HashSet<IDamageable> damaged = new();
    private GroundAreaPowerData settings;
    private PlayerStats source;
    private Transform owner;
    private Collider ownerBody;
    private Transform footAnchor;
    private PlayerInventory inventory;
    private float untilTick;
    private float animationTime;

    public void Follow(GroundAreaPowerData power, PlayerStats player, Transform target)
    {
        settings = power;
        source = player;
        owner = target;
        ownerBody = owner.GetComponent<Collider>();
        footAnchor = owner.Find("Visual");
        inventory = owner.GetComponent<PlayerInventory>();
        untilTick = 0f;
        animationTime = 0f;
        FollowGround();
        Animate();
        Resize(settings.radius * source.Get(StatType.Area));
    }

    private void LateUpdate()
    {
        if (settings == null || owner == null || PauseManager.IsPaused || Time.deltaTime <= 0f) return;
        FollowGround();
        animationTime += Time.deltaTime;
        Animate();
        var bonuses = inventory.FindPower(settings)?.bonuses;
        float radius = settings.radius * source.Get(StatType.Area) * (1f + (bonuses?.area ?? 0f));
        Resize(radius);
        float speed = Mathf.Max(0.1f, source.Get(StatType.AttackSpeed) + (bonuses?.attackSpeed ?? 0f));
        untilTick -= Time.deltaTime * speed;
        if (untilTick > 0f) return;
        untilTick = settings.tickInterval;

        float damage = settings.damage * source.Get(StatType.Damage) * (1f + (bonuses?.damage ?? 0f));
        float crit = Mathf.Clamp01(source.EffectiveCriticalChance + settings.intrinsicCriticalChance +
            (bonuses?.criticalChance ?? 0f));
        damaged.Clear();
        Vector3 origin = transform.position;
        int count = Physics.OverlapCapsuleNonAlloc(origin, origin + Vector3.up * 0.4f,
            radius, hits, settings.targetLayers, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < count; i++)
        {
            Collider hit = hits[i];
            if (hit.bounds.min.y > origin.y + 0.65f || hit.bounds.max.y < origin.y - 0.35f) continue;
            Vector3 closest = hit.bounds.ClosestPoint(origin);
            closest.y = origin.y;
            if ((closest - origin).sqrMagnitude > radius * radius) continue;
            var target = hit.GetComponentInParent<IDamageable>();
            if (target != null && damaged.Add(target))
            {
                if (damaged.Count == 1) AudioManager.PlayAt(settings.castSound, origin, .74f);
                PlayerDamage.Deal(target, hit, damage, source, crit);
            }
        }
    }

    private void FollowGround()
    {
        Vector3 point = footAnchor != null ? footAnchor.position : owner.position;
        if (ownerBody != null) point.y = ownerBody.bounds.min.y;
        if (BossGround.TrySample(point, out var ground)) point = ground;
        transform.position = point;
    }

    private void Animate()
    {
        // Rotate around the center of the ground footprint, keeping its radius fixed.
        float yaw = Mathf.Repeat(animationTime * swirlDegreesPerSecond, 360f);
        artwork.transform.rotation = Quaternion.Euler(0f, yaw, 0f) * Quaternion.Euler(90f, 0f, 0f);
        if (frames != null && frames.Length > 0)
            artwork.sprite = frames[Mathf.FloorToInt(animationTime * framesPerSecond) % frames.Length];
    }

    private void Resize(float radius)
    {
        Vector3 size = artwork.sprite.bounds.size;
        artwork.transform.localScale = new Vector3(2f * radius / size.x, 2f * radius / size.y, 1f);
    }

    private void OnDisable()
    {
        settings = null;
        source = null;
        owner = null;
        ownerBody = null;
        footAnchor = null;
        inventory = null;
        damaged.Clear();
    }
}
