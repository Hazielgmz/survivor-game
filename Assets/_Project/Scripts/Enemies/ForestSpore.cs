using UnityEngine;

public sealed class ForestSpore : MonoBehaviour
{
    [SerializeField, Range(0.1f, 1f)] private float speedMultiplier = 0.75f;

    private Vector3 velocity;
    private float damage;
    private float lifetime;
    private IDamageable attacker;
    private GameObject source;
    private readonly RaycastHit[] hits = new RaycastHit[32];

    public void Launch(Vector3 movement, float amount, IDamageable owner, GameObject origin)
    {
        velocity = movement * speedMultiplier;
        damage = amount;
        attacker = owner;
        source = origin;
        // Keep the projectile's travel distance when its speed changes.
        lifetime = 2f / speedMultiplier;
    }

    private void Update()
    {
        if (PauseManager.IsPaused) return;
        float dt = Time.deltaTime;
        lifetime -= dt;
        Vector3 movement = velocity * dt;
        int count = Physics.SphereCastNonAlloc(transform.position, 0.12f, velocity.normalized,
            hits, movement.magnitude, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        Collider closest = null;
        float distance = float.PositiveInfinity;
        for (int i = 0; i < count; i++)
        {
            var hit = hits[i];
            if (hit.distance >= distance || hit.collider.transform.IsChildOf(source.transform) ||
                hit.collider.GetComponentInParent<GolemController>() != null ||
                hit.collider.GetComponentInParent<MinotaurBoss>() != null) continue;
            closest = hit.collider;
            distance = hit.distance;
        }

        if (closest != null)
        {
            var health = closest.GetComponentInParent<Health>();
            if (health != null && health.CompareTag("Player") && !health.IsDead)
                health.TakeDamageFrom(damage, source.activeInHierarchy ? attacker : null);
        }
        if (closest != null || lifetime <= 0f) PoolManager.Instance.Release(gameObject);
        else transform.position += movement;
    }
}
