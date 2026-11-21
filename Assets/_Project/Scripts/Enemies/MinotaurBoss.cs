using System;
using System.Collections;
using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public sealed class MinotaurBoss : MonoBehaviour, IDamageable, ISlowable
{
    [SerializeField] private EnemyData data;
    [SerializeField] private Animator animator;
    [SerializeField] private SpriteRenderer sprite;
    [SerializeField, Min(0f)] private float windup = 0.55f;
    [SerializeField, Min(0f)] private float recovery = 0.65f;
    [SerializeField, Min(1f)] private float gravity = 28f;
    [SerializeField] private bool artworkFacesLeft = true;
    [SerializeField, Min(0.1f)] private float awakeningDuration = 1.65f;
    private BossAwakening awakening;
    private CharacterController body;
    private ForestEnemyVisual forest;
    private FinalBossAttacks finalAttacks;
    private bool roots, nextRoots;
    [SerializeField, Min(1f)] private float rootsRange = 14f;
    [SerializeField, Min(0.1f)] private float rootsWarning = 0.85f;
    private Vector3 rootTarget;
    private ForestRootsEffect rootsEffect;
    [SerializeField, Range(15f, 90f)] private float sweepHalfAngle = 75f;
    [SerializeField, Min(0.1f)] private float sweepRange = 3.2f;
    private LineRenderer sweepWarning;
    private Vector3 sweepDirection;
    [SerializeField, Min(1f)] private float throwRange = 10f;
    [SerializeField, Min(0.1f)] private float throwRadius = 1.45f;
    [SerializeField, Min(0.1f)] private float flightDuration = 1f;
    [SerializeField, Min(0.1f)] private float flightHeight = 3.2f;
    [SerializeField, Min(0.1f)] private float explosionDuration = 0.28f;
    private const int VolleyShots = 3;
    private bool throwing, preferThrow;
    private int shotsRemaining;
    private float explosionTime;
    private float flight;
    private Vector3 throwStart, throwTarget;
    private LineRenderer landingWarning, ember, explosion;
    private float MeleeRange => IsGravedigger ? sweepRange : data.attackRange;
    private bool IsGravedigger => forest != null && forest.EnemyKind == ForestEnemyVisual.Kind.Gravedigger;
    public string DisplayName => finalAttacks != null ? finalAttacks.DisplayName : IsGravedigger ? "SEPULTURERO DE CENIZA" :
        forest != null ? "ROBLE HUECO" : "MINOTAURO";
    private Transform player;
    private Health playerHealth;
    private Collider playerBody;
    private float cooldown, action, impact, verticalSpeed, hitFlash;
    private bool pending, initialized;
    private string state;
    public bool IsDead { get; private set; }
    public float CurrentHealth { get; private set; }
    public float MaxHealth => data != null ? data.maxHealth : 1f;
    public event Action<float, float> HealthChanged;
    public event Action<Vector3> Defeated;
    private readonly Collider[] hits = new Collider[64];

    private float slowedUntil;
    public void SlowFor(float seconds) => slowedUntil = Mathf.Max(slowedUntil, Time.time + seconds);
    private float MoveSpeed => data.moveSpeed * (Time.time < slowedUntil ? 0.55f : 1f);

    private void Awake()
    {
        body = GetComponent<CharacterController>();
        forest = GetComponent<ForestEnemyVisual>();
        finalAttacks = GetComponent<FinalBossAttacks>();
    }
    private bool finalEncounter;

    public void Initialize(Transform target, bool endsRun = false)
    {
        finalEncounter = endsRun;
        slowedUntil = 0f;
        if (body == null) Awake();
        player = target; playerHealth = player.GetComponent<Health>();
        playerBody = player.GetComponent<Collider>();
        IsDead = false; CurrentHealth = MaxHealth; cooldown = 1f;
        action = impact = hitFlash = 0f; pending = false; verticalSpeed = 0f;
        body.enabled = true; initialized = true; state = null;
        foreach (var golem in FindObjectsByType<GolemController>())
            Physics.IgnoreCollision(body, golem.GetComponent<Collider>());
        CancelThrow(); preferThrow = true;
        roots = false; nextRoots = false; forest?.ResetPose();
        if (forest != null && !IsGravedigger && rootsEffect == null)
            rootsEffect = new ForestRootsEffect(transform, sprite.sharedMaterial);
        rootsEffect?.Hide();
        finalAttacks?.ResetAttacks();
        Play("Idle"); HealthChanged?.Invoke(CurrentHealth, MaxHealth);
        Ground();
        sprite.color = Color.white;
        body.enabled = false;
        awakening ??= new BossAwakening(transform, sprite, animator);
        Color energy = finalAttacks != null ? new Color(1f, .22f, .16f)
            : IsGravedigger ? new Color(1f, .56f, .18f)
            : forest != null ? new Color(.48f, .95f, .28f)
            : new Color(1f, .72f, .35f);
        awakening.Begin(awakeningDuration, body.height, energy, FindAnyObjectByType<CameraFollow>());
    }
    private Vector3 Center => transform.TransformPoint(body.center);
    private void Update()
    {
        if (!initialized || IsDead) return;
        if (awakening.Active)
        {
            if (playerHealth == null || playerHealth.IsDead) awakening.Stop();
            else awakening.Step(Time.unscaledDeltaTime);
            if (!awakening.Active) body.enabled = true;
            return;
        }
        if (PauseManager.IsPaused || Time.deltaTime <= 0f) return;
        if (playerHealth == null || playerHealth.IsDead)
        {
            pending = false;
            rootsEffect?.Hide();
            HideSweep();
            CancelThrow();
            finalAttacks?.ResetAttacks();
            Play("Idle");
            return;
        }
        float dt = Time.deltaTime;
        if (finalAttacks != null)
        {
            UpdateFinalBoss(dt);
            return;
        }
        rootsEffect?.Step(dt);
        if (throwing) StepThrow(dt);
        if (IsDead) return;
        cooldown -= dt; action -= dt; hitFlash -= dt;
        sprite.color = hitFlash > 0f ? new Color(1f, 0.45f, 0.45f) : Color.white;
        if (pending && (impact -= dt) <= 0f)
        {
            pending = false;
            HideSweep();
            if (roots) rootsEffect.Erupt();
            AudioManager.PlayAt(roots ? SoundCue.BossRoots : SoundCue.BossMelee, roots ? rootTarget : transform.position);
            Vector3 hitCenter = roots ? rootTarget + Vector3.up * 0.25f : Center;
            float radius = roots ? forest.RootsRadius : MeleeRange;
            int count = Physics.OverlapSphereNonAlloc(hitCenter, radius, hits,
                1 << playerBody.gameObject.layer, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++) if (hits[i] == playerBody && (!IsGravedigger || InSweep()))
            { playerHealth.TakeDamageFrom(data.contactDamage, this); break; }
            if (IsDead) return; // Thorns can kill the boss during its own impact.
        }
        Vector3 direction = player.position - transform.position; direction.y = 0f;
        if (forest != null)
        {
            if (action <= 0f) forest.Face(direction);
        }
        else if (direction.sqrMagnitude > 0.001f)
        {
            Vector3 right = Camera.main != null ? Vector3.ProjectOnPlane(Camera.main.transform.right, Vector3.up).normalized : Vector3.right;
            float side = Vector3.Dot(direction, right);
            if (Mathf.Abs(side) > 0.01f) sprite.flipX = artworkFacesLeft ? side > 0f : side < 0f;
        }
        bool inRange = (playerBody.bounds.ClosestPoint(Center) - Center).sqrMagnitude <= MeleeRange * MeleeRange;
        bool canUseRoots = forest != null && !IsGravedigger && (nextRoots || !inRange) &&
            direction.sqrMagnitude <= rootsRange * rootsRange;
        Vector3 velocity = Vector3.zero;
        if (action <= 0f && !throwing)
        {
            bool canThrow = IsGravedigger && preferThrow && direction.sqrMagnitude <= throwRange * throwRange;
            if (canThrow && cooldown <= 0f)
                BeginThrow();
            else if ((inRange || canUseRoots) && cooldown <= 0f)
            {
                roots = canUseRoots;
                if (forest != null) nextRoots = !roots;
                if (roots)
                {
                    Vector3 target = player.position;
                    rootTarget = BossGround.TrySample(target, out var ground) ? ground : target;
                    rootsEffect.Warn(rootTarget, forest.RootsRadius);
                }
                cooldown = data.attackCooldown;
                impact = roots ? rootsWarning : forest != null ? forest.AttackDuration * (IsGravedigger ? 3f : 4f) / 6f : windup;
                pending = true;
                AudioManager.PlayAt(SoundCue.BossWindup, roots ? rootTarget : transform.position, .75f);
                action = roots ? rootsWarning + recovery : forest != null ? forest.AttackDuration + recovery :
                    Mathf.Max(ClipLength("Attack"), windup + recovery);
                if (roots)
                {
                    state = "Roots";
                    forest.Play(3, rootsWarning * 2f);
                }
                else
                {
                    if (IsGravedigger)
                    {
                        sweepDirection = direction.sqrMagnitude > 0.001f ? direction.normalized : transform.forward;
                        preferThrow = true;
                        ShowSweep();
                        state = "Attack";
                        forest.Play(2, forest.AttackDuration);
                    }
                    else Play("Attack");
                }
            }
            else if (!inRange) { velocity = direction.normalized * MoveSpeed; Play("Walk"); }
            else Play("Idle");
        }
        verticalSpeed = body.isGrounded ? -2f : verticalSpeed - gravity * dt;
        body.Move((velocity + Vector3.up * verticalSpeed) * dt);
        Ground();
    }

    private void UpdateFinalBoss(float dt)
    {
        hitFlash -= dt;
        sprite.color = hitFlash > 0f ? new Color(1f, .45f, .45f) : Color.white;
        Vector3 offset = player.position - transform.position;
        offset.y = 0;
        var velocity = Vector3.zero;
        if (!finalAttacks.Busy)
        {
            var camera = Camera.main;
            float side = Vector3.Dot(offset, camera != null ? camera.transform.right : Vector3.right);
            if (Mathf.Abs(side) > .01f) sprite.flipX = artworkFacesLeft ? side > 0f : side < 0f;
            var move = finalAttacks.ChooseAttack(player.position, offset);
            if (move != null) Play(move);
            else
            {
                if (offset.sqrMagnitude > finalAttacks.PreferredDistanceSquared)
                    velocity = offset.normalized * MoveSpeed;
                Play(velocity.sqrMagnitude > 0 ? "Walk" : "Idle");
            }
        }
        var strike = finalAttacks.Step(dt, playerBody, playerHealth, this);
        if (IsDead) return;
        if (strike != null) Play(strike);
        verticalSpeed = body.isGrounded ? -2f : verticalSpeed - gravity * dt;
        body.Move((velocity + Vector3.up * verticalSpeed) * dt);
        Ground();
    }
    private void BeginThrow()
    {
        shotsRemaining = VolleyShots;
        preferThrow = false;
        cooldown = data.attackCooldown;
        action = VolleyShots * (flightDuration + explosionDuration) + recovery;
        LaunchEmber();
    }

    private void LaunchEmber()
    {
        if (!BossGround.TrySample(player.position, out throwTarget))
            throwTarget = new Vector3(player.position.x, playerBody.bounds.min.y, player.position.z);
        throwStart = Center + Vector3.up * 0.8f;
        AudioManager.PlayAt(SoundCue.BossLaunch, throwStart);
        flight = 0f;
        throwing = true;
        forest.Face(throwTarget - transform.position);
        state = "Throw";
        forest.Play(2, flightDuration);
        if (landingWarning == null)
        {
            landingWarning = CreateThrowLine("Zona de caída", 40, 0.09f, new Color(1f, 0.38f, 0.05f));
            landingWarning.loop = true;
            ember = CreateThrowLine("Brasa en arco", 2, 0.26f, new Color(1f, 0.72f, 0.18f));
            ember.numCapVertices = 6;
            explosion = CreateThrowLine("Explosión de ceniza", 40, 0.2f, new Color(1f, 0.57f, 0.12f));
            explosion.loop = true;
            explosion.enabled = false;
        }
        DrawImpactRing(landingWarning, throwRadius);
        landingWarning.enabled = true;
        ember.SetPosition(0, throwStart);
        ember.SetPosition(1, throwStart + Vector3.up * 0.12f);
        ember.enabled = true;
    }

    private void DrawImpactRing(LineRenderer ring, float radius)
    {
        for (int i = 0; i < ring.positionCount; i++)
        {
            float angle = 2f * Mathf.PI * i / ring.positionCount;
            Vector3 point = throwTarget + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * radius;
            ring.SetPosition(i, ring == explosion ? point + Vector3.up * 0.12f : SweepGround(point));
        }
    }

    private void StepThrow(float dt)
    {
        if (explosion.enabled)
        {
            explosionTime += dt;
            float expansion = Mathf.Clamp01(explosionTime / explosionDuration);
            explosion.widthMultiplier = Mathf.Lerp(0.2f, 0.04f, expansion);
            DrawImpactRing(explosion, Mathf.Lerp(throwRadius * 0.25f, throwRadius, expansion));
            if (expansion < 1f) return;
            explosion.enabled = false;
            if (shotsRemaining > 0) LaunchEmber();
            else CancelThrow();
            return;
        }

        flight += dt;
        float progress = Mathf.Clamp01(flight / flightDuration);
        Vector3 position = Vector3.Lerp(throwStart, throwTarget, progress) +
            Vector3.up * (4f * flightHeight * progress * (1f - progress));
        ember.SetPosition(0, position);
        ember.SetPosition(1, position + Vector3.up * 0.12f);
        if (progress < 1f) return;

        shotsRemaining--;
        landingWarning.enabled = false;
        ember.enabled = false;
        explosionTime = 0f;
        explosion.widthMultiplier = 0.2f;
        DrawImpactRing(explosion, throwRadius * 0.25f);
        explosion.enabled = true;
        AudioManager.PlayAt(SoundCue.BossExplosion, throwTarget);
        Vector3 center = throwTarget + Vector3.up * 0.35f;
        int count = Physics.OverlapSphereNonAlloc(center, throwRadius, hits,
            1 << playerBody.gameObject.layer, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < count; i++)
        {
            if (hits[i] != playerBody) continue;
            playerHealth.TakeDamageFrom(data.contactDamage, this);
            break;
        }
    }

    private LineRenderer CreateThrowLine(string objectName, int points, float width, Color color)
    {
        var line = new GameObject(objectName).AddComponent<LineRenderer>();
        line.transform.SetParent(transform, false);
        line.sharedMaterial = sprite.sharedMaterial;
        line.positionCount = points;
        line.startWidth = line.endWidth = width;
        line.startColor = line.endColor = color;
        return line;
    }

    private void CancelThrow()
    {
        throwing = false;
        shotsRemaining = 0;
        if (explosion != null) explosion.enabled = false;
        if (landingWarning != null) landingWarning.enabled = false;
        if (ember != null) ember.enabled = false;
    }

    private bool InSweep()
    {
        Vector3 offset = playerBody.bounds.center - Center;
        offset.y = 0f;
        return offset.sqrMagnitude < 0.001f || Vector3.Angle(sweepDirection, offset) <= sweepHalfAngle;
    }

    private void ShowSweep()
    {
        const int arcPoints = 25;
        if (sweepWarning == null)
        {
            sweepWarning = new GameObject("Aviso del Tajo de Lápida").AddComponent<LineRenderer>();
            sweepWarning.transform.SetParent(transform, false);
            sweepWarning.sharedMaterial = sprite.sharedMaterial;
            sweepWarning.startColor = sweepWarning.endColor = new Color(1f, 0.47f, 0.12f);
            sweepWarning.startWidth = sweepWarning.endWidth = 0.09f;
            sweepWarning.positionCount = arcPoints + 2;
        }
        sweepWarning.SetPosition(0, SweepGround(transform.position));
        for (int i = 0; i < arcPoints; i++)
        {
            float angle = Mathf.Lerp(-sweepHalfAngle, sweepHalfAngle, i / (float)(arcPoints - 1));
            Vector3 edge = transform.position + Quaternion.AngleAxis(angle, Vector3.up) * sweepDirection * MeleeRange;
            sweepWarning.SetPosition(i + 1, SweepGround(edge));
        }
        sweepWarning.SetPosition(arcPoints + 1, SweepGround(transform.position));
        sweepWarning.enabled = true;
    }

    private static Vector3 SweepGround(Vector3 point) =>
        (BossGround.TrySample(point, out var ground) ? ground : point) + Vector3.up * 0.08f;

    private void HideSweep()
    {
        if (sweepWarning != null) sweepWarning.enabled = false;
    }

    private void Ground()
    {
        if (!BossGround.TrySample(transform.position, out var floor)) return;
        // The root is at the feet; terrain height is independent of the sprite/billboard.
        float delta = floor.y + body.skinWidth - transform.position.y;
        body.Move(Vector3.up * delta);
        if (transform.position.y < floor.y)
        {
            body.enabled = false; transform.position = floor + Vector3.up * body.skinWidth; body.enabled = true;
        }
    }
    private void OnControllerColliderHit(ControllerColliderHit hit)
    {
        if (hit.collider.GetComponent<GolemController>() != null) Physics.IgnoreCollision(body, hit.collider);
    }
    public void TakeDamage(float amount)
    {
        if (!initialized || IsDead || awakening.Active || amount <= 0f || float.IsNaN(amount)) return;
        CurrentHealth = Mathf.Max(0f, CurrentHealth - amount);
        if (CurrentHealth <= 0f) IsDead = true;
        HealthChanged?.Invoke(CurrentHealth, MaxHealth);
        if (!IsDead)
        {
            hitFlash = 0.18f;
            if (finalAttacks == null && action <= 0f) { action = 0.18f; Play("Hit"); }
            return;
        }
        rootsEffect?.Hide();
        HideSweep();
        CancelThrow();
        finalAttacks?.ResetAttacks();
        pending = false; body.enabled = false; sprite.color = Color.white;
        if (forest != null) forest.Die();
        else Play("Death");
        AudioManager.PlayAt(SoundCue.BossDefeat, transform.position);
        var run = FindAnyObjectByType<RunStats>();
        if (run != null)
        {
            run.AddKill();
            var stats = player.GetComponent<PlayerStats>();
            run.AddMoneyReward(data.moneyReward * (stats != null ? stats.Get(StatType.MoneyGain) : 1f));
        }
        if (!finalEncounter) player.GetComponent<PlayerExperience>()?.AddExperience(data.experienceReward);
        StartCoroutine(FinishDeath());
    }
    private IEnumerator FinishDeath()
    {
        yield return new WaitForSeconds(forest != null ? 0.35f : ClipLength("Death"));
        Vector3 position = transform.position;
        if (BossGround.TrySample(position, out var floor)) position = floor;
        Defeated?.Invoke(position);
        if (PoolManager.Instance != null) PoolManager.Instance.Release(gameObject);
        else gameObject.SetActive(false);
    }
    private float ClipLength(string name)
    {
        foreach (var clip in animator.runtimeAnimatorController.animationClips) if (clip.name == name) return clip.length;
        return 1f;
    }
    private void Play(string name)
    {
        if (state == name) return;
        state = name;
        if (forest != null)
            forest.Play(name == "Walk" ? 1 : name == "Attack" ? 2 : name == "Roots" ? 3 : 0);
        else animator.Play(name, 0, 0f);
    }
    private void OnDisable()
    {
        awakening?.Stop();
        StopAllCoroutines();
        rootsEffect?.Hide();
        HideSweep();
        CancelThrow();
        finalAttacks?.ResetAttacks();
        initialized = false;
        pending = false;
        HealthChanged = null;
        Defeated = null;
    }
    private void OnDrawGizmosSelected()
    { if (data == null) return; var cc = GetComponent<CharacterController>(); Gizmos.color = Color.red; Gizmos.DrawWireSphere(transform.TransformPoint(cc.center), MeleeRange); }
}

