using UnityEngine;

// Attach to player-owned projectile/effect prefabs, never to enemy attacks.
public sealed class PlayerAttackVisuals : MonoBehaviour
{
    private Renderer[] visuals;
    private bool[] previous;
    private bool hidden;
    private void Awake()
    {
        visuals = GetComponentsInChildren<Renderer>(true);
        previous = new bool[visuals.Length];
    }
    private void OnEnable() { GameSettings.Changed += Apply; Apply(); }
    private void OnDisable() { GameSettings.Changed -= Apply; Restore(); }
    private void Apply()
    {
        if (!GameSettings.HidePlayerAttacks) { Restore(); return; }
        if (hidden) return;
        hidden = true;
        for (int i = 0; i < visuals.Length; i++)
        {
            var r = visuals[i];
            if (!(r is SpriteRenderer || r is ParticleSystemRenderer || r is TrailRenderer || r is LineRenderer)) continue;
            previous[i] = r.enabled; r.enabled = false;
        }
    }
    private void Restore()
    {
        if (!hidden) return;
        for (int i = 0; i < visuals.Length; i++)
            if (visuals[i] != null && (visuals[i] is SpriteRenderer || visuals[i] is ParticleSystemRenderer || visuals[i] is TrailRenderer || visuals[i] is LineRenderer)) visuals[i].enabled = previous[i];
        hidden = false;
    }
}
