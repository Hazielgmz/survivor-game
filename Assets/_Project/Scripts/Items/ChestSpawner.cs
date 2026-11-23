using System.Collections.Generic;
using UnityEngine;

public sealed class ChestSpawner : MonoBehaviour
{
    private const int BossRewardCount = 3;

    [SerializeField] private GameObject epicPrefab, crownedPrefab;
    [SerializeField] private ChestItemData[] rewards;
    [SerializeField] private ChestRewardPanel rewardPanel;
    [SerializeField] private int[] saleByRarity = { 5, 12, 25, 50, 100 };
    [SerializeField, Min(0)] private int epicCount = 5, crownedCount = 20;
    [SerializeField, Min(0)] private float edgeMargin = 8f;
    [SerializeField, Min(0)] private float spacing = 12f;
    [SerializeField, Range(0, 65)] private float maxSlope = 24f;
    [SerializeField] private JackpotMachine jackpotPrefab;
    [SerializeField, Min(0)] private int jackpotCount = 2;
    private readonly List<Vector3> locations = new List<Vector3>();
    private readonly List<ChestInteraction> spawned = new List<ChestInteraction>();
    private PlayerInventory inventory;
    private PlayerStats stats;
    private RunStats run;
    private Terrain[] terrains;
    private Transform player;
    private MinotaurAltar altar;
    private ChestItemData pendingReward;
    private readonly Queue<ChestItemData> jackpotRewards = new Queue<ChestItemData>();
    private bool claimingJackpot;
    private LevelUpManager levelUp;
    public IReadOnlyList<ChestItemData> Rewards => rewards;
    private void Start()
    {
        var playerObject = GameObject.FindGameObjectWithTag("Player");
        if (playerObject == null) { Debug.LogError("Cofres: falta jugador.", this); return; }
        player = playerObject.transform; inventory = playerObject.GetComponent<PlayerInventory>();
        stats = playerObject.GetComponent<PlayerStats>(); run = FindAnyObjectByType<RunStats>();
        altar = FindAnyObjectByType<MinotaurAltar>();
        terrains = FindObjectsByType<Terrain>(FindObjectsSortMode.None);
        if (terrains.Length == 0 || inventory == null || run == null || rewardPanel == null)
        { Debug.LogError("Cofres: faltan terreno, inventario, dinero o tarjeta de recompensa.", this); return; }
        levelUp = FindAnyObjectByType<LevelUpManager>();
        rewardPanel.Bind(this);
        SpawnAll();
        SpawnJackpots();
    }
    private void SpawnAll()
    {
        if (epicPrefab == null || crownedPrefab == null) { Debug.LogError("Cofres: prefab faltante.", this); return; }
        int total = epicCount + crownedCount;
        if (total == 0) return;
        // Both gameplay maps use one terrain. Divide it into cells before drawing random positions.
        var terrain = terrains[0];
        var size = terrain.terrainData.size;
        int columns = Mathf.Max(1, Mathf.CeilToInt(Mathf.Sqrt(total * size.x / size.z)));
        int rows = Mathf.CeilToInt(total / (float)columns);
        var cells = new List<Vector2Int>();
        for (int z=0;z<rows;z++) for (int x=0;x<columns;x++) cells.Add(new Vector2Int(x,z));
        Shuffle(cells);
        var kinds = new List<bool>();
        for (int i=0;i<epicCount;i++) kinds.Add(false);
        for (int i=0;i<crownedCount;i++) kinds.Add(true);
        Shuffle(kinds);
        int createdEpic=0, createdCrowned=0;
        for (int i=0;i<kinds.Count;i++)
        {
            var cell = cells[i];
            Vector3 position = default;
            bool found = false;
            float cellWidth = size.x / columns, cellHeight = size.z / rows;
            for (int attempt=0;attempt<50 && !found;attempt++)
            {
                float x = (cell.x + Random.Range(.25f,.75f)) * cellWidth;
                float z = (cell.y + Random.Range(.25f,.75f)) * cellHeight;
                found = TryPosition(terrain, x, z, out position);
            }
            // If a sector is blocked, search globally while retaining the minimum separation.
            for (int attempt=0;attempt<300 && !found;attempt++)
                found = TryPosition(terrain, Random.Range(edgeMargin,size.x-edgeMargin),
                    Random.Range(edgeMargin,size.z-edgeMargin), out position);
            if (!found) continue;
            bool paid = kinds[i];
            SpawnChest(position, Quaternion.Euler(0, Random.Range(0,360), 0), paid);
            if (paid) createdCrowned++; else createdEpic++;
        }
        if (createdEpic < epicCount || createdCrowned < crownedCount)
            Debug.LogWarning($"Cofres: se colocaron {createdEpic}/{epicCount} Epic y {createdCrowned}/{crownedCount} Crowned; reduce margen o separación.", this);
    }

