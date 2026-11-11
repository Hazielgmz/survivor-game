using System;
using System.Collections;
using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public sealed class MinotaurBoss : MonoBehaviour, IDamageable
{
    [SerializeField] private EnemyData data;
    [SerializeField] private Animator animator;
    [SerializeField] private SpriteRenderer sprite;
    [SerializeField, Min(0f)] private float windup = 0.55f;
    [SerializeField, Min(0f)] private float recovery = 0.65f;
    [SerializeField, Min(1f)] private float gravity = 28f;
    [SerializeField] private bool artworkFacesLeft = true;
    private CharacterController body;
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

    private void Awake() => body = GetComponent<CharacterController>();
    public void Initialize(Transform target)
    {
        if (body == null) Awake();
        player = target; playerHealth = player.GetComponent<Health>();
        playerBody = player.GetComponent<Collider>();
        IsDead = false; CurrentHealth = MaxHealth; cooldown = 1f;
        action = impact = hitFlash = 0f; pending = false; verticalSpeed = 0f;
        body.enabled = true; initialized = true; state = null;
        foreach (var golem in FindObjectsByType<GolemController>())
            Physics.IgnoreCollision(body, golem.GetComponent<Collider>());
        Play("Idle"); HealthChanged?.Invoke(CurrentHealth, MaxHealth);
        Ground();
    }
    private Vector3 Center => transform.TransformPoint(body.center);
    private void Update()
    {
        if (!initialized || IsDead || PauseManager.IsPaused || Time.deltaTime <= 0f) return;
        if (playerHealth == null || playerHealth.IsDead) { Play("Idle"); return; }
        float dt = Time.deltaTime;
        cooldown -= dt; action -= dt; hitFlash -= dt;
        sprite.color = hitFlash > 0f ? new Color(1f, 0.45f, 0.45f) : Color.white;
        if (pending && (impact -= dt) <= 0f)
        {
            pending = false;
            int count = Physics.OverlapSphereNonAlloc(Center, data.attackRange, hits,
                1 << playerBody.gameObject.layer, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++) if (hits[i] == playerBody)
            { playerHealth.TakeDamageFrom(data.contactDamage, this); break; }
            if (IsDead) return; // Thorns can kill the boss during its own impact.
        }
        Vector3 direction = player.position - transform.position; direction.y = 0f;
        if (direction.sqrMagnitude > 0.001f)
        {
            Vector3 right = Camera.main != null ? Vector3.ProjectOnPlane(Camera.main.transform.right, Vector3.up).normalized : Vector3.right;
            float side = Vector3.Dot(direction, right);
            if (Mathf.Abs(side) > 0.01f) sprite.flipX = artworkFacesLeft ? side > 0f : side < 0f;
        }
        bool inRange = (playerBody.bounds.ClosestPoint(Center) - Center).sqrMagnitude <= data.attackRange * data.attackRange;
        Vector3 velocity = Vector3.zero;
        if (action <= 0f)
        {
            if (inRange && cooldown <= 0f)
            {
                cooldown = data.attackCooldown; impact = windup; pending = true;
                action = Mathf.Max(ClipLength("Attack"), windup + recovery); Play("Attack");
            }
            else if (!inRange) { velocity = direction.normalized * data.moveSpeed; Play("Walk"); }
            else Play("Idle");
        }
        verticalSpeed = body.isGrounded ? -2f : verticalSpeed - gravity * dt;
        body.Move((velocity + Vector3.up * verticalSpeed) * dt);
        Ground();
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
        if (!initialized || IsDead || amount <= 0f || float.IsNaN(amount)) return;
        CurrentHealth = Mathf.Max(0f, CurrentHealth - amount);
        if (CurrentHealth <= 0f) IsDead = true;
        HealthChanged?.Invoke(CurrentHealth, MaxHealth);
        if (!IsDead)
        {
            hitFlash = 0.18f;
            if (action <= 0f) { action = 0.18f; Play("Hit"); }
            return;
        }
        pending = false; body.enabled = false; sprite.color = Color.white;
        Play("Death");
        var run = FindAnyObjectByType<RunStats>();
        if (run != null)
        {
            run.AddKill();
            var stats = player.GetComponent<PlayerStats>();
            run.AddMoneyReward(data.moneyReward * (stats != null ? stats.Get(StatType.MoneyGain) : 1f));
        }
        player.GetComponent<PlayerExperience>()?.AddExperience(data.experienceReward);
        StartCoroutine(FinishDeath());
    }
    private IEnumerator FinishDeath()
    {
        yield return new WaitForSeconds(ClipLength("Death"));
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
    { if (state == name) return; state = name; animator.Play(name, 0, 0f); }
    private void OnDisable()
    { StopAllCoroutines(); initialized = false; pending = false; HealthChanged = null; Defeated = null; }
    private void OnDrawGizmosSelected()
    { if (data == null) return; var cc = GetComponent<CharacterController>(); Gizmos.color = Color.red; Gizmos.DrawWireSphere(transform.TransformPoint(cc.center), data.attackRange); }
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
        grounded = point; return false;
    }
}
