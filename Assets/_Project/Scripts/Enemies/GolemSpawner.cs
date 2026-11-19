using System.Collections.Generic;
using UnityEngine;

public sealed class GolemSpawner : MonoBehaviour
{
    [SerializeField] private GameObject[] golemPrefabs = new GameObject[3];
    [SerializeField] private Transform enemyContainer;
    [SerializeField] private RunStats runStats;
    [SerializeField, Min(0.1f)] private float initialInterval = 4f;
    [SerializeField, Min(0.1f)] private float finalInterval = 1.45f;
    [SerializeField, Min(1)] private int maximumAlive = 64;
    [SerializeField, Min(0f)] private float minimumSpawnRadius = 15f;
    [SerializeField, Min(0f)] private float maximumSpawnRadius = 22f;
    [SerializeField] private bool uniformSelection;

    [Header("Wave Size")]
    [SerializeField, Min(1)] private int initialWaveSize = 2;
    [SerializeField, Min(1)] private int finalWaveSize = 7;
    [SerializeField, Min(1)] private int initialAliveLimit = 24;

    [Header("Enemy Scaling")]
    [SerializeField, Min(1f)] private float finalHealthMultiplier = 1.4f;
    [SerializeField, Min(1f)] private float finalExperienceMultiplier = 1.5f;
    [SerializeField, Min(1f)] private float fallbackDuration = 600f;

    [Header("Overtime")]
    [SerializeField, Min(.1f)] private float overtimeInterval = .8f;
    [SerializeField, Min(1)] private int overtimeAliveLimit = 120;
    [SerializeField, Min(1)] private int overtimeWaveMultiplier = 3;
    [SerializeField, Min(1f)] private float overtimeHealthMultiplier = 1.5f;
    [SerializeField, Min(1f)] private float overtimeExperienceMultiplier = 1.75f;
    [SerializeField, Min(1f)] private float peakOvertimeHealthMultiplier = 2f;
    [SerializeField, Min(1f)] private float peakOvertimeExperienceMultiplier = 2.5f;
    [SerializeField, Min(1f)] private float overtimeRampSeconds = 300f;

    private readonly HashSet<GolemController> active = new HashSet<GolemController>();
    private Transform player;
    private float elapsed;
    private float nextWave;
    private bool wasOvertime;
    private Terrain[] terrains;
    private readonly List<int> eligible = new List<int>(32);

    private void Awake()
    {
        if (enemyContainer == null) enemyContainer = transform;
        if (runStats == null) runStats = FindAnyObjectByType<RunStats>();
        CachePlayer();
        terrains = FindObjectsByType<Terrain>();
    }

    private void Start() => PrewarmPools();

    private void CachePlayer()
    {
        if (player != null) return;
        GameObject playerObject = GameObject.FindGameObjectWithTag("Player");
        if (playerObject != null) player = playerObject.transform;
    }

    private void PrewarmPools()
    {
        if (PoolManager.Instance == null) { Debug.LogError("GolemSpawner necesita PoolManager.", this); return; }
        foreach (GameObject prefab in golemPrefabs)
        {
            if (prefab == null) continue;
            var instance = PoolManager.Instance.Get(prefab, transform.position, Quaternion.identity);
            PoolManager.Instance.Release(instance);
        }
    }

