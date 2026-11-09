using System.Collections.Generic;
using UnityEngine;
[RequireComponent(typeof(PlayerInventory))]
public sealed class PowerManager : MonoBehaviour
{
    private PlayerInventory inventory;
    private PlayerStats stats;
    private Transform container;
    private readonly Dictionary<PowerData, Power> equipped = new Dictionary<PowerData, Power>();
    private readonly List<PowerData> removed = new List<PowerData>();
    private void Awake()
    {
        inventory = GetComponent<PlayerInventory>(); stats = GetComponent<PlayerStats>();
        container = transform.Find("Powers");
        if (container == null) { container = new GameObject("Powers").transform; container.SetParent(transform, false); }
    }
    private void OnEnable() { inventory.OnInventoryChanged += Synchronize; Synchronize(); }
    private void OnDisable() => inventory.OnInventoryChanged -= Synchronize;
    private void Start()
    {
        var initial = stats != null && stats.CharacterData != null ? stats.CharacterData.startingPower : null;
        if (initial == null) Debug.LogWarning("El personaje no tiene poder inicial.", this);
        else if (inventory.Powers.Count == 0) inventory.AddPower(initial);
        Synchronize();
    }
    private void Synchronize()
    {
        removed.Clear();
        foreach (var pair in equipped)
        {
            bool found = false;
            foreach (var entry in inventory.Powers) if (entry.data == pair.Key) { found = true; break; }
            if (!found) removed.Add(pair.Key);
        }
        foreach (var key in removed) { if (equipped[key] != null) Destroy(equipped[key].gameObject); equipped.Remove(key); }
        foreach (var entry in inventory.Powers)
        {
            if (entry.data == null || entry.data.powerPrefab == null) continue;
            if (!equipped.TryGetValue(entry.data, out var power) || power == null)
            {
                power = Instantiate(entry.data.powerPrefab, container).GetComponent<Power>();
                if (power == null) { Debug.LogWarning("El prefab no tiene componente Power.", entry.data); continue; }
                equipped[entry.data] = power;
                power.Initialize(entry.data, entry.level, stats, transform);
            }
            else power.SetLevel(entry.level);
        }
    }
    [ContextMenu("Probar: subir nivel del primer poder")]
    private void Increase() { if (Application.isPlaying && inventory.Powers.Count > 0) inventory.LevelUpPower(inventory.Powers[0].data); }
    [ContextMenu("Probar: bajar nivel del primer poder")]
    private void Decrease()
    {
        if (!Application.isPlaying || inventory.Powers.Count == 0) return;
        // La entrada sigue siendo propiedad del inventario.
        var entry = inventory.Powers[0];
        entry.level = Mathf.Clamp(entry.level - 1, 1, entry.data.maxLevel);
        Synchronize();
    }
    [ContextMenu("Probar: imprimir poderes")]
    private void Print()
    {
        if (inventory == null) inventory = GetComponent<PlayerInventory>();
        foreach (var entry in inventory.Powers) Debug.Log(entry.data.displayName + ": " + entry.level, this);
    }
}
