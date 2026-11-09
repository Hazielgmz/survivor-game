using UnityEngine;
public abstract class Power : MonoBehaviour
{
    protected PowerData data;
    protected PlayerStats stats;
    protected Transform owner;
    protected int level;
    public virtual void Initialize(PowerData value, int initialLevel, PlayerStats playerStats, Transform player)
    {
        data = value; stats = playerStats; owner = player; SetLevel(initialLevel);
    }
    public void SetLevel(int value) => level = Mathf.Clamp(value, 1, data != null ? Mathf.Max(1, data.maxLevel) : 1);
}
