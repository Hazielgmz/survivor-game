using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public sealed class GolemController : MonoBehaviour, IDamageable, ISlowable
{
    [SerializeField] private EnemyData data;
    [SerializeField] private Transform visual;
    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private Animator animator;
    [SerializeField, Min(0f)] private float gravity = 28f;
    [SerializeField, Min(0f)] private float attackImpactDelay = 0.38f;
    [SerializeField] private bool artworkFacesLeft;
    [SerializeField] private bool playSpawnAnimation;

    private CharacterController characterController;
    private Transform player;
    private GolemSpawner owner;
    private Collider playerCollider;
    private IDamageable playerDamageable;
    private readonly Collider[] attackHits = new Collider[64];
    private static readonly HashSet<GolemController> activeGolems = new HashSet<GolemController>();
    private ForestEnemyVisual forest;
    private Vector3 attackDirection;
    private bool leaping;
    private float verticalSpeed;
    private float attackCooldownRemaining;
    private float actionRemaining;
    private float impactRemaining;
    private bool impactPending;
    private bool dead;
    private string animationState;

    public EnemyData Data => data;
    public bool IsDead => dead;
    public float CurrentHealth => currentHealth;
    private float spawnHealthMultiplier = 1f;
    private float spawnExperienceMultiplier = 1f;
    public float MaxHealth => data != null ? data.maxHealth * spawnHealthMultiplier : 0f;

    private float slowedUntil;
    public void SlowFor(float seconds) => slowedUntil = Mathf.Max(slowedUntil, Time.time + seconds);
    private float AttackDamage => data.contactDamage * GameSession.Ensure().EnemyDifficultyMultiplier;
    private float MoveSpeed => data.moveSpeed * (Time.time < slowedUntil ? 0.55f : 1f);

    private void Awake()
    {
        characterController = GetComponent<CharacterController>();
        forest = GetComponent<ForestEnemyVisual>();
        if (visual == null) visual = transform.Find("Visual");
        if (visual != null)
        {
        if (spriteRenderer == null) spriteRenderer = visual.GetComponent<SpriteRenderer>();
            if (animator == null) animator = visual.GetComponent<Animator>();
        }
    }

    public void Initialize(Transform target, GolemSpawner spawner, float healthMultiplier, float experienceMultiplier)
    {
        slowedUntil = 0f;
        if (characterController == null) Awake();
        player = target;
        owner = spawner;
        playerCollider = target != null ? target.GetComponent<CharacterController>() : null;
        if (playerCollider == null && target != null) playerCollider = target.GetComponent<Collider>();
        playerDamageable = target != null ? target.GetComponent<IDamageable>() : null;
        dead = false;
        forest?.ResetPose();
        leaping = false;
        spawnHealthMultiplier = healthMultiplier;
        spawnExperienceMultiplier = experienceMultiplier;
        currentHealth = data != null ? MaxHealth : 1f;
        verticalSpeed = -2f;
        attackCooldownRemaining = Random.Range(0.15f, 0.6f);
        actionRemaining = impactRemaining = 0f;
        impactPending = false;
        if (characterController != null) characterController.enabled = true;
        IgnoreOtherGolems();
        if (playSpawnAnimation && animator != null && animator.HasState(0, Animator.StringToHash("Spawn")))
        {
            actionRemaining = AnimationLength("Spawn", 0.6f);
            SetAnimation("Spawn");
        }
        else SetAnimation("Idle");
    }

    private void Update()
    {
        if (dead || PauseManager.IsPaused || data == null || player == null) return;

        float dt = Time.deltaTime;
        attackCooldownRemaining -= dt;
        if (actionRemaining > 0f) actionRemaining -= dt;
        if (impactPending)
        {
            impactRemaining -= dt;
            if (impactRemaining <= 0f)
            {
                impactPending = false;
                if (forest != null && forest.UsesProjectiles)
                {
                    if (playerCollider != null && playerCollider.enabled)
                        forest.Fire(AttackCenter, playerCollider.bounds.center, AttackDamage, this);
                }
                else if (forest != null && forest.UsesLeap)
                {
                    leaping = true;
                    verticalSpeed = forest.JumpSpeed;
                }
                else ApplyAttackDamage();
                if (dead) return;
            }
        }

        Vector3 towardPlayer = player.position - transform.position;
        towardPlayer.y = 0f;
        float distance = towardPlayer.magnitude;
        if (forest == null || actionRemaining <= 0f && !leaping) FacePlayer(towardPlayer);
        float range = forest != null && forest.UsesProjectiles
            ? forest.RangedDistance : data.attackRange;

        Vector3 horizontalMove = Vector3.zero;
        // Broad phase for choosing the animation; the actual hit uses collider geometry.
        if (playerCollider != null && playerCollider.enabled &&
            (playerCollider.bounds.ClosestPoint(AttackCenter) - AttackCenter).sqrMagnitude <=
            range * range)
        {
            if (attackCooldownRemaining <= 0f && actionRemaining <= 0f && !leaping)
                BeginAttack(towardPlayer.normalized);
            else if (actionRemaining <= 0f)
                SetAnimation("Idle");
        }
        else if (actionRemaining <= 0f)
        {
            if (distance > 0.001f) horizontalMove = towardPlayer / distance * MoveSpeed;
            SetAnimation(horizontalMove.sqrMagnitude > 0.001f ? "Walking" : "Idle");
        }

        if (leaping) horizontalMove = attackDirection * forest.JumpForwardSpeed;
        if (characterController.isGrounded && verticalSpeed < 0f) verticalSpeed = -2f;
        verticalSpeed -= gravity * dt;
        CollisionFlags flags = characterController.Move((horizontalMove + Vector3.up * verticalSpeed) * dt);
        if (leaping && (flags & CollisionFlags.Below) != 0 && verticalSpeed <= 0f)
        {
            leaping = false;
            if (forest.EnemyKind == ForestEnemyVisual.Kind.Wolf)
                actionRemaining = Mathf.Max(actionRemaining, forest.AttackDuration / 3f);
            ApplyAttackDamage();
            if (dead) return;
        }
        if ((flags & CollisionFlags.Above) != 0 && verticalSpeed > 0f) verticalSpeed = 0f;
        if (characterController.isGrounded && verticalSpeed < 0f) verticalSpeed = -2f;
    }

    private void FacePlayer(Vector3 towardPlayer)
    {
        if (forest != null) { forest.Face(towardPlayer); return; }
        if (spriteRenderer == null || towardPlayer.sqrMagnitude < 0.001f) return;
        Transform cameraTransform = Camera.main != null ? Camera.main.transform : null;
        Vector3 screenRight = cameraTransform != null
            ? Vector3.ProjectOnPlane(cameraTransform.right, Vector3.up).normalized
            : Vector3.right;
        float side = Vector3.Dot(towardPlayer, screenRight);
        if (Mathf.Abs(side) > 0.001f) spriteRenderer.flipX = artworkFacesLeft ? side > 0f : side < 0f;
    }

    private void BeginAttack(Vector3 direction)
    {
        attackCooldownRemaining = data.attackCooldown;
        attackDirection = direction;
        impactRemaining = forest == null ? attackImpactDelay :
            forest.AttackDuration * (forest.EnemyKind == ForestEnemyVisual.Kind.Wolf ? 2f : forest.UsesLeap ? 1f : 3f) / 6f;
        impactPending = true;
        actionRemaining = forest != null ? forest.AttackDuration : Mathf.Max(attackImpactDelay, AnimationLength("Attacking", 0.65f));
        SetAnimation("Attacking");
        AudioManager.PlayAt(SoundCue.EnemyAttack, transform.position, .47f);
    }

    private Vector3 AttackCenter
    {
        get
        {
            CharacterController body = characterController != null
                ? characterController : GetComponent<CharacterController>();
            return body != null ? transform.TransformPoint(body.center) : transform.position;
        }
    }

    private void ApplyAttackDamage()
    {
        if (playerCollider == null || !playerCollider.enabled || playerDamageable == null) return;
        int playerLayer = LayerMask.NameToLayer("Player");
        // Existing scenes use Default. Restrict results to the tracked player's collider below.
        int mask = 1 << (playerLayer >= 0 && playerCollider.gameObject.layer == playerLayer
            ? playerLayer : playerCollider.gameObject.layer);
        int count = Physics.OverlapSphereNonAlloc(AttackCenter, data.attackRange,
            attackHits, mask, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < count; i++)
        {
            if (attackHits[i] != playerCollider) continue;
            if (playerDamageable is Health playerHealth) playerHealth.TakeDamageFrom(AttackDamage, this);
            else playerDamageable.TakeDamage(AttackDamage);
            return;
        }

        // A crowded Default layer can fill the buffer. Test the target alone without allocating.
        if (count == attackHits.Length && playerCollider is CharacterController capsule)
        {
            Vector3 scale = capsule.transform.lossyScale;
            float radius = capsule.radius * Mathf.Max(Mathf.Abs(scale.x), Mathf.Abs(scale.z));
            float halfSegment = Mathf.Max(0f, capsule.height * Mathf.Abs(scale.y) * 0.5f - radius);
            Vector3 center = capsule.transform.TransformPoint(capsule.center);
            Vector3 axis = capsule.transform.up;
            Vector3 closest = center + axis * Mathf.Clamp(Vector3.Dot(AttackCenter - center, axis),
                -halfSegment, halfSegment);
            float combinedRadius = data.attackRange + radius;
            if ((AttackCenter - closest).sqrMagnitude <= combinedRadius * combinedRadius) {
                if (playerDamageable is Health playerHealth) playerHealth.TakeDamageFrom(AttackDamage, this);
                else playerDamageable.TakeDamage(AttackDamage);
            }
        }
    }

    private void IgnoreOtherGolems()
    {
        if (characterController == null || !characterController.enabled) return;
        foreach (GolemController other in activeGolems)
            if (other != null && other != this && other.characterController != null &&
                other.characterController.enabled)
                Physics.IgnoreCollision(characterController, other.characterController, true);
    }

    private void OnDrawGizmosSelected()
    {
        if (data == null) return;
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(AttackCenter, data.attackRange);
    }

    public void TakeDamage(float amount)
    {
        if (dead || amount <= 0f || data == null) return;
        currentHealth = Mathf.Max(0f, currentHealth - amount);
        if (currentHealth <= 0f) Die();
        else if (forest == null && actionRemaining <= 0f)
        {
            actionRemaining = AnimationLength("Hurt", 0.4f);
            SetAnimation("Hurt");
        }
    }

    public void ApplyDamage(float amount) => TakeDamage(amount);

    public void DespawnWithoutRewards()
    {
        StopAllCoroutines(); impactPending = false;
        if (owner != null) owner.Recycle(this);
        else if (PoolManager.Instance != null) PoolManager.Instance.Release(gameObject);
    }

    private float currentHealth;

    private void Die()
    {
        if (dead) return;
        dead = true;
        impactPending = false;
        currentHealth = 0f;
        if (characterController != null) characterController.enabled = false;
        if (forest != null) forest.Die();
        else SetAnimation("Dying");
        AudioManager.PlayAt(SoundCue.EnemyDefeat, transform.position, .42f);

        TryDropHealingPotion();
        var xp = player != null ? player.GetComponent<PlayerExperience>() : null;
        if (xp != null) xp.AddExperience(data.experienceReward * spawnExperienceMultiplier);
        RunStats runStats = FindAnyObjectByType<RunStats>();
        if (runStats != null)
        {
            runStats.AddKill();
            float multiplier=player != null && player.TryGetComponent<PlayerStats>(out var stats) ? stats.Get(StatType.MoneyGain) : 1;
            runStats.AddMoneyReward(data.moneyReward * multiplier);
        }
        StartCoroutine(ReturnAfterDeath());
    }

    private void TryDropHealingPotion()
    {
        if (playerDamageable is not Health health || Random.Range(0, 100) >= HealingPotion.DropPercentage)
            return;

        Vector3 position = transform.position;
        if (owner != null && owner.TryFindGround(position, out Vector3 ground)) position = ground;
        HealingPotion.Spawn(position, health);
    }

    private IEnumerator ReturnAfterDeath()
    {
        yield return new WaitForSeconds(forest != null ? 0.35f : AnimationLength("Dying", 1.1f));
        if (owner != null) owner.Recycle(this);
        else gameObject.SetActive(false);
    }

    private float AnimationLength(string clipName, float fallback)
    {
        if (animator == null || animator.runtimeAnimatorController == null) return fallback;
        foreach (AnimationClip clip in animator.runtimeAnimatorController.animationClips)
            if (clip.name == clipName) return clip.length;
        return fallback;
    }

    private void SetAnimation(string state)
    {
        if (forest != null)
        {
            forest.Play(state == "Walking" ? 1 : state == "Attacking" ? 2 : 0);
            return;
        }
        if (animator == null || animationState == state) return;
        animationState = state;
        animator.Play(state, 0, 0f);
    }

    private void OnEnable()
    {
        if (characterController == null) characterController = GetComponent<CharacterController>();
        dead = false;
        attackCooldownRemaining = actionRemaining = impactRemaining = 0f;
        impactPending = false;
        verticalSpeed = -2f;
        animationState = null;
        activeGolems.Add(this);
        IgnoreOtherGolems();
        spawnHealthMultiplier = spawnExperienceMultiplier = 1f;
        if (data != null) currentHealth = MaxHealth;
    }

    private void OnDisable()
    {
        StopAllCoroutines();
        activeGolems.Remove(this);
        player = null;
        playerCollider = null;
        playerDamageable = null;
        impactPending = false;
        animationState = null;
    }
}
