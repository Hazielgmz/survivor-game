using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;

public sealed class GolemSpawner : MonoBehaviour
{
    [SerializeField] private GameObject[] golemPrefabs = new GameObject[3];
    [SerializeField] private Transform enemyContainer;
    [SerializeField] private RunStats runStats;
    [SerializeField, Min(0.1f)] private float initialInterval = 3f;
    [SerializeField, Min(0.1f)] private float finalInterval = .37f;
    [SerializeField, Min(1)] private int maximumAlive = 64;
    [SerializeField, Min(0f)] private float minimumSpawnRadius = 15f;
    [SerializeField, Min(0f)] private float maximumSpawnRadius = 22f;
    [SerializeField] private bool uniformSelection;
    [SerializeField, Min(1f)] private float ambushRadius = 12f;

    [Header("Wave Size")]
    [SerializeField, Min(1)] private int initialWaveSize = 2;
    [SerializeField, Min(1)] private int finalWaveSize = 7;
    [SerializeField, Min(1)] private int initialAliveLimit = 24;

    [Header("Enemy Scaling")]
    [SerializeField, Min(1f)] private float finalHealthMultiplier = 6f;
    [SerializeField, Min(1f)] private float finalExperienceMultiplier = 1.5f;
    [SerializeField, Min(1f)] private float fallbackDuration = 600f;

    [Header("Overtime")]
    [SerializeField, Min(.1f)] private float overtimeInterval = .37f;
    [SerializeField, Min(1)] private int overtimeAliveLimit = 240;
    [SerializeField, Min(1)] private int overtimeWaveMultiplier = 6;
    [SerializeField, Min(1)] private int overtimeAliveGrowthPerMinute = 100;
    [SerializeField, Min(1)] private int overtimeWaveGrowthPerMinute = 4;
    [SerializeField, Min(1f)] private float overtimeHealthMultiplier = 6f;
    [SerializeField, Min(1f)] private float overtimeExperienceMultiplier = 1.75f;
    [FormerlySerializedAs("peakOvertimeHealthMultiplier")]
    [SerializeField, Min(1f)] private float healthMultiplierAtRampTime = 253f;
    [FormerlySerializedAs("peakOvertimeExperienceMultiplier")]
    [SerializeField, Min(1f)] private float experienceMultiplierAtRampTime = 2.5f;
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
        float progress = WaveProgress;
        bool overtime = IsOvertime;
        if (overtime && !wasOvertime) nextWave = 0f;
        wasOvertime = overtime;
        nextWave -= Time.deltaTime;
        if (nextWave > 0f) return;

        float spawnRate = player.TryGetComponent<PlayerStats>(out var stats)
            ? Mathf.Max(1f, stats.Get(StatType.SpawnRate)) : 1f;
        float interval = overtime ? overtimeInterval : Mathf.Lerp(initialInterval, finalInterval, progress);
        float difficulty = GameSession.Ensure().EnemyDifficultyMultiplier;
        nextWave = interval / (spawnRate * difficulty);

        int waveSize = Mathf.RoundToInt(Mathf.Lerp(initialWaveSize, finalWaveSize, progress));
        int aliveLimit = Mathf.RoundToInt(Mathf.Lerp(Mathf.Min(initialAliveLimit, maximumAlive), maximumAlive, progress));
        if (overtime)
        {
            float minutes = OvertimeElapsed / 60f;
            waveSize = finalWaveSize * overtimeWaveMultiplier + Mathf.FloorToInt(minutes * overtimeWaveGrowthPerMinute);
            aliveLimit = Mathf.Max(maximumAlive, overtimeAliveLimit) + Mathf.FloorToInt(minutes * overtimeAliveGrowthPerMinute);
        }
        int count = Mathf.Min(waveSize, Mathf.RoundToInt(aliveLimit * difficulty) - active.Count);
        if (count <= 0) return;