    internal void SpawnBossRewards(Transform portal)
    {
        if (epicPrefab == null || rewardPanel == null || inventory == null) return;

        int placed = 0;
        float sector = 360f / BossRewardCount;
        for (int index = 0; index < BossRewardCount; index++)
        {
            // Center the gap between two chests on the portal entrance.
            float angle = portal.eulerAngles.y + sector * (index + 0.5f);
            if (!TryBossRewardPosition(portal.position, angle, out Vector3 position)) continue;

            Vector3 towardPortal = portal.position - position;
            towardPortal.y = 0f;
            SpawnChest(position, Quaternion.LookRotation(towardPortal), paid: false);
            placed++;
        }

        if (placed < BossRewardCount)
            Debug.LogWarning($"Cofres: se colocaron {placed}/{BossRewardCount} recompensas alrededor del portal.", this);
    }

    private bool TryBossRewardPosition(Vector3 center, float angle, out Vector3 position)
    {
        // Try the closest ring first, alternating sides when the preferred spot is blocked.
        for (float radius = 4.5f; radius <= 9f; radius += 1.5f)
        {
            for (int attempt = 0; attempt < 24; attempt++)
            {
                int step = (attempt + 1) / 2 * (attempt % 2 == 0 ? 1 : -1);
                Vector3 offset = Quaternion.Euler(0f, angle + 15f * step, 0f) * Vector3.forward * radius;
                if (!BossGround.TrySample(center + offset, out position) ||
                    Mathf.Abs(position.y - center.y) > 1.5f || HasChestNear(position, 2.5f) ||
                    Physics.CheckSphere(position + Vector3.up * 0.65f, 0.55f, ~0, QueryTriggerInteraction.Ignore))
                    continue;
                return true;
            }
        }

        position = default;
        return false;
    }

    private void SpawnChest(Vector3 position, Quaternion rotation, bool paid)
    {
        var instance = Instantiate(paid ? crownedPrefab : epicPrefab, position, rotation, transform);
        var chest = instance.GetComponent<ChestInteraction>();
        if (chest == null) chest = instance.AddComponent<ChestInteraction>();
        chest.Initialize(this, paid);
        MapLandmark.Track(chest, paid ? MapLandmark.Kind.Chest : MapLandmark.Kind.FreeChest);
        locations.Add(position);
        spawned.Add(chest);
    }

    private void SpawnJackpots()
    {
        if (jackpotPrefab == null || jackpotCount == 0) return;
        var enemies = FindAnyObjectByType<GolemSpawner>();
        var hud = FindAnyObjectByType<HudController>();
        var canvas = hud != null ? hud.GetComponentInParent<Canvas>() : null;
        if (enemies == null || canvas == null) return;

        var terrain = terrains[0];
        var size = terrain.terrainData.size;
        var playerLocal = player.position - terrain.transform.position;
        var panel = JackpotPanel.Create(canvas, this);
        for (int index = 0; index < jackpotCount; index++)
        {
            Vector3 position = default;
            bool found = false;
            // Keep the first machine close enough to discover from the map entrance.
            for (int attempt = 0; index == 0 && attempt < 100 && !found; attempt++)
            {
                Vector2 offset = Random.insideUnitCircle.normalized * Random.Range(12f, 25f);
                found = TryPosition(terrain, playerLocal.x + offset.x, playerLocal.z + offset.y, out position);
            }
            for (int attempt = 0; attempt < 300 && !found; attempt++)
                found = TryPosition(terrain, Random.Range(edgeMargin, size.x - edgeMargin),
                    Random.Range(edgeMargin, size.z - edgeMargin), out position);
            if (!found) continue;

            Vector3 towardPlayer = player.position - position;
            towardPlayer.y = 0f;
            var machine = Instantiate(jackpotPrefab, position, Quaternion.LookRotation(towardPlayer), transform);
            machine.Bind(player, this, stats, run, enemies, panel);
            MapLandmark.Track(machine, MapLandmark.Kind.Jackpot);
            locations.Add(position);
        }
    }

