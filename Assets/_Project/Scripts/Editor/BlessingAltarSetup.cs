using System;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Button = UnityEngine.UI.Button;
using HorizontalLayoutGroup = UnityEngine.UI.HorizontalLayoutGroup;
using Image = UnityEngine.UI.Image;
using Object = UnityEngine.Object;

public static class BlessingAltarSetup
{
    private const string Root = "Assets/_Project/";
    private const string Props = Root + "Art/Environment/Props";
    private const string AltarPath = Root + "Prefabs/Environment/BlessingAltar.prefab";
    private const string PanelPath = Root + "Prefabs/UI/BlessingAltarUI.prefab";
    private static readonly Color Ink = new Color(.083f, .075f, .098f);
    private static readonly Color Ivory = new Color(.99f, .96f, .90f);

    [MenuItem("Tools/Maps/Install Blessing Altars")]
    public static void Install()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Sal de Play antes de instalar los altares.");

        var altar = AssetDatabase.LoadAssetAtPath<GameObject>(AltarPath) ?? BuildAltar();
        var panel = AssetDatabase.LoadAssetAtPath<GameObject>(PanelPath) ?? BuildUI();
        foreach (string map in new[] { "Map1", "Map2" })
        {
            string path = Root + "Scenes/" + map + ".unity";
            var scene = SceneManager.GetSceneByPath(path);
            bool opened = !scene.isLoaded;
            if (opened) scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
            try
            {
                if (scene.isDirty) throw new InvalidOperationException($"Guarda {map} antes de instalar los altares.");
                InstallInScene(scene, altar, panel);
                EditorSceneManager.MarkSceneDirty(scene);
                if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException($"No se pudo guardar {map}.");
            }
            finally { if (opened && !scene.isDirty) EditorSceneManager.CloseScene(scene, true); }
        }

