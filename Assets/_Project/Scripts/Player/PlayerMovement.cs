using UnityEngine;

[RequireComponent(typeof(CharacterController), typeof(PlayerAnimationDriver))]
public class PlayerMovement : MonoBehaviour
{
    [SerializeField] private float speed = 5f;
    [SerializeField] private float jumpHeight = 1.8f;
    [SerializeField] private float gravity = 25f;
    [SerializeField] private int maxJumps = 1;
    [SerializeField, Min(.1f)] private float stepDistance = 1.55f;
    private CharacterController controller;
    private PlayerAnimationDriver animationDriver;
    private PlayerStats stats;
    private Transform cameraTransform;
    private float verticalSpeed;
    private int jumpsUsed;
    private float distanceToStep;
    private float airSeconds;

    public bool IsGrounded => controller != null && controller.isGrounded;
    public bool IsDead => animationDriver != null && animationDriver.IsDead;
    public bool IsMoving { get; private set; }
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
        Vector3 previousPosition = transform.position;
        CollisionFlags flags = controller.Move((movement + Vector3.up * verticalSpeed) * Time.deltaTime);
        if (!IsDead && Time.deltaTime > 0f) PlayMovementSound(previousPosition, movement != Vector3.zero);
        if ((flags & CollisionFlags.Above) != 0 && verticalSpeed > 0f) verticalSpeed = 0f;
        if (IsGrounded && verticalSpeed <= 0f) { jumpsUsed = 0; verticalSpeed = -2f; }
        Vector3 displacement = transform.position - previousPosition;
        if (IsGrounded) displacement.y = 0f;
        IsMoving = !IsDead && Time.deltaTime > 0f &&
            (displacement.sqrMagnitude > 0.000001f || jumpsUsed > 0);
    }

    private void TryJump()
    {
        // El primer salto requiere suelo; los adicionales permiten doble salto.
        if (IsDead || jumpsUsed >= maxJumps || (!IsGrounded && jumpsUsed == 0)) return;
        verticalSpeed = Mathf.Sqrt(2f * Mathf.Max(0.001f, gravity) * Mathf.Max(0f, jumpHeight));
        jumpsUsed++;
        AudioManager.PlayUi(SoundCue.Jump, .52f);
        OnJump?.Invoke();
    }

    private void PlayMovementSound(Vector3 previousPosition, bool moving)
    {
        if (!IsGrounded)
        {
            airSeconds += Time.deltaTime;
            distanceToStep = 0f;
            return;
        }
        if (airSeconds >= .14f) AudioManager.PlayUi(SoundCue.Land, .63f);
        airSeconds = 0f;
        if (!moving) return;
        Vector3 traveled = transform.position - previousPosition;
        traveled.y = 0f;
        distanceToStep += traveled.magnitude;
        if (distanceToStep < stepDistance) return;
        distanceToStep %= stepDistance;
        AudioManager.PlayUi(SoundCue.Step, .48f);
    }
}
