using UnityEngine;
public sealed class PooledObject : MonoBehaviour
{
    public GameObject Prefab { get; internal set; }
    internal PoolManager Owner;
    internal bool Released;
}
