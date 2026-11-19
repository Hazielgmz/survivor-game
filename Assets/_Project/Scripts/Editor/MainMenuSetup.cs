using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public static class MainMenuSetup
{
    private const string Root = "Assets/_Project/";
    private const string ScenePath = Root + "Scenes/MainMenu.unity";
    private static readonly Color Panel = new(0.063f, 0.071f, 0.086f);
    private static readonly Color ButtonColor = new(0.11f, 0.13f, 0.16f);
    private static readonly Color Accent = new(0.61f, 0.85f, 0.87f);

    [MenuItem("Tools/Menu/Build Best Survivor")]
    public static void Build()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        var scene = EditorSceneManager.OpenScene(ScenePath);
        var previous = scene.GetRootGameObjects().FirstOrDefault(obj => obj.name == "Best Survivor Menu");
        if (previous != null) Object.DestroyImmediate(previous);

        var root = new GameObject("Best Survivor Menu", typeof(RectTransform), typeof(Canvas),
            typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(MainMenuScreen));
        root.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = root.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1200, 675);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

        var background = Full("Fondo", root.transform);
        background.gameObject.AddComponent<Image>().color = Color.black;
        var menu = root.GetComponent<MainMenuScreen>();
        menu.home = Full("Inicio", root.transform).gameObject;
        var home = menu.home.transform;
        Label(home, "BEST SURVIVOR", 0, 231, 800, 90, 67, true);
        menu.portrait = Box(home, "Retrato", 0, 38, 167, 195, Color.white);
        menu.portrait.preserveAspect = true;
        menu.portrait.raycastTarget = false;
        menu.portrait.sprite = AssetDatabase.LoadAllAssetsAtPath(Root +
            "Art/Sprites/Characters/MaleAdventurer/Idle/idle_right_down.png")
            .OfType<Sprite>().First(s => s.name.EndsWith("_0"));
        menu.playableCharacter = AssetDatabase.LoadAssetAtPath<CharacterData>(Root + "ScriptableObjects/Characters/MaleAdventurer.asset");
        menu.fireCharacter = AssetDatabase.LoadAssetAtPath<CharacterData>(Root + "ScriptableObjects/Characters/FireAdventurer.asset");
        menu.characterName = Label(home, "Mago de agua", 0, -96, 240, 52, 22);
        Action(home, "‹", -145, 38, 48, 50, menu.Previous, 30);
        Action(home, "›", 145, 38, 48, 50, menu.Next, 30);
        menu.play = Action(home, "JUGAR", 0, -159, 230, 62, menu.Play, 28);
        menu.play.image.color = new Color(0.09f, 0.30f, 0.35f);

        var left = Rect("Navegación", home, 0, 0, 0, 0);
        left.anchorMin = left.anchorMax = Vector2.zero;
        Action(left, "Ajustes", 124, 190, 168, 38, menu.ShowOptions);
        Action(left, "Logros", 124, 143, 168, 38, menu.ShowAchievements);
        Action(left, "Créditos", 124, 96, 168, 38, menu.ShowCredits);
        Action(left, "Salir", 124, 49, 168, 38, menu.Quit);

        var card = Box(home, "Récords", 0, 0, 270, 218, Panel).rectTransform;
        card.anchorMin = card.anchorMax = new Vector2(1, 0.5f);
        card.anchoredPosition = new Vector2(-171, -4);
        Label(card, "Mis mejores partidas", 0, 76, 256, 35, 23, true);
        Label(card, "Mayor número de bajas", 0, 25, 246, 28, 18);
        menu.kills = Label(card, "—", 0, -3, 246, 30, 25, true);
        menu.kills.color = Accent;
        Label(card, "Mayor tiempo sobrevivido", 0, -49, 246, 28, 18);
        menu.time = Label(card, "—:—", 0, -79, 246, 30, 25, true);
        menu.time.color = Accent;

        menu.achievements = Full("Logros", root.transform).gameObject;
        var page = menu.achievements.transform;
        Label(page, "Logros", 0, 270, 720, 60, 42, true);
        menu.achievementRows = new TMP_Text[RunRecords.Achievements.Length];
        for (int i = 0; i < menu.achievementRows.Length; i++)
        {
            var tile = Box(page, "Logro " + (i + 1), i < 5 ? -252 : 252, 186 - 88 * (i % 5), 474, 72, Panel);
            menu.achievementRows[i] = Label(tile.transform, "", 0, 0, 444, 64, 17);
            menu.achievementRows[i].alignment = TextAlignmentOptions.MidlineLeft;
        }
        Action(page, "Volver", 0, -280, 150, 42, menu.Back);

        menu.credits = Full("Créditos", root.transform).gameObject;
        page = menu.credits.transform;
        var creditsTitle = Label(page, "Créditos", 0, 130, 720, 70, 44, true);
        var creditsText = Label(page, "Desarrollado por\nHaziel Gomez y Antonio Mogollon\n\nAgradecemos al Dr. Morales Acevedo Omar Alejandro\npor enseñarnos a desarrollar en Unity.", 0, -12, 830, 188, 24);
        var creditsBack = Action(page, "Volver", 0, -155, 150, 42, menu.Back);
        LayoutCredits(page, creditsTitle, creditsText, (RectTransform)creditsBack.transform);

        menu.options = Full("Ajustes", root.transform).gameObject;
        var pausePrefab = AssetDatabase.LoadAssetAtPath<PauseMenu>(Root + "Prefabs/UI/PauseMenu.prefab");
        var cloned = Object.Instantiate(pausePrefab.optionsPanel, menu.options.transform, false);
        var optionsRect = (RectTransform)cloned.transform;
        optionsRect.anchorMin = optionsRect.anchorMax = optionsRect.pivot = new Vector2(.5f, .5f);
        optionsRect.anchoredPosition = Vector2.zero;
        optionsRect.localScale = Vector3.one * 0.78f;
        var originalBack = cloned.GetComponentsInChildren<Button>(true).FirstOrDefault(b => b.name == pausePrefab.backButton.name);
        if (originalBack != null)
        {
            originalBack.onClick = new Button.ButtonClickedEvent();
            UnityEventTools.AddPersistentListener(originalBack.onClick, menu.Back);
        }
        else Action(menu.options.transform, "Volver", 0, -292, 150, 38, menu.Back);
        cloned.SetActive(true);
        menu.options.SetActive(false);
        menu.credits.SetActive(false);
        menu.achievements.SetActive(false);

        if (Object.FindAnyObjectByType<EventSystem>() == null)
            new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene))
            throw new System.InvalidOperationException("No se pudo guardar MainMenu.");
        Debug.Log("Menú BEST SURVIVOR guardado.");
    }

    private static void LayoutCredits(Transform page, TMP_Text title, TMP_Text text, RectTransform back)
    {
        var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(Root + "Art/UI/Tinos-Regular SDF.asset");
        var university = AssetDatabase.LoadAssetAtPath<Sprite>(Root + "Art/UI/UAT-Logo-Blanco.png");
        var engineering = AssetDatabase.LoadAssetAtPath<Sprite>(Root + "Art/UI/Facultad-Ingenieria-Tampico-Logo-Blanco.png");
        if (font == null || university == null || engineering == null)
            throw new System.InvalidOperationException("Faltan los recursos institucionales de Créditos.");

        title.rectTransform.anchoredPosition = new Vector2(0f, 234f);
        text.rectTransform.anchoredPosition = new Vector2(0f, -66f);
        text.font = font;
        back.anchoredPosition = new Vector2(0f, -210f);

        var previous = page.Find("UAT y Facultad de Ingeniería Tampico");
        if (previous != null) Object.DestroyImmediate(previous.gameObject);

        var existingName = page.Find("Nombre de la universidad");
        var universityName = existingName != null ? existingName.GetComponent<TMP_Text>()
            : Label(page, "UNIVERSIDAD\nAUTÓNOMA DE\nTAMAULIPAS", 0f, 117f, 334f, 106f, 30);
        universityName.gameObject.name = "Nombre de la universidad";
        universityName.font = font;
        universityName.color = Color.white;

        InstitutionLogo(page, "Logotipo UAT", university, -278f, 186f);
        InstitutionLogo(page, "Logotipo Facultad de Ingeniería Tampico", engineering, 284f, 208f);
    }

    private static void InstitutionLogo(Transform page, string name, Sprite sprite, float x, float width)
    {
        float height = width * sprite.rect.height / sprite.rect.width;
        var existing = page.Find(name);
        var image = existing != null ? existing.GetComponent<Image>()
            : Box(page, name, x, 117f, width, height, Color.white);
        image.sprite = sprite;
        image.preserveAspect = true;
        image.raycastTarget = false;
    }

    private static RectTransform Rect(string name, Transform parent, float x, float y, float width, float height)
    {
        var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.sizeDelta = new Vector2(width, height);
        rect.anchoredPosition = new Vector2(x, y);
        return rect;
    }

    private static RectTransform Full(string name, Transform parent)
    {
        var rect = Rect(name, parent, 0, 0, 0, 0);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        return rect;
    }

    private static Image Box(Transform parent, string name, float x, float y, float width, float height, Color color)
    {
        var image = Rect(name, parent, x, y, width, height).gameObject.AddComponent<Image>();
        image.color = color;
        return image;
    }

    private static TMP_Text Label(Transform parent, string value, float x, float y, float width, float height, int size, bool bold = false)
    {
        var label = Rect(value, parent, x, y, width, height).gameObject.AddComponent<TextMeshProUGUI>();
        label.text = value;
        label.font = TMP_Settings.defaultFontAsset;
        label.color = Color.white;
        label.fontSize = size;
        label.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal;
        label.alignment = TextAlignmentOptions.Center;
        label.raycastTarget = false;
        return label;
    }

    private static Button Action(Transform parent, string value, float x, float y, float width, float height, UnityAction handler, int size = 19)
    {
        var image = Box(parent, value, x, y, width, height, ButtonColor);
        var button = image.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        Label(image.transform, value, 0, 0, width, height, size, true);
        UnityEventTools.AddPersistentListener(button.onClick, handler);
        return button;
    }
}
