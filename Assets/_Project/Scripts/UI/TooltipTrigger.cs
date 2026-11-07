using UnityEngine;
using UnityEngine.EventSystems;
public class TooltipTrigger : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    private TooltipUI tooltip;
    private string title, subtitle, description;
    private bool filled;
    public void Configure(TooltipUI target, string heading, string subheading, string body)
    {
        if (tooltip != null) tooltip.Hide(this);
        tooltip = target; title = heading; subtitle = subheading; description = body; filled = !string.IsNullOrEmpty(heading);
    }
    public void OnPointerEnter(PointerEventData eventData) { if (filled && tooltip != null) tooltip.Show(this, title, subtitle, description); }
    public void OnPointerExit(PointerEventData eventData) { if (tooltip != null) tooltip.Hide(this); }
    private void OnDisable() { if (tooltip != null) tooltip.Hide(this); }
}
