using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

[DefaultExecutionOrder(10)]
public sealed class BlessingAltarSpawner : MonoBehaviour
{
    [Serializable]
    private struct Tier
    {
        [Min(0)] public int count;
        [Min(1f)] public float chargeSeconds;
        [Min(0f)] public float bonusMultiplier;
        [Min(1)] public int extraProjectiles;

        public Tier(int count, float seconds, float multiplier, int projectiles)
        {
            this.count = count;
            chargeSeconds = seconds;
            bonusMultiplier = multiplier;
            extraProjectiles = projectiles;
        }
    }

    [SerializeField] private BlessingAltar altarPrefab;
    [SerializeField] private BlessingAltarUI ui;
    [SerializeField] private Terrain terrain;
    [SerializeField] private ChestSpawner chests;
    [SerializeField] private MinotaurAltar bossAltar;
    [SerializeField, Min(1f)] private float chargeRadius = 3.5f;
    [SerializeField, Min(1f)] private float edgeMargin = 10f;
    [SerializeField, Min(1f)] private float spacing = 17f;
    [SerializeField, Range(0f, 45f)] private float maxSlope = 20f;
    [SerializeField] private Tier[] tiers =
    {
        new Tier(2, 7f, 1f, 1),
        new Tier(2, 10f, 1.35f, 1),
        new Tier(2, 13f, 1.75f, 2),
        new Tier(1, 17f, 2.25f, 2),
        new Tier(1, 22f, 3f, 3)
    };

    [SerializeField] private StatModifier[] baseBlessings =
    {
        new StatModifier(StatType.Damage, StatModifierType.Percent, .12f),
        new StatModifier(StatType.ExtraProjectiles, StatModifierType.Flat, 1f),
        new StatModifier(StatType.MoveSpeed, StatModifierType.Percent, .07f),
        new StatModifier(StatType.HealthRegen, StatModifierType.Flat, .25f),
        new StatModifier(StatType.MaxHealth, StatModifierType.Flat, 12f),
        new StatModifier(StatType.AttackSpeed, StatModifierType.Percent, .08f),
        new StatModifier(StatType.CriticalChance, StatModifierType.Flat, .04f),
        new StatModifier(StatType.CriticalDamage, StatModifierType.Flat, .12f),
        new StatModifier(StatType.Armor, StatModifierType.Flat, 5f),
        new StatModifier(StatType.ExperienceGain, StatModifierType.Percent, .10f),
        new StatModifier(StatType.Luck, StatModifierType.Flat, 8f),
        new StatModifier(StatType.MoneyGain, StatModifierType.Percent, .12f)
    };

    private readonly List<BlessingAltar> altars = new List<BlessingAltar>();
    private readonly List<Bounds> water = new List<Bounds>();
    private readonly Collider[] overlaps = new Collider[24];
    private Transform player;
    private Health health;
    private PlayerStats stats;
    private ChestItemRuntime chestItems;
    private ProgressionBalance balance;

    private void Start()
    {
        var target = GameObject.FindGameObjectWithTag("Player");
        balance = GameSession.Ensure().Balance;
        if (target == null || terrain == null || altarPrefab == null || ui == null || balance == null)
        {
            Debug.LogError("Faltan referencias para los altares de bendición.", this);
            enabled = false;
            return;
        }
        player = target.transform;
        health = target.GetComponent<Health>();
        stats = target.GetComponent<PlayerStats>();
        chestItems = target.GetComponent<ChestItemRuntime>();
        ui.Bind(health);
        foreach (var root in gameObject.scene.GetRootGameObjects())
        foreach (var renderer in root.GetComponentsInChildren<Renderer>())
        {
            var material = renderer.sharedMaterial;
            if (material != null && (material.name.Contains("Water") || material.shader.name.Contains("Water")))
                water.Add(renderer.bounds);
        }
        Physics.SyncTransforms();
        SpawnAltars();
    }

