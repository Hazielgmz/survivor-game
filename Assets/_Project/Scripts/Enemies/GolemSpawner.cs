using System.Collections.Generic;
using UnityEngine;

public sealed class GolemSpawner : MonoBehaviour
{
    [SerializeField] private GameObject[] golemPrefabs = new GameObject[3];
    [SerializeField] private Transform enemyContainer;
    [SerializeField] private RunStats runStats;
    [SerializeField, Min(0.1f)] private float initialInterval = 8f;
    [SerializeField, Min(0.1f)] private float finalInterval = 1.8f;
    [SerializeField, Min(1)] private int maximumAlive = 35;
    [SerializeField, Min(0f)] private float minimumSpawnRadius = 15f;
    [SerializeField, Min(0f)] private float maximumSpawnRadius = 22f;

    private readonly Dictionary<GameObject, Stack<GolemController>> pools = new Dictionary<GameObject, Stack<GolemController>>();
    private readonly Dictionary<GolemController, GameObject> prefabByInstance = new Dictionary<GolemController, GameObject>();
    private Transform player;
    private float elapsed;
    private float nextWave;
    private int alive;
    private bool stopped;
    private const float MatchLength = 600f;

    private void Awake()
    {
        if (enemyContainer == null) enemyContainer = transform;
        if (runStats == null) runStats = FindAnyObjectByType<RunStats>();
        CachePlayer();
        if (runStats != null) runStats.OnTimerFinished += StopSpawning;
        PrewarmPools();
    }

    private void OnDestroy()
    {
        if (runStats != null) runStats.OnTimerFinished -= StopSpawning;
    }

    private void CachePlayer()
    {
        if (player != null) return;
        GameObject playerObject = GameObject.FindGameObjectWithTag("Player");
        if (playerObject != null) player = playerObject.transform;
    }

    private void PrewarmPools()
    {
        foreach (GameObject prefab in golemPrefabs)
        {
            if (prefab == null) continue;
            if (!pools.TryGetValue(prefab, out Stack<GolemController> pool))
            {
                pool = new Stack<GolemController>();
                pools.Add(prefab, pool);
            }
            GameObject instanceObject = Instantiate(prefab, transform.position, Quaternion.identity);
            GolemController instance = instanceObject.GetComponent<GolemController>();
            if (instance == null)
            {
                instanceObject.SetActive(false);
                instanceObject.transform.SetParent(enemyContainer, true);
                Debug.LogError("El prefab de enemigo no tiene GolemController: " + prefab.name, prefab);
                continue;
            }
            prefabByInstance[instance] = prefab;
            instanceObject.SetActive(false);
            instanceObject.transform.SetParent(enemyContainer, true);
            pool.Push(instance);
        }
    }

    private void Update()
    {
        if (stopped || PauseManager.IsPaused) return;
        CachePlayer();
        if (player == null) return;
        elapsed += Time.deltaTime;
        float progress = runStats != null
            ? Mathf.Clamp01(1f - runStats.TimeRemaining / MatchLength)
            : Mathf.Clamp01(elapsed / MatchLength);
        nextWave -= Time.deltaTime;
        if (nextWave > 0f) return;
        float spawnRate=player.TryGetComponent<PlayerStats>(out var stats) ? Mathf.Max(1,stats.Get(StatType.SpawnRate)) : 1;
        nextWave = Mathf.Lerp(initialInterval, finalInterval, progress) / spawnRate;

        int waveSize = Mathf.Clamp(1 + Mathf.FloorToInt(progress * 5f), 1, 5);
        int count = Mathf.Min(waveSize, maximumAlive - alive);
        for (int i = 0; i < count; i++) SpawnOne(progress);
    }

    private void SpawnOne(float progress)
    {
        List<int> eligible = new List<int>(3);
        float totalWeight = 0f;
        for (int i = 0; i < golemPrefabs.Length; i++)
        {
            GameObject prefab = golemPrefabs[i];
            if (prefab == null) continue;
            GolemController brain = prefab.GetComponent<GolemController>();
            EnemyData data = brain != null ? brain.Data : null;
            if (data == null || progress < data.spawnUnlockProgress) continue;
            float weight = i == 0 ? data.spawnWeight : data.spawnWeight * Mathf.Clamp01((progress - data.spawnUnlockProgress + 0.12f) / 0.4f);
            if (weight <= 0f) continue;
            eligible.Add(i);
            totalWeight += weight;
        }
        if (eligible.Count == 0) return;

        float choice = Random.value * totalWeight;
        int selectedIndex = eligible[0];
        foreach (int index in eligible)
        {
            EnemyData data = golemPrefabs[index].GetComponent<GolemController>().Data;
            float weight = index == 0 ? data.spawnWeight : data.spawnWeight * Mathf.Clamp01((progress - data.spawnUnlockProgress + 0.12f) / 0.4f);
            choice -= weight;
            if (choice <= 0f) { selectedIndex = index; break; }
        }

        Vector2 radial = Random.insideUnitCircle.normalized * Random.Range(minimumSpawnRadius, maximumSpawnRadius);
        Vector3 candidate = player.position + new Vector3(radial.x, 0f, radial.y);
        if (!TryFindGround(candidate, out Vector3 groundPoint)) return;
        GameObject selectedPrefab = golemPrefabs[selectedIndex];
        GolemController golem = GetFromPool(selectedPrefab, groundPoint);
        if (golem == null) return;
        golem.transform.SetParent(enemyContainer, true);
        golem.transform.position = groundPoint;
        golem.Initialize(player, this);
        alive++;
    }

    private bool TryFindGround(Vector3 candidate, out Vector3 point)
    {
        Terrain[] terrains = FindObjectsByType<Terrain>();
        foreach (Terrain terrain in terrains)
        {
            if (terrain == null || terrain.terrainData == null) continue;
            Vector3 local = terrain.transform.InverseTransformPoint(candidate);
            Vector3 size = terrain.terrainData.size;
            if (local.x < 0f || local.z < 0f || local.x > size.x || local.z > size.z) continue;
            float y = terrain.SampleHeight(candidate);
            point = new Vector3(candidate.x, y, candidate.z);
            return true;
        }

        RaycastHit[] hits = Physics.RaycastAll(candidate + Vector3.up * 500f, Vector3.down, 1000f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
        foreach (RaycastHit hit in hits)
        {
            if (hit.collider is TerrainCollider)
            {
                point = hit.point;
                return true;
            }
        }
        point = default;
        return false;
    }

    private GolemController GetFromPool(GameObject prefab, Vector3 position)
    {
        if (!pools.TryGetValue(prefab, out Stack<GolemController> pool))
        {
            pool = new Stack<GolemController>();
            pools.Add(prefab, pool);
        }
        GolemController instance = pool.Count > 0 ? pool.Pop() : null;
        if (instance == null)
        {
            GameObject created = Instantiate(prefab, position, Quaternion.identity);
            instance = created.GetComponent<GolemController>();
            prefabByInstance[instance] = prefab;
        }
        else
        {
            instance.transform.SetParent(null, true);
            instance.transform.position = position;
            instance.gameObject.SetActive(true);
        }
        return instance;
    }

    public void Recycle(GolemController golem)
    {
        if (golem == null) return;
        alive = Mathf.Max(0, alive - 1);
        if (!prefabByInstance.TryGetValue(golem, out GameObject prefab) || prefab == null)
        {
            golem.gameObject.SetActive(false);
            return;
        }
        golem.gameObject.SetActive(false);
        golem.transform.SetParent(enemyContainer, true);
        pools[prefab].Push(golem);
    }

    private void StopSpawning() => stopped = true;
}
