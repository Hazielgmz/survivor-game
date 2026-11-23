using UnityEngine;
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
using UnityEngine.InputSystem;
#endif

public class CameraFollow : MonoBehaviour
{
    [Header("Seguimiento")]
    [SerializeField] private Transform target;
    [SerializeField] private Transform cameraTransform;
    [SerializeField] private float smoothTime = 0.12f;

    [Header("Órbita con el mouse")]
    [SerializeField] private float rotationSpeed = 3f;
    [SerializeField] private bool invertVertical = false;
    [SerializeField] private float yaw = 0f;
    [SerializeField] private float pitch = 40f;
    [SerializeField] private float minPitch = 25f;
    [SerializeField] private float maxPitch = 70f;

    [Header("Zoom con la rueda")]
    [Tooltip("Distancia deseada. La rueda modifica este valor.")]
    [SerializeField] private float distance = 12f;
    [SerializeField] private float minDistance = 5f;
    [SerializeField] private float maxDistance = 20f;
    [SerializeField] private float zoomSpeed = 2f;
    [SerializeField] private float zoomSmoothTime = 0.1f;
    [SerializeField] private bool invertZoom = false;

    private PlayerMovement playerMovement;
    private Vector3 followVelocity;
    private float currentDistance;   // distancia real, suavizada hacia 'distance'
    private float zoomVelocity;
    private Transform jackpotFocus;
    private Vector3 jackpotPosition;
    private Quaternion jackpotRotation;
    private float jackpotBlend;
    private Vector3 bossAwakeningPoint;
    private float bossAwakeningHeight, bossAwakeningBlend;

    private bool CanControlCamera => target != null && Application.isFocused &&
        !PauseManager.IsPaused && Time.timeScale > 0f;

    internal void SetBossAwakening(Vector3 point, float height, float blend)
    {
        bossAwakeningPoint = point;
        bossAwakeningHeight = height;
        bossAwakeningBlend = Mathf.SmoothStep(0f, 1f, blend);
    }

    internal void SetJackpotFocus(Transform machine) => jackpotFocus = machine;

    private void Start()
    {
        if (target == null)
        {
            var player = GameObject.FindGameObjectWithTag("Player");
            if (player != null) target = player.transform;
        }

        distance = Mathf.Clamp(distance, minDistance, maxDistance);
        currentDistance = distance;
        zoomVelocity = 0f;

        if (target == null) return;
        playerMovement = target.GetComponent<PlayerMovement>();

        // Empieza sobre el jugador, sin desplazamiento inicial.
        transform.position = target.position;
        followVelocity = Vector3.zero;
        ApplyCameraPose();
    }

    private void Update()
    {
        if (CanControlCamera) HandleInput();
    }

    private void LateUpdate()
    {
        SetCursorCaptured(CanControlCamera && playerMovement != null && playerMovement.IsMoving);
        if (target == null) return;

        transform.position = Vector3.SmoothDamp(
            transform.position, target.position, ref followVelocity, smoothTime);

        currentDistance = Mathf.SmoothDamp(
            currentDistance, distance, ref zoomVelocity, zoomSmoothTime);

        ApplyCameraPose();
        ApplyJackpotPose();
        ApplyBossAwakeningPose();
    }

    private void OnDisable() => SetCursorCaptured(false);

    private void OnApplicationFocus(bool hasFocus)
    {
        if (!hasFocus) SetCursorCaptured(false);
    }

    private static void SetCursorCaptured(bool captured)
    {
        CursorLockMode lockMode = captured ? CursorLockMode.Locked : CursorLockMode.None;
        if (Cursor.lockState != lockMode) Cursor.lockState = lockMode;
        if (Cursor.visible == captured) Cursor.visible = !captured;
    }

    private void ApplyJackpotPose()
    {
        if (cameraTransform == null) return;
        jackpotBlend = Mathf.MoveTowards(jackpotBlend, jackpotFocus != null ? 1f : 0f, Time.unscaledDeltaTime * 5f);
        if (jackpotBlend <= 0f) return;

        if (jackpotFocus != null)
        {
            jackpotPosition = jackpotFocus.position + jackpotFocus.forward * 5.3f
                + jackpotFocus.right * 1.3f + Vector3.up * 2.6f;
            var aim = jackpotFocus.position + Vector3.up * .12f;
            jackpotRotation = Quaternion.LookRotation(aim - jackpotPosition);
        }

        float blend = Mathf.SmoothStep(0f, 1f, jackpotBlend);
        cameraTransform.SetPositionAndRotation(
            Vector3.Lerp(cameraTransform.position, jackpotPosition, blend),
            Quaternion.Slerp(cameraTransform.rotation, jackpotRotation, blend));
    }

