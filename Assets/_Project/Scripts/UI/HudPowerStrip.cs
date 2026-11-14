using TMPro;
using UnityEngine;

public sealed class HudPowerStrip : MonoBehaviour
{
    public UnityEngine.UI.Image[] icons;
    public TMP_Text[] levels;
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
        var powers = inventory.Powers;
        for (int i = 0; i < icons.Length; i++)
        {
            var power = i < powers.Count ? powers[i] : null;
            icons[i].sprite = power?.data?.icon;
            icons[i].enabled = icons[i].sprite != null;
            levels[i].text = power == null ? "–" : $"Nv. {power.level}";
        }
    }
}
