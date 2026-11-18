using UnityEngine;

public sealed class ChestItemInventoryView : MonoBehaviour
{
    private readonly Vector3[] corners = new Vector3[4];
    private Vector2 scroll;
    private PlayerInventory inventory;
    private GUIStyle labelStyle, headingStyle;

    private void OnGUI()
    {
        if (!PauseManager.IsPaused) return;
        var pauseMenu = FindAnyObjectByType<PauseMenu>();
        if (pauseMenu == null || !pauseMenu.inventoryPanel.isActiveAndEnabled ||
            !pauseMenu.content.activeInHierarchy || pauseMenu.overlayBlocker.activeInHierarchy) return;
        if (inventory == null) inventory = FindAnyObjectByType<PlayerInventory>();
        if (inventory == null || inventory.ChestItems.Count == 0) return;

        var panel = (RectTransform)pauseMenu.inventoryPanel.transform;
        var grid = pauseMenu.inventoryPanel.itemsGrid;
        var slots = grid.childCount > 0 ? (RectTransform)grid.GetChild(0) : (RectTransform)grid;
        var canvas = panel.GetComponentInParent<Canvas>().rootCanvas;
        var camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        var bounds = ScreenRect(panel, camera);
        float scale = bounds.width / panel.rect.width;
        float padding = 24f * scale;
        float top = ScreenRect(slots, camera).yMax + padding;
        var area = Rect.MinMaxRect(bounds.xMin + padding, top, bounds.xMax - padding, bounds.yMax - padding);
        if (area.width <= 0 || area.height <= 0) return;

        labelStyle ??= new GUIStyle(GUI.skin.label) { wordWrap = true };
        headingStyle ??= new GUIStyle(labelStyle) { fontStyle = FontStyle.Bold };
        labelStyle.fontSize = headingStyle.fontSize = Mathf.Max(12, Mathf.RoundToInt(20f * scale));
        GUILayout.BeginArea(area);
        GUILayout.Label("Objetos de cofres", headingStyle);
        scroll = GUILayout.BeginScrollView(scroll);
        foreach (var entry in inventory.ChestItems)
        {
            var data = entry.data;
            if (data == null) continue;

            GUILayout.BeginHorizontal();
            if (data.icon != null) DrawIcon(data.icon, 44f * scale);
            GUILayout.Label($"{data.displayName} · {data.rarity} · {entry.count}/{data.maxCopies}\n{data.description}", labelStyle);
            GUILayout.EndHorizontal();
            GUILayout.Space(6f * scale);
        }
        GUILayout.EndScrollView();
        GUILayout.EndArea();
    }

    private Rect ScreenRect(RectTransform rect, Camera camera)
    {
        rect.GetWorldCorners(corners);
        var bottomLeft = RectTransformUtility.WorldToScreenPoint(camera, corners[0]);
        var topRight = RectTransformUtility.WorldToScreenPoint(camera, corners[2]);
        return Rect.MinMaxRect(bottomLeft.x, Screen.height - topRight.y,
            topRight.x, Screen.height - bottomLeft.y);
    }

    private static void DrawIcon(Sprite icon, float size)
    {
        var destination = GUILayoutUtility.GetRect(size, size, GUILayout.ExpandWidth(false));
        if (Event.current.type != EventType.Repaint) return;

        // Chest icons are standalone sprites. Use UVs so transparent padding stays intact.
        var texture = icon.texture;
        var uv = icon.rect;
        GUI.DrawTextureWithTexCoords(destination, texture,
            new Rect(uv.x / texture.width, uv.y / texture.height, uv.width / texture.width, uv.height / texture.height));
    }
}
