using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class PlayerAnimationDriver : MonoBehaviour
{
    private static readonly string[] Directions = { "Up", "RightUp", "RightDown", "Down", "LeftDown", "LeftUp" };
    private static readonly float[] Centers = { 90f, 30f, -30f, -90f, -150f, 150f };
    private static readonly int[,] StateHashes = BuildHashes();
    private CharacterController controller;
    private Animator animator;
    private Animator shadowAnimator;
    private PlayerMovement movement;
    private bool jumping;
    private readonly float[] jumpLengths = new float[6];
    private static readonly int ShadowDefault = Animator.StringToHash("Base Layer.Shadow_Default");
    private static readonly int ShadowJump = Animator.StringToHash("Base Layer.Shadow_Jump");
    private static readonly int[] ShadowDeath = System.Array.ConvertAll(Directions, d => Animator.StringToHash("Base Layer.ShadowDeath_" + d));
    private Transform cameraTransform;
    private Vector3 lastWorldDirection;
    private Vector3? attackDirection;

    public void SetAttackDirection(Vector3? value) => attackDirection = value;
    private bool directionInitialized;
    private int direction = 3;
    private int action = -1;
    public bool IsDead { get; private set; }

    private static int[,] BuildHashes()
    {
        var hashes = new int[4, 6];
        string[] actions = { "Idle", "Walk", "Death", "Jump" };
        for (int a = 0; a < 4; a++)
            for (int d = 0; d < 6; d++)
                hashes[a, d] = Animator.StringToHash("Base Layer." + actions[a] + "_" + Directions[d]);
        return hashes;
    }

    private void Awake()
    {
        controller = GetComponent<CharacterController>();
        animator = transform.Find("Visual")?.GetComponent<Animator>();
        var character = GetComponent<PlayerStats>()?.CharacterData;
        if (animator != null && character != null && character.animationController != null)
            animator.runtimeAnimatorController = character.animationController;
        shadowAnimator = transform.Find("Shadow")?.GetComponent<Animator>();
        movement = GetComponent<PlayerMovement>();
        if (animator != null && animator.runtimeAnimatorController != null)
            foreach (var clip in animator.runtimeAnimatorController.animationClips)
                for (int i = 0; i < 6; i++)
                    if (clip.name == "Jump_" + Directions[i]) jumpLengths[i] = clip.length;
        CacheCamera();
    }

    private void OnEnable()
    {
        if (movement == null) movement = GetComponent<PlayerMovement>();
        if (movement != null) movement.OnJump += HandleJump;
    }

    private void OnDisable()
    {
        if (movement != null) movement.OnJump -= HandleJump;
    }

    private void HandleJump()
    {
        if (IsDead || animator == null) return;
        jumping = true;
        action = 3;
        PlayState(0f);
    }

    private void PlayState(float phase)
    {
        animator.speed = action == 3 ? jumpLengths[direction] / Mathf.Max(0.001f, movement.AirTime) : 1f;
        animator.Play(StateHashes[action, direction], 0, phase);
        animator.Update(0f);
        SyncShadow();
    }

    private void SyncShadow()
    {
        if (shadowAnimator == null || animator == null || action < 0) return;
        int hash = action == 2 ? ShadowDeath[direction] : action == 3 ? ShadowJump : ShadowDefault;
        shadowAnimator.speed = animator.speed;
        // La fase común sincroniza incluso hojas con distinto número de frames.
        shadowAnimator.Play(hash, 0, animator.GetCurrentAnimatorStateInfo(0).normalizedTime);
        shadowAnimator.Update(0f);
    }

    private void CacheCamera()
    {
        if (cameraTransform == null && Camera.main != null) cameraTransform = Camera.main.transform;
        if (!directionInitialized && cameraTransform != null)
        {
            lastWorldDirection = -Vector3.ProjectOnPlane(cameraTransform.forward, Vector3.up).normalized;
            directionInitialized = true;
        }
    }

    private void LateUpdate()
    {
        if (animator == null) return;
        if (IsDead) { SyncShadow(); return; }
        if (jumping && movement.IsGrounded) jumping = false;
        if (!jumping && !movement.IsGrounded) { SyncShadow(); return; }
        CacheCamera();
        if (cameraTransform == null) return;
        Vector3 velocity = Vector3.ProjectOnPlane(controller.velocity, Vector3.up);
        bool walking = velocity.magnitude > 0.1f;
        if (walking) lastWorldDirection = velocity.normalized;
        Vector3 right = Vector3.ProjectOnPlane(cameraTransform.right, Vector3.up).normalized;
        Vector3 forward = Vector3.ProjectOnPlane(cameraTransform.forward, Vector3.up).normalized;
        Vector3 facing = attackDirection ?? lastWorldDirection;
        float angle = Mathf.Atan2(Vector3.Dot(facing, forward), Vector3.Dot(facing, right)) * Mathf.Rad2Deg;
        int nextDirection = direction;
        // El margen de 40 grados evita cambios nerviosos entre sectores.
        if (Mathf.Abs(Mathf.DeltaAngle(angle, Centers[direction])) >= 40f)
        {
            float closest = float.MaxValue;
            for (int i = 0; i < Centers.Length; i++)
            {
                float distance = Mathf.Abs(Mathf.DeltaAngle(angle, Centers[i]));
                if (distance < closest) { closest = distance; nextDirection = i; }
            }
        }
        int nextAction = jumping ? 3 : walking ? 1 : 0;
        if (nextAction == action && nextDirection == direction) { SyncShadow(); return; }
        float phase = nextAction == action ? (action == 3 ? Mathf.Clamp01(animator.GetCurrentAnimatorStateInfo(0).normalizedTime) : Mathf.Repeat(animator.GetCurrentAnimatorStateInfo(0).normalizedTime, 1f)) : 0f;
        action = nextAction;
        direction = nextDirection;
        PlayState(phase);
    }

    [ContextMenu("Probar muerte")]
    public void Die()
    {
        if (!Application.isPlaying || IsDead) return;
        IsDead = true;
        action = 2;
        jumping = false;
        if (animator != null) PlayState(0f);
    }
}
