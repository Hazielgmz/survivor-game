using TMPro;
using UnityEngine;
[RequireComponent(typeof(TMP_Text))]
public class ThemedText : MonoBehaviour
{
    public enum Role { Title, Heading, Body, Dim, Accent }
    public Role role;
    public void Apply(UITheme theme)
    {
        if (theme == null) return;
        var text = GetComponent<TMP_Text>();
        text.font = theme.font != null ? theme.font : TMP_Settings.defaultFontAsset;
        text.color = role == Role.Dim ? theme.dimTextColor : role == Role.Accent ? theme.accentColor : theme.textColor;
    }
}