    private void SpawnAltars()
    {
        var rarities = new List<UpgradeRarity>();
        for (int i = 0; i < tiers.Length; i++)
            for (int copy = 0; copy < tiers[i].count; copy++) rarities.Add((UpgradeRarity)i);
        if (rarities.Count == 0) return;

        var size = terrain.terrainData.size;
        int columns = Mathf.CeilToInt(Mathf.Sqrt(rarities.Count * size.x / size.z));
        int rows = Mathf.CeilToInt(rarities.Count / (float)columns);
        var cells = new List<Vector2Int>();
        for (int z = 0; z < rows; z++)
            for (int x = 0; x < columns; x++) cells.Add(new Vector2Int(x, z));
        Shuffle(cells);
        Shuffle(rarities);

        for (int i = 0; i < rarities.Count; i++)
        {
            var cell = cells[i];
            Vector3 position = default;
            bool found = false;
            for (int attempt = 0; attempt < 56 && !found; attempt++)
                found = TryPosition((cell.x + Random.Range(.16f, .84f)) * size.x / columns,
                    (cell.y + Random.Range(.16f, .84f)) * size.z / rows, out position);
            for (int attempt = 0; attempt < 480 && !found; attempt++)
                found = TryPosition(Random.Range(edgeMargin, size.x - edgeMargin),
                    Random.Range(edgeMargin, size.z - edgeMargin), out position);
            if (!found) continue;

            UpgradeRarity rarity = rarities[i];
            var altar = Instantiate(altarPrefab, position, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f), transform);
            altar.name = $"Altar de bendición {altars.Count + 1}";
            altar.Initialize(rarity, balance.rarities[(int)rarity].color, terrain, chargeRadius);
            altars.Add(altar);
        }
        if (altars.Count != rarities.Count)
            Debug.LogWarning($"Se pudieron colocar {altars.Count} de {rarities.Count} altares.", this);
    }

    private bool TryPosition(float x, float z, out Vector3 position)
    {
        position = default;
        var size = terrain.terrainData.size;
        if (x < edgeMargin || z < edgeMargin || x > size.x - edgeMargin || z > size.z - edgeMargin ||
            terrain.terrainData.GetSteepness(x / size.x, z / size.z) > maxSlope) return false;
        position = terrain.transform.position + new Vector3(x, 0f, z);
        position.y += terrain.SampleHeight(position);
        if (HorizontalSqrDistance(player.position, position) < 144f ||
            (bossAltar != null && HorizontalSqrDistance(bossAltar.transform.position, position) < 144f) ||
            (chests != null && chests.HasChestNear(position, 7f))) return false;
        foreach (var altar in altars)
            if (HorizontalSqrDistance(altar.transform.position, position) < spacing * spacing) return false;
        foreach (var surface in water)
            if (position.x > surface.min.x - 1.5f && position.x < surface.max.x + 1.5f &&
                position.z > surface.min.z - 1.5f && position.z < surface.max.z + 1.5f &&
                position.y < surface.center.y + .4f) return false;
        int count = Physics.OverlapSphereNonAlloc(position + Vector3.up, 1.35f, overlaps, ~0, QueryTriggerInteraction.Ignore);
        if (count == overlaps.Length) return false;
        for (int i = 0; i < count; i++)
            if (overlaps[i] is not TerrainCollider) return false;
        return true;
    }

    private void Update()
    {
        if (health == null || health.IsDead || PauseManager.IsPaused || MapTransition.IsActive)
        {
            if (ui != null) ui.HideCharge();
            return;
        }
        BlessingAltar nearest = null;
        float best = chargeRadius * chargeRadius;
        foreach (var altar in altars)
        {
            if (altar.Used) continue;
            var difference = player.position - altar.transform.position;
            float distance = difference.x * difference.x + difference.z * difference.z;
            altar.SetRing(distance < 225f);
            if (distance > best || Mathf.Abs(difference.y) > 3f) continue;
            best = distance;
            nearest = altar;
        }

        int runes = chestItems != null ? chestItems.Count(ChestItemEffect.AltarCharge) : 0;
        float delta = Time.deltaTime;
        float decay = delta * Mathf.Pow(.5f, runes);
        foreach (var altar in altars)
        {
            if (altar == nearest) altar.Charge += delta * (1f + .3f * runes);
            else if (!altar.Used) altar.Charge = Mathf.Max(0f, altar.Charge - decay);
        }
        if (nearest == null) { ui.HideCharge(); return; }
        var tier = tiers[(int)nearest.Rarity];
        if (nearest.Charge < tier.chargeSeconds)
        {
            ui.ShowCharge(balance.rarities[(int)nearest.Rarity], nearest.Charge, tier.chargeSeconds);
            return;
        }
        Grant(nearest, tier);
    }

    private void Grant(BlessingAltar altar, Tier tier)
    {
        if (altar.Used) return;
        bool legendary = altar.Rarity == UpgradeRarity.Legendary;
        var candidates = new List<StatModifier>(baseBlessings);
        if (stats.EffectiveCriticalChance >= 1f)
            candidates.RemoveAll(modifier => modifier.stat == StatType.CriticalChance);
        Shuffle(candidates);
        int count = legendary ? 4 : 3;
        var offers = new StatModifier[count];
        for (int i = 0; i < count; i++)
        {
            var sample = candidates[i];
            float amount = sample.stat == StatType.ExtraProjectiles ? tier.extraProjectiles : sample.value * tier.bonusMultiplier;
            offers[i] = new StatModifier(sample.stat, sample.type, amount);
        }
        var rarity = balance.rarities[(int)altar.Rarity];
        ui.HideCharge();
        if (!ui.ShowChoices(altar.Rarity, rarity, offers, stats.AddModifier)) return;
        altar.Consume();
    }

    private static float HorizontalSqrDistance(Vector3 first, Vector3 second)
    {
        var delta = first - second;
        return delta.x * delta.x + delta.z * delta.z;
    }

    private static void Shuffle<T>(List<T> list)
    {
        for (int i = list.Count - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            (list[i], list[j]) = (list[j], list[i]);
        }
    }
}
