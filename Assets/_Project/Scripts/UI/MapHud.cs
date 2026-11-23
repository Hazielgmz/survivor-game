using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

// Handle Escape after PauseMenu has checked the pause held by the map.
[DefaultExecutionOrder(75)]
internal sealed class MapHud : MonoBehaviour
{
    private const float FrameSize = 252f;
    private const float TopMargin = 36f;
    private const float RightMargin = 24f;
    private const float CounterHeight = 40f;
    private const float PausePanelGap = 12f;
    private const float ChartFraction = .76f;
    private const float RadarSpan = 50f;
    private const float DiscoveryRadius = 14f;
    private const int MinimapSortingOrder = 110;
    private static readonly Color Ink = new Color32(21, 20, 25, 255);
    private static readonly Color Backdrop = new Color32(13, 15, 23, 150);
    private static readonly Color LegendPlate = new Color32(21, 20, 25, 228);
    private static readonly Color Panel = new Color32(36, 34, 41, 255);
    private static readonly Color Border = new Color32(84, 76, 72, 255);
    private static readonly Color Gold = new Color32(255, 194, 84, 255);
    private static readonly Color Cyan = new Color32(114, 218, 237, 255);
    private static readonly Color Paper = new Color32(255, 246, 233, 255);
    private static readonly Color Dim = new Color32(188, 177, 174, 255);

    private readonly Dictionary<MapLandmark, LandmarkPins> discovered = new();
    private readonly Dictionary<MapLandmark.Kind, Texture2D> landmarkArt = new();
    private readonly Vector3[] pausePanelCorners = new Vector3[4];
    private Health player;
    private RunStats run;
    private UITheme theme;
    private MapOverview overview;
    private MapFog fog;
    private Texture2D radar;
    private MapSurface minimap, expandedMap;
    private GameObject overlay, miniPanel;
    private CanvasGroup minimapInput, hudUnderlay;
    private RectTransform pauseStats;
    private bool opened;
    private float previousHudAlpha;
    private float nextDiscovery;
    private Vector2 playerPoint;

    private sealed class MapSurface
    {
        internal RectTransform landmarks;
        internal RectTransform player;
    }

    private struct LandmarkPins
    {
        internal RectTransform mini, full;
        internal Vector2 point;
    }

    internal static void Create(Canvas canvas, Health target, RunStats run, RectTransform kills, RectTransform money)
    {
        var overview = MapOverview.Create(canvas.gameObject.scene);
        if (overview == null) return;

        var root = GameUiLayout.CreateRect("MapHud", canvas.transform);
        var map = root.gameObject.AddComponent<MapHud>();
        var pause = FindAnyObjectByType<PauseMenu>();
        map.player = target;
        map.run = run;
        map.theme = pause != null ? pause.theme : null;
        map.pauseStats = pause != null && pause.statsPanel != null ? pause.statsPanel.transform as RectTransform : null;
        map.overview = overview;
        map.fog = new MapFog();
        map.radar = MapArtwork.Radar();
        var hud = kills.parent.gameObject;
        if (!hud.TryGetComponent(out map.hudUnderlay)) map.hudUnderlay = hud.AddComponent<CanvasGroup>();
        map.Build(root);

        float firstCounter = TopMargin + FrameSize + 10f;
        PlaceCounter(kills, firstCounter);
        PlaceCounter(money, firstCounter + CounterHeight + 8f);
    }

    private static void PlaceCounter(RectTransform text, float top)
    {
        GameUiLayout.Position(text, Vector2.one, Vector2.one,
            new Vector2(-RightMargin - 8f, -top - 3f), new Vector2(FrameSize - 16f, CounterHeight - 6f));
        if (text.parent.Find("SurvivorBacking_" + text.name) is RectTransform backing)
            GameUiLayout.Position(backing, Vector2.one, Vector2.one * .5f,
                new Vector2(-RightMargin - FrameSize * .5f, -top - CounterHeight * .5f), new Vector2(FrameSize, CounterHeight));
    }

