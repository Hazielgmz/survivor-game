using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class ChestItemInventoryView : MonoBehaviour
{
    private sealed class Row
    {
        public RectTransform root;
        public Image icon, rarity;
        public TMP_Text title, quantity;
        public TooltipTrigger tooltip;
    }

    private readonly List<Row> rows = new List<Row>();
    private RectTransform list;
    private TMP_Text empty;
    private TooltipUI tooltip;
    private UITheme theme;

    internal void Build(RectTransform panel, UITheme style, TooltipUI sharedTooltip)
    {
        if (list != null) return;
        theme = style;
        tooltip = sharedTooltip;
        AddHeading(panel, "Hechizos", 29f);
        AddHeading(panel, "Herramientas", 168f);
        AddHeading(panel, "Objetos", 289f);

        var scrollRoot = GameUiLayout.CreateRect("Objetos de cofres", panel);
        GameUiLayout.Position(scrollRoot, new Vector2(.5f, 1f), new Vector2(.5f, 1f),
            new Vector2(0f, -323f), new Vector2(472f, 290f));
        GameUiLayout.Surface(scrollRoot, theme.headerColor, theme.slot, true);
        var scroll = scrollRoot.gameObject.AddComponent<ScrollRect>();
        scroll.horizontal = false;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.scrollSensitivity = 34f;

        var viewport = GameUiLayout.CreateRect("Viewport", scrollRoot);
        GameUiLayout.Stretch(viewport, new Vector2(8f, 7f), new Vector2(-22f, -7f));
        GameUiLayout.Surface(viewport, Color.white, raycast: true);
        viewport.gameObject.AddComponent<Mask>().showMaskGraphic = false;

        list = GameUiLayout.CreateRect("Content", viewport);
        list.anchorMin = new Vector2(0f, 1f);
        list.anchorMax = Vector2.one;
        list.pivot = new Vector2(.5f, 1f);
        list.anchoredPosition = Vector2.zero;
        list.sizeDelta = Vector2.zero;
        var stack = list.gameObject.AddComponent<VerticalLayoutGroup>();
        stack.spacing = 5f;
        stack.childControlWidth = stack.childForceExpandWidth = true;
        stack.childControlHeight = true;
        stack.childForceExpandHeight = false;
        list.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        var scrollbarRect = GameUiLayout.CreateRect("Desplazamiento", scrollRoot);
        scrollbarRect.anchorMin = new Vector2(1f, 0f);
        scrollbarRect.anchorMax = Vector2.one;
        scrollbarRect.offsetMin = new Vector2(-16f, 8f);
        scrollbarRect.offsetMax = new Vector2(-7f, -8f);
        GameUiLayout.Surface(scrollbarRect, theme.panelColor, raycast: true);
        var scrollbar = scrollbarRect.gameObject.AddComponent<Scrollbar>();
        scrollbar.direction = Scrollbar.Direction.BottomToTop;
        var sliding = GameUiLayout.CreateRect("Área de desplazamiento", scrollbarRect);
        GameUiLayout.Stretch(sliding, new Vector2(0f, 2f), new Vector2(0f, -2f));
        var handle = GameUiLayout.CreateRect("Control", sliding);
        scrollbar.handleRect = handle;
        scrollbar.targetGraphic = GameUiLayout.Surface(handle, theme.accentColor, raycast: true);
        scroll.viewport = viewport;
        scroll.content = list;
        scroll.verticalScrollbar = scrollbar;
        scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;

        var emptyRect = GameUiLayout.CreateRect("Sin objetos", scrollRoot);
        empty = GameUiLayout.Text(emptyRect, theme, 21, theme.dimTextColor, TextAlignmentOptions.Center);
        empty.text = "Aún no tienes objetos";
    }

    private void AddHeading(RectTransform panel, string name, float top)
    {
        var rect = GameUiLayout.CreateRect(name, panel);
        GameUiLayout.Position(rect, new Vector2(.5f, 1f), new Vector2(.5f, 1f),
            new Vector2(0f, -top), new Vector2(472f, 30f));
        GameUiLayout.Text(rect, theme, 23, theme.accentColor, TextAlignmentOptions.MidlineLeft, FontStyles.Bold).text = name;
    }

    internal void Refresh(IReadOnlyList<ChestItemEntry> entries)
    {
        if (list == null) return;
        int count = 0;
        var balance = GameSession.Ensure().Balance;
        if (entries != null)
        {
            foreach (var entry in entries)
            {
                if (entry.data == null || entry.count <= 0) continue;
                if (rows.Count == count) rows.Add(CreateRow());
                var row = rows[count++];
                var item = entry.data;
                var rarity = balance != null ? balance.rarities[(int)item.rarity] : null;
                row.root.gameObject.SetActive(true);
                row.icon.sprite = item.icon;
                row.icon.enabled = item.icon != null;
                row.rarity.color = rarity != null ? rarity.color : theme.accentColor;
                row.title.text = item.displayName;
                row.quantity.text = $"{entry.count}/{item.maxCopies}";
                row.tooltip.Configure(tooltip, item.displayName, $"{rarity?.label} · {row.quantity.text} copias", item.description);
            }
        }
        empty.gameObject.SetActive(count == 0);
        for (int i = count; i < rows.Count; i++) rows[i].root.gameObject.SetActive(false);
    }

    private Row CreateRow()
    {
        var root = GameUiLayout.CreateRect("Objeto", list);
        root.gameObject.AddComponent<LayoutElement>().preferredHeight = 52f;
        GameUiLayout.Surface(root, theme.buttonColor, theme.slot, true);

        var edge = GameUiLayout.CreateRect("Rareza", root);
        edge.anchorMax = new Vector2(0f, 1f);
        edge.offsetMin = new Vector2(4f, 5f);
        edge.offsetMax = new Vector2(8f, -5f);
        var rarity = GameUiLayout.Surface(edge, theme.accentColor);

        var iconRect = GameUiLayout.CreateRect("Icono", root);
        GameUiLayout.Position(iconRect, new Vector2(0f, .5f), new Vector2(0f, .5f),
            new Vector2(17f, 0f), new Vector2(34f, 34f));
        var icon = GameUiLayout.Surface(iconRect, Color.white);
        icon.preserveAspect = true;

        var titleRect = GameUiLayout.CreateRect("Nombre", root);
        GameUiLayout.Stretch(titleRect, new Vector2(62f, 2f), new Vector2(-75f, -2f));
        var title = GameUiLayout.Text(titleRect, theme, 21, theme.textColor, TextAlignmentOptions.MidlineLeft);
        title.textWrappingMode = TextWrappingModes.NoWrap;
        title.overflowMode = TextOverflowModes.Ellipsis;

        var countRect = GameUiLayout.CreateRect("Copias", root);
        GameUiLayout.Position(countRect, new Vector2(1f, .5f), new Vector2(1f, .5f),
            new Vector2(-12f, 0f), new Vector2(62f, 42f));
        var amount = GameUiLayout.Text(countRect, theme, 20, theme.accentColor, TextAlignmentOptions.MidlineRight, FontStyles.Bold);
        return new Row
        {
            root = root, icon = icon, rarity = rarity, title = title, quantity = amount,
            tooltip = root.gameObject.AddComponent<TooltipTrigger>()
        };
    }
}
