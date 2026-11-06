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
    [Tooltip("Si está activo, solo rota mientras mantienes el clic derecho.")]
    [SerializeField] private bool holdRightMouseToRotate = true;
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

    private Vector3 followVelocity;
    private float currentDistance;   // distancia real, suavizada hacia 'distance'
    private float zoomVelocity;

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

        // Empieza sobre el jugador, sin desplazamiento inicial.
        transform.position = target.position;
        followVelocity = Vector3.zero;
        ApplyCameraPose();
    }

    private void Update()
    {
        if (target == null) return;
        if (!PauseManager.IsPaused) HandleInput();
    }

    private void LateUpdate()
    {
        if (target == null) return;

        transform.position = Vector3.SmoothDamp(
            transform.position, target.position, ref followVelocity, smoothTime);

        currentDistance = Mathf.SmoothDamp(
            currentDistance, distance, ref zoomVelocity, zoomSmoothTime);

        ApplyCameraPose();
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
        ReadMouse(out Vector2 look, out float scroll, out bool rightHeld);

        // Órbita: mouse a la derecha gira la vista a la derecha; arriba mira hacia arriba.
        if (!holdRightMouseToRotate || rightHeld)
        {
            yaw += look.x * rotationSpeed * GameSettings.CameraSensitivity;
            float vertical = invertVertical ? look.y : -look.y;
            pitch = Mathf.Clamp(pitch + vertical * rotationSpeed * GameSettings.CameraSensitivity, minPitch, maxPitch);
        }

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
    private static void ReadMouse(out Vector2 look, out float scroll, out bool rightHeld)
    {
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
        var mouse = Mouse.current;
        if (mouse == null)
        {
            look = Vector2.zero;
            scroll = 0f;
            rightHeld = false;
            return;
        }
        look = mouse.delta.ReadValue() * 0.1f;   // misma escala que el Input clásico
        scroll = Mathf.Clamp(mouse.scroll.ReadValue().y, -1f, 1f);
        rightHeld = mouse.rightButton.isPressed;
#else
        look = new Vector2(Input.GetAxis("Mouse X"), Input.GetAxis("Mouse Y"));
        scroll = Input.mouseScrollDelta.y;
        rightHeld = Input.GetMouseButton(1);
#endif
    }
}