// Shared only by the new encounter. Terrain.SampleHeight requires the terrain's world Y offset.
public static class BossGround
{
    private static readonly RaycastHit[] supports = new RaycastHit[32];
    public static bool TrySample(Vector3 point, out Vector3 grounded)
    {
        foreach (var terrain in Terrain.activeTerrains)
        {
            Vector3 local = point - terrain.transform.position;
            Vector3 size = terrain.terrainData.size;
            if (local.x < 0 || local.z < 0 || local.x > size.x || local.z > size.z) continue;
            float height = terrain.SampleHeight(point) + terrain.transform.position.y;
            // Bridges/platforms can lie above terrain. Never use actors or interaction triggers as floor.
            int count = Physics.RaycastNonAlloc(new Vector3(point.x, height + 3f, point.z), Vector3.down,
                supports, 3.1f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            float supportHeight = height;
            for (int i = 0; i < count; i++)
            {
                var collider = supports[i].collider;
                if (collider is CharacterController || collider.GetComponentInParent<IDamageable>() != null ||
                    collider.GetComponentInParent<BossPortal>() != null || supports[i].normal.y < 0.35f) continue;
                supportHeight = Mathf.Max(supportHeight, supports[i].point.y);
            }
            grounded = new Vector3(point.x, supportHeight, point.z);
            return true;
        }
        int floorCount = Physics.RaycastNonAlloc(point + Vector3.up * 5f, Vector3.down,
            supports, 12f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        float floorHeight = float.NegativeInfinity;
        for (int i = 0; i < floorCount; i++)
        {
            var hit = supports[i];
            if (hit.normal.y >= 0.35f && hit.collider.CompareTag("Terrain"))
                floorHeight = Mathf.Max(floorHeight, hit.point.y);
        }
        grounded = float.IsNegativeInfinity(floorHeight) ? point : new Vector3(point.x, floorHeight, point.z);
        return !float.IsNegativeInfinity(floorHeight);
    }
}
