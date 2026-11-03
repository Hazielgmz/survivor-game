using UnityEngine;

public class ShadowFollow : MonoBehaviour
{
    [SerializeField] private Vector3 shadowOffset = Vector3.zero;
    [SerializeField] private float shadowScale = 1f;
    private PlayerMovement movement;
    private CharacterController controller;
    private Transform player;
    private Transform cameraTransform;
    private float groundHeight;

    private void Awake()
    {
        movement = GetComponentInParent<PlayerMovement>();
        if (movement == null) return;
        player = movement.transform;
        controller = movement.GetComponent<CharacterController>();
        groundHeight = FeetHeight();
    }

    private float FeetHeight() => player.position.y + controller.center.y - controller.height / 2f;

    private void LateUpdate()
    {
        if (player == null || controller == null) return;
        // Durante el salto conserva la última altura del suelo.
        if (movement.IsGrounded) groundHeight = FeetHeight();
        if (cameraTransform == null && Camera.main != null) cameraTransform = Camera.main.transform;
        float yaw = cameraTransform != null ? cameraTransform.eulerAngles.y : 0f;
        transform.position = new Vector3(player.position.x, groundHeight + 0.02f, player.position.z) + shadowOffset;
        transform.rotation = Quaternion.Euler(90f, yaw, 0f);
        transform.localScale = Vector3.one * shadowScale;
    }
}