    private bool TryPosition(Terrain terrain, float x, float z, out Vector3 position)
    {
        var data = terrain.terrainData;
        var origin = terrain.transform.position;
        position = default;
        if (x < edgeMargin || z < edgeMargin || x > data.size.x-edgeMargin || z > data.size.z-edgeMargin) return false;
        if (data.GetSteepness(x/data.size.x, z/data.size.z) > maxSlope) return false;
        position = new Vector3(origin.x+x, 0, origin.z+z);
        position.y = terrain.SampleHeight(position) + origin.y;
        if (HorizontalDistanceSquared(player.position, position) < 100f ||
            (altar != null && HorizontalDistanceSquared(altar.transform.position, position) < 100f)) return false;
        foreach (var placed in locations)
            if (HorizontalDistanceSquared(placed, position) < spacing*spacing) return false;
        foreach (var hit in Physics.OverlapSphere(position + Vector3.up, 1.5f, ~0, QueryTriggerInteraction.Ignore))
            if (!(hit is TerrainCollider) && hit.transform != player && !hit.transform.IsChildOf(player)) return false;
        return true;
    }
    internal bool HasChestNear(Vector3 position, float distance)
    {
        foreach (var location in locations)
            if (HorizontalDistanceSquared(location, position) < distance * distance) return true;
        return false;
    }

    private static float HorizontalDistanceSquared(Vector3 a, Vector3 b)
    {
        float dx=a.x-b.x, dz=a.z-b.z;
        return dx*dx+dz*dz;
    }
    private static void Shuffle<T>(List<T> list)
    {
        for (int i=list.Count-1;i>0;i--)
        {
            int j=Random.Range(0,i+1);
            (list[i],list[j])=(list[j],list[i]);
        }
    }
    public int Price
    {
        get
        {
            int opened = Mathf.Min(GameSession.Ensure().CrownedOpened, 25);
            long basePrice = 17L << opened;
            float discount = player != null ? player.GetComponent<ChestItemRuntime>()?.ChestDiscount ?? 0f : 0f;
            return Mathf.Max(1, Mathf.CeilToInt(Mathf.Min(int.MaxValue, basePrice * (1f - discount))));
        }
    }
    public bool TryOpen(ChestInteraction chest)
    {
        if (chest == null || chest.Opened || inventory == null || rewardPanel == null || pendingReward != null) return false;
        var eligible = new List<ChestItemData>();
        foreach (var item in rewards) if (item != null && inventory.CanAddChestItem(item)) eligible.Add(item);
        if (eligible.Count == 0) return false;
        var balance = GameSession.Ensure().Balance;
        if (balance == null) return false;
        var chosen = RollReward(eligible, balance, stats.Get(StatType.Luck));
        if (chosen == null) return false;
        int cost = chest.Paid ? Price : 0;
        if (chest.Paid && run.Money < cost) return false;
        if (!rewardPanel.Show(chosen, SaleValue(chosen.rarity))) return false;
        if (chest.Paid && !run.SpendMoney(cost)) return false;
        if (chest.Paid)
        {
            GameSession.Ensure().CrownedOpened++;
        }
        pendingReward = chosen;
        chest.Open(chosen);
        return true;
    }
    internal static ChestItemData RollReward(List<ChestItemData> eligible, ProgressionBalance balance, float luck)
    {
        if (eligible.Count == 0 || balance == null) return null;

        float total = 0f;
        for (int i = 0; i < balance.rarities.Length; i++)
            if (eligible.Exists(item => (int)item.rarity == i))
                total += balance.Weight(balance.rarities[i], luck);
        if (total <= 0f) return null;

        float roll = Random.value * total;
        List<ChestItemData> matching = null;
        for (int i = 0; i < balance.rarities.Length; i++)
        {
            float weight = balance.Weight(balance.rarities[i], luck);
            if (weight <= 0f || !eligible.Exists(item => (int)item.rarity == i)) continue;
            matching = eligible.FindAll(item => (int)item.rarity == i);
            roll -= weight;
            if (roll <= 0f) break;
        }
        return matching != null ? matching[Random.Range(0, matching.Count)] : null;
    }

