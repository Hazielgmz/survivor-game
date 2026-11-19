using TMPro;
using UnityEngine;
using Image = UnityEngine.UI.Image;

internal static class GameUiLayout
{
    internal static RectTransform CreateRect(string name, Transform parent)
    {
        var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.gameObject.layer = parent.gameObject.layer;
        rect.SetParent(parent, false);
        Stretch(rect, Vector2.zero, Vector2.zero);
        return rect;
    }

    internal static void Stretch(RectTransform rect, Vector2 minimum, Vector2 maximum)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = minimum;
        rect.offsetMax = maximum;
    }

    internal static void Position(RectTransform rect, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size)
    {
        rect.anchorMin = rect.anchorMax = anchor;
        rect.pivot = pivot;
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
    }

    internal static Image Surface(RectTransform rect, Color color, Sprite sprite = null, bool raycast = false)
    {
        var image = rect.gameObject.AddComponent<Image>();
        image.color = color;
        image.sprite = sprite;
        image.type = sprite != null ? Image.Type.Sliced : Image.Type.Simple;
        image.raycastTarget = raycast;
        return image;
    }

    internal static TMP_Text Text(RectTransform rect, UITheme theme, int size, Color color,
        TextAlignmentOptions alignment, FontStyles style = FontStyles.Normal)
    {
        var text = rect.gameObject.AddComponent<TextMeshProUGUI>();
        text.font = theme != null && theme.font != null ? theme.font : TMP_Settings.defaultFontAsset;
        text.fontSize = size;
        text.alignment = alignment;
        text.fontStyle = style;
        text.color = color;
        text.raycastTarget = false;
        return text;
    }
}