        var rune = AssetDatabase.LoadAssetAtPath<ChestItemData>(Root + "ScriptableObjects/Objects/Runa_del_altar.asset");
        if (rune != null)
        {
            rune.description = "Carga de altares de bendición +30% y descarga a mitad de velocidad por copia.";
            EditorUtility.SetDirty(rune);
            AssetDatabase.SaveAssetIfDirty(rune);
        }
    }

    private static void InstallInScene(Scene scene, GameObject altar, GameObject panel)
    {
        T Find<T>() where T : Component => scene.GetRootGameObjects()
            .SelectMany(root => root.GetComponentsInChildren<T>(true)).SingleOrDefault();
        var terrain = Find<Terrain>();
        var level = Find<LevelUpPanel>();
        var canvas = level != null ? level.GetComponentInParent<Canvas>(true) : null;
        if (terrain == null || canvas == null || canvas.GetComponent<UnityEngine.UI.GraphicRaycaster>() == null ||
            Find<UnityEngine.EventSystems.EventSystem>() == null)
            throw new InvalidOperationException($"{scene.name}: falta Terrain, Canvas o EventSystem.");
        var ui = Find<BlessingAltarUI>();
        if (ui == null)
        {
            var uiRoot = (GameObject)PrefabUtility.InstantiatePrefab(panel, scene);
            uiRoot.transform.SetParent(canvas.transform, false);
            ui = uiRoot.GetComponent<BlessingAltarUI>();
        }
        var spawner = Find<BlessingAltarSpawner>();
        if (spawner == null)
        {
            var root = new GameObject("BlessingAltars");
            SceneManager.MoveGameObjectToScene(root, scene);
            root.transform.SetParent(scene.GetRootGameObjects().Single(go => go.name == "Managers").transform, false);
            spawner = root.AddComponent<BlessingAltarSpawner>();
        }
        var serialized = new SerializedObject(spawner);
        Set(serialized, "altarPrefab", altar.GetComponent<BlessingAltar>());
        Set(serialized, "ui", ui);
        Set(serialized, "terrain", terrain);
        Set(serialized, "chests", Find<ChestSpawner>());
        Set(serialized, "bossAltar", Find<MinotaurAltar>());
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    private static GameObject BuildAltar()
    {
        if (!AssetDatabase.IsValidFolder(Props)) AssetDatabase.CreateFolder(Root + "Art/Environment", "Props");
        var shaft = MeshAsset("BlessingAltarStone", 4, new[] { (.01f, 1.08f), (.14f, 1.14f), (1.34f, .75f), (1.45f, .62f) });
        var trim = MeshAsset("BlessingAltarTrim", 4, new[] { (0f, .94f), (.13f, 1f), (.86f, .88f), (1f, .75f) });
        var gem = MeshAsset("BlessingAltarCrystal", 6, new[] { (0f, 0f), (.24f, .29f), (.66f, .23f), (.93f, 0f) });
        var stone = MaterialAsset("BlessingAltarSandstone", new Color(.65f, .52f, .34f), .15f);
        var bronze = MaterialAsset("BlessingAltarBronze", new Color(.68f, .38f, .17f), .32f, .32f);
        var dark = MaterialAsset("BlessingAltarDarkMetal", new Color(.13f, .15f, .18f), .38f, .35f);
        var crystalMaterial = MaterialAsset("BlessingAltarCrystal", Color.cyan, .62f, .16f, emission: true);
        var ringMaterial = MaterialAsset("BlessingAltarRing", Color.white, 0f, unlit: true);
        var root = new GameObject("BlessingAltar");
        root.transform.localScale = Vector3.one * .7f;
        try
        {
            var collider = root.AddComponent<BoxCollider>();
            collider.center = Vector3.up * .7f;
            collider.size = new Vector3(1.52f, 1.4f, 1.52f);
            Piece("Sandstone", shaft, stone, Vector3.zero, Vector3.one);
            Piece("Bronze plinth", trim, bronze, Vector3.zero, new Vector3(1.3f, .23f, 1.3f));
            Piece("Crown", trim, dark, Vector3.up * 1.33f, new Vector3(.77f, .23f, .77f));
            for (int i = 0; i < 4; i++)
            {
                float angle = (i * 90f + 45f) * Mathf.Deg2Rad;
                var corner = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                Piece("Bronze footing", trim, bronze, corner * .87f, new Vector3(.43f, .59f, .43f));
                Piece("Crown bracket", trim, dark, corner * .48f + Vector3.up * 1.46f, new Vector3(.28f, .27f, .28f));
                Piece("Bronze inlay", trim, bronze, corner * .34f + Vector3.up * 1.57f, new Vector3(.12f, .07f, .12f));
            }
            var crystal = Piece("Floating crystal", gem, crystalMaterial, Vector3.up * 1.84f, Vector3.one);
            var ringObject = new GameObject("Charge radius");
            ringObject.transform.SetParent(root.transform, false);
            var ring = ringObject.AddComponent<LineRenderer>();
            ring.loop = true;
            ring.useWorldSpace = true;
            ring.widthMultiplier = .06f;
            ring.alignment = LineAlignment.TransformZ;
            ring.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            ring.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            ring.sharedMaterial = ringMaterial;
            ring.enabled = false;
            var component = root.AddComponent<BlessingAltar>();
            var so = new SerializedObject(component);
            Set(so, "crystal", crystal);
            Set(so, "ring", ring);
            so.ApplyModifiedPropertiesWithoutUndo();
            return PrefabUtility.SaveAsPrefabAsset(root, AltarPath);

            MeshRenderer Piece(string name, Mesh mesh, Material material, Vector3 position, Vector3 scale)
            {
                var part = new GameObject(name);
                part.transform.SetParent(root.transform, false);
                part.transform.localPosition = position;
                part.transform.localScale = scale;
                part.AddComponent<MeshFilter>().sharedMesh = mesh;
                var renderer = part.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = material;
                return renderer;
            }
        }
        finally { Object.DestroyImmediate(root); }
    }

    private static Mesh MeshAsset(string name, int sides, (float height, float radius)[] rings)
    {
        string path = Props + "/" + name + ".asset";
        var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (existing != null) return existing;
        var vertices = new System.Collections.Generic.List<Vector3>();
        var triangles = new System.Collections.Generic.List<int>();
        Vector3 Point((float height, float radius) ring, int side)
        {
            float angle = Mathf.PI / sides + side * 2f * Mathf.PI / sides;
            return new Vector3(ring.radius * Mathf.Cos(angle), ring.height, ring.radius * Mathf.Sin(angle));
        }
        void Face(Vector3 a, Vector3 b, Vector3 c)
        {
            if (Vector3.Cross(b - a, c - a).sqrMagnitude < .000001f) return;
            int start = vertices.Count;
            vertices.Add(a); vertices.Add(b); vertices.Add(c);
            triangles.Add(start); triangles.Add(start + 1); triangles.Add(start + 2);
        }
        for (int i = 0; i < sides; i++)
        {
            int next = (i + 1) % sides;
            for (int row = 0; row < rings.Length - 1; row++)
            {
                var lower = rings[row];
                var upper = rings[row + 1];
                Face(Point(lower, i), Point(upper, i), Point(upper, next));
                Face(Point(lower, i), Point(upper, next), Point(lower, next));
            }
            Face(Vector3.up * rings[0].height, Point(rings[0], i), Point(rings[0], next));
            var top = rings[rings.Length - 1];
            Face(Vector3.up * top.height, Point(top, next), Point(top, i));
        }
        var mesh = new Mesh { name = name };
        mesh.SetVertices(vertices);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        AssetDatabase.CreateAsset(mesh, path);
        return mesh;
    }

    private static Material MaterialAsset(string name, Color color, float smoothness, float metallic = 0f,
        bool emission = false, bool unlit = false)
    {
        string path = Root + "Art/Materials/" + name + ".mat";
        var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (existing != null) return existing;
        var material = new Material(Shader.Find(unlit ? "Universal Render Pipeline/Unlit" : "Universal Render Pipeline/Lit"))
            { name = name };
        material.SetColor("_BaseColor", color);
        if (!unlit)
        {
            material.SetFloat("_Smoothness", smoothness);
            material.SetFloat("_Metallic", metallic);
        }
        if (emission)
        {
            material.EnableKeyword("_EMISSION");
            material.SetColor("_EmissionColor", color);
        }
        AssetDatabase.CreateAsset(material, path);
        return material;
    }

    private static GameObject BuildUI()
    {
        var plate = AssetDatabase.LoadAssetAtPath<Sprite>(Root + "Art/UI/SurvivorPlate.png");
        var font = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "Prefabs/UI/LevelUpUI.prefab")
            .GetComponentInChildren<LevelUpPanel>(true).heading.font ?? TMP_Settings.defaultFontAsset;
        var root = Rect("BlessingAltarUI", null);
        try
        {
            var charge = Rect("Charge", root);
            Place(charge, new Vector2(.5f, 0f), new Vector2(0f, 181f), new Vector2(433f, 72f));
            Surface(charge, Ink, plate);
            var chargeText = Text("Charge text", charge, font, 24, Ivory);
            Place(chargeText.rectTransform, new Vector2(.5f, 1f), new Vector2(0f, -22f), new Vector2(417f, 35f));
            var bar = Rect("Progress track", charge);
            Place(bar, new Vector2(.5f, 0f), new Vector2(0f, 19f), new Vector2(395f, 10f));
            Surface(bar, new Color(.23f, .21f, .26f));
            var fill = Surface(Rect("Progress fill", bar), Color.cyan);
            fill.rectTransform.anchorMax = new Vector2(0f, 1f);

            var notice = Rect("Received", root);
            Place(notice, new Vector2(.5f, 0f), new Vector2(0f, 264f), new Vector2(650f, 57f));
            Surface(notice, Ink, plate);
            var received = Text("Received text", notice, font, 23, Ivory);

            var so = new SerializedObject(root.gameObject.AddComponent<BlessingAltarUI>());
            Set(so, "chargePanel", charge.gameObject);
            Set(so, "chargeText", chargeText);
            Set(so, "chargeFill", fill);
            Set(so, "receivedText", received);
            ConfigureChoices(root, so);
            charge.gameObject.SetActive(false);
            notice.gameObject.SetActive(false);
            return PrefabUtility.SaveAsPrefabAsset(root.gameObject, PanelPath);
        }
        finally { Object.DestroyImmediate(root.gameObject); }
    }

    [MenuItem("Tools/Maps/Update Blessing Cards")]
    public static void UpdateChoiceCards()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Sal de Play antes de actualizar las tarjetas.");
        var root = PrefabUtility.LoadPrefabContents(PanelPath);
        try
        {
            var serialized = new SerializedObject(root.GetComponent<BlessingAltarUI>());
            ConfigureChoices((RectTransform)root.transform, serialized);
            PrefabUtility.SaveAsPrefabAsset(root, PanelPath, out bool saved);
            if (!saved) throw new InvalidOperationException("No se guardó el panel de bendiciones.");
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
    }

    private static void ConfigureChoices(RectTransform root, SerializedObject so)
    {
        var level = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "Prefabs/UI/LevelUpUI.prefab")
            .GetComponentInChildren<LevelUpPanel>(true);
        var oldChoice = so.FindProperty("choicePanel").objectReferenceValue as GameObject;
        if (oldChoice != null) Object.DestroyImmediate(oldChoice);

        var choice = Rect("Blessing choice", root);
        var blocker = Surface(choice, Color.clear);
        blocker.raycastTarget = true;
        blocker.canvasRenderer.cullTransparentMesh = false;
        var cards = Rect("Cards", choice);
        Place(cards, new Vector2(.5f, .5f), Vector2.zero, new Vector2(1120f, 356f));
        var layout = cards.gameObject.AddComponent<HorizontalLayoutGroup>();
        layout.spacing = 16f;
        layout.childAlignment = TextAnchor.MiddleCenter;
        layout.childForceExpandWidth = false;
        layout.childForceExpandHeight = true;
        layout.childControlWidth = layout.childControlHeight = true;

        var buttons = new Button[4];
        var names = new TMP_Text[4];
        var values = new TMP_Text[4];
        var categories = new TMP_Text[4];
        var ranks = new TMP_Text[4];
        var bands = new Image[4];
        var icons = new Image[4];
        for (int i = 0; i < buttons.Length; i++)
        {
            var card = Object.Instantiate(level.cards[0].gameObject, cards, false);
            card.name = $"Blessing {i + 1}";
            buttons[i] = card.GetComponent<Button>();
            var size = card.GetComponent<UnityEngine.UI.LayoutElement>();
            size.preferredWidth = 264f;
            size.flexibleWidth = 0f;
            names[i] = card.transform.Find("SurvivorName/PowerName").GetComponent<TMP_Text>();
            values[i] = card.transform.Find("Text").GetComponent<TMP_Text>();
            values[i].alignment = TextAlignmentOptions.Center;
            values[i].fontStyle = FontStyles.Bold;
            values[i].fontSizeMax = 35f;
            values[i].fontSizeMin = 19f;
            categories[i] = card.transform.Find("SurvivorCategory/CategoryLabel").GetComponent<TMP_Text>();
            ranks[i] = card.transform.Find("SurvivorRarity/RarityLabel").GetComponent<TMP_Text>();
            bands[i] = card.transform.Find("SurvivorCategory").GetComponent<Image>();
            icons[i] = card.transform.Find("SurvivorIcon").GetComponent<Image>();
        }

        Set(so, "choicePanel", choice.gameObject);
        SetArray(so, "choiceButtons", buttons);
        SetArray(so, "choiceNames", names);
        SetArray(so, "choiceValues", values);
        SetArray(so, "choiceCategories", categories);
        SetArray(so, "choiceRanks", ranks);
        SetArray(so, "choiceBands", bands);
        SetArray(so, "choiceIcons", icons);
        var stats = (StatType[])Enum.GetValues(typeof(StatType));
        var sprites = new Sprite[stats.Max(stat => (int)stat) + 1];
        foreach (var stat in stats)
        {
            var artwork = stat == StatType.CriticalDamage ? StatType.CriticalChance : stat;
            sprites[(int)stat] = AssetDatabase.LoadAssetAtPath<Sprite>(Root + $"Art/UI/Skill_{artwork}.png");
        }
        SetArray(so, "statIcons", sprites);
        so.ApplyModifiedPropertiesWithoutUndo();
        choice.gameObject.SetActive(false);
    }

    private static RectTransform Rect(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform)) { layer = 5 };
        var rect = (RectTransform)go.transform;
        rect.SetParent(parent, false);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        return rect;
    }

    private static void Place(RectTransform rect, Vector2 anchor, Vector2 position, Vector2 size)
    {
        rect.anchorMin = rect.anchorMax = anchor;
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
    }

    private static Image Surface(RectTransform rect, Color color, Sprite sprite = null)
    {
        var image = rect.gameObject.AddComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        if (sprite != null)
        {
            image.sprite = sprite;
            image.type = Image.Type.Sliced;
        }
        return image;
    }

    private static TMP_Text Text(string name, RectTransform parent, TMP_FontAsset font, int size, Color color)
    {
        var text = Rect(name, parent).gameObject.AddComponent<TextMeshProUGUI>();
        text.font = font;
        text.color = color;
        text.fontSize = size;
        text.fontStyle = FontStyles.Bold;
        text.alignment = TextAlignmentOptions.Center;
        text.raycastTarget = false;
        text.enableAutoSizing = true;
        text.fontSizeMax = size;
        text.fontSizeMin = size * .68f;
        return text;
    }

    private static void Set(SerializedObject obj, string field, Object value)
        => obj.FindProperty(field).objectReferenceValue = value;

    private static void SetArray(SerializedObject obj, string field, Object[] values)
    {
        var property = obj.FindProperty(field);
        property.arraySize = values.Length;
        for (int i = 0; i < values.Length; i++) property.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
    }
}
