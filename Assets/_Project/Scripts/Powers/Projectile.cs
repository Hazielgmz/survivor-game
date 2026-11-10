using UnityEngine;
[RequireComponent(typeof(Rigidbody), typeof(SphereCollider), typeof(PooledObject))]
public sealed class Projectile : MonoBehaviour
{
    private Rigidbody body;
    private SphereCollider sphere;
    private Transform visual;
    private SpriteFlipbook flipbook;
    private ProjectileData data;
    private Vector3 direction;
    private float damage, remaining;
    private PlayerStats source;
    private float criticalChance, areaScale, speedScale;
    private LayerMask targets;
    private Collider targetCollider;
    private IDamageable targetHealth;
    private bool launched, consumed;
    private readonly Collider[] hits = new Collider[64];
    private readonly IDamageable[] damaged = new IDamageable[64];
    private void Awake()
    {
        body = GetComponent<Rigidbody>(); sphere = GetComponent<SphereCollider>();
        visual = transform.Find("Visual");
        flipbook = GetComponentInChildren<SpriteFlipbook>();
    }
    private void OnEnable()
    {
        if (body == null) Awake();
        data = null; direction = Vector3.zero; damage = remaining = 0; targets = 0;
        targetCollider = null; targetHealth = null; launched = consumed = false;
        sphere.enabled = false;
        if (flipbook != null) flipbook.SetFrames(null, 0);
        if (visual != null) { visual.localScale = Vector3.one; visual.localRotation = Quaternion.identity; }
        System.Array.Clear(hits, 0, hits.Length); System.Array.Clear(damaged, 0, damaged.Length);
    }
    public void Launch(ProjectileData value, Vector3 heading, float amount, LayerMask layers, Transform homingTarget, PlayerStats attacker = null, float critical = 0, float area = 1, float speed = 1)
    {
        data = value; direction = heading.sqrMagnitude > 0 ? heading.normalized : Vector3.forward;
        source = attacker; criticalChance = critical; areaScale = area; speedScale = speed;
        damage = amount; targets = layers; remaining = data.lifetime;
        targetCollider = homingTarget != null ? homingTarget.GetComponent<Collider>() : null;
        targetHealth = homingTarget != null ? homingTarget.GetComponentInParent<IDamageable>() : null;
        sphere.radius = data.hitRadius; sphere.enabled = true; launched = true;
        if (visual != null) visual.localScale = Vector3.one * data.visualScale;
        if (flipbook != null) flipbook.SetFrames(data.frames, data.framesPerSecond);
    }
    private void Update()
    {
        if (!launched || consumed || Time.deltaTime <= 0) return;
        remaining -= Time.deltaTime;
        if (remaining <= 0) Release();
    }
    private void FixedUpdate()
    {
        if (!launched || consumed) return;
        if (data.movement == ProjectileData.MovementMode.Homing && targetCollider != null &&
            targetCollider.enabled && targetCollider.gameObject.activeInHierarchy && targetHealth != null && !targetHealth.IsDead)
            direction = Vector3.RotateTowards(direction, (targetCollider.bounds.center - body.position).normalized,
                data.homingTurnRate * Mathf.Deg2Rad * Time.fixedDeltaTime, 0).normalized;
        body.MovePosition(body.position + direction * data.speed * speedScale * Time.fixedDeltaTime);
    }
    private void OnTriggerEnter(Collider other)
    {
        if (!launched || consumed || (targets.value & (1 << other.gameObject.layer)) == 0) return;
        var health = other.GetComponentInParent<IDamageable>();
        if (health == null || health.IsDead) return;
        consumed = true; sphere.enabled = false;
        DealDamage(health, damage);
        if (data.explosionRadius > 0)
        {
            int count = Physics.OverlapSphereNonAlloc(body.position, data.explosionRadius * areaScale, hits, targets, QueryTriggerInteraction.Ignore);
            int unique = 0;
            for (int i = 0; i < count; i++)
            {
                var candidate = hits[i].GetComponentInParent<IDamageable>();
                if (candidate == null || candidate == health || candidate.IsDead) continue;
                bool duplicate = false;
                for (int j = 0; j < unique; j++) if (damaged[j] == candidate) { duplicate = true; break; }
                if (duplicate) continue;
                damaged[unique++] = candidate;
                DealDamage(candidate, damage * data.explosionDamageMultiplier);
            }
        }
        Release();
    }
    private void DealDamage(IDamageable target, float amount)
    {
        if (source != null) {
            var balance=GameSession.Instance.Balance;
            if (Random.value < criticalChance) amount *= (balance != null ? balance.criticalMultiplier : 1.75f) + source.Get(StatType.CriticalDamage);
        }
        float before = target.CurrentHealth;
        target.TakeDamage(amount);
        float actual = Mathf.Max(0,before-target.CurrentHealth);
        if (source != null) source.GetComponent<Health>().Heal(actual * Mathf.Max(0,source.Get(StatType.LifeSteal)));
    }
    private void Release()
    {
        consumed = true; launched = false; sphere.enabled = false;
        var token = GetComponent<PooledObject>();
        if (token.Owner != null) token.Owner.Release(gameObject);
        else gameObject.SetActive(false);
    }
    private void LateUpdate()
    {
        if (!launched || visual == null || Camera.main == null) return;
        var cameraTransform = Camera.main.transform;
        Vector3 screen = cameraTransform.InverseTransformDirection(direction);
        float angle = data.rotateToDirection ? Mathf.Atan2(screen.y, screen.x) * Mathf.Rad2Deg - data.artFacingDegrees : 0;
        visual.rotation = cameraTransform.rotation * Quaternion.Euler(0, 0, angle);
    }
}
