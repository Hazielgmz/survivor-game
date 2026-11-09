using UnityEngine;
[CreateAssetMenu(menuName = "Data/Power")]
public class PowerData : ScriptableObject
{
    public ElementData element;
    public GameObject powerPrefab;
    public string displayName;
    [TextArea] public string description;
    public Sprite icon;
    [Min(1)] public int maxLevel = 10;
}
