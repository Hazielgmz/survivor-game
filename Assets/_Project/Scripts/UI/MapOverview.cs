using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

internal sealed class MapOverview
{
    private const int Resolution = 1024;
    private static readonly Color Background = new Color32(23, 24, 30, 255);
    private readonly Camera captureCamera;
    private readonly Vector3 center;
    private readonly float span;

    internal RenderTexture Texture { get; }
    internal float Span => span;
    internal bool Ready => Texture.IsCreated() && !captureCamera.enabled;

    internal static MapOverview Create(Scene scene)
    {
        Bounds bounds = default;
        bool found = false;
        foreach (Terrain terrain in Terrain.activeTerrains)
        {
            if (terrain.gameObject.scene != scene || terrain.terrainData == null) continue;
            Vector3 size = terrain.terrainData.size;
            var terrainBounds = new Bounds(terrain.transform.position + size * 0.5f, size);
            if (found) bounds.Encapsulate(terrainBounds);
            else bounds = terrainBounds;
            found = true;
        }

        if (!found)
        {
            foreach (GameObject floor in GameObject.FindGameObjectsWithTag("Terrain"))
            {
                if (floor.scene != scene || !floor.TryGetComponent<Collider>(out var collider)) continue;
                if (found) bounds.Encapsulate(collider.bounds);
                else bounds = collider.bounds;
                found = true;
            }
        }

        return found && bounds.size.x > 0f && bounds.size.z > 0f ? new MapOverview(scene, bounds) : null;
    }

    private MapOverview(Scene scene, Bounds bounds)
    {
        center = bounds.center;
        span = Mathf.Max(bounds.size.x, bounds.size.z) * 1.04f;
        Texture = new RenderTexture(Resolution, Resolution, 24, RenderTextureFormat.ARGB32)
        {
            name = "Vista cenital del mapa",
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp
        };

        var rig = new GameObject("Cámara del minimapa", typeof(Camera), typeof(UniversalAdditionalCameraData));
        SceneManager.MoveGameObjectToScene(rig, scene);
        rig.transform.SetPositionAndRotation(new Vector3(center.x, bounds.max.y + 45f, center.z), Quaternion.Euler(90f, 0f, 0f));
        captureCamera = rig.GetComponent<Camera>();
        captureCamera.orthographic = true;
        captureCamera.orthographicSize = span * 0.5f;
        captureCamera.aspect = 1f;
        captureCamera.farClipPlane = bounds.size.y + 60f;
        captureCamera.clearFlags = CameraClearFlags.SolidColor;
        captureCamera.backgroundColor = Background;
        captureCamera.cullingMask = ~LayerMask.GetMask("UI", "Enemy", "Player", "Projectile", "Pickup");
        captureCamera.allowHDR = false;
        captureCamera.allowMSAA = false;
        captureCamera.useOcclusionCulling = false;
        captureCamera.targetTexture = Texture;
        rig.GetComponent<UniversalAdditionalCameraData>().renderShadows = false;
        RenderPipelineManager.endCameraRendering += FinishCapture;
    }

    internal void RestoreTexture()
    {
        if (!Texture.IsCreated()) captureCamera.enabled = true;
    }

    private void FinishCapture(ScriptableRenderContext context, Camera camera)
    {
        if (camera == captureCamera) captureCamera.enabled = false;
    }

    internal Vector2 MapPoint(Vector3 position) => new Vector2(
        (position.x - center.x) / span + 0.5f,
        (position.z - center.z) / span + 0.5f);

    internal void Dispose()
    {
        RenderPipelineManager.endCameraRendering -= FinishCapture;
        if (captureCamera != null)
        {
            captureCamera.enabled = false;
            captureCamera.targetTexture = null;
            Object.Destroy(captureCamera.gameObject);
        }
        Texture.Release();
        Object.Destroy(Texture);
    }
}
