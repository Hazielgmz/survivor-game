using System;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

// Execute GeneratedEnemyImporter.Generate() from the Unity editor command interface.
// Sprite metadata is created exclusively through Unity's sprite data provider.
public static class GeneratedEnemyImporter
{
    const string Art = "Assets/_Project/Art/Sprites/Enemies/Generated_Enemy_Sheets/";
    const string Prefabs = "Assets/_Project/Prefabs/Enemies/";
    const string Animations = "Assets/_Project/Animations/Enemies/";
    const string Data = "Assets/_Project/ScriptableObjects/Enemies/";
    static readonly string[] Rows = { "Walking", "Attacking", "Spawn", "Dying" };

    [MenuItem("Tools/Enemies/Refresh generated enemy animations")]
    public static void RefreshAnimations()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Stop Play first.");
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        for (int i=1;i<=20;i++) BuildEnemy(i);
        AssetDatabase.SaveAssets();
    }

    public static void Generate()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Stop Play first.");
        if (SceneManager.GetActiveScene().name != "BossFinal") throw new InvalidOperationException("Open BossFinal first.");
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        var prefabs = new GameObject[20];
        for (int i = 1; i <= 20; i++) prefabs[i-1] = BuildEnemy(i);
        ConfigureMap(prefabs);
        AssetDatabase.SaveAssets();
        Debug.Log("BossFinal: 20 pooled enemy variants configured.");
    }

    static GameObject BuildEnemy(int index)
    {
        string name = $"Enemy_{index:00}";
        string folder = Animations + name;
        if (!AssetDatabase.IsValidFolder(folder)) AssetDatabase.CreateFolder(Animations.TrimEnd('/'), name);
        Sprite[] frames = Slice(Art + name + "_Sheet.png", name);
        var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(folder + "/" + name + ".controller");
        if (controller == null) controller = AnimatorController.CreateAnimatorControllerAtPath(folder + "/" + name + ".controller");
        var machine = controller.layers[0].stateMachine;
        for (int row = 0; row < 6; row++)
        {
            string stateName = row < 4 ? Rows[row] : row == 4 ? "Idle" : "Hurt";
            string path = folder + "/" + stateName + ".anim";
            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
            if (clip == null) { clip = new AnimationClip(); AssetDatabase.CreateAsset(clip, path); }
            clip.name = stateName; clip.frameRate = 20; clip.ClearCurves();
            int count = row < 4 ? 12 : 1;
            var keys = new ObjectReferenceKeyframe[count+1];
            for (int f = 0; f <= count; f++) keys[f] = new ObjectReferenceKeyframe {
                time = f/clip.frameRate, value = frames[(row < 4 ? row*12 : 0)+Mathf.Min(f,count-1)] };
            AnimationUtility.SetObjectReferenceCurve(clip, EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite"), keys);
            var settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = stateName == "Walking" || stateName == "Idle";
            AnimationUtility.SetAnimationClipSettings(clip, settings);
            var state = machine.states.Select(x => x.state).FirstOrDefault(x => x.name == stateName) ?? machine.AddState(stateName);
            state.motion = clip;
            if (stateName == "Idle") machine.defaultState = state;
            EditorUtility.SetDirty(clip);
        }
        EditorUtility.SetDirty(controller);
        var data = AssetDatabase.LoadAssetAtPath<EnemyData>(Data + name + ".asset");
        if (data == null)
        {
            data = Object.Instantiate(AssetDatabase.LoadAssetAtPath<EnemyData>(Data + "Golem_01.asset"));
            data.name = name; data.spawnUnlockProgress = 0; data.spawnWeight = 1;
            AssetDatabase.CreateAsset(data, Data + name + ".asset");
        }
        // A variant keeps the existing common enemy controller, billboard and pool hooks.
        var root = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + "Golem_01.prefab"));
        try
        {
            root.name = name; root.transform.localScale = Vector3.one;
            var visual = root.transform.Find("Visual"); visual.localPosition = Vector3.zero; visual.localScale = Vector3.one;
            visual.GetComponent<SpriteRenderer>().sprite = frames[0];
            visual.GetComponent<Animator>().runtimeAnimatorController = controller;
            var cc = root.GetComponent<CharacterController>();
            cc.height = 1.8f; cc.radius = .35f; cc.center = new Vector3(0,.9f,0); cc.stepOffset = .25f;
            var brain = new SerializedObject(root.GetComponent<GolemController>());
            brain.FindProperty("data").objectReferenceValue = data;
            brain.FindProperty("artworkFacesLeft").boolValue = index != 4 && index != 7;
            brain.FindProperty("playSpawnAnimation").boolValue = true;
            brain.FindProperty("attackImpactDelay").floatValue = .25f;
            brain.ApplyModifiedPropertiesWithoutUndo();
            if (root.GetComponent<EnemyPresence>() == null) root.AddComponent<EnemyPresence>();
            return PrefabUtility.SaveAsPrefabAsset(root, Prefabs + name + ".prefab");
        }
        finally { Object.DestroyImmediate(root); }
    }

    static Sprite[] Slice(string path, string name)
    {
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType = TextureImporterType.Sprite; importer.spriteImportMode = SpriteImportMode.Multiple;
        importer.spritePixelsPerUnit = 48; importer.filterMode = FilterMode.Point;
        importer.mipmapEnabled = false; importer.alphaIsTransparency = true;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.npotScale = TextureImporterNPOTScale.None; importer.maxTextureSize = 2048; importer.wrapMode = TextureWrapMode.Clamp;
        var settings = new TextureImporterSettings(); importer.ReadTextureSettings(settings);
        settings.spriteMeshType = SpriteMeshType.FullRect; importer.SetTextureSettings(settings);
        importer.SaveAndReimport();
        var factory = new SpriteDataProviderFactories(); factory.Init();
        var provider = factory.GetSpriteEditorDataProviderFromObject(importer);
        if (provider == null) throw new InvalidOperationException("Sprite provider unavailable: " + path);
        provider.InitSpriteEditorDataProvider();
        var capability = provider.GetDataProvider<ISpriteFrameEditCapability>();
        if (capability == null || !capability.GetEditCapability().HasCapability(EEditCapability.CreateAndDeleteSprite)
            || !capability.GetEditCapability().HasCapability(EEditCapability.EditPivot))
            throw new InvalidOperationException("Sprite importer cannot slice or set pivot: " + path);
        var old = provider.GetSpriteRects();
        var rects = new SpriteRect[48];
        for (int r = 0; r < 4; r++) for (int c = 0; c < 12; c++)
        {
            string spriteName = name + "_" + Rows[r] + "_" + c;
            var previous = old.FirstOrDefault(x => x.name == spriteName);
            rects[r*12+c] = new SpriteRect { name = spriteName, rect = new Rect(c*128,(3-r)*128,128,128),
                alignment = SpriteAlignment.Custom, pivot = new Vector2(.5f,2f/128),
                spriteID = previous != null ? previous.spriteID : GUID.Generate() };
        }
        provider.SetSpriteRects(rects);
        var names = provider.GetDataProvider<ISpriteNameFileIdDataProvider>();
        if (names == null) throw new InvalidOperationException("Sprite name/file ID provider unavailable.");
        names.SetNameFileIdPairs(rects.Select(r => new SpriteNameFileIdPair(r.name,r.spriteID)));
        provider.Apply(); importer.SaveAndReimport();
        var sprites = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().ToArray();
        if (sprites.Length != 48) throw new InvalidOperationException("Expected 48 frames: " + path);
        return rects.Select(r => sprites.Single(s => s.name == r.name)).ToArray();
    }

    static void ConfigureMap(GameObject[] prefabs)
    {
        var destination = SceneManager.GetActiveScene();
        if (GameObject.FindGameObjectWithTag("Player") == null)
        {
            // Clone the linked groups together so Unity remaps player/camera/HUD references.
            var source = EditorSceneManager.OpenScene("Assets/_Project/Scenes/Map1.unity", OpenSceneMode.Additive);
            try
            {
                var bundle = new GameObject("Map2GameplayTransfer"); SceneManager.MoveGameObjectToScene(bundle, source);
                string[] groups = {"Player","Managers","UI","Cameras","Enemies","Projectiles","Pickups","EventSystem"};
                foreach (var group in source.GetRootGameObjects().Where(g => groups.Contains(g.name)).ToArray())
                    group.transform.SetParent(bundle.transform, true);
                var copy = Object.Instantiate(bundle); SceneManager.MoveGameObjectToScene(copy, destination);
                foreach (Transform child in copy.transform.Cast<Transform>().ToArray()) child.SetParent(null, true);
                Object.DestroyImmediate(copy);
            }
            finally { EditorSceneManager.CloseScene(source, true); }
            var oldCamera = destination.GetRootGameObjects().FirstOrDefault(g => g.name == "Main Camera");
            if (oldCamera != null) { oldCamera.name = "DesertPreviewCamera"; oldCamera.SetActive(false); }
            foreach (var bossUI in Object.FindObjectsByType<BossEncounterUI>(FindObjectsInactive.Include,FindObjectsSortMode.None))
                if (bossUI.gameObject.scene == destination) Object.DestroyImmediate(bossUI.gameObject);
            var player = GameObject.FindGameObjectWithTag("Player");
            var terrain = Terrain.activeTerrain;
            Vector3 point = terrain.transform.position + new Vector3(terrain.terrainData.size.x*.5f,0,terrain.terrainData.size.z*.5f);
            var body = player.GetComponent<CharacterController>();
            point.y = terrain.SampleHeight(point)+terrain.transform.position.y + (body.height*.5f-body.center.y)*player.transform.lossyScale.y + .15f;
            player.transform.position = point;
            var rig = Object.FindAnyObjectByType<CameraFollow>();
            if (rig != null) rig.transform.position = point;
        }
        var spawner = Object.FindAnyObjectByType<GolemSpawner>();
        if (spawner == null) throw new InvalidOperationException("Missing shared spawner.");
        spawner.transform.localScale = Vector3.one;
        var so = new SerializedObject(spawner);
        var array = so.FindProperty("golemPrefabs"); array.arraySize = prefabs.Length;
        for (int i = 0; i < prefabs.Length; i++) array.GetArrayElementAtIndex(i).objectReferenceValue = prefabs[i];
        so.FindProperty("uniformSelection").boolValue = true;
        so.FindProperty("enemyContainer").objectReferenceValue = spawner.transform;
        so.FindProperty("runStats").objectReferenceValue = Object.FindAnyObjectByType<RunStats>();
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorSceneManager.MarkSceneDirty(destination); EditorSceneManager.SaveScene(destination);
    }
}
