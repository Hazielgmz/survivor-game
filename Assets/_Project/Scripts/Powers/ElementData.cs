using UnityEngine;
[CreateAssetMenu(menuName = "Data/Element")]
public class ElementData : ScriptableObject
{
    public string displayName;
    public Color color = Color.white;
    public Sprite icon;
}
