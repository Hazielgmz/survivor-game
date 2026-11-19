using UnityEngine;

[DisallowMultipleComponent]
public sealed class FinalBossAttacks : MonoBehaviour
{
    [SerializeField] private string displayName = "GUARDIÁN CARMESÍ";
    [SerializeField] private LineRenderer warning, effect;
    [SerializeField] private FinalBossAttackVisuals visuals;
    [SerializeField, Min(.1f)] private float closeRange = 2.8f, shockRange = 7.5f, distantRange = 28f;
    [SerializeField, Min(0f)] private float punchDamage = 22, shockDamage = 18, emberDamage = 24;
    [SerializeField, Min(.1f)] private float punchWarning = .55f, shockWarning = .8f, emberWarning = .75f;
    [SerializeField, Min(.1f)] private float recovery = .8f, waveDuration = .55f, flightDuration = .85f;
    [SerializeField, Min(.1f)] private float emberRadius = 2.15f, flightHeight = 3.6f;
    private static readonly Color PunchTint = new Color(1, .24f, .13f);
    private static readonly Color ShockTint = new Color(1, .67f, .13f);
    private static readonly Color EmberTint = new Color(1, .35f, .4f);
    private enum Attack { None, Punch, Shock, Ember }
    private enum Phase { Windup, Active, Recovery }
    private Attack attack;
    private Phase phase;
    private float elapsed, delay, previousRadius;
    private bool hit;
    private Vector3 origin, direction, target;
    private const int RingSegments = 40;
    private const float PunchHalfAngle = 68f;

    public string DisplayName => displayName;
    public bool Busy => attack != Attack.None;
    public float PreferredDistanceSquared => closeRange * closeRange * .58f;

    public void ResetAttacks()
    {
        attack = Attack.None;
        delay = .7f;
        if (warning != null) warning.enabled = false;
        if (effect != null) effect.enabled = false;
        visuals?.ResetEffects();
    }

    public string ChooseAttack(Vector3 player, Vector3 offset)
    {
        if (delay > 0 || offset.sqrMagnitude > distantRange * distantRange) return null;
        float distance = offset.magnitude;
        attack = distance <= closeRange ? Attack.Punch : distance <= shockRange ? Attack.Shock : Attack.Ember;
        phase = Phase.Windup;
        elapsed = previousRadius = 0;
        hit = false;
        origin = GroundAt(transform.position);
        direction = offset.sqrMagnitude > .001f ? offset.normalized : transform.forward;
        target = GroundAt(player);
        AudioManager.PlayAt(SoundCue.BossWindup, attack == Attack.Ember ? target : origin);
        if (attack == Attack.Punch)
        {
            DrawSector(warning, PunchTint, .075f);
            return "PunchWindup";
        }
        if (attack == Attack.Shock)
        {
            DrawRing(warning, origin, shockRange, ShockTint, .08f);
            return "ShockWindup";
        }
        DrawRing(warning, target, emberRadius, EmberTint, .11f);
        return "EmberWindup";
    }

    public string Step(float dt, Collider player, Health health, MinotaurBoss owner)
    {
        delay -= dt;
        if (!Busy || player == null) return null;
        elapsed += dt;
        if (phase == Phase.Windup)
        {
            float windup = attack == Attack.Punch ? punchWarning : attack == Attack.Shock ? shockWarning : emberWarning;
            warning.widthMultiplier = .065f + .045f * Mathf.PingPong(elapsed * 6, 1);
            float charge = Mathf.Clamp01(elapsed / windup);
            if (attack == Attack.Punch)
                visuals?.Punch(origin, direction, closeRange * .45f, charge * .65f);
            else if (attack == Attack.Shock)
                visuals?.Telegraph(origin, shockRange, charge, ShockTint, false);
            else
                visuals?.Telegraph(target, emberRadius, charge, EmberTint, true);
            if (elapsed < windup) return null;
            phase = Phase.Active;
            elapsed = 0;
            if (attack != Attack.Ember) warning.enabled = false;
            if (attack == Attack.Shock)
            {
                visuals?.WaveBurst(origin);
                AudioManager.PlayAt(SoundCue.BossShock, origin);
                return "Shock";
            }
            if (attack == Attack.Ember)
            {
                AudioManager.PlayAt(SoundCue.BossLaunch, origin);
                return "Ember";
            }
            DrawSector(effect, PunchTint, .22f);
            visuals?.PunchBurst(origin, direction, closeRange);
            AudioManager.PlayAt(SoundCue.BossMelee, origin);
            Vector3 offset = FlatOffset(player, origin);
            if (NearGround(player, origin.y, 1.8f) && offset.magnitude <= closeRange + FlatRadius(player)
                && Vector3.Angle(direction, offset) <= PunchHalfAngle)
                health.TakeDamageFrom(punchDamage, owner);
            if (!owner.IsDead) BeginRecovery();
            return "Punch";
        }
        if (phase == Phase.Recovery)
        {
            if (elapsed > .22f) effect.enabled = false;
            if (elapsed < .34f)
            {
                float fade = elapsed / .34f;
                if (attack == Attack.Punch) visuals?.Punch(origin, direction, closeRange, fade);
                if (attack == Attack.Shock) visuals?.Wave(origin, shockRange, 1, 1 - fade);
                if (attack == Attack.Ember) visuals?.EmberImpact(target, emberRadius, fade);
            }
            else visuals?.ClearLines();
            if (elapsed >= recovery) attack = Attack.None;
            return null;
        }
        if (attack == Attack.Shock) StepWave(player, health, owner);
        else StepEmber(player, health, owner);
        return null;
    }

