using UnityEngine;
[CreateAssetMenu(menuName = "Data/Item")]
public class ItemData : ScriptableObject
{
    public string displayName;
    [TextArea] public string description;
    public Sprite icon;
    [Min(1)] public int maxStacks = 1;
}
