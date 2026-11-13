using System.Collections.Generic;
using TMPro;
using UnityEngine;
public class InventoryPanel : MonoBehaviour
{
    public Transform powersRow, itemsGrid;
    public GameObject powerSlotPrefab, itemSlotPrefab;
    [SerializeField, Min(1)] private int powerSlots = 3;
    private readonly List<GameObject> powerViews = new List<GameObject>(), itemViews = new List<GameObject>();
    private PlayerInventory inventory;
    private TooltipUI tooltip;
    private UITheme theme;
    private bool warned;
    public void Build(TooltipUI tooltipUI, UITheme uiTheme)
    {
        tooltip = tooltipUI; theme = uiTheme;
        if (powerViews.Count > 0) return;
        for (int i = 0; i < powerSlots; i++) powerViews.Add(Instantiate(powerSlotPrefab, powersRow));
        var source = FindAnyObjectByType<PlayerInventory>();
        int slots = source != null ? source.MaxTools : PlayerInventory.DefaultToolSlots;
        var grid = itemsGrid.GetComponent<UnityEngine.UI.GridLayoutGroup>(); grid.constraintCount = slots;
        for (int i = 0; i < slots; i++) itemViews.Add(Instantiate(itemSlotPrefab, itemsGrid));
    }
    public void Bind(PlayerInventory source)
    {
        if (inventory != null) inventory.OnInventoryChanged -= Refresh;
        inventory = source;
        if (isActiveAndEnabled && inventory != null) inventory.OnInventoryChanged += Refresh;
        Refresh();
    }
    private void OnEnable() { if (inventory != null) inventory.OnInventoryChanged += Refresh; Refresh(); }
    private void OnDisable() { if (inventory != null) inventory.OnInventoryChanged -= Refresh; }
    public void Refresh()
    {
        var powers = inventory != null ? inventory.Powers : null;
        var items = inventory != null ? inventory.Items : null;
        for (int i = 0; i < powerViews.Count; i++)
        {
            var view = powerViews[i]; var entry = powers != null && i < powers.Count ? powers[i] : null;
            var data = entry != null ? entry.data : null; bool full = data != null;
            view.GetComponent<UnityEngine.UI.Image>().raycastTarget = full;
            var icon = view.transform.Find("Icon").GetComponent<UnityEngine.UI.Image>(); icon.enabled = full && data.icon != null; icon.sprite = full ? data.icon : null;
            view.transform.Find("EmptyMark").gameObject.SetActive(!full);
            var level = view.transform.Find("LevelText").GetComponent<TMP_Text>(); level.gameObject.SetActive(full);
            if (full) level.text = entry.level >= data.LevelLimit ? "MAX" : "Nv. " + entry.level;
            view.GetComponent<TooltipTrigger>().Configure(tooltip, full ? data.displayName : null, full ? (entry.level >= data.LevelLimit ? "Nivel MAX" : $"Nivel {entry.level}/{data.LevelLimit}") : null, full ? data.description : null);
        }
        for (int i = 0; i < itemViews.Count; i++)
        {
            var view = itemViews[i]; var entry = items != null && i < items.Count ? items[i] : null;
            var data = entry != null ? entry.data : null; bool full = data != null;
            var frame = view.GetComponent<UnityEngine.UI.Image>(); frame.enabled = full; frame.raycastTarget = full;
            var icon = view.transform.Find("Icon").GetComponent<UnityEngine.UI.Image>(); icon.enabled = full && data.icon != null; icon.sprite = full ? data.icon : null;
            var count = view.transform.Find("CountText").GetComponent<TMP_Text>(); count.gameObject.SetActive(full);
            if (full)
            {
                int limit = inventory.ToolLimit(data);
                bool max = entry.count >= limit;
                count.text = max ? "MAX" : "Nv. " + entry.count;
                var themed = count.GetComponent<ThemedText>(); themed.role = max ? ThemedText.Role.Accent : ThemedText.Role.Body; themed.Apply(theme);
            }
            view.GetComponent<TooltipTrigger>().Configure(tooltip, full ? data.displayName : null, full ? (entry.count >= inventory.ToolLimit(data) ? "MAX" : $"Herramienta · Nivel {entry.count}/{inventory.ToolLimit(data)}") : null, full ? data.description : null);
        }
        if (items != null && items.Count > itemViews.Count && !warned) { warned = true; Debug.LogWarning("El inventario tiene más herramientas que espacios visibles.", this); }
    }
}