    private void Build(RectTransform root)
    {
        var miniFrame = GameUiLayout.CreateRect("Minimap", root);
        var topRight = Vector2.one;
        GameUiLayout.Position(miniFrame, topRight, topRight, new Vector2(-RightMargin, -TopMargin), Vector2.one * FrameSize);
        var minimapCanvas = miniFrame.gameObject.AddComponent<Canvas>();
        minimapCanvas.overrideSorting = true;
        minimapCanvas.sortingOrder = MinimapSortingOrder;
        miniFrame.gameObject.AddComponent<GraphicRaycaster>();
        minimapInput = miniFrame.gameObject.AddComponent<CanvasGroup>();
        minimap = BuildSurface(miniFrame, compact: true);
        miniPanel = miniFrame.gameObject;
        var shortcut = GameUiLayout.CreateRect("OpenMapHint", miniFrame);
        GameUiLayout.Position(shortcut, Vector2.right, Vector2.right, new Vector2(-9f, 9f), new Vector2(31f, 30f));
        GameUiLayout.Surface(shortcut, Ink);
        Label(shortcut, "OpenMapKey", "M", 20, Gold, TextAlignmentOptions.Center, FontStyles.Bold);

        var modal = GameUiLayout.CreateRect("FullMap", root);
        overlay = modal.gameObject;
        GameUiLayout.Surface(modal, Backdrop, raycast: true);
        var header = Label(modal, "Title", "Mapa", 46, Paper, TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
        GameUiLayout.Position(header.rectTransform, Vector2.up, Vector2.up, new Vector2(38f, -14f), new Vector2(340f, 58f));
        var exploration = Label(modal, "Exploration", "Explora para descubrir ubicaciones", 21, Dim, TextAlignmentOptions.MidlineLeft);
        GameUiLayout.Position(exploration.rectTransform, Vector2.up, Vector2.up, new Vector2(40f, -65f), new Vector2(400f, 29f));

        var close = GameUiLayout.CreateRect("CloseMap", modal);
        GameUiLayout.Position(close, topRight, topRight, new Vector2(-38f, -29f), new Vector2(176f, 50f));
        var closeSurface = GameUiLayout.Surface(close, Panel, theme != null ? theme.slot : null, raycast: true);
        var closeButton = close.gameObject.AddComponent<Button>();
        closeButton.targetGraphic = closeSurface;
        var colors = closeButton.colors;
        colors.highlightedColor = new Color32(255, 224, 162, 255);
        closeButton.colors = colors;
        closeButton.onClick.AddListener(Close);
        Label(close, "CloseLabel", "Cerrar  [M]", 23, Paper, TextAlignmentOptions.Center, FontStyles.Bold);

        var holder = GameUiLayout.CreateRect("MapHolder", modal);
        GameUiLayout.Stretch(holder, new Vector2(34f, 34f), new Vector2(-34f, -104f));
        var content = GameUiLayout.CreateRect("MapContent", holder);
        var fitter = content.gameObject.AddComponent<AspectRatioFitter>();
        fitter.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
        fitter.aspectRatio = 1f / ChartFraction;
        var mapFrame = GameUiLayout.CreateRect("MapFrame", content);
        mapFrame.anchorMax = new Vector2(ChartFraction, 1f);
        expandedMap = BuildSurface(mapFrame, compact: false);
        BuildLegend(content);
        overlay.SetActive(false);
        miniPanel.SetActive(false);
    }

    private void BuildLegend(RectTransform content)
    {
        var legend = GameUiLayout.CreateRect("Legend", content);
        legend.anchorMin = new Vector2(ChartFraction, .57f);
        legend.offsetMin = new Vector2(10f, 0f);
        GameUiLayout.Surface(legend, LegendPlate);
        var entries = new (MapLandmark.Kind kind, string label)[]
        {
            (MapLandmark.Kind.Chest, "Cofre de pago"), (MapLandmark.Kind.FreeChest, "Cofre gratis"),
            (MapLandmark.Kind.Jackpot, "Jackpot"), (MapLandmark.Kind.Blessing, "Bendición"),
            (MapLandmark.Kind.Boss, "Jefe"), (MapLandmark.Kind.Portal, "Portal")
        };
        for (int i = 0; i < entries.Length; i++)
        {
            var entry = entries[i];
            var cell = GameUiLayout.CreateRect(entry.kind.ToString(), legend);
            cell.anchorMin = new Vector2(0f, 1f - (i + 1) / (float)entries.Length);
            cell.anchorMax = new Vector2(1f, 1f - i / (float)entries.Length);
            cell.offsetMin = Vector2.zero;
            cell.offsetMax = Vector2.zero;
            var icon = CreateLandmarkPin(cell, LandmarkIcon(entry.kind), 28f);
            GameUiLayout.Position(icon, new Vector2(0f, .5f), new Vector2(0f, .5f), new Vector2(12f, 0f), Vector2.one * 28f);
            var label = Label(cell, "Label", entry.label, 22, Paper, TextAlignmentOptions.MidlineLeft);
            GameUiLayout.Stretch(label.rectTransform, new Vector2(50f, 2f), new Vector2(-9f, -2f));
            label.enableAutoSizing = true;
            label.fontSizeMin = 11;
            label.fontSizeMax = 22;
        }
    }

    private MapSurface BuildSurface(RectTransform frame, bool compact)
    {
        if (!compact) GameUiLayout.Surface(frame, Border);
        var area = GameUiLayout.CreateRect(compact ? "Radar" : "TerrainImage", frame);
        if (!compact) GameUiLayout.Stretch(area, Vector2.one * 3f, Vector2.one * -3f);
        var art = area.gameObject.AddComponent<RawImage>();
        art.texture = compact ? radar : overview.Texture;
        art.raycastTarget = compact;
        if (compact)
        {
            var button = area.gameObject.AddComponent<Button>();
            button.targetGraphic = art;
            button.transition = Selectable.Transition.None;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            button.onClick.AddListener(Open);
        }
        area.gameObject.AddComponent<RectMask2D>();
        if (!compact)
        {
            var fogLayer = GameUiLayout.CreateRect("Unexplored", area).gameObject.AddComponent<RawImage>();
            fogLayer.texture = fog.Texture;
            fogLayer.raycastTarget = false;
        }

        var surface = new MapSurface { landmarks = GameUiLayout.CreateRect("Landmarks", area) };
        var playerPin = GameUiLayout.CreateRect("PlayerPosition", area);
        playerPin.sizeDelta = Vector2.one * (compact ? 12f : 17f);
        playerPin.localRotation = Quaternion.Euler(0f, 0f, 45f);
        GameUiLayout.Surface(playerPin, Ink);
        var playerCenter = GameUiLayout.CreateRect("PlayerCenter", playerPin);
        GameUiLayout.Stretch(playerCenter, Vector2.one * 2f, Vector2.one * -2f);
        GameUiLayout.Surface(playerCenter, Cyan);
        surface.player = playerPin;

        if (compact)
        {
            AddCompassLabel(area, "N", new Vector2(.5f, .92f), 15, Gold);
            AddCompassLabel(area, "E", new Vector2(.92f, .5f), 13, Dim);
            AddCompassLabel(area, "S", new Vector2(.5f, .08f), 13, Dim);
            AddCompassLabel(area, "O", new Vector2(.08f, .5f), 13, Dim);
        }
        else AddCompassLabel(area, "N", new Vector2(.035f, .965f), 21, Paper);
        return surface;
    }

    private void AddCompassLabel(RectTransform area, string direction, Vector2 anchor, int size, Color color)
    {
        var badge = GameUiLayout.CreateRect("Compass" + direction, area);
        GameUiLayout.Position(badge, anchor, Vector2.one * .5f, Vector2.zero, Vector2.one * (size + 6f));
        GameUiLayout.Surface(badge, Ink);
        Label(badge, "Direction", direction, size, color, TextAlignmentOptions.Center, FontStyles.Bold);
    }

    private TMP_Text Label(RectTransform parent, string name, string value, int size, Color color,
        TextAlignmentOptions alignment, FontStyles style = FontStyles.Normal)
    {
        var text = GameUiLayout.Text(GameUiLayout.CreateRect(name, parent), theme, size, color, alignment, style);
        text.text = value;
        return text;
    }

    private bool CanView => player != null && !player.IsDead && (run == null || !run.IsStopped) && !MapTransition.IsActive;

    private void Update()
    {
        if (overview == null) return;
        overview.RestoreTexture();
        if (!fog.HasTerrainPreview && overview.Ready) fog.SetTerrainPreview(overview.Texture);
        if (!CanView) Close();
#if ENABLE_INPUT_SYSTEM
        var keyboard = Keyboard.current;
        bool toggle = keyboard != null && keyboard.mKey.wasPressedThisFrame;
        bool escape = keyboard != null && keyboard.escapeKey.wasPressedThisFrame;
#else
        bool toggle = Input.GetKeyDown(KeyCode.M);
        bool escape = Input.GetKeyDown(KeyCode.Escape);
#endif
        if (opened && (toggle || escape)) Close();
        else if (toggle) Open();

        bool showMini = !opened && CanView;
        if (miniPanel.activeSelf != showMini) miniPanel.SetActive(showMini);
        minimapInput.blocksRaycasts = showMini && !PauseManager.IsPaused;
    }

    private void LateUpdate()
    {
        if (overview == null || player == null) return;
        if (miniPanel.activeSelf) LayoutMinimap();
        Vector3 position = player.transform.position;
        playerPoint = overview.MapPoint(position);
        PlacePin(minimap.player, Vector2.one * .5f);
        PlacePin(expandedMap.player, new Vector2(Mathf.Clamp01(playerPoint.x), Mathf.Clamp01(playerPoint.y)));

        if (!PauseManager.IsPaused && CanView && Time.unscaledTime >= nextDiscovery)
        {
            nextDiscovery = Time.unscaledTime + .15f;
            DiscoverLocations(position);
        }
        RefreshRadar();
    }

    private void LayoutMinimap()
    {
        var frame = (RectTransform)miniPanel.transform;
        float size = FrameSize;
        float top = TopMargin;
        float right = RightMargin;
        if (pauseStats != null && pauseStats.gameObject.activeInHierarchy)
        {
            var parent = (RectTransform)frame.parent;
            pauseStats.GetWorldCorners(pausePanelCorners);
            Vector3 bottomLeft = parent.InverseTransformPoint(pausePanelCorners[0]);
            Vector3 topRight = parent.InverseTransformPoint(pausePanelCorners[2]);
            float frameRight = parent.rect.xMax - RightMargin;
            if (bottomLeft.x < frameRight + PausePanelGap && topRight.x > frameRight - FrameSize - PausePanelGap)
            {
                float above = parent.rect.yMax - TopMargin - topRight.y - PausePanelGap;
                if (above < FrameSize)
                {
                    size = above;
                    if (above < 120f)
                    {
                        float below = bottomLeft.y - parent.rect.yMin - PausePanelGap * 2f;
                        float left = bottomLeft.x - parent.rect.xMin - RightMargin - PausePanelGap;
                        if (left >= FrameSize)
                        {
                            right = parent.rect.xMax - bottomLeft.x + PausePanelGap;
                            size = FrameSize;
                        }
                        else if (below > above)
                        {
                            top = parent.rect.yMax - bottomLeft.y + PausePanelGap;
                            size = below;
                        }
                    }
                }
            }
        }

        var position = new Vector2(-right, -top);
        var dimensions = Vector2.one * Mathf.Clamp(size, 0f, FrameSize);
        if (frame.anchoredPosition != position) frame.anchoredPosition = position;
        if (frame.sizeDelta != dimensions) frame.sizeDelta = dimensions;
    }

    private void DiscoverLocations(Vector3 position)
    {
        float range = Mathf.Min(DiscoveryRadius, overview.Span * .23f);
        fog.Reveal(playerPoint, range / overview.Span);
        foreach (MapLandmark landmark in MapLandmark.Active)
        {
            if (landmark.gameObject.scene != gameObject.scene || !landmark.Available || discovered.ContainsKey(landmark))
                continue;

            Vector3 offset = landmark.transform.position - position;
            offset.y = 0f;
            if (offset.sqrMagnitude > range * range) continue;
            RevealLandmark(landmark);
        }
    }

    private void RevealLandmark(MapLandmark landmark)
    {
        Texture2D texture = LandmarkIcon(landmark.Icon);
        Vector2 point = overview.MapPoint(landmark.transform.position);
        var pins = new LandmarkPins
        {
            mini = CreateLandmarkPin(minimap.landmarks, texture, 23f),
            full = CreateLandmarkPin(expandedMap.landmarks, texture, 35f),
            point = point
        };
        PlacePin(pins.full, point);
        discovered.Add(landmark, pins);
    }

    private Texture2D LandmarkIcon(MapLandmark.Kind kind)
    {
        if (landmarkArt.TryGetValue(kind, out Texture2D texture)) return texture;
        texture = MapArtwork.Icon(kind);
        landmarkArt.Add(kind, texture);
        return texture;
    }

    private static RectTransform CreateLandmarkPin(RectTransform parent, Texture texture, float size)
    {
        var pin = GameUiLayout.CreateRect(texture.name, parent);
        pin.sizeDelta = Vector2.one * size;
        var image = pin.gameObject.AddComponent<RawImage>();
        image.texture = texture;
        image.raycastTarget = false;
        return pin;
    }

    private Vector2 RadarOffset(Vector2 point) => (point - playerPoint) * (overview.Span / RadarSpan);

    private void RefreshRadar()
    {
        Vector2 center = Vector2.one * .5f;
        foreach (var entry in discovered)
        {
            var pins = entry.Value;
            bool available = entry.Key != null && entry.Key.Available;
            if (pins.full.gameObject.activeSelf != available) pins.full.gameObject.SetActive(available);
            Vector2 offset = RadarOffset(pins.point);
            bool visible = available && RadarExtent(offset) <= .45f;
            if (pins.mini.gameObject.activeSelf != visible) pins.mini.gameObject.SetActive(visible);
            if (visible) PlacePin(pins.mini, center + offset);
        }
    }

    private static float RadarExtent(Vector2 offset) => Mathf.Max(Mathf.Abs(offset.x), Mathf.Abs(offset.y));

    private void Open()
    {
        if (overview == null || opened || !CanView || PauseManager.IsPaused || !overview.Ready) return;
        opened = true;
        transform.SetAsLastSibling();
        miniPanel.SetActive(false);
        overlay.SetActive(true);
        previousHudAlpha = hudUnderlay.alpha;
        hudUnderlay.alpha = 0f;
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
        PauseManager.Request(this);
    }

    private void Close()
    {
        if (!opened) return;
        opened = false;
        overlay.SetActive(false);
        if (hudUnderlay != null) hudUnderlay.alpha = previousHudAlpha;
        PauseManager.Release(this);
    }

    private static void PlacePin(RectTransform pin, Vector2 point)
    {
        if (pin.anchorMin == point && pin.anchorMax == point) return;
        pin.anchorMin = pin.anchorMax = point;
        pin.anchoredPosition = Vector2.zero;
    }

    private void OnDisable() => Close();

    private void OnDestroy()
    {
        if (overview != null) overview.Dispose();
        if (fog != null) Destroy(fog.Texture);
        if (radar != null) Destroy(radar);
        foreach (Texture2D texture in landmarkArt.Values) Destroy(texture);
    }
}
