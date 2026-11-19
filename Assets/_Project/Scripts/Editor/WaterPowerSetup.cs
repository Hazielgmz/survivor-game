using System;
using UnityEditor;
using UnityEngine;

public static class WaterPowerSetup
{
    private const string Root = "Assets/_Project/";
    private const string Data = Root + "ScriptableObjects/Powers/Water/";

    [MenuItem("Tools/Progression/Install water powers")]
    public static void Run()
    {
        var basePower = AssetDatabase.LoadAssetAtPath<ProjectilePowerData>(Data + "WaterSphere_Power.asset");
        var balance = AssetDatabase.LoadAssetAtPath<ProgressionBalance>(ProgressionSetup.BalancePath);
        var tornadoFrames = new Sprite[6];
        for (int i = 0; i < tornadoFrames.Length; i++) tornadoFrames[i] = Import($"WaterTornado_{i + 1}");
        var tornadoArt = Import("WaterTornado");
        var piranhaArt = Import("PiranhaPool");
        var projectile = GetData<ProjectileData>("WaterTornado_Projectile");
        projectile.frames = tornadoFrames;
        projectile.framesPerSecond = 12f;
        projectile.rotateToDirection = false;
        projectile.visualScale = 1.4f;
        projectile.speed = 6f;
        projectile.lifetime = 2.2f;
        projectile.hitRadius = 0.75f;
        projectile.piercing = true;
        projectile.groundClearance = 0.55f;
        projectile.slowDuration = 0.4f;
        EditorUtility.SetDirty(projectile);

        var tornado = GetData<ProjectilePowerData>("WaterTornado_Power");
        Configure(tornado, basePower, "Tornado de agua", "Atraviesa enemigos y los ralentiza durante 0,4 s.", tornadoArt,
            PowerStat.Damage, PowerStat.Cooldown, PowerStat.Area, PowerStat.CriticalChance, PowerStat.Projectiles, PowerStat.AttackSpeed);
        tornado.projectile = projectile;
        tornado.targetLayers = basePower.targetLayers;
        tornado.randomUpgrades = true;
        tornado.projectileSpacing = 1.05f;
        tornado.levels[0] = new ProjectilePowerData.Level { damage = 12f, cooldown = 4f, projectileCount = 1 };
        tornado.powerPrefab = SavePower<ProjectilePower>("WaterTornado", power =>
        {
            var serialized = new SerializedObject(power);
            serialized.FindProperty("projectilePrefab").objectReferenceValue =
                AssetDatabase.LoadAssetAtPath<GameObject>(Root + "Prefabs/Projectiles/WaterSphere.prefab");
            serialized.ApplyModifiedPropertiesWithoutUndo();
        });

        var pool = GetData<GroundAreaPowerData>("PiranhaPool_Power");
        Configure(pool, basePower, "Mar de pirañas", "Un charco permanente te sigue y daña a los enemigos que lo pisan.", piranhaArt,
            PowerStat.Damage, PowerStat.CriticalChance, PowerStat.AttackSpeed, PowerStat.Area);
        pool.targetLayers = basePower.targetLayers;
        pool.effect = SaveEffect(piranhaArt);
        pool.powerPrefab = SavePower<GroundAreaPower>("PiranhaPool");
        var powers = new System.Collections.Generic.List<PowerData>(balance.powers ?? Array.Empty<PowerData>());
        if (!powers.Contains(tornado)) powers.Add(tornado);
        if (!powers.Contains(pool)) powers.Add(pool);
        balance.powers = powers.ToArray();
        EditorUtility.SetDirty(balance);
        AssetDatabase.SaveAssets();
        Debug.Log("Tornado de agua y Mar de pirañas instalados.");
    }

    private static void Configure(PowerData data, PowerData template, string name, string description, Sprite icon, params PowerStat[] upgrades)
    {
        data.element = template.element;
        data.displayName = name;
        data.description = description;
        data.icon = icon;
        data.upgradeStats = upgrades;
        EditorUtility.SetDirty(data);
    }

    private static T GetData<T>(string name) where T : ScriptableObject
    {
        string path = Data + name + ".asset";
        var value = AssetDatabase.LoadAssetAtPath<T>(path);
        if (value != null) return value;
        value = ScriptableObject.CreateInstance<T>();
        AssetDatabase.CreateAsset(value, path);
        return value;
    }

    private static Sprite Import(string name)
    {
        string path = Root + "Art/Sprites/Projectiles/" + name + ".png";
        var importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer == null) throw new InvalidOperationException("Falta " + path);
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.spritePixelsPerUnit = 64;
        importer.mipmapEnabled = false;
        importer.filterMode = FilterMode.Point;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    private static GameObject SavePower<T>(string name, Action<T> configure = null) where T : Power
    {
        var root = new GameObject(name);
        try
        {
            configure?.Invoke(root.AddComponent<T>());
            if (root.GetComponent<T>() == null) root.AddComponent<T>();
            return PrefabUtility.SaveAsPrefabAsset(root, Root + "Prefabs/Powers/" + name + ".prefab");
        }
        finally { UnityEngine.Object.DestroyImmediate(root); }
    }

    private static GroundAreaEffect SaveEffect(Sprite art)
    {
        var root = new GameObject("PiranhaPoolEffect");
        try
        {
            var child = new GameObject("Visual");
            child.transform.SetParent(root.transform, false);
            child.transform.localPosition = Vector3.up * 0.08f;
            child.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            var renderer = child.AddComponent<SpriteRenderer>();
            renderer.sprite = art;
            var serialized = new SerializedObject(root.AddComponent<GroundAreaEffect>());
            serialized.FindProperty("artwork").objectReferenceValue = renderer;
            var frames = serialized.FindProperty("frames");
            frames.arraySize = 6;
            for (int i = 0; i < frames.arraySize; i++)
                frames.GetArrayElementAtIndex(i).objectReferenceValue = Import($"PiranhaPool_{i + 1}");
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return PrefabUtility.SaveAsPrefabAsset(root, Root + "Prefabs/Projectiles/PiranhaPoolEffect.prefab")
                .GetComponent<GroundAreaEffect>();
        }
        finally { UnityEngine.Object.DestroyImmediate(root); }
    }
}
