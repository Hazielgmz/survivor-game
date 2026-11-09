using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

public static class GameOverPanelGenerator
{
    private const string PrefabPath = "Assets/_Project/Prefabs/UI/GameOverPanel.prefab";
    [MenuItem("Tools/UI/Generate Game Over Panel")]
    public static void Generate()
    {
        if (EditorApplication.isPlaying) throw new System.InvalidOperationException("Sal del modo Play antes de generar el panel.");
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        var scene = EditorSceneManager.OpenScene("Assets/_Project/Scenes/Map1.unity");
        var canvas = Object.FindAnyObjectByType<Canvas>();
        if (canvas == null) throw new System.InvalidOperationException("Map1 no tiene Canvas.");
        var root = Rect("GameOverPanel", null);
        var controller = root.AddComponent<GameOverPanel>();
        var summary = Panel("SummaryPanel", root.transform);
        var options = Panel("OptionsPanel", root.transform);
        Text(summary.transform, "Title", "MORISTE", 170, 64);
        var time = Text(summary.transform, "Time", "Tiempo total: 00:00", 65, 30);
        var level = Text(summary.transform, "Level", "Nivel alcanzado: 1", 10, 30);
        var kills = Text(summary.transform, "Kills", "Bajas: 0", -45, 30);
        var next = Button(summary.transform, "Continuar", -150);
        var menu = Button(options.transform, "Ir al menú", 55);
        var restart = Button(options.transform, "Reiniciar partida", -55);
        var serialized = new SerializedObject(controller);
        Assign(serialized, "summaryPanel", summary); Assign(serialized, "optionsPanel", options);
        Assign(serialized, "timeText", time); Assign(serialized, "levelText", level); Assign(serialized, "killsText", kills);
        Assign(serialized, "continueButton", next); Assign(serialized, "menuButton", menu); Assign(serialized, "restartButton", restart);
        serialized.ApplyModifiedPropertiesWithoutUndo();
        summary.SetActive(false); options.SetActive(false);
        var prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        Object.DestroyImmediate(root);
        var existing = canvas.GetComponentInChildren<GameOverPanel>(true);
        if (existing == null) PrefabUtility.InstantiatePrefab(prefab, canvas.transform);
        EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        Debug.Log("GameOverPanel generado y conectado en Map1.");
    }
    private static void Assign(SerializedObject target, string name, Object value)
        => target.FindProperty(name).objectReferenceValue = value;
    private static GameObject Rect(string name, Transform parent)
    {
        var obj = new GameObject(name, typeof(RectTransform));
        obj.transform.SetParent(parent, false);
        var rect = (RectTransform)obj.transform;
        rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        return obj;
    }
    private static GameObject Panel(string name, Transform parent)
    {
        var obj = Rect(name, parent);
        obj.AddComponent<Image>().color = new Color(0.025f, 0.035f, 0.055f, 0.96f);
        return obj;
    }
    private static TMP_Text Text(Transform parent, string name, string value, float y, float size)
    {
        var obj = Rect(name, parent);
        var rect = (RectTransform)obj.transform;
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = new Vector2(800, 80); rect.anchoredPosition = new Vector2(0, y);
        var text = obj.AddComponent<TextMeshProUGUI>();
        text.font = TMP_Settings.defaultFontAsset; text.text = value; text.fontSize = size;
        text.alignment = TextAlignmentOptions.Center; text.raycastTarget = false;
        return text;
    }
    private static UnityEngine.UI.Button Button(Transform parent, string caption, float y)
    {
        var obj = Rect(caption, parent); var rect = (RectTransform)obj.transform;
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = new Vector2(420, 80); rect.anchoredPosition = new Vector2(0, y);
        var image = obj.AddComponent<Image>(); image.color = new Color(0.22f, 0.27f, 0.36f);
        var button = obj.AddComponent<UnityEngine.UI.Button>(); button.targetGraphic = image;
        var label = Text(obj.transform, "Label", caption, 0, 30);
        ((RectTransform)label.transform).sizeDelta = new Vector2(400, 70);
        return button;
    }
}
