using UnityEngine;

[RequireComponent(typeof(CharacterController), typeof(PlayerAnimationDriver))]
public class PlayerMovement : MonoBehaviour
{
    [SerializeField] private float speed = 5f;
    [SerializeField] private float jumpHeight = 1.8f;
    [SerializeField] private float gravity = 25f;
    [SerializeField] private int maxJumps = 1;
    private CharacterController controller;
    private PlayerAnimationDriver animationDriver;
    private PlayerStats stats;
    private Transform cameraTransform;
    private float verticalSpeed;
    private int jumpsUsed;

    public bool IsGrounded => controller != null && controller.isGrounded;
    public bool IsDead => animationDriver != null && animationDriver.IsDead;
    public float AirTime => 2f * Mathf.Sqrt(2f * Mathf.Max(0f, jumpHeight) / Mathf.Max(0.001f, gravity));
    public event System.Action OnJump;

    private void Awake()
    {
        controller = GetComponent<CharacterController>();
        animationDriver = GetComponent<PlayerAnimationDriver>();
        stats = GetComponent<PlayerStats>();
    }

    private void Update()
    {
        if (cameraTransform == null && Camera.main != null) cameraTransform = Camera.main.transform;
        if (IsGrounded && verticalSpeed <= 0f)
        {
            jumpsUsed = 0;
            verticalSpeed = -2f;
        }
        Vector3 movement = Vector3.zero;
        if (!IsDead && !PauseManager.IsPaused)
        {
            // Input clásico, habilitado por la configuración Ambos.
            Vector2 input = Vector2.ClampMagnitude(new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical")), 1f);
            if (cameraTransform != null)
            {
                Vector3 forward = Vector3.ProjectOnPlane(cameraTransform.forward, Vector3.up).normalized;
                Vector3 right = Vector3.ProjectOnPlane(cameraTransform.right, Vector3.up).normalized;
                movement = Vector3.ClampMagnitude(forward * input.y + right * input.x, 1f) * (stats != null ? stats.Get(StatType.MoveSpeed) : speed);
            }
            if (Input.GetKeyDown(KeyCode.Space)) TryJump();
        }
        verticalSpeed -= Mathf.Max(0.001f, gravity) * Time.deltaTime;
        CollisionFlags flags = controller.Move((movement + Vector3.up * verticalSpeed) * Time.deltaTime);
        if ((flags & CollisionFlags.Above) != 0 && verticalSpeed > 0f) verticalSpeed = 0f;
        if (IsGrounded && verticalSpeed <= 0f) { jumpsUsed = 0; verticalSpeed = -2f; }
    }

    private void TryJump()
    {
        // El primer salto requiere suelo; los adicionales permiten doble salto.
        if (IsDead || jumpsUsed >= maxJumps || (!IsGrounded && jumpsUsed == 0)) return;
        verticalSpeed = Mathf.Sqrt(2f * Mathf.Max(0.001f, gravity) * Mathf.Max(0f, jumpHeight));
        jumpsUsed++;
        OnJump?.Invoke();
    }
}