        GetWaveScaling(progress, overtime, out float health, out float experience);
        for (int i = 0; i < count; i++)
            if (TryFindSpawnPoint(out Vector3 point)) SpawnAt(point, progress, health, experience);
    }

    private float WaveProgress => runStats != null
        ? Mathf.Clamp01(1f - runStats.TimeRemaining / Mathf.Max(0.01f, runStats.Duration))
        : Mathf.Clamp01(elapsed / fallbackDuration);

    private bool IsOvertime => runStats != null ? runStats.TimerFinished : elapsed >= fallbackDuration;
    private float OvertimeElapsed => Mathf.Max(0f, runStats != null ? runStats.OvertimeElapsed : elapsed - fallbackDuration);

    private void GetWaveScaling(float progress, bool overtime, out float health, out float experience)
    {
        health = Mathf.Lerp(1f, finalHealthMultiplier, progress);
        experience = Mathf.Lerp(1f, finalExperienceMultiplier, progress);
        if (overtime)
        {
            float overtimeProgress = OvertimeElapsed / overtimeRampSeconds;
            float startingHealth = Mathf.Max(finalHealthMultiplier, overtimeHealthMultiplier);
            float startingExperience = Mathf.Max(finalExperienceMultiplier, overtimeExperienceMultiplier);
            health = Mathf.LerpUnclamped(startingHealth, Mathf.Max(startingHealth, healthMultiplierAtRampTime), overtimeProgress);
            experience = Mathf.LerpUnclamped(startingExperience, Mathf.Max(startingExperience, experienceMultiplierAtRampTime), overtimeProgress);
        }
        health *= GameSession.Ensure().EnemyDifficultyMultiplier;
    }

    internal int SpawnAmbush(int count)
    {
        CachePlayer();
        if (player == null || count <= 0) return 0;

        float progress = WaveProgress;
        GetWaveScaling(progress, IsOvertime, out float health, out float experience);
        var positions = new List<Vector3>(count);
        float rotation = Random.Range(0f, 2f * Mathf.PI);
        for (int i = 0; i < count; i++)
        {
            float angle = rotation + i * (2f * Mathf.PI / count);
            if (!TryFindAmbushPoint(angle, positions, out Vector3 point)) continue;
            if (SpawnAt(point, progress, health, experience)) positions.Add(point);
        }
        return positions.Count;
    }

    private bool TryFindAmbushPoint(float angle, List<Vector3> used, out Vector3 point)
    {
        // Keep the ring when possible, then fan out on the playable side of walls and map edges.
        for (int attempt = 0; attempt < 72; attempt++)
        {
            int step = attempt % 24;
            float offset = (step + 1) / 2 * (step % 2 == 0 ? 1 : -1) * (Mathf.PI / 12f);
            float radius = ambushRadius * (1f - .2f * (attempt / 24));
            var direction = new Vector3(Mathf.Cos(angle + offset), 0f, Mathf.Sin(angle + offset));
            if (!TryFindGround(player.position + direction * radius, out point)) continue;
            Vector3 candidate = point;
            if (used.Exists(other => (other - candidate).sqrMagnitude < 4f)) continue;
            var hits = Physics.OverlapSphere(point + Vector3.up, .9f, ~0, QueryTriggerInteraction.Ignore);
            if (System.Array.Exists(hits, hit => !(hit is TerrainCollider))) continue;
            return true;
        }

        point = default;
        return false;
    }

    private bool SpawnAt(Vector3 groundPoint, float progress, float healthMultiplier, float experienceMultiplier)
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
        if (eligible.Count == 0) return false;

        float choice = Random.value * totalWeight;
        int selectedIndex = eligible[0];
        foreach (int index in eligible)
        {
            EnemyData data = golemPrefabs[index].GetComponent<GolemController>().Data;
            float weight = uniformSelection || index == 0 ? data.spawnWeight : data.spawnWeight * Mathf.Clamp01((progress - data.spawnUnlockProgress + 0.12f) / 0.4f);
            choice -= weight;
            if (choice <= 0f) { selectedIndex = index; break; }
        }

        GameObject selectedPrefab = golemPrefabs[selectedIndex];
        GolemController golem = GetFromPool(selectedPrefab, groundPoint);
        if (golem == null) return false;
        golem.transform.SetParent(enemyContainer, true);
        golem.transform.position = groundPoint;
        golem.Initialize(player, this, healthMultiplier, experienceMultiplier);
        active.Add(golem);
        return true;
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

    internal bool TryFindGround(Vector3 candidate, out Vector3 point)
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
