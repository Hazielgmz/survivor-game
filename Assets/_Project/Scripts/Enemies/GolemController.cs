using System.Collections;
using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public sealed class GolemController : MonoBehaviour, IDamageable
{
    [SerializeField] private EnemyData data;
    [SerializeField] private Transform visual;
    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private Animator animator;
    [SerializeField, Min(0f)] private float gravity = 28f;
    [SerializeField, Min(0f)] private float attackImpactDelay = 0.38f;

    private CharacterController characterController;
    private Transform player;
    private GolemSpawner owner;
    private Health playerHealth;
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
    public float MaxHealth => data != null ? data.maxHealth : 0f;

    private void Awake()
    {
        characterController = GetComponent<CharacterController>();
        if (visual == null) visual = transform.Find("Visual");
        if (visual != null)
        {
            if (spriteRenderer == null) spriteRenderer = visual.GetComponent<SpriteRenderer>();
            if (animator == null) animator = visual.GetComponent<Animator>();
        }
    }

    public void Initialize(Transform target, GolemSpawner spawner)
    {
        if (characterController == null) Awake();
        player = target;
        owner = spawner;
        playerHealth = target != null ? target.GetComponent<Health>() : null;
        dead = false;
        currentHealth = data != null ? data.maxHealth : 1f;
        verticalSpeed = -2f;
        attackCooldownRemaining = Random.Range(0.15f, 0.6f);
        actionRemaining = impactRemaining = 0f;
        impactPending = false;
        if (characterController != null) characterController.enabled = true;
        SetAnimation("Idle");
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
                if (player != null && playerHealth != null &&
                    Vector3.Distance(transform.position, player.position) <= data.attackRange + 0.15f)
                    playerHealth.TakeDamage(data.contactDamage);
            }
        }

        Vector3 towardPlayer = player.position - transform.position;
        towardPlayer.y = 0f;
        float distance = towardPlayer.magnitude;
        FacePlayer(towardPlayer);

        Vector3 horizontalMove = Vector3.zero;
        if (distance <= data.attackRange)
        {
            if (attackCooldownRemaining <= 0f && actionRemaining <= 0f)
                BeginAttack();
            else if (actionRemaining <= 0f)
                SetAnimation("Idle");
        }
        else if (actionRemaining <= 0f)
        {
            if (distance > 0.001f) horizontalMove = towardPlayer / distance * data.moveSpeed;
            SetAnimation(horizontalMove.sqrMagnitude > 0.001f ? "Walking" : "Idle");
        }

        if (characterController.isGrounded && verticalSpeed < 0f) verticalSpeed = -2f;
        verticalSpeed -= gravity * dt;
        CollisionFlags flags = characterController.Move((horizontalMove + Vector3.up * verticalSpeed) * dt);
        if ((flags & CollisionFlags.Above) != 0 && verticalSpeed > 0f) verticalSpeed = 0f;
        if (characterController.isGrounded && verticalSpeed < 0f) verticalSpeed = -2f;
    }

    private void FacePlayer(Vector3 towardPlayer)
    {
        if (spriteRenderer == null || towardPlayer.sqrMagnitude < 0.001f) return;
        Transform cameraTransform = Camera.main != null ? Camera.main.transform : null;
        Vector3 screenRight = cameraTransform != null
            ? Vector3.ProjectOnPlane(cameraTransform.right, Vector3.up).normalized
            : Vector3.right;
        spriteRenderer.flipX = Vector3.Dot(towardPlayer, screenRight) < 0f;
    }

    private void BeginAttack()
    {
        attackCooldownRemaining = data.attackCooldown;
        impactRemaining = attackImpactDelay;
        impactPending = true;
        actionRemaining = AnimationLength("Attacking", 0.65f);
        SetAnimation("Attacking");
    }

    public void TakeDamage(float amount)
    {
        if (dead || amount <= 0f || data == null) return;
        currentHealth = Mathf.Max(0f, currentHealth - amount);
        if (currentHealth <= 0f) Die();
        else if (actionRemaining <= 0f)
        {
            actionRemaining = AnimationLength("Hurt", 0.4f);
            SetAnimation("Hurt");
        }
    }

    public void ApplyDamage(float amount) => TakeDamage(amount);

    private float currentHealth;

    private void Die()
    {
        if (dead) return;
        dead = true;
        impactPending = false;
        currentHealth = 0f;
        if (characterController != null) characterController.enabled = false;
        SetAnimation("Dying");

        var xp = player != null ? player.GetComponent<PlayerExperience>() : null;
        if (xp != null) xp.AddExperience(data.experienceReward);
        RunStats runStats = FindAnyObjectByType<RunStats>();
        if (runStats != null)
        {
            runStats.AddKill();
            runStats.AddMoney(data.moneyReward);
        }
        StartCoroutine(ReturnAfterDeath());
    }

    private IEnumerator ReturnAfterDeath()
    {
        yield return new WaitForSeconds(AnimationLength("Dying", 1.1f));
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
        if (animator == null || animationState == state) return;
        animationState = state;
        animator.Play(state, 0, 0f);
    }

    private void OnEnable()
    {
        if (data != null) currentHealth = data.maxHealth;
    }

    private void OnDisable()
    {
        StopAllCoroutines();
        player = null;
        playerHealth = null;
        impactPending = false;
        animationState = null;
    }
}
