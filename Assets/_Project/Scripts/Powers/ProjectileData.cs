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
    public float explosionRadius, explosionDamageMultiplier = 0.5f;
}
