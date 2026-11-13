using UnityEngine;
[CreateAssetMenu(menuName = "Data/Projectile")]
public class ProjectileData : ScriptableObject
{
    public enum MovementMode { Straight, Homing }
    public Sprite[] frames;
    public float framesPerSecond = 12, visualScale = 1;
    public bool rotateToDirection = true;
    public float artFacingDegrees;
    public MovementMode movement;
    public float speed = 12, lifetime = 3, hitRadius = 0.4f, homingTurnRate = 180;
    public bool piercing;
    [Min(0f)] public float groundClearance;
    public bool fixedProjectileCount;
    public bool targetedStrike;
    [Min(0)] public float streamLength;
    public Sprite strikeMarker;
    [Min(0)] public float impactFramesPerSecond;
    public Sprite[] impactFrames;
    [Min(0.1f)] public float strikeWarning = 0.65f;
    [Min(0.1f)] public float strikeFall = 0.28f;
    [Min(0.1f)] public float strikeHeight = 6f;
    [Min(0)] public float slowDuration;
    public float explosionRadius, explosionDamageMultiplier = 0.5f;
}
