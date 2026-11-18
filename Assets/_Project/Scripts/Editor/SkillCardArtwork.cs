using System;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class SkillCardArtwork
{
    private const string Root = "Assets/_Project/";
    private const string BossPath = Root + "Scenes/BossFinal.unity";

    [MenuItem("Tools/UI/Center Cards and Assign Icons")]
    public static void Apply()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Sal de Play Mode para guardar las cartas.");
        var boss = SceneManager.GetSceneByPath(BossPath);
        if (boss.isLoaded && boss.isDirty)
            throw new InvalidOperationException("Guarda BossFinal antes de aplicar los cambios.");

        var icons = new System.Collections.Generic.Dictionary<StatType, Sprite>();
        foreach (var guid in AssetDatabase.FindAssets("t:ItemData", new[] { Root + "ScriptableObjects/Items" }))
        {
            var item = AssetDatabase.LoadAssetAtPath<ItemData>(AssetDatabase.GUIDToAssetPath(guid));
            if (item == null || item.icon != null) continue;
            var modifiers = item.GetModifiers(UpgradeRarity.Common);
            if (modifiers == null || modifiers.Length == 0) continue;
            var stat = modifiers[0].stat;
            if (!icons.TryGetValue(stat, out var icon))
            {
                icon = CreateIcon(stat);
                icons.Add(stat, icon);
            }
            item.icon = icon;
            EditorUtility.SetDirty(item);
        }

        const string prefabPath = Root + "Prefabs/UI/LevelUpUI.prefab";
        var prefab = PrefabUtility.LoadPrefabContents(prefabPath);
        try
        {
            UpdateCards(prefab.GetComponentInChildren<LevelUpPanel>(true));
            PrefabUtility.SaveAsPrefabAsset(prefab, prefabPath);
        }
        finally { PrefabUtility.UnloadPrefabContents(prefab); }

        bool opened = !boss.isLoaded;
        if (opened) boss = EditorSceneManager.OpenScene(BossPath, OpenSceneMode.Additive);
        try
        {
            foreach (var root in boss.GetRootGameObjects())
            foreach (var panel in root.GetComponentsInChildren<LevelUpPanel>(true))
                if (!PrefabUtility.IsPartOfPrefabInstance(panel)) UpdateCards(panel);
            EditorSceneManager.MarkSceneDirty(boss);
            if (!EditorSceneManager.SaveScene(boss))
                throw new InvalidOperationException("No se pudo guardar BossFinal.");
        }
        finally { if (opened) EditorSceneManager.CloseScene(boss, true); }
        AssetDatabase.SaveAssets();
    }

    private static void UpdateCards(LevelUpPanel panel)
    {
        SurvivorUIStyle.CenterCards((RectTransform)panel.heading.transform.parent);
        for (int i = 0; i < panel.cards.Length; i++)
        {
            var icon = panel.cardIcons[i].rectTransform;
            icon.sizeDelta = new Vector2(56, 56);
            var body = panel.cardTexts[i];
            body.margin = Vector4.zero;
            body.alignment = TextAlignmentOptions.Top;
        }
    }

    private static Sprite CreateIcon(StatType stat)
    {
        string path = Root + "Art/UI/Skill_" + stat + ".png";
        var existing = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        if (existing != null) return existing;
        var (hex, pattern) = Artwork(stat);
        ColorUtility.TryParseHtmlString("#" + hex, out var color);
        var rows = pattern.Split('/');
        var texture = new Texture2D(16, 16, TextureFormat.RGBA32, false);
        var pixels = new Color[256];
        var shadow = Color.Lerp(color, Color.black, .42f);
        for (int y = 0; y < rows.Length; y++)
        for (int x = 0; x < rows[y].Length; x++)
        {
            if (rows[y][x] == '.') continue;
            int index = (13 - y) * 16 + x + (16 - rows[y].Length) / 2;
            pixels[index - 16] = shadow;
            pixels[index] = rows[y][x] == '+' ? Color.Lerp(color, Color.white, .65f) : color;
        }
        texture.SetPixels(pixels);
        texture.Apply();
        File.WriteAllBytes(path, texture.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(texture);
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.filterMode = FilterMode.Point;
        importer.mipmapEnabled = false;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    // Original pixel silhouettes, keyed by the first effect shown on each card.
    private static (string color, string pixels) Artwork(StatType stat) => stat switch
    {
        StatType.LifeSteal => ("F95D79", "....+..../...+++.../...###.../..#####../.#######./.#######./.###++##./..##++#../...###.../....#...."),
        StatType.HealthRegen => ("69E9A6", "...+++.../...+++.../...###.../#########/#########/#########/...###.../...###.../...###..."),
        StatType.SpawnRate => ("CD9DFB", "......+../.....+.../......++./.......+./......+../.....+.../....#..../....#..../...###.../.#######./..#####.."),
        StatType.MaxHealth => ("FF6860", ".++...++./+##+.+##+/#########/#########/.#######./..#####../...###.../....#...."),
        StatType.Armor => ("75CFFF", "....+..../..+++++../+++++++++/###+#####/###+#####/.##+####./..#+###../...###.../....#...."),
        StatType.Damage => ("FFAA62", ".......++/......+++ /.....+++./....###../...###.../..###..../#.#..#.../.#..#..../##.......".Replace(" ", "")),
        StatType.AttackSpeed => ("FFDB69", ".....###./....###../...###.../.#######./...####../..###..../.###...../.#......."),
        StatType.MoveSpeed => ("65E4EA", "...++..../...###.../....###../.....###./.#######./#########/.######.."),
        StatType.Evasion => ("91E4ED", "....#..../...###.../..#####../.###+###./....+..../...###.../..#####../.#######."),
        StatType.CriticalChance => ("FF855B", "....+..../....+..../.#..#..#./..#.#.#../+#######+/..#####../.#..#..#./....#...."),
        StatType.ExperienceGain => ("75F3E7", "....+..../...+++.../..++###../.++#####./..+####../...###.../....#...."),
        StatType.ExtraProjectiles => ("74D8FF", "......++./.....###./....##.../...##..++/......###/.....##../..++.#.../.###...../##......."),
        StatType.ProjectileSpeed => ("F4C475", ".......++/.....++##/....####./#..####../..####.../.####..../###....../#........"),
        StatType.Area => ("7CCBFF", "..++ ++../.+.....+./+.......+/+...#...+/+..###..+/+...#...+/+.......+/.+.....+./..++ ++..".Replace(" ", "")),
        StatType.Luck => ("A1EC6F", ".++...++./+##+.+##+/####+####/.#######./####+####/+##+#+##+/.++.#.++./...#....."),
        StatType.Thorns => ("B5E878", "....+..../.#..#..#./.##.#.##./..#####../.#######./##.###.##/...###.../....#...."),
        StatType.MoneyGain => ("FFD459", "..+++++../.+#####+./+##+++##+/#++#+###+/##+++###+/##+#++##+/#+++####+/.######../..#####.."),
        _ => ("ECDAFA", "....+..../...+++.../..++###../.++#####./..#####../...###.../....#....")
    };
}
