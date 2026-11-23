using UnityEngine;

public sealed class BlessingAltar : MonoBehaviour
{
    [SerializeField] private Renderer crystal;
    [SerializeField] private LineRenderer ring;
    private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
    private static readonly int EmissionColor = Shader.PropertyToID("_EmissionColor");
    private MaterialPropertyBlock properties;
    private Vector3 crystalRest;

    public UpgradeRarity Rarity { get; private set; }
    public float Charge { get; set; }
    public bool Used { get; private set; }

    public void Initialize(UpgradeRarity rarity, Color color, Terrain terrain, float radius)
    {
        Rarity = rarity;
        crystalRest = crystal.transform.localPosition;
        ApplyTint(color);
        const int segments = 64;
        var positions = new Vector3[segments];
        for (int i = 0; i < segments; i++)
        {
            float angle = i * 2f * Mathf.PI / segments;
            Vector3 point = transform.position + radius * new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
            point.y = terrain.SampleHeight(point) + terrain.transform.position.y + .08f;
            positions[i] = point;
        }
        ring.positionCount = segments;
        ring.SetPositions(positions);
        SetRing(false);
        MapLandmark.Track(this, MapLandmark.Kind.Blessing);
    }

    public void SetRing(bool visible) => ring.enabled = visible && !Used;

    public void Consume()
    {
        Used = true;
        SetRing(false);
        ApplyTint(new Color(.27f, .25f, .23f));
        crystal.transform.localPosition = crystalRest - Vector3.up * .2f;
    }

    private void ApplyTint(Color value)
    {
        properties ??= new MaterialPropertyBlock();
        properties.SetColor(BaseColor, value);
        properties.SetColor(EmissionColor, value * .75f);
        crystal.SetPropertyBlock(properties);
        ring.SetPropertyBlock(properties);
    }

    private void Update()
    {
        if (Used || PauseManager.IsPaused) return;
        crystal.transform.localPosition = crystalRest + Vector3.up * (.12f * Mathf.Sin(Time.time * 2f + transform.position.x));
        crystal.transform.Rotate(Vector3.up, 28f * Time.deltaTime, Space.World);
    }
}
