using TMPro;
using UnityEngine;

public sealed class HudPowerStrip : MonoBehaviour
{
    public UnityEngine.UI.Image[] icons;
    public TMP_Text[] levels;
    public bool showTools;
    private PlayerInventory inventory;

    private void Start() => Bind();
    private void OnEnable() => Bind();

    private void Bind()
    {
        if (inventory != null) return;
        var player = GameObject.FindGameObjectWithTag("Player");
        if (player == null || !player.TryGetComponent(out inventory)) return;
        inventory.OnInventoryChanged += Refresh;
        Refresh();
    }

    private void OnDisable()
    {
        if (inventory != null) inventory.OnInventoryChanged -= Refresh;
        inventory = null;
    }

    private void Refresh()
    {
        if (showTools)
        {
            RefreshTools();
            return;
        }

        var powers = inventory.Powers;
        for (int i = 0; i < icons.Length; i++)
        {
            var power = i < powers.Count ? powers[i] : null;
            SetSlot(i, power?.data?.icon, power == null ? "–" : $"Nv. {power.level}");
        }
    }

    private void RefreshTools()
    {
        var tools = inventory.Items;
        for (int i = 0; i < icons.Length; i++)
        {
            var tool = i < tools.Count ? tools[i] : null;
            if (tool?.data == null)
            {
                SetSlot(i, null, "–");
                continue;
            }

            string level = tool.count >= inventory.ToolLimit(tool.data) ? "MAX" : $"Nv. {tool.count}";
            SetSlot(i, tool.data.icon, level);
        }
    }

    private void SetSlot(int index, Sprite icon, string level)
    {
        icons[index].sprite = icon;
        icons[index].enabled = icon != null;
        levels[index].text = level;
    }
}
