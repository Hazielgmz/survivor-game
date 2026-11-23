using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class GolemAssetGenerator
{
    private const string SourceRoot = "Assets/_Project/Animations/Enemies";
    private const string PrefabRoot = "Assets/_Project/Prefabs/Enemies";
    private const string DataRoot = "Assets/_Project/ScriptableObjects/Enemies";
    private const string Map1Path = "Assets/_Project/Scenes/Map1.unity";

    private static readonly Dictionary<string, (float hp, float speed, float damage, float cooldown, float range, float xp, int money, float unlock, float weight)> Stats =
        new Dictionary<string, (float, float, float, float, float, float, int, float, float)>
        {
            { "Golem_01", (40f, 3.36f, 8f, 1.25f, 1.35f, 3f, 1, 0f, 1f) },
            { "Golem_02", (85f, 2.892f, 13f, 1.45f, 1.5f, 6f, 2, 0.18f, 0.8f) },
            { "Golem_03", (160f, 2.424f, 20f, 1.7f, 1.7f, 12f, 5, 0.42f, 0.65f) }
        };

    [MenuItem("Tools/Enemies/Generate Golem System")]
    public static void Generate()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Debug.LogError("Detén el modo Play antes de generar y guardar el sistema de golems.");
            return;
        }
        try
        {
            EnsureFolder(PrefabRoot);
            EnsureFolder(DataRoot);
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            Dictionary<string, GameObject> prefabs = new Dictionary<string, GameObject>();
            foreach (string golemName in Stats.Keys)
            {
                string root = SourceRoot + "/" + golemName;
                string sequenceRoot = root + "/PNG Sequences";
                if (!AssetDatabase.IsValidFolder(sequenceRoot))
                    throw new InvalidOperationException("No existe la carpeta de secuencias: " + sequenceRoot);

                ConfigureSpriteImports(sequenceRoot);
                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
                Dictionary<string, AnimationClip> clips = BuildAnimationClips(golemName, sequenceRoot);
                AnimatorController controller = BuildController(root, golemName, clips);
                EnemyData data = BuildEnemyData(golemName);
                prefabs.Add(golemName, BuildPrefab(golemName, data, controller));
            }

            ConnectSpawner(prefabs);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("Sistema de golems generado: animaciones, datos, prefabs y spawner de Map1.");
        }
        catch (Exception exception)
        {
            Debug.LogException(exception);
            throw;
        }
    }

    private static void ConfigureSpriteImports(string sequenceRoot)
    {
        string[] paths = AssetDatabase.FindAssets("t:Texture2D", new[] { sequenceRoot })
            .Select(AssetDatabase.GUIDToAssetPath)
            .Where(path => path.EndsWith(".png", StringComparison.OrdinalIgnoreCase))
            .ToArray();

        foreach (string path in paths)
        {
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) continue;
            TextureImporterSettings textureSettings = new TextureImporterSettings();
            importer.ReadTextureSettings(textureSettings);
            bool changed = importer.textureType != TextureImporterType.Sprite ||
                           importer.spriteImportMode != SpriteImportMode.Single ||
                           !Mathf.Approximately(importer.spritePixelsPerUnit, 240f) ||
                           importer.spritePivot != new Vector2(0.5f, 0f) ||
                           importer.filterMode != FilterMode.Point ||
                           importer.textureCompression != TextureImporterCompression.Uncompressed ||
                           importer.mipmapEnabled || importer.wrapMode != TextureWrapMode.Clamp ||
                           textureSettings.spriteAlignment != (int)SpriteAlignment.Custom ||
                           textureSettings.spritePivot != new Vector2(0.5f, 0f);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 240f;
            importer.spritePivot = new Vector2(0.5f, 0f);
            textureSettings.spriteAlignment = (int)SpriteAlignment.Custom;
            textureSettings.spritePivot = new Vector2(0.5f, 0f);
            importer.SetTextureSettings(textureSettings);
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.wrapMode = TextureWrapMode.Clamp;
            if (changed) importer.SaveAndReimport();
        }
    }

    private static Dictionary<string, AnimationClip> BuildAnimationClips(string golemName, string sequenceRoot)
    {
        Dictionary<string, AnimationClip> clips = new Dictionary<string, AnimationClip>();
        string animationRoot = SourceRoot + "/" + golemName + "/Animations";
        EnsureFolder(animationRoot);
        string[] sequenceFolders = AssetDatabase.GetSubFolders(sequenceRoot);
        foreach (string folder in sequenceFolders)
        {
            string action = Path.GetFileName(folder);
            string[] imagePaths = Directory.GetFiles(folder, "*.png")
                .OrderBy(path => Path.GetFileName(path), StringComparer.Ordinal)
                .ToArray();
            if (imagePaths.Length == 0) continue;

            List<Sprite> frames = new List<Sprite>(imagePaths.Length);
            foreach (string imagePath in imagePaths)
            {
                string assetPath = imagePath.Replace('\\', '/');
                Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
                if (sprite != null) frames.Add(sprite);
            }
            if (frames.Count == 0) continue;

            string clipName = action.Replace(' ', '_');
            string clipPath = animationRoot + "/" + clipName + ".anim";
            AnimationClip clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(clipPath);
            if (clip == null) clip = new AnimationClip();
            clip.name = clipName;
            clip.frameRate = 12f;
            clip.ClearCurves();
            ObjectReferenceKeyframe[] keys = new ObjectReferenceKeyframe[frames.Count];
            for (int i = 0; i < frames.Count; i++)
                keys[i] = new ObjectReferenceKeyframe { time = i / clip.frameRate, value = frames[i] };
            EditorCurveBinding binding = EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite");
            AnimationUtility.SetObjectReferenceCurve(clip, binding, keys);
            bool loops = action == "Idle" || action == "Idle Blink" || action == "Walking" || action == "Jump Loop";
            AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = loops;
            AnimationUtility.SetAnimationClipSettings(clip, settings);
            EditorUtility.SetDirty(clip);
            if (AssetDatabase.LoadAssetAtPath<AnimationClip>(clipPath) == null)
                AssetDatabase.CreateAsset(clip, clipPath);
            clips.Add(clipName, clip);
        }
        return clips;
    }

    private static AnimatorController BuildController(string root, string golemName, Dictionary<string, AnimationClip> clips)
    {
        string controllerPath = root + "/" + golemName + ".controller";
        AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath);
        if (controller == null)
            controller = AnimatorController.CreateAnimatorControllerAtPath(controllerPath);

        AnimatorStateMachine stateMachine = controller.layers[0].stateMachine;
        foreach (ChildAnimatorState child in stateMachine.states)
            if (child.state != null) stateMachine.RemoveState(child.state);
        foreach (KeyValuePair<string, AnimationClip> pair in clips)
        {
            AnimatorState state = stateMachine.AddState(pair.Key);
            state.motion = pair.Value;
            if (pair.Key == "Idle") stateMachine.defaultState = state;
        }
        EditorUtility.SetDirty(controller);
        return controller;
    }

    private static EnemyData BuildEnemyData(string golemName)
    {
        string path = DataRoot + "/" + golemName + ".asset";
        EnemyData data = AssetDatabase.LoadAssetAtPath<EnemyData>(path);
        if (data == null)
        {
            data = ScriptableObject.CreateInstance<EnemyData>();
            AssetDatabase.CreateAsset(data, path);
        }
        var stats = Stats[golemName];
        data.maxHealth = stats.hp;
        data.moveSpeed = stats.speed;
        data.contactDamage = stats.damage;
        data.attackCooldown = stats.cooldown;
        data.attackRange = stats.range;
        data.experienceReward = stats.xp;
        data.moneyReward = stats.money;
        data.scaleMultiplier = 1.3f;
        data.spawnUnlockProgress = stats.unlock;
        data.spawnWeight = stats.weight;
        EditorUtility.SetDirty(data);
        return data;
    }

    private static GameObject BuildPrefab(string golemName, EnemyData data, AnimatorController controller)
    {
        GameObject root = new GameObject(golemName);
        root.transform.localScale = Vector3.one * data.scaleMultiplier;
        CharacterController cc = root.AddComponent<CharacterController>();
        cc.height = 2f;
        cc.radius = 0.43f;
        cc.center = new Vector3(0f, 1f, 0f);
        cc.slopeLimit = 50f;
        cc.stepOffset = 0.3f;
        cc.skinWidth = 0.08f;
        cc.minMoveDistance = 0f;

        GameObject visual = new GameObject("Visual");
        visual.transform.SetParent(root.transform, false);
        visual.transform.localPosition = Vector3.zero;
        SpriteRenderer renderer = visual.AddComponent<SpriteRenderer>();
        Animator animator = visual.AddComponent<Animator>();
        animator.runtimeAnimatorController = controller;
        animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        visual.AddComponent<SpriteBillboard>();
        string idlePath = SourceRoot + "/" + golemName + "/PNG Sequences/Idle/" + golemName + "_Idle_000.png";
        renderer.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(idlePath);
        GolemController brain = root.AddComponent<GolemController>();
        SerializedObject serializedBrain = new SerializedObject(brain);
        serializedBrain.FindProperty("data").objectReferenceValue = data;
        serializedBrain.FindProperty("visual").objectReferenceValue = visual.transform;
        serializedBrain.FindProperty("spriteRenderer").objectReferenceValue = renderer;
        serializedBrain.FindProperty("animator").objectReferenceValue = animator;
        serializedBrain.ApplyModifiedPropertiesWithoutUndo();

        string path = PrefabRoot + "/" + golemName + ".prefab";
        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
        UnityEngine.Object.DestroyImmediate(root);
        return prefab;
    }

    private static void ConnectSpawner(Dictionary<string, GameObject> prefabs)
    {
        Scene scene = EditorSceneManager.OpenScene(Map1Path, OpenSceneMode.Single);
        GameObject enemyRoot = GameObject.Find("Enimies");
        if (enemyRoot == null) throw new InvalidOperationException("No se encontró el objeto Enimies en Map1.");
        GolemSpawner spawner = enemyRoot.GetComponent<GolemSpawner>();
        if (spawner == null) spawner = Undo.AddComponent<GolemSpawner>(enemyRoot);
        RunStats runStats = UnityEngine.Object.FindAnyObjectByType<RunStats>();
        SerializedObject serialized = new SerializedObject(spawner);
        SerializedProperty prefabsProperty = serialized.FindProperty("golemPrefabs");
        prefabsProperty.arraySize = 3;
        prefabsProperty.GetArrayElementAtIndex(0).objectReferenceValue = prefabs["Golem_01"];
        prefabsProperty.GetArrayElementAtIndex(1).objectReferenceValue = prefabs["Golem_02"];
        prefabsProperty.GetArrayElementAtIndex(2).objectReferenceValue = prefabs["Golem_03"];
        serialized.FindProperty("enemyContainer").objectReferenceValue = enemyRoot.transform;
        serialized.FindProperty("runStats").objectReferenceValue = runStats;
        serialized.ApplyModifiedPropertiesWithoutUndo();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    private static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string parent = Path.GetDirectoryName(path)?.Replace('\\', '/');
        string folder = Path.GetFileName(path);
        if (string.IsNullOrEmpty(parent) || !AssetDatabase.IsValidFolder(parent))
            throw new InvalidOperationException("No existe el directorio padre para " + path);
        AssetDatabase.CreateFolder(parent, folder);
    }
}
