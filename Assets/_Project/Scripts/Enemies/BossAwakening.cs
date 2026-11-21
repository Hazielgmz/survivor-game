using UnityEngine;
using UnityEngine.Rendering;

internal sealed class BossAwakening
{
    private readonly Transform boss;
    private readonly SpriteRenderer sprite;
    private readonly Animator animator;
    private readonly LineRenderer seal, ripple;
    private CameraFollow cameraRig;
    private Vector3 restingPosition;
    private AnimatorUpdateMode previousUpdateMode;
    private Color energy;
    private float height, duration, elapsed;

    internal bool Active { get; private set; }

    internal BossAwakening(Transform boss, SpriteRenderer sprite, Animator animator)
    {
        this.boss = boss;
        this.sprite = sprite;
        this.animator = animator;
        seal = CreateRing("Sello de invocación");
        ripple = CreateRing("Onda de despertar");
    }

    internal void Begin(float seconds, float bodyHeight, Color tint, CameraFollow camera)
    {
        cameraRig = camera;
        duration = seconds;
        elapsed = 0f;
        height = bodyHeight;
        energy = tint;
        restingPosition = sprite.transform.localPosition;
        if (animator != null)
        {
            previousUpdateMode = animator.updateMode;
            animator.updateMode = AnimatorUpdateMode.UnscaledTime;
        }
        Active = true;
        Draw(0f);
        PauseManager.Request(this);
    }

    internal void Step(float delta)
    {
        elapsed += delta;
        if (elapsed >= duration) Stop();
        else Draw(elapsed / duration);
    }

    internal void Stop()
    {
        if (!Active) return;
        Active = false;
        seal.enabled = ripple.enabled = false;
        sprite.transform.localPosition = restingPosition;
        sprite.color = Color.white;
        if (animator != null) animator.updateMode = previousUpdateMode;
        if (cameraRig != null) cameraRig.SetBossAwakening(default, 0f, 0f);
        cameraRig = null;
        PauseManager.Release(this);
    }

    private void Draw(float progress)
    {
        float emergence = Mathf.InverseLerp(.10f, .76f, progress);
        float rise = Mathf.SmoothStep(0f, 1f, emergence);
        Vector3 offset = Vector3.down * (height * .65f * (1f - rise));
        var visual = sprite.transform;
        visual.localPosition = restingPosition + visual.parent.InverseTransformVector(offset);
        float glow = Mathf.Sin(emergence * Mathf.PI);
        Color tint = Color.Lerp(Color.white, energy, glow * .55f);
        tint.a = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.08f, .52f, progress));
        sprite.color = tint;

        float frame = Mathf.Min(Mathf.InverseLerp(0f, .24f, progress), Mathf.InverseLerp(1f, .72f, progress));
        if (cameraRig != null) cameraRig.SetBossAwakening(boss.position, height, frame);

        float radius = Mathf.Max(.9f, height * .6f);
        float charge = Mathf.InverseLerp(0f, .64f, progress);
        float burst = Mathf.InverseLerp(.58f, 1f, progress);
        DrawRing(seal, radius * Mathf.Lerp(1.3f, .55f, charge), .13f + rise * .18f,
            .06f + charge * .08f, Mathf.Sin(charge * Mathf.PI) * .9f, progress * 4f);
        DrawRing(ripple, radius * Mathf.Lerp(.5f, 2.35f, burst), .15f,
            Mathf.Lerp(.22f, .05f, burst), Mathf.Sin(burst * Mathf.PI) * .95f, -progress * 3f);
    }

    private LineRenderer CreateRing(string name)
    {
        var line = new GameObject(name).AddComponent<LineRenderer>();
        line.transform.SetParent(boss, false);
        line.sharedMaterial = sprite.sharedMaterial;
        line.shadowCastingMode = ShadowCastingMode.Off;
        line.receiveShadows = false;
        line.positionCount = 48;
        line.loop = true;
        line.enabled = false;
        return line;
    }

    private void DrawRing(LineRenderer line, float radius, float altitude, float width, float alpha, float phase)
    {
        line.enabled = alpha > .001f;
        if (!line.enabled) return;

        line.widthMultiplier = width;
        var color = energy;
        color.a = alpha;
        line.startColor = line.endColor = color;
        Vector3 origin = boss.position + Vector3.up * altitude;
        for (int i = 0; i < line.positionCount; i++)
        {
            float angle = i * (2f * Mathf.PI / line.positionCount);
            float rim = radius * (1f + .08f * Mathf.Cos(6f * angle + phase));
            line.SetPosition(i, origin + new Vector3(Mathf.Cos(angle) * rim, 0f, Mathf.Sin(angle) * rim));
        }
    }
}