    private void ApplyBossAwakeningPose()
    {
        if (cameraTransform == null || bossAwakeningBlend <= 0f) return;

        Vector3 heading = Vector3.ProjectOnPlane(cameraTransform.forward, Vector3.up).normalized;
        heading = Quaternion.AngleAxis(24f, Vector3.up) * heading;
        Vector3 aim = bossAwakeningPoint + Vector3.up * (bossAwakeningHeight * .55f);
        Vector3 eye = aim - heading * Mathf.Max(5.5f, bossAwakeningHeight * 2.2f)
            + Vector3.up * Mathf.Max(2.2f, bossAwakeningHeight);
        if (BossGround.TrySample(eye, out Vector3 ground))
            eye.y = Mathf.Max(eye.y, ground.y + 1.5f);
        cameraTransform.SetPositionAndRotation(
            Vector3.Lerp(cameraTransform.position, eye, bossAwakeningBlend),
            Quaternion.Slerp(cameraTransform.rotation, Quaternion.LookRotation(aim - eye), bossAwakeningBlend));
    }

    private void OnValidate()
    {
        minDistance = Mathf.Max(0.5f, minDistance);
        maxDistance = Mathf.Max(minDistance, maxDistance);
        distance = Mathf.Clamp(distance, minDistance, maxDistance);
        maxPitch = Mathf.Max(minPitch, maxPitch);
        pitch = Mathf.Clamp(pitch, minPitch, maxPitch);

        if (!Application.isPlaying) currentDistance = distance;
        if (target == null) return;

        // Vista previa inmediata; en Play conserva el seguimiento suave.
        if (!Application.isPlaying)
        {
            transform.position = target.position;
            followVelocity = Vector3.zero;
        }
        ApplyCameraPose();
    }

    private void HandleInput()
    {
        ReadMouse(out Vector2 look, out float scroll);

        // Órbita: mouse a la derecha gira la vista a la derecha; arriba mira hacia arriba.
        yaw += look.x * rotationSpeed * GameSettings.CameraSensitivity;
        float vertical = invertVertical ? look.y : -look.y;
        pitch = Mathf.Clamp(pitch + vertical * rotationSpeed * GameSettings.CameraSensitivity, minPitch, maxPitch);

        // Zoom: rueda hacia adelante acerca, hacia atrás aleja.
        if (Mathf.Abs(scroll) > 0.001f)
        {
            float dir = invertZoom ? 1f : -1f;
            distance = Mathf.Clamp(distance + dir * scroll * zoomSpeed * GameSettings.ZoomSpeed, minDistance, maxDistance);
        }
    }

    private void ApplyCameraPose()
    {
        transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        if (cameraTransform == null && transform.childCount > 0)
            cameraTransform = transform.GetChild(0);
        if (cameraTransform == null) return;

        float angle = pitch * Mathf.Deg2Rad;
        cameraTransform.localPosition = new Vector3(
            0f, currentDistance * Mathf.Sin(angle), -currentDistance * Mathf.Cos(angle));
        cameraTransform.localRotation = Quaternion.Euler(pitch, 0f, 0f);
    }

    // Lee el mouse con el sistema de input que tenga activo el proyecto.
    private static void ReadMouse(out Vector2 look, out float scroll)
    {
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
        var mouse = Mouse.current;
        if (mouse == null)
        {
            look = Vector2.zero;
            scroll = 0f;
            return;
        }
        look = mouse.delta.ReadValue() * 0.1f;   // misma escala que el Input clásico
        scroll = Mathf.Clamp(mouse.scroll.ReadValue().y, -1f, 1f);
#else
        look = new Vector2(Input.GetAxis("Mouse X"), Input.GetAxis("Mouse Y"));
        scroll = Input.mouseScrollDelta.y;
#endif
    }
}
