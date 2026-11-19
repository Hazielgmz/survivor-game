using System.Collections.Generic;
using UnityEngine;

public sealed class ForestEnemyVisual : MonoBehaviour
{
    public enum Kind { Slime, Goblin, Mushroom, Oak, Wolf, Skeleton, Lantern, Gravedigger }

    [SerializeField] private Kind kind;
    [SerializeField] private Texture2D[] sheets;
    [SerializeField] private SpriteRenderer rendererTarget;
    [SerializeField, Min(0.1f)] private float attackDuration = 0.8f;
    [SerializeField, Min(0.1f)] private float rangedDistance = 4f;
    [SerializeField, Min(0.1f)] private float projectileSpeed = 6f;
    [SerializeField, Min(0.1f)] private float jumpSpeed = 4.5f;
    [SerializeField, Min(0.1f)] private float jumpForwardSpeed = 5f;
    [SerializeField, Min(0.1f)] private float rootsRadius = 1.6f;
    [SerializeField] private ForestSpore sporePrefab;

    private static readonly Dictionary<Texture2D, Sprite[]> Frames = new();
    private Vector3 facing = Vector3.right;
    private float elapsed;
    private int row;
    private float actionDuration;
    private bool dying;

    public Kind EnemyKind => kind;
    public bool UsesLeap => kind == Kind.Slime || kind == Kind.Wolf;
    public bool UsesProjectiles => kind == Kind.Mushroom || kind == Kind.Lantern;
    [SerializeField, Range(1f, 45f)] private float emberSpread = 18f;
    public float AttackDuration => attackDuration;
    public float RangedDistance => rangedDistance;
    public float JumpSpeed => jumpSpeed;
    public float JumpForwardSpeed => jumpForwardSpeed;
    public float RootsRadius => rootsRadius;

    public void ResetPose()
    {
        dying = false;
        row = 0;
        actionDuration = attackDuration;
        elapsed = 0;
        facing = Vector3.right;
        rendererTarget.flipX = false;
        rendererTarget.color = Color.white;
    }

    public void Face(Vector3 direction)
    {
        if (direction.sqrMagnitude > 0.001f) facing = direction;
    }

    public void Play(int action, float duration = 0f)
    {
        if (row == action && duration <= 0f) return;
        row = action;
        actionDuration = duration > 0f ? duration : attackDuration;
        elapsed = 0;
    }

    public void Die()
    {
        dying = true;
        elapsed = 0;
    }

    public void Fire(Vector3 origin, Vector3 target, float damage, IDamageable attacker)
    {
        if (sporePrefab == null || PoolManager.Instance == null) return;
        Vector3 direction = (target - origin).normalized;
        if (direction.sqrMagnitude < 0.01f) return;
        LaunchProjectile(origin, direction, damage, attacker);
        if (kind == Kind.Lantern)
        {
            LaunchProjectile(origin, Quaternion.AngleAxis(-emberSpread, Vector3.up) * direction, damage, attacker);
            LaunchProjectile(origin, Quaternion.AngleAxis(emberSpread, Vector3.up) * direction, damage, attacker);
        }
    }

    private void LaunchProjectile(Vector3 origin, Vector3 direction, float damage, IDamageable attacker)
    {
        var instance = PoolManager.Instance.Get(sporePrefab.gameObject, origin, Quaternion.identity);
        instance.GetComponent<ForestSpore>().Launch(direction * projectileSpeed, damage, attacker, gameObject);
    }

    private void LateUpdate()
    {
        var camera = Camera.main;
        Vector3 right = camera != null ? Vector3.ProjectOnPlane(camera.transform.right, Vector3.up).normalized : Vector3.right;
        Vector3 north = Vector3.Cross(right, Vector3.up);
        float angle = Mathf.Atan2(Vector3.Dot(facing, right), Vector3.Dot(facing, north));
        int direction = (Mathf.RoundToInt(angle * Mathf.Rad2Deg / 45f) + 8) % 8;
        Texture2D sheet = sheets[direction];
        if (!Frames.TryGetValue(sheet, out Sprite[] frames))
        {
            frames = new Sprite[6 * sheet.height / 64];
            for (int i = 0; i < frames.Length; i++)
                frames[i] = Sprite.Create(sheet, new Rect(i % 6 * 64, sheet.height - (i / 6 + 1) * 64, 64, 64),
                    new Vector2(0.5f, 5f / 64f), 32, 0, SpriteMeshType.FullRect);
            Frames.Add(sheet, frames);
        }

        if (!PauseManager.IsPaused) elapsed += Time.deltaTime;
        int frame = row >= 2 ? Mathf.Min(5, (int)(elapsed * 6 / actionDuration)) :
            (int)(elapsed * (row == 0 ? 6 : 10)) % 6;
        rendererTarget.sprite = frames[row * 6 + frame];
        if (dying) rendererTarget.color = new Color(1, 1, 1, Mathf.Clamp01(1 - elapsed / 0.35f));
    }
}
