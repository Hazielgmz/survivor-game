using System;
using System.Collections.Generic;
using System.Globalization;
using TMPro;
using UnityEngine;
public class StatsPanel : MonoBehaviour
{
    public enum StatFormat { Integer, Decimal, PerSecond, Percent }
    [Serializable] public class Row
    {
        public StatType stat; public string label; public StatFormat format; public bool startsGroup;
        public Row(StatType stat, string label, StatFormat format, bool group = false) { this.stat=stat; this.label=label; this.format=format; startsGroup=group; }
    }
    [SerializeField] private List<Row> rows = new List<Row>
    {
        new Row(StatType.MaxHealth,"Vida máxima",StatFormat.Integer,true),
        new Row(StatType.HealthRegen,"Regeneración",StatFormat.PerSecond),
        new Row(StatType.Damage,"Daño",StatFormat.Percent,true),
        new Row(StatType.AttackSpeed,"Velocidad de ataque",StatFormat.Percent),
        new Row(StatType.MoveSpeed,"Velocidad",StatFormat.Decimal,true),
        new Row(StatType.PickupRange,"Alcance de recogida",StatFormat.Decimal,true),
        new Row(StatType.ExperienceGain,"Experiencia",StatFormat.Percent)
    };
    public Transform rowsRoot;
    public GameObject rowPrefab;
    private readonly List<TMP_Text> values = new List<TMP_Text>();
    private PlayerStats stats;
    public void Build()
    {
        if (values.Count > 0) return;
        foreach (StatType stat in Enum.GetValues(typeof(StatType))) {
            if (rows.Exists(row => row.stat == stat)) continue;
            bool percent = StatLabels.Ratio(stat) || stat == StatType.Area || stat == StatType.SpawnRate || stat == StatType.ProjectileSpeed || stat == StatType.MoneyGain;
            rows.Add(new Row(stat, StatLabels.Name(stat), percent ? StatFormat.Percent : StatFormat.Decimal));
        }
        for (int i = 0; i < rows.Count; i++)
        {
            if (i > 0 && rows[i].startsGroup)
            {
                var gap = new GameObject("GroupSpace", typeof(RectTransform), typeof(UnityEngine.UI.LayoutElement));
                gap.transform.SetParent(rowsRoot, false); gap.GetComponent<UnityEngine.UI.LayoutElement>().preferredHeight = 5;
            }
            var row = Instantiate(rowPrefab, rowsRoot);
            var layout=row.GetComponent<UnityEngine.UI.LayoutElement>();
            if(layout == null) layout=row.AddComponent<UnityEngine.UI.LayoutElement>();
            layout.minHeight=layout.preferredHeight=27;
            foreach(var text in row.GetComponentsInChildren<TMP_Text>()) text.fontSize=18;
            row.transform.Find("Label").GetComponent<TMP_Text>().text = rows[i].label;
            values.Add(row.transform.Find("Value").GetComponent<TMP_Text>());
        }
    }
    public void Bind(PlayerStats source)
    {
        if (stats != null) stats.OnStatsChanged -= Refresh;
        stats = source;
        if (isActiveAndEnabled && stats != null) stats.OnStatsChanged += Refresh;
        Refresh();
    }
    private void OnEnable() { if (stats != null) stats.OnStatsChanged += Refresh; Refresh(); }
    private void OnDisable() { if (stats != null) stats.OnStatsChanged -= Refresh; }
    public void Refresh()
    {
        if (stats == null) return;
        float baseMoveSpeed = stats.CharacterData != null ? stats.CharacterData.baseStats.MoveSpeed : 0f;
        if (baseMoveSpeed <= 0f) baseMoveSpeed = StatBlock.Default.MoveSpeed;
        for (int i = 0; i < values.Count; i++)
        {
            float value = stats.Get(rows[i].stat); string format = "0"; string suffix = "";
            if (rows[i].stat == StatType.MoveSpeed)
            {
                values[i].text = (100f * value / baseMoveSpeed).ToString("0.#", CultureInfo.InvariantCulture) + "%";
                continue;
            }
            switch (rows[i].format)
            {
                case StatFormat.Decimal: format="0.0"; break;
                case StatFormat.PerSecond: format="0.0"; suffix="/s"; break;
                case StatFormat.Percent: value *= 100; suffix="%"; break;
            }
            values[i].text = value.ToString(format, CultureInfo.InvariantCulture) + suffix;
        }
    }
}
