using TMPro;
using UnityEngine;
[CreateAssetMenu(menuName = "UI/Theme")]
public class UITheme : ScriptableObject
{
    public Sprite panel, button, buttonHighlighted, buttonPressed, buttonDisabled, slot, powerSlot, tooltip, sliderBackground, sliderFill, sliderHandle;
    public TMP_FontAsset font;
    public Color dimColor = new Color(0,0,0,.65f);
    public Color panelColor = Hex("1E1E2A"), headerColor = Hex("2A2A3A");
    public Color buttonColor = Hex("34344A"), highlightedColor = Hex("4A4A66"), pressedColor = Hex("262638"), disabledColor = Hex("22222E");
    public Color slotColor = Hex("2A2A3A"), powerSlotColor = Hex("33334A"), tooltipColor = new Color(20f / 255f, 20f / 255f, 28f / 255f, .97f);
    public Color sliderBackgroundColor = Hex("2A2A3A"), sliderFillColor = Hex("E8B04A"), sliderHandleColor = Hex("E6E6EE");
    public Color textColor = Hex("E6E6EE"), dimTextColor = Hex("8A8A9A"), accentColor = Hex("E8B04A");
    private static Color Hex(string hex) { ColorUtility.TryParseHtmlString("#" + hex, out var color); return color; }
}
