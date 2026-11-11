using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public sealed class EnemyPresence : MonoBehaviour
{
    private static readonly HashSet<EnemyPresence> active = new HashSet<EnemyPresence>();
    private static readonly Dictionary<int,int> counts = new Dictionary<int,int>();
    private int scene;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Reset() { active.Clear(); counts.Clear(); }
    private void OnEnable()
    {
        if (!active.Add(this)) return;
        scene = gameObject.scene.handle; counts.TryGetValue(scene,out int count); counts[scene]=count+1;
    }
    private void OnDisable()
    {
        if (!active.Remove(this)) return;
        if (counts.TryGetValue(scene,out int count)) counts[scene]=Mathf.Max(0,count-1);
    }
    public static int Count(Scene map) => counts.TryGetValue(map.handle,out int count)?count:0;
    public static void RemoveRegularEnemies(Scene map)
    {
        // This snapshot is created only when the user presses the button, not every frame/hit.
        var snapshot = new EnemyPresence[active.Count]; active.CopyTo(snapshot);
        foreach (var enemy in snapshot)
        {
            if (enemy == null || enemy.gameObject.scene != map || enemy.GetComponent<MinotaurBoss>() != null) continue;
            if (enemy.TryGetComponent<GolemController>(out var golem)) golem.DespawnWithoutRewards();
            else if (PoolManager.Instance != null) PoolManager.Instance.Release(enemy.gameObject);
        }
    }
}
