using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;
public sealed class PoolManager : MonoBehaviour
{
    public static PoolManager Instance { get; private set; }
    private readonly Dictionary<GameObject, ObjectPool<GameObject>> pools = new Dictionary<GameObject, ObjectPool<GameObject>>();
    private Transform inactive;
    private void Awake()
    {
        if (Instance != null && Instance != this) { enabled = false; return; }
        Instance = this;
        var storage = new GameObject("Reserva de proyectiles");
        inactive = storage.transform;
        inactive.SetParent(transform, false);
        storage.SetActive(false);
    }
    public GameObject Get(GameObject prefab, Vector3 position, Quaternion rotation, Transform parent = null)
    {
        if (!pools.TryGetValue(prefab, out var pool))
        {
            // La creación y descarte pertenecen exclusivamente al pool.
            pool = new ObjectPool<GameObject>(() =>
            {
                var created = Instantiate(prefab, inactive);
                created.SetActive(false);
                var token = created.GetComponent<PooledObject>();
                if (token == null) token = created.AddComponent<PooledObject>();
                token.Prefab = prefab; token.Owner = this; token.Released = true;
                return created;
            }, null, obj =>
            {
                obj.SetActive(false);
                // During scene teardown the parent may be deactivating; Unity forbids reparenting then.
                if (obj.transform.parent == null || obj.transform.parent.gameObject.activeInHierarchy)
                    obj.transform.SetParent(inactive, false);
            },
            obj => Destroy(obj), true, 20, 200);
            pools.Add(prefab, pool);
        }
        var instance = pool.Get();
        instance.transform.SetParent(parent, false);
        // Restore prefab scale after previous users parented the object under a scaled container.
        instance.transform.localScale = prefab.transform.localScale;
        instance.transform.SetPositionAndRotation(position, rotation);
        instance.GetComponent<PooledObject>().Released = false;
        instance.SetActive(true);
        return instance;
    }
    public void Release(GameObject instance)
    {
        if (instance == null) return;
        var token = instance.GetComponent<PooledObject>();
        if (token == null || token.Owner != this || token.Released) return;
        token.Released = true;
        pools[token.Prefab].Release(instance);
    }
    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
        foreach (var pool in pools.Values) pool.Clear();
        pools.Clear();
    }
}
