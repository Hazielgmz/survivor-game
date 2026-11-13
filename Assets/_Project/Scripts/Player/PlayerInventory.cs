using System;
using System.Collections.Generic;
using UnityEngine;

public class PlayerInventory : MonoBehaviour
{
    [Serializable] public class PowerEntry { public PowerData data; public int level; public PowerBonuses bonuses = new PowerBonuses(); }
    [Serializable] public class ItemEntry { public ItemData data; public int count; }
    [SerializeField, Min(1)] private int maxPowers = 3;
    public const int DefaultToolSlots = 4;
    [SerializeField, Min(1)] private int maxTools = DefaultToolSlots;
    public int MaxTools => Mathf.Max(1, maxTools);
    // Existing ItemData/Items serialization represents tools; future objects are not implemented.
    public int ToolLevel(ItemData data) => data == null ? 0 : items.Find(i => i.data == data)?.count ?? 0;
    public int ToolLimit(ItemData data) => data == null ? 0 : data.maxStacks + (GameSession.Ensure().ChestItems.Exists(e => e.data != null && e.data.effect == ChestItemEffect.ToolLevels) ? 2 : 0);
    [SerializeField] private List<PowerEntry> powers = new List<PowerEntry>();
    [SerializeField] private List<ItemEntry> items = new List<ItemEntry>();
    public IReadOnlyList<PowerEntry> Powers => powers.AsReadOnly();
    public IReadOnlyList<ItemEntry> Items => items.AsReadOnly();
    public IReadOnlyList<ChestItemEntry> ChestItems => GameSession.Ensure().ChestItems.AsReadOnly();
    public int ChestItemCount(ChestItemData data) => data == null ? 0 : GameSession.Ensure().ChestItems.Find(e => e.data == data)?.count ?? 0;
    public bool CanAddChestItem(ChestItemData data) => data != null && ChestItemCount(data) < data.maxCopies;
    public bool AddChestItem(ChestItemData data)
    {
        if (!CanAddChestItem(data)) return false;
        var entries = GameSession.Ensure().ChestItems;
        var entry = entries.Find(e => e.data == data);
        if (entry == null) entries.Add(new ChestItemEntry { data = data, count = 1 });
        else entry.count++;
        var stats = GetComponent<PlayerStats>();
        foreach (var modifier in data.modifiers)
            stats.AddModifier(new StatModifier(modifier.stat, modifier.type, modifier.value));
        if (data.effect == ChestItemEffect.InstantLevels)
            GetComponent<PlayerExperience>()?.GrantLevels(2);
        OnInventoryChanged?.Invoke();
        return true;
    }
    public event Action OnInventoryChanged;
    private PowerData testPower;
    private ItemData testA, testB;
    private readonly List<UnityEngine.Object> testObjects = new List<UnityEngine.Object>();

    private void Awake()
    {
        var session = GameSession.Ensure();
        powers = session.Powers; items = session.Items;
    }
    public PowerEntry FindPower(PowerData data) => powers.Find(p => p.data == data);
    public bool UpgradePower(PowerData data, PowerStat[] selected, RarityBalance rarity)
    {
        var entry=FindPower(data);
        if (entry == null || entry.level >= data.LevelLimit) return false;
        foreach(var stat in selected) entry.bonuses.Add(stat, rarity.Get(stat));
        return LevelUpPower(data);
    }
    public bool CanAddPower() => powers.Count < maxPowers;
    public bool AddPower(PowerData data)
    {
        if (data == null || !CanAddPower() || powers.Exists(p => p.data == data)) return false;
        powers.Add(new PowerEntry { data = data, level = 1 });
        OnInventoryChanged?.Invoke(); return true;
    }
    public bool LevelUpPower(PowerData data)
    {
        var entry = powers.Find(p => p.data == data);
        if (data == null || entry == null || entry.level >= data.LevelLimit) return false;
        entry.level++; OnInventoryChanged?.Invoke(); return true;
    }
    public bool CanAddItem(ItemData data) => data != null && !IsItemAtMax(data)
        && (ToolLevel(data) > 0 || items.Count < MaxTools);
    public bool IsItemAtMax(ItemData data)
    {
        var entry = items.Find(i => i.data == data);
        return data != null && entry != null && entry.count >= Mathf.Max(1, ToolLimit(data));
    }
    public bool AddItem(ItemData data) => AddItem(data, UpgradeRarity.Common);
    public bool AddItem(ItemData data, UpgradeRarity rarity)
    {
        if (!CanAddItem(data)) return false;
        var entry = items.Find(i => i.data == data);
        if (entry == null) items.Add(new ItemEntry { data = data, count = 1 });
        else entry.count++;
        data.Apply(GetComponent<PlayerStats>(), rarity);
        OnInventoryChanged?.Invoke(); return true;
    }
    private Sprite Icon(Color color)
    {
        var texture = new Texture2D(32, 32) { filterMode = FilterMode.Point, hideFlags = HideFlags.DontSave };
        var pixels = new Color[1024]; for (int i = 0; i < pixels.Length; i++) pixels[i] = color;
        texture.SetPixels(pixels); texture.Apply();
        var sprite = Sprite.Create(texture, new Rect(0, 0, 32, 32), new Vector2(.5f, .5f));
        sprite.hideFlags = HideFlags.DontSave;
        testObjects.Add(sprite); testObjects.Add(texture); return sprite;
    }
    private void EnsureTestData()
    {
        if (testPower != null) return;
        testPower = ScriptableObject.CreateInstance<PowerData>();
        testPower.displayName = "Poder de prueba"; testPower.description = "Ejemplo visual de un poder. No ejecuta ataques.";
        testPower.icon = Icon(new Color(.9f, .55f, .2f));
        testA = ScriptableObject.CreateInstance<ItemData>();
        testA.displayName = "Objeto A"; testA.description = "Ejemplo acumulable hasta cinco unidades."; testA.maxStacks = 5; testA.icon = Icon(Color.cyan);
        testB = ScriptableObject.CreateInstance<ItemData>();
        testB.displayName = "Objeto B"; testB.description = "Ejemplo acumulable hasta dos unidades."; testB.maxStacks = 2; testB.icon = Icon(Color.magenta);
        foreach (var data in new UnityEngine.Object[] { testPower, testA, testB }) { data.hideFlags = HideFlags.DontSave; testObjects.Add(data); }
    }
    [ContextMenu("Probar: agregar poder")]
    private void TestPower() { if (!Application.isPlaying) return; EnsureTestData(); AddPower(testPower); }
    [ContextMenu("Probar: subir poder")]
    private void TestLevel() { if (!Application.isPlaying) return; EnsureTestData(); LevelUpPower(testPower); }
    [ContextMenu("Probar: agregar objeto A (máx 5)")]
    private void TestA() { if (!Application.isPlaying) return; EnsureTestData(); AddItem(testA); }
    [ContextMenu("Probar: agregar objeto B (máx 2)")]
    private void TestB() { if (!Application.isPlaying) return; EnsureTestData(); AddItem(testB); }
    [ContextMenu("Probar: vaciar inventario")]
    private void ClearTest() { if (!Application.isPlaying) return; powers.Clear(); items.Clear(); OnInventoryChanged?.Invoke(); }
    private void OnDestroy() { foreach (var obj in testObjects) if (obj != null) Destroy(obj); }
}
