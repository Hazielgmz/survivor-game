using UnityEngine;

public class SpriteBillboard : MonoBehaviour
{
    private Transform cameraTransform;
    private void LateUpdate()
    {
        if (cameraTransform == null && Camera.main != null) cameraTransform = Camera.main.transform;
        if (cameraTransform != null)
            transform.rotation = Quaternion.Euler(0f, cameraTransform.eulerAngles.y, 0f);
    }
}
