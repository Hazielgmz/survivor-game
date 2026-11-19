using UnityEngine;

public sealed class FinalBossAttackVisuals : MonoBehaviour
{
    [SerializeField] private LineRenderer accent, flash;
    [SerializeField] private ParticleSystem sparks;
    private readonly System.Random random = new System.Random(9127);
    private static readonly Color Gold = new Color(1, .54f, .11f);
    private static readonly Color Flame = new Color(1, .18f, .08f);
    private static readonly Color Bright = new Color(1, .88f, .47f);

    public void ClearLines()
    {
        accent.enabled = false;
        flash.enabled = false;
    }

    public void ResetEffects()
    {
        ClearLines();
        sparks.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
    }

    public void Telegraph(Vector3 center, float radius, float progress, Color tint, bool target)
    {
        float size = target ? Mathf.Lerp(radius * .92f, radius * .24f, progress)
            : radius * Mathf.Lerp(.79f, .99f, progress);
        Ring(accent, center, size, .105f, .07f, Fade(tint, .45f + .5f * progress), target ? .12f : .04f);
        if (target)
            Ring(flash, center, radius * .21f, .12f, .07f, Fade(Bright, .65f), .12f);
    }

    public void Punch(Vector3 origin, Vector3 direction, float radius, float fraction)
    {
        float reach = radius * Mathf.Lerp(.67f, 1, fraction);
        Crescent(accent, origin, direction, reach, .46f, 1 - fraction, Flame);
        Crescent(flash, origin, direction, reach * .85f, .28f, 1 - fraction, Bright);
    }

    public void PunchBurst(Vector3 origin, Vector3 direction, float radius)
        => Burst(origin + direction * (radius * .75f) + Vector3.up * .25f, direction, 28, 5.2f);

    public void Wave(Vector3 origin, float radius, float progress, float intensity = 1)
    {
        Ring(accent, origin, radius, .31f, .15f, Fade(Gold, intensity * (1 - progress * .3f)), radius * .027f);
        Ring(flash, origin, Mathf.Max(.1f, radius - .36f), .11f, .21f, Fade(Bright, intensity), radius * .035f);
    }

    public void WaveBurst(Vector3 origin) => Burst(origin + Vector3.up * .18f, Vector3.zero, 42, 7);

    public void EmberFlight(Vector3 head, Vector3 previous)
    {
        Vector3 heading = (head - previous).normalized;
        if (heading == Vector3.zero) heading = Vector3.up;
        Configure(accent, 2, .66f, Fade(Flame, .9f), false);
        accent.SetPosition(0, head - heading * .33f);
        accent.SetPosition(1, head + heading * .2f);
        Configure(flash, 2, .27f, Bright, false);
        flash.SetPosition(0, head - heading * .16f);
        flash.SetPosition(1, head + heading * .18f);
    }

    public void EmberBurst(Vector3 point) => Burst(point + Vector3.up * .2f, Vector3.zero, 65, 8.5f);

    public void EmberImpact(Vector3 point, float radius, float progress)
    {
        float fade = 1 - progress;
        Ring(accent, point, Mathf.Lerp(.22f, radius, progress), .36f, .15f, Fade(Flame, fade), .12f);
        Ring(flash, point, Mathf.Lerp(.09f, radius * .65f, progress), .22f, .36f, Fade(Bright, fade), .1f);
    }

    private void Burst(Vector3 position, Vector3 forward, int count, float speed)
    {
        if (!sparks.isPlaying) sparks.Play(false);
        for (int i = 0; i < count; i++)
        {
            float angle = (float)random.NextDouble() * Mathf.PI * 2;
            Vector3 spread = new Vector3(Mathf.Cos(angle), .15f + (float)random.NextDouble() * .7f, Mathf.Sin(angle));
            var particle = new ParticleSystem.EmitParams
            {
                position = position + spread * .15f,
                velocity = (spread + forward * .74f) * Mathf.Lerp(speed * .3f, speed, (float)random.NextDouble()),
                startLifetime = Mathf.Lerp(.22f, .64f, (float)random.NextDouble()),
                startSize = Mathf.Lerp(.07f, .22f, (float)random.NextDouble()),
                startColor = i % 5 == 0 ? Bright : i % 3 == 0 ? Flame : Gold
            };
            sparks.Emit(particle, 1);
        }
    }

    private static void Crescent(LineRenderer line, Vector3 center, Vector3 direction, float radius,
        float width, float intensity, Color color)
    {
        const int points = 28;
        Configure(line, points, width, Fade(color, intensity), false);
        for (int i = 0; i < points; i++)
        {
            float t = i / (float)(points - 1);
            Vector3 edge = Quaternion.AngleAxis(Mathf.Lerp(-68, 68, t), Vector3.up) * direction;
            line.SetPosition(i, center + edge * (radius * (.88f + Mathf.Sin(t * Mathf.PI) * .12f))
                + Vector3.up * (1.05f + .67f * t));
        }
    }

    private static void Ring(LineRenderer line, Vector3 center, float radius, float width, float height,
        Color color, float irregularity)
    {
        const int points = 48;
        Configure(line, points, width, color, true);
        for (int i = 0; i < points; i++)
        {
            float angle = i * (Mathf.PI * 2 / points);
            float rim = radius + irregularity * Mathf.Sin(11 * angle);
            line.SetPosition(i, center + new Vector3(Mathf.Cos(angle) * rim, height, Mathf.Sin(angle) * rim));
        }
    }

    private static void Configure(LineRenderer line, int points, float width, Color color, bool loop)
    {
        line.positionCount = points;
        line.loop = loop;
        line.widthMultiplier = width;
        line.startColor = line.endColor = color;
        line.enabled = true;
    }

    private static Color Fade(Color color, float alpha) => new Color(color.r, color.g, color.b, alpha);
}