    private void StepWave(Collider player, Health health, MinotaurBoss owner)
    {
        float radius = Mathf.Lerp(.15f, shockRange, Mathf.Clamp01(elapsed / waveDuration));
        DrawRing(effect, origin, radius, ShockTint, .24f);
        visuals?.Wave(origin, radius, Mathf.Clamp01(elapsed / waveDuration));
        float distance = FlatOffset(player, origin).magnitude;
        float thickness = .26f + FlatRadius(player);
        if (!hit && NearGround(player, origin.y, .68f) &&
            distance >= previousRadius - thickness && distance <= radius + thickness)
        {
            hit = true;
            health.TakeDamageFrom(shockDamage, owner);
        }
        previousRadius = radius;
        if (!owner.IsDead && elapsed >= waveDuration) BeginRecovery();
    }

    private void StepEmber(Collider player, Health health, MinotaurBoss owner)
    {
        float progress = Mathf.Clamp01(elapsed / flightDuration);
        Configure(effect, EmberTint, .38f, 5, false);
        for (int i = 0; i < 5; i++)
        {
            float t = Mathf.Clamp01(progress - (4 - i) * .029f);
            Vector3 point = Vector3.Lerp(origin + Vector3.up * 2.1f, target + Vector3.up * .2f, t)
                + Vector3.up * (4 * flightHeight * t * (1 - t));
            effect.SetPosition(i, point);
        }
        visuals?.EmberFlight(effect.GetPosition(4), effect.GetPosition(3));
        if (progress < 1) return;
        warning.enabled = false;
        DrawRing(effect, target, emberRadius, EmberTint, .28f);
        visuals?.EmberBurst(target);
        AudioManager.PlayAt(SoundCue.BossExplosion, target);
        Vector3 center = target + Vector3.up * .38f;
        if ((player.ClosestPoint(center) - center).sqrMagnitude <= emberRadius * emberRadius)
            health.TakeDamageFrom(emberDamage, owner);
        if (!owner.IsDead) BeginRecovery();
    }

    private void BeginRecovery()
    {
        phase = Phase.Recovery;
        elapsed = 0;
    }

    private void DrawSector(LineRenderer line, Color color, float width)
    {
        const int arcPoints = 25;
        Configure(line, color, width, arcPoints + 1, true);
        line.SetPosition(0, origin + Vector3.up * .07f);
        for (int i = 0; i < arcPoints; i++)
        {
            float angle = Mathf.Lerp(-PunchHalfAngle, PunchHalfAngle, i / (float)(arcPoints - 1));
            line.SetPosition(i + 1, origin + Quaternion.AngleAxis(angle, Vector3.up) * direction * closeRange + Vector3.up * .07f);
        }
    }

    private static void DrawRing(LineRenderer line, Vector3 center, float radius, Color color, float width)
    {
        Configure(line, color, width, RingSegments, true);
        for (int i = 0; i < RingSegments; i++)
        {
            float angle = i * (Mathf.PI * 2 / RingSegments);
            line.SetPosition(i, center + new Vector3(Mathf.Cos(angle) * radius, .08f, Mathf.Sin(angle) * radius));
        }
    }

    private static void Configure(LineRenderer line, Color color, float width, int points, bool loop)
    {
        line.loop = loop;
        line.positionCount = points;
        line.startColor = line.endColor = color;
        line.widthMultiplier = width;
        line.enabled = true;
    }

    private static Vector3 GroundAt(Vector3 point) => BossGround.TrySample(point, out var ground) ? ground : point;
    private static bool NearGround(Collider body, float groundY, float height) => body.bounds.min.y <= groundY + height;
    private static float FlatRadius(Collider body) => Mathf.Min(body.bounds.extents.x, body.bounds.extents.z);
    private static Vector3 FlatOffset(Collider body, Vector3 center)
    {
        Vector3 offset = body.bounds.center - center;
        offset.y = 0;
        return offset;
    }
}