    private void Update()
    {
        if (PauseManager.IsPaused || (runStats != null && runStats.IsStopped)) return;
        CachePlayer();
        if (player == null) return;
        elapsed += Time.deltaTime;
        float progress = runStats != null
            ? Mathf.Clamp01(1f - runStats.TimeRemaining / Mathf.Max(0.01f, runStats.Duration))
            : Mathf.Clamp01(elapsed / fallbackDuration);
        bool overtime = runStats != null ? runStats.TimerFinished : elapsed >= fallbackDuration;
        if (overtime && !wasOvertime) nextWave = 0f;
        wasOvertime = overtime;
        nextWave -= Time.deltaTime;
        if (nextWave > 0f) return;

        float spawnRate = player.TryGetComponent<PlayerStats>(out var stats)
            ? Mathf.Max(1f, stats.Get(StatType.SpawnRate)) : 1f;
        float interval = overtime ? overtimeInterval : Mathf.Lerp(initialInterval, finalInterval, progress);
        nextWave = interval / spawnRate;

        int waveSize = Mathf.RoundToInt(Mathf.Lerp(initialWaveSize, finalWaveSize, progress));
        int aliveLimit = overtime ? Mathf.Max(maximumAlive, overtimeAliveLimit)
            : Mathf.RoundToInt(Mathf.Lerp(Mathf.Min(initialAliveLimit, maximumAlive), maximumAlive, progress));
        if (overtime) waveSize *= overtimeWaveMultiplier;
        int count = Mathf.Min(waveSize, aliveLimit - active.Count);
        if (count <= 0) return;

        float health = Mathf.Lerp(1f, finalHealthMultiplier, progress);
        float experience = Mathf.Lerp(1f, finalExperienceMultiplier, progress);
        if (overtime)
        {
            float overtimeElapsed = runStats != null ? runStats.OvertimeElapsed : elapsed - fallbackDuration;
            float overtimeProgress = Mathf.Clamp01(overtimeElapsed / overtimeRampSeconds);
            float startingHealth = Mathf.Max(finalHealthMultiplier, overtimeHealthMultiplier);
            float startingExperience = Mathf.Max(finalExperienceMultiplier, overtimeExperienceMultiplier);
            health = Mathf.Lerp(startingHealth, Mathf.Max(startingHealth, peakOvertimeHealthMultiplier), overtimeProgress);
            experience = Mathf.Lerp(startingExperience, Mathf.Max(startingExperience, peakOvertimeExperienceMultiplier), overtimeProgress);
        }
        for (int i = 0; i < count; i++) SpawnOne(progress, health, experience);
    }

    private void SpawnOne(float progress, float healthMultiplier, float experienceMultiplier)
    {
        eligible.Clear();
        float totalWeight = 0f;
        for (int i = 0; i < golemPrefabs.Length; i++)
        {
            GameObject prefab = golemPrefabs[i];
            if (prefab == null) continue;
            GolemController brain = prefab.GetComponent<GolemController>();
            EnemyData data = brain != null ? brain.Data : null;
            if (data == null || progress < data.spawnUnlockProgress) continue;
            float weight = uniformSelection || i == 0 ? data.spawnWeight : data.spawnWeight * Mathf.Clamp01((progress - data.spawnUnlockProgress + 0.12f) / 0.4f);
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
            float weight = uniformSelection || index == 0 ? data.spawnWeight : data.spawnWeight * Mathf.Clamp01((progress - data.spawnUnlockProgress + 0.12f) / 0.4f);
            choice -= weight;
            if (choice <= 0f) { selectedIndex = index; break; }
        }

        if (!TryFindSpawnPoint(out Vector3 groundPoint)) return;
        GameObject selectedPrefab = golemPrefabs[selectedIndex];
        GolemController golem = GetFromPool(selectedPrefab, groundPoint);
        if (golem == null) return;
        golem.transform.SetParent(enemyContainer, true);
        golem.transform.position = groundPoint;
        golem.Initialize(player, this, healthMultiplier, experienceMultiplier);
        active.Add(golem);
    }

    private bool TryFindSpawnPoint(out Vector3 point)
    {
        // Retry off-map samples so waves stay populated near terrain boundaries.
        for (int attempt = 0; attempt < 4; attempt++)
        {
            Vector2 radial = Random.insideUnitCircle.normalized * Random.Range(minimumSpawnRadius, maximumSpawnRadius);
            var candidate = player.position + new Vector3(radial.x, 0f, radial.y);
            if (TryFindGround(candidate, out point)) return true;
        }
        point = default;
        return false;
    }

    private bool TryFindGround(Vector3 candidate, out Vector3 point)
    {
        foreach (Terrain terrain in terrains)
        {
            if (terrain == null || terrain.terrainData == null) continue;
            Vector3 local = terrain.transform.InverseTransformPoint(candidate);
            Vector3 size = terrain.terrainData.size;
            if (local.x < 0f || local.z < 0f || local.x > size.x || local.z > size.z) continue;
            float y = terrain.SampleHeight(candidate) + terrain.transform.position.y;
            point = new Vector3(candidate.x, y, candidate.z);
            return true;
        }

        point = default;
        return false;
    }

    private GolemController GetFromPool(GameObject prefab, Vector3 position)
    {
        if (PoolManager.Instance == null) return null;
        return PoolManager.Instance.Get(prefab, position, Quaternion.identity).GetComponent<GolemController>();
    }

    public void Recycle(GolemController golem)
    {
        if (golem == null || !active.Remove(golem)) return;
        if (PoolManager.Instance != null) PoolManager.Instance.Release(golem.gameObject);
    }

}
