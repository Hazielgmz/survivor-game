using UnityEngine;
[RequireComponent(typeof(UnityEngine.UI.Image))]
public class ThemedImage : MonoBehaviour
{
    public enum Role { Panel, Header, Button, Slot, PowerSlot, Tooltip, SliderBackground, SliderFill, SliderHandle, Dim }
    public Role role;
    public void Apply(UITheme theme)
    {
        if (theme == null) return;
        Sprite sprite = null; Color color = theme.panelColor;
        switch (role)
        {
            case Role.Panel: sprite = theme.panel; break;
            case Role.Header: color = theme.headerColor; break;
            case Role.Button: sprite = theme.button; color = theme.buttonColor; break;
            case Role.Slot: sprite = theme.slot; color = theme.slotColor; break;
            case Role.PowerSlot: sprite = theme.powerSlot; color = theme.powerSlotColor; break;
            case Role.Tooltip: sprite = theme.tooltip; color = theme.tooltipColor; break;
            case Role.SliderBackground: sprite = theme.sliderBackground; color = theme.sliderBackgroundColor; break;
            case Role.SliderFill: sprite = theme.sliderFill; color = theme.sliderFillColor; break;
            case Role.SliderHandle: sprite = theme.sliderHandle; color = theme.sliderHandleColor; break;
            case Role.Dim: color = theme.dimColor; break;
        }
        var image = GetComponent<UnityEngine.UI.Image>();
        image.sprite = sprite; image.type = sprite != null ? UnityEngine.UI.Image.Type.Sliced : UnityEngine.UI.Image.Type.Simple;
        bool spriteSwap = role == Role.Button && sprite != null && theme.buttonHighlighted != null
            && theme.buttonPressed != null && theme.buttonDisabled != null;
        image.color = spriteSwap ? Color.white : color;
        if (role != Role.Button || !TryGetComponent<UnityEngine.UI.Button>(out var button)) return;
        button.targetGraphic = image;
        if (spriteSwap)
        {
            button.transition = UnityEngine.UI.Selectable.Transition.SpriteSwap;
            button.spriteState = new UnityEngine.UI.SpriteState { highlightedSprite = theme.buttonHighlighted, selectedSprite = theme.buttonHighlighted, pressedSprite = theme.buttonPressed, disabledSprite = theme.buttonDisabled };
        }
        else
        {
            image.color = Color.white;
            button.transition = UnityEngine.UI.Selectable.Transition.ColorTint;
            var colors = UnityEngine.UI.ColorBlock.defaultColorBlock;
            colors.normalColor = theme.buttonColor; colors.highlightedColor = colors.selectedColor = theme.highlightedColor;
            colors.pressedColor = theme.pressedColor; colors.disabledColor = theme.disabledColor;
            button.colors = colors;
        }
    }
}
