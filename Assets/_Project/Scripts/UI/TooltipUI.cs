using TMPro;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
using UnityEngine.InputSystem;
#endif
public class TooltipUI : MonoBehaviour
{
    public TMP_Text title, subtitle, description;
    private RectTransform rect;
    private object owner;
    public void Show(object source, string heading, string subheading, string body)
    {
        owner = source; title.text = heading; subtitle.text = subheading; description.text = body;
        gameObject.SetActive(true); Canvas.ForceUpdateCanvases(); Follow();
    }
    public void Hide(object source = null)
    {
        if (source != null && source != owner) return;
        owner = null; gameObject.SetActive(false);
    }
    private void Update() => Follow();
    private void Follow()
    {
        if (rect == null) rect = (RectTransform)transform;
        var parent = (RectTransform)rect.parent;
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
        Vector2 mouse = Mouse.current != null ? Mouse.current.position.ReadValue() : Vector2.zero;
#else
        Vector2 mouse = Input.mousePosition;
#endif
        RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, mouse, null, out var point);
        point += new Vector2(16, -16);
        point.x = Mathf.Clamp(point.x, parent.rect.xMin, Mathf.Max(parent.rect.xMin, parent.rect.xMax - rect.rect.width));
        point.y = Mathf.Clamp(point.y, Mathf.Min(parent.rect.yMax, parent.rect.yMin + rect.rect.height), parent.rect.yMax);
        rect.localPosition = point;
    }
}
