using UnityEngine;

[CreateAssetMenu(menuName = "Cooperative Game/Enemies/Enemy Data", fileName = "EnemyData")]
public sealed class EnemyData : ScriptableObject
{
    [Header("Stats")]
    [Min(1f)] public float maxHealth = 40f;
    [Min(0f)] public float moveSpeed = 3.36f;
    [Min(0f)] public float contactDamage = 8f;
    [Min(0.1f)] public float attackCooldown = 1.25f;
    [Min(0.1f)] public float attackRange = 1.35f;
    [Min(0f)] public float experienceReward = 3f;
    [Min(0)] public int moneyReward = 1;
    [Range(1.25f, 1.35f)] public float scaleMultiplier = 1.3f;
    [Min(0f)] public float spawnUnlockProgress;
    [Min(0f)] public float spawnWeight = 1f;
}
