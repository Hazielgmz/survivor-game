using System;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class SurvivorUIStyle
{
    private const string Root = "Assets/_Project/";
    private static readonly Color Ink = ColorOf("151419");
    private static readonly Color Panel = ColorOf("242229");
    private static readonly Color Gold = ColorOf("FFC254");
    private static readonly Color Coral = ColorOf("FF6A57");
    private static readonly Color Cyan = ColorOf("72DAED");
    private static readonly Color Paper = ColorOf("FFF6E9");

    [MenuItem("Tools/UI/Apply Survivor Style")]
    public static void Apply()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Sal de Play Mode antes de aplicar el tema.");

        string[] scenes = { "MainMenu", "BossFinal" };
        foreach (string name in scenes)
        {
            var scene = SceneManager.GetSceneByPath(Root + "Scenes/" + name + ".unity");
            if (scene.isLoaded && scene.isDirty)
                throw new InvalidOperationException("Guarda " + name + " antes de aplicar el tema.");
        }

        var plate = CreatePlate();
        var theme = AssetDatabase.LoadAssetAtPath<UITheme>(Root + "ScriptableObjects/UI/UITheme_Default.asset");
        theme.button = plate;
        theme.slot = plate;
        theme.powerSlot = plate;
        theme.panelColor = Panel;
        theme.headerColor = Ink;
        theme.buttonColor = ColorOf("373038");
        theme.highlightedColor = ColorOf("9B4837");
        theme.pressedColor = ColorOf("5B2928");
        theme.disabledColor = ColorOf("54505A");
        theme.slotColor = Ink;
        theme.powerSlotColor = ColorOf("253744");
        theme.tooltipColor = Ink;
        theme.sliderBackgroundColor = Ink;
        theme.sliderFillColor = Gold;
        theme.textColor = Paper;
        theme.dimTextColor = ColorOf("BCB1AE");
        theme.accentColor = Gold;
        EditorUtility.SetDirty(theme);

        string[] names = { "UIButton", "StatRow", "ItemSlot", "PowerSlot", "HUD", "PauseMenu",
            "GameOverPanel", "LevelUpUI", "ChestRewardUI", "BossEncounterUI", "BossEncounterUI_Map2" };
        foreach (var name in names)
        {
            var path = Root + "Prefabs/UI/" + name + ".prefab";
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                Style(root, theme, plate);
                if (root.TryGetComponentInChildren<LevelUpPanel>(out var levelUp))
                    StyleCards(levelUp, plate);
                if (root.TryGetComponentInChildren<ChestRewardPanel>(out var chest))
                    StyleChestCard(chest, plate);
                if (name == "HUD")
                    StyleHud(root, plate);
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        foreach (string name in scenes)
            StyleScene(name, theme, plate);
        AssetDatabase.SaveAssets();
    }

    private static void StyleScene(string name, UITheme theme, Sprite plate)
    {
        string path = Root + "Scenes/" + name + ".unity";
        var scene = SceneManager.GetSceneByPath(path);
        bool opened = !scene.isLoaded;
        if (opened) scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
        try
        {
            foreach (var root in scene.GetRootGameObjects())
            {
                if (root.GetComponentInChildren<Canvas>(true) == null) continue;
                Style(root, theme, plate);
                if (name == "MainMenu")
                    StyleMenu(root, plate);
                if (name == "BossFinal")
                {
                    StyleHud(root, plate);
                    foreach (var levelUp in root.GetComponentsInChildren<LevelUpPanel>(true))
                        StyleCards(levelUp, plate);
                }
            }
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene))
                throw new InvalidOperationException("Unity no pudo guardar " + name + ".");
        }
        finally { if (opened) EditorSceneManager.CloseScene(scene, true); }
    }

    private static void Style(GameObject root, UITheme theme, Sprite plate)
    {
        foreach (var graphic in root.GetComponentsInChildren<Image>(true))
        {
            var name = graphic.name;
            if ((name == "Fondo" || name.EndsWith("Panel") || name is "Content" or "Header" or "Card")
                && graphic.sprite == null && graphic.color.a > .1f && graphic.color.r < .4f)
                graphic.color = name == "Header" ? Ink : new Color(Panel.r, Panel.g, Panel.b, graphic.color.a);
        }

        foreach (var button in root.GetComponentsInChildren<Button>(true))
        {
            if (button.targetGraphic is not Image image || button.name.StartsWith("Card")) continue;
            if (image.sprite != null && image.sprite != plate)
            {
                var spritePath = AssetDatabase.GetAssetPath(image.sprite);
                if (spritePath.StartsWith("Assets/") || spritePath.StartsWith("Packages/")) continue;
            }
            SetPlate(image, plate);
            image.color = Color.white;
            var colors = button.colors;
            colors.normalColor = button.name.Equals("JUGAR", StringComparison.OrdinalIgnoreCase)
                ? ColorOf("9A392F") : theme.buttonColor;
            colors.highlightedColor = colors.selectedColor = theme.highlightedColor;
            colors.pressedColor = theme.pressedColor;
            colors.disabledColor = theme.disabledColor;
            button.colors = colors;
            button.transition = Selectable.Transition.ColorTint;
        }

        foreach (var text in root.GetComponentsInChildren<TextMeshProUGUI>(true))
        {
            string name = text.name;
            bool title = name is "Title" or "Heading" or "BEST SURVIVOR" || text.fontSize >= 42;
            if (title)
            {
                text.fontStyle |= FontStyles.Bold | FontStyles.Italic;
                text.color = Gold;
                text.characterSpacing = 1.5f;
                if (text.alignment == TextAlignmentOptions.Center && text.rectTransform.rect.height >= 44)
                    Bar(text.rectTransform, "SurvivorUnderline", plate, Coral, 4, 0, .22f, .78f);
            }
            else if (text.GetComponentInParent<Button>(true) != null)
            {
                text.fontStyle |= FontStyles.Bold;
                text.color = Paper;
            }
        }
    }

    private static void StyleHud(GameObject root, Sprite plate)
    {
        foreach (var image in root.GetComponentsInChildren<Image>(true))
        {
            if (image.transform.parent.name is not ("HealthBar" or "ExperienceBar")) continue;
            if (image.name == "Background")
            {
                SetPlate(image, plate);
                image.color = Ink;
                var bar = (RectTransform)image.transform.parent;
                if (bar.name == "HealthBar")
                    bar.sizeDelta = new Vector2(305, 34);
                else
                {
                    bar.anchorMin = bar.anchorMax = new Vector2(.5f, 0);
                    bar.sizeDelta = new Vector2(520, 16);
                    bar.anchoredPosition = new Vector2(0, 24);
                }
            }
            else if (image.name == "Fill")
                image.color = image.transform.parent.name == "HealthBar" ? Coral : Cyan;
        }
        foreach (var text in root.GetComponentsInChildren<TextMeshProUGUI>(true))
        {
            if (text.name is not ("Timer" or "MoneyCounter" or "KillCounter" or "LevelText")) continue;
            text.color = text.name == "LevelText" ? Cyan : Gold;
            text.fontStyle |= FontStyles.Bold;
            Backing(text.rectTransform, plate, new Vector2(8, 3));
            Bar(text.rectTransform, "SurvivorUnderline", plate, text.color, 3, 0, .18f, .82f);
        }
        foreach (var hud in root.GetComponentsInChildren<HudController>(true))
        {
            var health = hud.GetComponentInChildren<TextMeshProUGUI>(true);
            StylePowerStrip((RectTransform)hud.transform, plate, health != null ? health.font : null);
        }
    }

    private static void StyleMenu(GameObject root, Sprite plate)
    {
        foreach (var menu in root.GetComponentsInChildren<MainMenuScreen>(true))
        {
            var title = root.GetComponentsInChildren<TextMeshProUGUI>(true);
            foreach (var text in title)
            {
                if (text.name != "BEST SURVIVOR") continue;
                Backing(text.rectTransform, plate, new Vector2(22, 10));
            }
            if (menu.play.targetGraphic is Image play)
            {
                SetPlate(play, plate);
                var colors = menu.play.colors;
                colors.normalColor = ColorOf("A73B33");
                colors.highlightedColor = colors.selectedColor = ColorOf("D05441");
                menu.play.colors = colors;
                Bar(play.rectTransform, "SurvivorActionEdge", plate, Gold, 4, 3, .035f, .965f);
            }
            if (menu.characterName != null)
                Bar(menu.characterName.rectTransform, "SurvivorCharacterEdge", plate, Cyan, 4, 0, .1f, .9f);
        }
    }

    private static void Backing(RectTransform target, Sprite plate, Vector2 padding)
    {
        if (target.parent is not RectTransform parent || parent.GetComponent<LayoutGroup>() != null) return;
        var image = Bar(parent, "SurvivorBacking_" + target.name, plate, Ink, 1, 0, 0, 1);
        var rect = image.rectTransform;
        rect.anchorMin = target.anchorMin;
        rect.anchorMax = target.anchorMax;
        rect.offsetMin = target.offsetMin - padding;
        rect.offsetMax = target.offsetMax + padding;
        if (rect.GetSiblingIndex() > target.GetSiblingIndex())
            rect.SetSiblingIndex(target.GetSiblingIndex());
    }

    private static void StylePowerStrip(RectTransform hud, Sprite plate, TMP_FontAsset font)
    {
        var strip = Bar(hud, "SurvivorPowerStrip", plate, Ink, 64, 34, 1, 1);
        strip.rectTransform.offsetMin = new Vector2(-248, 34);
        strip.rectTransform.offsetMax = new Vector2(-24, 98);
        var view = strip.GetComponent<HudPowerStrip>();
        if (view == null) view = strip.gameObject.AddComponent<HudPowerStrip>();
        view.icons = new Image[3];
        view.levels = new TMP_Text[3];
        for (int i = 0; i < view.icons.Length; i++)
        {
            float left = i / 3f + .018f;
            float right = (i + 1) / 3f - .018f;
            var slot = Bar(strip.rectTransform, "Power" + i, plate, ColorOf("343440"), 52, 6, left, right);
            var icon = Bar(slot.rectTransform, "Icon", null, Color.white, 31, 18, .5f, .5f);
            icon.rectTransform.sizeDelta = new Vector2(34, 31);
            icon.preserveAspect = true;
            icon.enabled = false;
            var badge = Bar(slot.rectTransform, "Level", null, Ink, 16, 2, .1f, .9f);
            view.icons[i] = icon;
            view.levels[i] = Label(badge.rectTransform, "Text", Gold, 12, font);
            view.levels[i].text = "–";
        }
    }

    private static void StyleCards(LevelUpPanel screen, Sprite plate)
    {
        int count = screen.cards.Length;
        screen.cardCategories = new TMP_Text[count];
        screen.cardRanks = new TMP_Text[count];
        screen.cardNames = new TMP_Text[count];
        screen.cardIcons = new Image[count];
        screen.cardBands = new Image[count];
        StyleCardScreen(screen.heading, plate);
        for (int i = 0; i < count; i++)
        {
            var button = screen.cards[i];
            var colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = colors.selectedColor = ColorOf("FFE4AC");
            colors.pressedColor = ColorOf("E4BC87");
            button.colors = colors;
            (screen.cardBands[i], screen.cardCategories[i], screen.cardIcons[i],
                screen.cardRanks[i], screen.cardNames[i]) =
                StyleCard((RectTransform)button.transform, screen.cardTexts[i], screen.heading.font, plate);
        }
    }

    internal static void StyleChestReward(GameObject root, ChestRewardPanel screen)
    {
        var plate = CreatePlate();
        var theme = AssetDatabase.LoadAssetAtPath<UITheme>(Root + "ScriptableObjects/UI/UITheme_Default.asset");
        Style(root, theme, plate);
        StyleChestCard(screen, plate);
    }

    private static void StyleChestCard(ChestRewardPanel screen, Sprite plate)
    {
        var serialized = new SerializedObject(screen);
        var heading = (TMP_Text)serialized.FindProperty("heading").objectReferenceValue;
        var text = (TMP_Text)serialized.FindProperty("cardText").objectReferenceValue;
        var card = (Image)serialized.FindProperty("cardBackground").objectReferenceValue;
        StyleCardScreen(heading, plate);
        var (band, category, icon, rank, name) = StyleCard(card.rectTransform, text, heading.font, plate);
        serialized.FindProperty("cardBand").objectReferenceValue = band;
        serialized.FindProperty("cardCategory").objectReferenceValue = category;
        serialized.FindProperty("cardIcon").objectReferenceValue = icon;
        serialized.FindProperty("cardRank").objectReferenceValue = rank;
        serialized.FindProperty("cardName").objectReferenceValue = name;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void StyleCardScreen(TMP_Text heading, Sprite plate)
    {
        if (heading.rectTransform.parent is not RectTransform content || content.name != "Content") return;
        CenterCards(content);
        if (content.GetComponent<Image>() is Image surface)
        {
            SetPlate(surface, plate);
            surface.color = Panel;
        }
        var veil = content.parent.GetComponent<Image>();
        if (veil != null) veil.color = new Color(.05f, .045f, .06f, .54f);
    }

    private static (Image band, TMP_Text category, Image icon, TMP_Text rank, TMP_Text name)
        StyleCard(RectTransform rect, TMP_Text text, TMP_FontAsset font, Sprite plate)
    {
        SetPlate(rect.GetComponent<Image>(), plate);
        var band = Bar(rect, "SurvivorCategory", plate, Gold, 37, -41, .035f, .965f, true);
        var category = Label(band.rectTransform, "CategoryLabel", Ink, 19, font);
        var well = Bar(rect, "SurvivorIconWell", plate, Ink, 62, -115, .5f, .5f, true);
        well.rectTransform.sizeDelta = new Vector2(68, 62);
        var icon = Bar(rect, "SurvivorIcon", null, Color.white, 50, -109, .5f, .5f, true);
        icon.transform.SetAsLastSibling();
        icon.rectTransform.sizeDelta = new Vector2(56, 56);
        icon.preserveAspect = true;
        var footer = Bar(rect, "SurvivorRarity", plate, Ink, 35, 3, .035f, .965f);
        var rank = Label(footer.rectTransform, "RarityLabel", Gold, 18, font);
        var nameplate = Bar(rect, "SurvivorName", plate, Ink, 52, -177, .065f, .935f, true);
        var name = Label(nameplate.rectTransform, "PowerName", Paper, 25, font);
        name.enableAutoSizing = true;
        name.fontSizeMin = 15;
        name.fontSizeMax = 25;

        text.rectTransform.offsetMin = new Vector2(18, 44);
        text.rectTransform.offsetMax = new Vector2(-18, -188);
        text.color = Ink;
        text.fontStyle = FontStyles.Normal;
        text.enableAutoSizing = true;
        text.fontSizeMin = 13;
        text.fontSizeMax = 25;
        text.alignment = TextAlignmentOptions.Top;
        text.margin = Vector4.zero;
        return (band, category, icon, rank, name);
    }

    internal static void CenterCards(RectTransform content)
    {
        content.anchorMin = new Vector2(.185f, .135f);
        content.anchorMax = new Vector2(.815f, .865f);
        content.offsetMin = content.offsetMax = Vector2.zero;
    }

    private static TMP_Text Label(RectTransform parent, string name, Color color, float size, TMP_FontAsset font)
    {
        var existing = parent.Find(name);
        var label = existing != null ? existing.GetComponent<TextMeshProUGUI>()
            : new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
        var rect = label.rectTransform;
        rect.SetParent(parent, false);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        label.font = font;
        label.fontSize = size;
        label.fontStyle = FontStyles.Bold | FontStyles.Italic;
        label.alignment = TextAlignmentOptions.Center;
        label.color = color;
        label.raycastTarget = false;
        return label;
    }

    private static Image Bar(RectTransform parent, string name, Sprite sprite, Color color, float height,
        float bottom, float left, float right, bool top = false)
    {
        var existing = parent.Find(name);
        var image = existing != null ? existing.GetComponent<Image>()
            : new GameObject(name, typeof(RectTransform), typeof(Image), typeof(LayoutElement)).GetComponent<Image>();
        var rect = image.rectTransform;
        rect.SetParent(parent, false);
        float y = top ? 1 : 0;
        rect.anchorMin = new Vector2(left, y);
        rect.anchorMax = new Vector2(right, y);
        rect.offsetMin = new Vector2(0, bottom);
        rect.offsetMax = new Vector2(0, bottom + height);
        image.GetComponent<LayoutElement>().ignoreLayout = true;
        image.raycastTarget = false;
        SetPlate(image, sprite);
        image.color = color;
        return image;
    }

    private static void SetPlate(Image image, Sprite sprite)
    {
        image.sprite = sprite;
        image.type = sprite != null ? Image.Type.Sliced : Image.Type.Simple;
    }

    private static Sprite CreatePlate()
    {
        const string path = Root + "Art/UI/SurvivorPlate.png";
        if (AssetDatabase.LoadAssetAtPath<Sprite>(path) is Sprite existing) return existing;
        var texture = new Texture2D(72, 40, TextureFormat.RGBA32, false);
        for (int y = 0; y < texture.height; y++)
        for (int x = 0; x < texture.width; x++)
        {
            int edge = Mathf.Min(Mathf.Min(x, 71 - x), Mathf.Min(y, 39 - y));
            int corner = Mathf.Min(x + 39 - y, 71 - x + y);
            float value = edge < 2 || corner < 12 ? .28f : y < 4 ? .66f : 1f;
            texture.SetPixel(x, y, corner < 9 ? Color.clear : new Color(value, value, value));
        }
        File.WriteAllBytes(path, texture.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(texture);
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.spriteBorder = new Vector4(12, 4, 12, 4);
        importer.filterMode = FilterMode.Point;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    private static Color ColorOf(string hex)
    {
        ColorUtility.TryParseHtmlString("#" + hex, out var color);
        return color;
    }

    private static bool TryGetComponentInChildren<T>(this GameObject root, out T component) where T : Component
    {
        component = root.GetComponentInChildren<T>(true);
        return component != null;
    }
}
