using TMPro;
using UnityEngine;

[RequireComponent(typeof(TextMeshPro))]
public sealed class DamageText : MonoBehaviour
{
    private TextMeshPro label;
    private float remaining, duration, speed;
    private Color color;
    public void Show(float amount, TMP_FontAsset font, float size, Color tint, float seconds, float riseSpeed)
    {
        if (label == null) label = GetComponent<TextMeshPro>();
        label.font = font != null ? font : TMP_Settings.defaultFontAsset;
        label.fontSize = size; color = tint; label.color = tint;
        label.SetText("{0}", Mathf.RoundToInt(amount));
        duration = remaining = Mathf.Max(0.05f, seconds); speed = riseSpeed;
    }
    public bool Tick(float delta)
    {
        remaining -= delta;
        transform.position += Vector3.up * (speed * delta);
        if (Camera.main != null) transform.rotation = Camera.main.transform.rotation;
        var faded = color; faded.a *= Mathf.Clamp01(remaining / duration); label.color = faded;
        return remaining > 0;
    }
}