    internal int AvailableCopies(ChestItemData item)
    {
        if (item == null) return 0;
        int remaining = item.maxCopies - inventory.ChestItemCount(item);
        foreach (var reserved in jackpotRewards)
            if (reserved == item) remaining--;
        return Mathf.Max(0, remaining);
    }

    internal void QueueJackpotReward(ChestItemData item) => jackpotRewards.Enqueue(item);

    internal void PresentJackpotRewards()
    {
        if (jackpotRewards.Count == 0 || claimingJackpot) return;
        claimingJackpot = true;
        PauseManager.Request(jackpotRewards);
        AdvanceJackpotRewards();
    }

    private void AdvanceJackpotRewards()
    {
        if (pendingReward != null) return;
        if (jackpotRewards.Count == 0 || run.IsStopped)
        {
            jackpotRewards.Clear();
            claimingJackpot = false;
            PauseManager.Release(jackpotRewards);
            return;
        }
        // An item can grant instant levels. Wait for those choices before showing the next card.
        if (levelUp != null && levelUp.Pending > 0) return;
        var item = jackpotRewards.Peek();
        if (!rewardPanel.Show(item, SaleValue(item.rarity), fromJackpot: true)) return;
        jackpotRewards.Dequeue();
        pendingReward = item;
    }

    private void OnDestroy() => PauseManager.Release(jackpotRewards);

    private int SaleValue(UpgradeRarity rarity)
    {
        int index = (int)rarity;
        return saleByRarity != null && index < saleByRarity.Length ? Mathf.Max(0, saleByRarity[index]) : 0;
    }
    public bool AcceptReward(ChestItemData item)
    {
        if (item == null || pendingReward != item || !inventory.AddChestItem(item)) return false;
        AudioManager.PlayUi(SoundCue.Reward);
        pendingReward = null;
        return true;
    }
    public void SellReward(ChestItemData item, int value)
    {
        if (item == null || pendingReward != item) return;
        run.AddMoney(Mathf.Max(0, value));
        AudioManager.PlayUi(SoundCue.Reward);
        pendingReward = null;
    }
    private void Update()
    {
        if (claimingJackpot)
        {
            AdvanceJackpotRewards();
            return;
        }
        if (player == null || PauseManager.IsPaused || pendingReward != null) return;
        ChestInteraction closest = null;
        float distance = 12.25f;
        foreach (var chest in spawned)
        {
            if (chest == null || chest.Opened) continue;
            float squared = (chest.transform.position - player.position).sqrMagnitude;
            if (squared > distance) continue;
            distance = squared;
            closest = chest;
        }
        if (closest == null) return;

        if (!closest.Paid)
        {
            InteractionPrompt.Offer(closest, distance, "Abrir cofre", "Cofre Epic · Gratis");
            return;
        }
        int price = Price;
        int missing = Mathf.Max(0, price - run.Money);
        string description = missing switch
        {
            0 => $"Cofre Crowned · {price} monedas",
            1 => "Cofre Crowned · Falta 1 moneda",
            _ => $"Cofre Crowned · Faltan {missing} monedas"
        };
        InteractionPrompt.Offer(closest, distance, "Abrir cofre", description, missing == 0);
    }
}
