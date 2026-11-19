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
    private bool striking, impacting;
    private float strikeTime;
    private Transform streamOwner;
    private Health streamOwnerHealth;
    private CharacterController streamController;
    private PlayerAnimationDriver streamAnimation;
    private float streamTick;
    private const float StreamTickInterval = 0.2f;
    private Vector3 strikePoint;
    private LineRenderer warning;
    private SpriteRenderer strikeMarker;
    private SpriteRenderer spriteRenderer;
    private readonly Collider[] hits = new Collider[64];
    private readonly System.Collections.Generic.HashSet<IDamageable> pierced = new();
    private void Awake()
    {
        body = GetComponent<Rigidbody>(); sphere = GetComponent<SphereCollider>();
        visual = transform.Find("Visual");
        flipbook = GetComponentInChildren<SpriteFlipbook>();
        spriteRenderer = visual.GetComponent<SpriteRenderer>();
    }
    private void OnEnable()
    {
        if (body == null) Awake();
        pierced.Clear();
        striking = impacting = false;
        streamOwner = null;
        streamOwnerHealth = null;
        if (strikeMarker != null) strikeMarker.enabled = false;
        if (warning != null) warning.enabled = false;
        data = null; direction = Vector3.zero; damage = remaining = 0; targets = 0;
        targetCollider = null; targetHealth = null; launched = consumed = false;
        sphere.enabled = false;
        if (flipbook != null) flipbook.SetFrames(null, 0);
        if (visual != null) { visual.gameObject.SetActive(true); visual.localPosition = Vector3.zero; visual.localScale = Vector3.one; visual.localRotation = Quaternion.identity; }
        System.Array.Clear(hits, 0, hits.Length);
    }
    public void Launch(ProjectileData value, Vector3 heading, float amount, LayerMask layers, Transform homingTarget, PlayerStats attacker = null, float critical = 0, float area = 1, float speed = 1)
    {
        data = value; direction = heading.sqrMagnitude > 0 ? heading.normalized : Vector3.forward;
        source = attacker; criticalChance = critical; areaScale = area; speedScale = speed;
        damage = amount; targets = layers; remaining = data.lifetime;
        targetCollider = homingTarget != null ? homingTarget.GetComponent<Collider>() : null;
        targetHealth = homingTarget != null ? homingTarget.GetComponentInParent<IDamageable>() : null;
        sphere.radius = data.hitRadius * (data.piercing ? areaScale : 1f); sphere.enabled = true; launched = true;
        if (visual != null) visual.localScale = Vector3.one * data.visualScale * (data.piercing ? areaScale : 1f);
        if (flipbook != null) flipbook.SetFrames(data.frames, data.framesPerSecond);
        if (data.groundClearance > 0f)
        {
            direction = Vector3.ProjectOnPlane(direction, Vector3.up).normalized;
            if (direction == Vector3.zero) direction = Vector3.forward;
            body.position = FollowGround(transform.position);
        }
    }

    private Vector3 FollowGround(Vector3 position)
    {
        return BossGround.TrySample(position, out var floor)
            ? floor + Vector3.up * data.groundClearance
            : position;
    }
    public void LaunchStream(ProjectileData value, Transform caster, Collider target, Vector3 heading,
        float amount, LayerMask layers, PlayerStats attacker, float critical, float area)
    {
        Launch(value, heading, amount, layers, target.transform, attacker, critical, area);
        sphere.enabled = false;
        targetCollider = target;
        streamOwner = caster;
        streamOwnerHealth = caster.GetComponent<Health>();
        streamController = caster.GetComponent<CharacterController>();
        streamAnimation = caster.GetComponent<PlayerAnimationDriver>();
        streamAnimation?.SetAttackDirection(direction);
        streamTick = 0f;
    }

    private void UpdateStream()
    {
        if (streamOwner == null || (streamOwnerHealth != null && streamOwnerHealth.IsDead))
        {
            Release();
            return;
        }

        if (targetCollider != null && targetCollider.enabled && targetCollider.gameObject.activeInHierarchy &&
            targetHealth != null && !targetHealth.IsDead)
        {
            Vector3 aim = Vector3.ProjectOnPlane(targetCollider.bounds.center - streamOwner.position, Vector3.up);
            if (aim.sqrMagnitude > 0.01f) direction = aim.normalized;
        }

        streamAnimation?.SetAttackDirection(direction);
        streamTick -= Time.deltaTime;
        if (streamTick > 0f) return;
        streamTick += StreamTickInterval;
        float halfLength = data.streamLength * areaScale * 0.5f;
        float halfWidth = data.hitRadius * areaScale;
        Vector3 center = StreamOrigin() + direction * halfLength;
        // Keep the hit volume low and widen it horizontally as Area increases.
        Vector3 halfExtents = new Vector3(halfWidth, 0.65f, halfLength);
        int count = Physics.OverlapBoxNonAlloc(center, halfExtents, hits,
            Quaternion.LookRotation(direction), targets, QueryTriggerInteraction.Ignore);
        pierced.Clear();
        for (int i = 0; i < count; i++)
        {
            var enemy = hits[i].GetComponentInParent<IDamageable>();
            if (enemy == null || enemy.IsDead || !pierced.Add(enemy)) continue;
            PlayerDamage.Deal(enemy, hits[i], damage * StreamTickInterval / data.lifetime, source, criticalChance);
        }
    }

    private Vector3 StreamOrigin()
    {
        Vector3 origin = streamOwner.position + direction * 0.2f;
        if (streamController != null && streamController.enabled)
            origin.y = streamController.bounds.min.y;
        return origin + Vector3.up * 0.45f;
    }

    public void LaunchStrike(ProjectileData value, Vector3 point, float amount, LayerMask layers,
        PlayerStats attacker, float critical, float area, float delay)
    {
        Launch(value, Vector3.down, amount, layers, null, attacker, critical, area);
        sphere.enabled = false;
        striking = true;
        strikeTime = -delay;
        strikePoint = point;
        body.position = point + Vector3.up * value.strikeHeight;
        visual.gameObject.SetActive(false);
        if (warning == null)
        {
            warning = new GameObject("Área de caída").AddComponent<LineRenderer>();
            warning.transform.SetParent(transform, false);
            warning.sharedMaterial = visual.GetComponent<SpriteRenderer>().sharedMaterial;
            warning.positionCount = 40;
            warning.loop = true;
            warning.startWidth = warning.endWidth = 0.06f;
            warning.startColor = warning.endColor = new Color(1f, 0.22f, 0.08f);
        }
        for (int i = 0; i < warning.positionCount; i++)
        {
            float angle = i * 2f * Mathf.PI / warning.positionCount;
            Vector3 edge = point + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) *
                (value.explosionRadius * area);
            if (BossGround.TrySample(edge, out var ground)) edge = ground;
            warning.SetPosition(i, edge + Vector3.up * 0.09f);
        }
        if (value.strikeMarker != null)
        {
            if (strikeMarker == null)
            {
                strikeMarker = new GameObject("Marca de meteoro").AddComponent<SpriteRenderer>();
                strikeMarker.transform.SetParent(transform, false);
                strikeMarker.sharedMaterial = spriteRenderer.sharedMaterial;
                strikeMarker.sortingLayerID = spriteRenderer.sortingLayerID;
                strikeMarker.sortingOrder = spriteRenderer.sortingOrder - 1;
            }
            strikeMarker.sprite = value.strikeMarker;
            float diameter = 2f * value.explosionRadius * area;
            strikeMarker.transform.localScale = Vector3.one * (diameter / value.strikeMarker.bounds.size.x);
        }
    }

    private void Update()
    {
        if (!launched || consumed || Time.deltaTime <= 0) return;
        if (striking)
        {
            strikeTime += Time.deltaTime;
            if (strikeTime < 0f) return;
            float charge = Mathf.Clamp01(strikeTime / data.strikeWarning);
            warning.enabled = true;
            warning.startColor = warning.endColor = new Color(1f, 0.17f + 0.35f * charge, 0.05f, 0.65f + 0.35f * charge);
            if (strikeMarker != null && data.strikeMarker != null)
            {
                strikeMarker.enabled = true;
                strikeMarker.color = new Color(1f, 1f, 1f, 0.45f + 0.55f * charge);
            }
            if (strikeTime < data.strikeWarning) return;
            visual.gameObject.SetActive(true);
            float phase = Mathf.Clamp01((strikeTime - data.strikeWarning) / data.strikeFall);
            body.position = strikePoint + Vector3.up * (data.strikeHeight * (1f - phase * phase));
            if (phase < 1f) return;
            striking = false;
            warning.enabled = false;
            if (strikeMarker != null) strikeMarker.enabled = false;
            Explode(strikePoint + Vector3.up * 0.45f, null, 1f);
            StartImpact();
            return;
        }
        if (data.streamLength > 0f) UpdateStream();
        if (!launched) return;
        remaining -= Time.deltaTime;
        if (remaining <= 0) Release();
    }
    private void FixedUpdate()
    {
        if (!launched || consumed || striking || impacting || data.streamLength > 0f) return;
        if (data.movement == ProjectileData.MovementMode.Homing && targetCollider != null &&
            targetCollider.enabled && targetCollider.gameObject.activeInHierarchy && targetHealth != null && !targetHealth.IsDead)
            direction = Vector3.RotateTowards(direction, (targetCollider.bounds.center - body.position).normalized,
                data.homingTurnRate * Mathf.Deg2Rad * Time.fixedDeltaTime, 0).normalized;
        Vector3 next = body.position + direction * data.speed * speedScale * Time.fixedDeltaTime;
        body.MovePosition(data.groundClearance > 0f ? FollowGround(next) : next);
    }
    private void OnTriggerEnter(Collider other)
    {
        if (!launched || consumed || impacting || striking || (targets.value & (1 << other.gameObject.layer)) == 0) return;
        var health = other.GetComponentInParent<IDamageable>();
        if (health == null || health.IsDead) return;
        if (data.piercing)
        {
            if (!pierced.Add(health)) return;
            PlayerDamage.Deal(health, other, damage, source, criticalChance);
            if (!health.IsDead && data.slowDuration > 0f && health is ISlowable slowable)
                slowable.SlowFor(data.slowDuration);
            return;
        }
        consumed = true; sphere.enabled = false;
        PlayerDamage.Deal(health, other, damage, source, criticalChance);
        if (data.explosionRadius > 0)
            Explode(body.position, health, data.explosionDamageMultiplier);
        StartImpact();
    }

    private void Explode(Vector3 point, IDamageable directTarget, float multiplier)
    {
        int count = Physics.OverlapSphereNonAlloc(point, data.explosionRadius * areaScale, hits,
            targets, QueryTriggerInteraction.Ignore);
        pierced.Clear();
        for (int i = 0; i < count; i++)
        {
            var candidate = hits[i].GetComponentInParent<IDamageable>();
            if (candidate == null || candidate == directTarget || candidate.IsDead || !pierced.Add(candidate)) continue;
            PlayerDamage.Deal(candidate, hits[i], damage * multiplier, source, criticalChance);
        }
    }

    private void StartImpact()
    {
        if (data.targetedStrike) AudioManager.PlayAt(SoundCue.MeteorImpact, transform.position, .88f);
        if (data.impactFrames == null || data.impactFrames.Length == 0) { Release(); return; }
        consumed = false;
        impacting = true;
        float rate = data.impactFramesPerSecond > 0f ? data.impactFramesPerSecond : data.framesPerSecond;
        remaining = data.impactFrames.Length / Mathf.Max(1f, rate);
        float diameter = data.explosionRadius * 2f * areaScale;
        float scale = data.targetedStrike ? diameter / data.impactFrames[0].bounds.size.x : diameter;
        visual.localScale = Vector3.one * scale;
        if (flipbook != null) flipbook.SetFrames(data.impactFrames, rate);
    }

    private void OnDisable()
    {
        if (streamAnimation != null) streamAnimation.SetAttackDirection(null);
        streamAnimation = null;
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
        if (striking && strikeMarker != null && strikeMarker.enabled)
            strikeMarker.transform.SetPositionAndRotation(strikePoint + Vector3.up * 0.045f, Quaternion.Euler(90f, 0f, 0f));

        if (streamOwner != null && spriteRenderer.sprite != null)
        {
            Vector3 start = StreamOrigin();
            Vector3 segment = direction * (data.streamLength * areaScale);
            Vector3 projected = cameraTransform.InverseTransformDirection(segment);
            float angleInView = Mathf.Atan2(projected.y, projected.x) * Mathf.Rad2Deg;
            visual.SetPositionAndRotation(start + segment * 0.5f,
                cameraTransform.rotation * Quaternion.Euler(0f, 0f, angleInView));
            Vector2 size = spriteRenderer.sprite.bounds.size;
            visual.localScale = new Vector3(new Vector2(projected.x, projected.y).magnitude / size.x,
                2f * data.hitRadius * areaScale / size.y, 1f);
            return;
        }

        Vector3 screen = cameraTransform.InverseTransformDirection(direction);
        float angle = !impacting && data.rotateToDirection ? Mathf.Atan2(screen.y, screen.x) * Mathf.Rad2Deg - data.artFacingDegrees : 0;
        visual.rotation = cameraTransform.rotation * Quaternion.Euler(0, 0, angle);
        if (data.groundClearance > 0f && spriteRenderer.sprite != null)
        {
            float bottom = spriteRenderer.sprite.bounds.min.y * visual.lossyScale.y * visual.up.y;
            visual.position = transform.position + Vector3.up * (0.08f - data.groundClearance - bottom);
        }
    }
}
