using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class ForestEnemySetup
{
    private const string Root = "Assets/_Project/";
    private const string Prefabs = Root + "Prefabs/Enemies/";
    private const string Map = Root + "Scenes/Map1.unity";
    private static readonly string[] Directions = { "n", "ne", "e", "se", "s", "so", "o", "no" };

    [MenuItem("Tools/Enemies/Integrate forest enemies into Map1")]
    public static void Run() => Integrate(Map,
        new[] { "baba-de-musgo", "duende-espinoso", "hongo-de-esporas", "roble-hueco" },
        ForestEnemyVisual.Kind.Slime, "Roble Hueco");

    [MenuItem("Tools/Enemies/Integrate withered enemies into Map2")]
    public static void RunMap2() => Integrate(Root + "Scenes/Map2.unity",
        new[] { "lobo-de-ceniza", "esqueleto-espadachin", "farol-errante", "sepulturero-de-ceniza" },
        ForestEnemyVisual.Kind.Wolf, "Sepulturero de Ceniza");

    private static void Integrate(string map, string[] names, ForestEnemyVisual.Kind firstKind, string bossName)
    {
        if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play mode before updating the scene.");
        var scene = EditorSceneManager.GetSceneByPath(map);
        if (!scene.isLoaded) scene = EditorSceneManager.OpenScene(map, OpenSceneMode.Additive);
        var spawner = FindInScene<GolemSpawner>(scene);
        var altar = FindInScene<MinotaurAltar>(scene);
        var spores = CreateSpore();
        string[] templates = { "Golem_01", "Golem_02", "Golem_03", "Minotaur" };
        var spawnSettings = new SerializedObject(spawner);
        var roster = spawnSettings.FindProperty("golemPrefabs");
        roster.arraySize = 3;
        for (int i = 0; i < names.Length; i++)
        {
            var prefab = CreateEnemy(names[i], templates[i], (ForestEnemyVisual.Kind)((int)firstKind + i), spores);
            if (i < 3) roster.GetArrayElementAtIndex(i).objectReferenceValue = prefab;
            else
            {
                var settings = new SerializedObject(altar);
                settings.FindProperty("bossPrefab").objectReferenceValue = prefab;
                settings.FindProperty("summonName").stringValue = bossName;
                settings.ApplyModifiedPropertiesWithoutUndo();
            }
        }
        spawnSettings.ApplyModifiedPropertiesWithoutUndo();
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException($"Could not save {map}.");
        AssetDatabase.SaveAssets();
        Debug.Log($"Forest enemies integrated into {map}.");
    }

    private static T FindInScene<T>(UnityEngine.SceneManagement.Scene scene) where T : Component
    {
        foreach (var root in scene.GetRootGameObjects())
        {
            var component = root.GetComponentInChildren<T>(true);
            if (component != null) return component;
        }
        throw new InvalidOperationException($"{scene.name} is missing {typeof(T).Name}.");
    }

    private static ForestSpore CreateSpore()
    {
        const string path = Root + "Prefabs/Projectiles/ForestSpore.prefab";
        var existing = AssetDatabase.LoadAssetAtPath<ForestSpore>(path);
        if (existing != null) return existing;
        var mesh = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        mesh.name = "ForestSpore";
        UnityEngine.Object.DestroyImmediate(mesh.GetComponent<Collider>());
        mesh.transform.localScale = Vector3.one * 0.22f;
        var renderer = mesh.GetComponent<MeshRenderer>();
        var blockMaterial = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
        blockMaterial.SetColor("_BaseColor", new Color(1f, 0.63f, 0.15f));
        const string materialPath = Root + "Art/Materials/ForestSpore.mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
        if (material == null)
        {
            AssetDatabase.CreateAsset(blockMaterial, materialPath);
            material = blockMaterial;
        }
        else UnityEngine.Object.DestroyImmediate(blockMaterial);
        renderer.sharedMaterial = material;
        mesh.AddComponent<ForestSpore>();
        var saved = PrefabUtility.SaveAsPrefabAsset(mesh, path);
        UnityEngine.Object.DestroyImmediate(mesh);
        return saved.GetComponent<ForestSpore>();
    }

    private static GameObject CreateEnemy(string name, string template, ForestEnemyVisual.Kind kind, ForestSpore spore)
    {
        string path = Prefabs + name + ".prefab";
        if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null &&
            !AssetDatabase.CopyAsset(Prefabs + template + ".prefab", path))
            throw new InvalidOperationException($"Could not copy {template}.");
        var root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            var renderer = root.GetComponentInChildren<SpriteRenderer>(true);
            if (renderer.TryGetComponent<Animator>(out var animator)) animator.enabled = false;
            var visual = root.GetComponent<ForestEnemyVisual>();
            if (visual == null) visual = root.AddComponent<ForestEnemyVisual>();
            var settings = new SerializedObject(visual);
            settings.FindProperty("kind").enumValueIndex = (int)kind;
            settings.FindProperty("rendererTarget").objectReferenceValue = renderer;
            if (kind == ForestEnemyVisual.Kind.Mushroom || kind == ForestEnemyVisual.Kind.Lantern)
                settings.FindProperty("sporePrefab").objectReferenceValue = spore;
            if (kind == ForestEnemyVisual.Kind.Lantern)
                settings.FindProperty("projectileSpeed").floatValue = 4f;
            if (kind == ForestEnemyVisual.Kind.Wolf)
            {
                settings.FindProperty("jumpSpeed").floatValue = 5f;
                settings.FindProperty("jumpForwardSpeed").floatValue = 5f;
                settings.FindProperty("attackDuration").floatValue = 0.95f;
            }
            if (kind == ForestEnemyVisual.Kind.Gravedigger)
                settings.FindProperty("attackDuration").floatValue = 1.35f;
            var sheets = settings.FindProperty("sheets");
            sheets.arraySize = Directions.Length;
            for (int i = 0; i < Directions.Length; i++)
            {
                string texturePath = Root + $"Art/Sprites/Enemies/{name}/{Directions[i]}.png";
                var importer = (TextureImporter)AssetImporter.GetAtPath(texturePath);
                importer.textureType = TextureImporterType.Default;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.npotScale = TextureImporterNPOTScale.None;
                importer.filterMode = FilterMode.Point;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.mipmapEnabled = false;
                importer.alphaIsTransparency = true;
                importer.SaveAndReimport();
                sheets.GetArrayElementAtIndex(i).objectReferenceValue = AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);
            }
            settings.ApplyModifiedPropertiesWithoutUndo();
            var controller = root.GetComponent<CharacterController>();
            if (kind == ForestEnemyVisual.Kind.Slime || kind == ForestEnemyVisual.Kind.Wolf)
            {
                controller.height = 0.9f;
                controller.radius = 0.36f;
                controller.center = Vector3.up * 0.45f;
            }
            float scale = kind switch
            {
                ForestEnemyVisual.Kind.Wolf => 0.88f,
                ForestEnemyVisual.Kind.Skeleton => 0.76f,
                ForestEnemyVisual.Kind.Lantern => 0.78f,
                ForestEnemyVisual.Kind.Gravedigger => 1.32f,
                _ => root.transform.localScale.x
            };
            root.transform.localScale = Vector3.one * scale;
            PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
        return AssetDatabase.LoadAssetAtPath<GameObject>(path);
    }
}
