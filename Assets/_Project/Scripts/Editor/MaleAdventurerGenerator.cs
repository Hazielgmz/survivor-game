using System;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Sprites;

public static class MaleAdventurerGenerator
{
    public const float IdleFps = 6f;
    public const float WalkFps = 10f;
    public const float DeathFps = 10f;
    private const string Art = "Assets/_Project/Art/Sprites/Characters/MaleAdventurer";
    private const string Animations = "Assets/_Project/Animations/Characters/MaleAdventurer";
    private const string Prefab = "Assets/_Project/Prefabs/Characters/Player.prefab";
    private static readonly string[] Directions = { "down", "up", "left_down", "left_up", "right_down", "right_up" };
    private static readonly string[] StateDirections = { "Down", "Up", "LeftDown", "LeftUp", "RightDown", "RightUp" };

    public static string Generate(string source)
    {
        var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        if (Application.isPlaying || scene.path != "Assets/_Project/Scenes/Map1.unity")
            throw new InvalidOperationException("Abre Map1 fuera de Play antes de generar.");
        if (AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(Animations + "/MaleAdventurer.controller") != null || File.Exists(Prefab))
            throw new InvalidOperationException("Ya existen assets del personaje; revisar antes de sobrescribir.");
        string[] actions = { "Idle", "Walk", "Death" };
        string[] prefixes = { "idle", "walk", "death_normal" };
        float[] rates = { IdleFps, WalkFps, DeathFps };
        // Valida toda la fuente antes de copiar.
        foreach (int a in Enumerable.Range(0, 3))
            foreach (string d in Directions)
            {
                string input = Path.Combine(source, actions[a], prefixes[a] + "_" + d + ".png");
                byte[] bytes = File.ReadAllBytes(input);
                int width = ReadInt(bytes, 16), height = ReadInt(bytes, 20);
                if (width != 384 || height != 64) throw new InvalidOperationException("Dimensiones inesperadas: " + input);
            }
        Folder(Animations);
        Folder("Assets/_Project/Prefabs/Characters");
        var controller = AnimatorController.CreateAnimatorControllerAtPath(Animations + "/MaleAdventurer.controller");
        var machine = controller.layers[0].stateMachine;
        Sprite initial = null;
        for (int a = 0; a < 3; a++)
        {
            Folder(Art + "/" + actions[a]);
            for (int d = 0; d < 6; d++)
            {
                string filename = prefixes[a] + "_" + Directions[d];
                string path = Art + "/" + actions[a] + "/" + filename + ".png";
                File.Copy(Path.Combine(source, actions[a], filename + ".png"), path, false);
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
                Slice(path, filename);
                var sprites = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>()
                    .OrderBy(s => int.Parse(s.name.Substring(s.name.LastIndexOf('_') + 1))).ToArray();
                if (sprites.Length != 8) throw new InvalidOperationException("Corte incompleto: " + path);
                if (a == 0 && d == 0) initial = sprites[0];
                string name = actions[a] + "_" + StateDirections[d];
                var clip = new AnimationClip { name = name, frameRate = rates[a] };
                // Unity añade la duración del último frame según el frame rate.
                var keys = new ObjectReferenceKeyframe[sprites.Length];
                for (int f = 0; f < sprites.Length; f++)
                    keys[f] = new ObjectReferenceKeyframe { time = f / rates[a], value = sprites[f] };
                AnimationUtility.SetObjectReferenceCurve(clip,
                    EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite"), keys);
                var settings = AnimationUtility.GetAnimationClipSettings(clip);
                settings.loopTime = a < 2;
                AnimationUtility.SetAnimationClipSettings(clip, settings);
                AssetDatabase.CreateAsset(clip, Animations + "/" + name + ".anim");
                var state = machine.AddState(name, new Vector3(d * 220, a * 100));
                state.motion = clip;
                if (a == 0 && d == 0) machine.defaultState = state;
            }
        }
        AssetDatabase.SaveAssets();
        return ConfigurePlayer();
    }

    public static string ConfigurePlayer()
    {
        var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        if (Application.isPlaying || scene.path != "Assets/_Project/Scenes/Map1.unity")
            throw new InvalidOperationException("Abre Map1 fuera de Play.");
        var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(Animations + "/MaleAdventurer.controller");
        var initial = AssetDatabase.LoadAllAssetsAtPath(Art + "/Idle/idle_down.png").OfType<Sprite>().Single(s => s.name == "idle_down_0");
        if (controller == null || controller.layers[0].stateMachine.states.Length != 18)
            throw new InvalidOperationException("Falta el controller completo.");
        var player = scene.GetRootGameObjects().SingleOrDefault(g => g.name == "Player");
        if (player == null) { player = new GameObject("Player"); Undo.RegisterCreatedObjectUndo(player, "Crear Player"); }
        Undo.RegisterFullObjectHierarchyUndo(player, "Configurar Player");
        player.tag = "Player";
        player.transform.position = new Vector3(0, 5.4f, 0);
        foreach (var capsule in player.GetComponents<CapsuleCollider>()) Undo.DestroyObjectImmediate(capsule);
        var mesh = player.GetComponent<MeshRenderer>();
        if (mesh != null) mesh.enabled = false;
        var cc = player.GetComponent<CharacterController>();
        if (cc == null) cc = player.AddComponent<CharacterController>();
        cc.height = 2; cc.radius = 0.5f; cc.center = Vector3.zero;
        var visualTransform = player.transform.Find("Visual");
        var visual = visualTransform != null ? visualTransform.gameObject : new GameObject("Visual");
        visual.transform.SetParent(player.transform, false);
        visual.transform.localPosition = new Vector3(0, -1, 0);
        visual.transform.localScale = Vector3.one;
        var renderer = visual.GetComponent<SpriteRenderer>();
        if (renderer == null) renderer = visual.AddComponent<SpriteRenderer>();
        renderer.sprite = initial;
        var animator = visual.GetComponent<Animator>();
        if (animator == null) animator = visual.AddComponent<Animator>();
        animator.runtimeAnimatorController = controller;
        animator.applyRootMotion = false;
        if (visual.GetComponent<SpriteBillboard>() == null) visual.AddComponent<SpriteBillboard>();
        if (player.GetComponent<PlayerAnimationDriver>() == null) player.AddComponent<PlayerAnimationDriver>();
        if (player.GetComponent<PlayerMovement>() == null) player.AddComponent<PlayerMovement>();
        PrefabUtility.SaveAsPrefabAssetAndConnect(player, Prefab, InteractionMode.AutomatedAction);
        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene)) throw new Exception("No se pudo guardar Map1.");
        Selection.activeGameObject = player;
        return "18 PNG, 144 sprites, 18 clips, controller y Player.prefab creados en Map1.";
    }

    private static int ReadInt(byte[] data, int index) => (data[index] << 24) | (data[index + 1] << 16) | (data[index + 2] << 8) | data[index + 3];

    private static void Folder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string parent = Path.GetDirectoryName(path).Replace('\\', '/');
        Folder(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
    }

    private static void Slice(string path, string name)
    {
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Multiple;
        importer.spritePixelsPerUnit = 32;
        importer.mipmapEnabled = false;
        importer.filterMode = FilterMode.Point;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.maxTextureSize = 512;
        var settings = new TextureImporterSettings();
        importer.ReadTextureSettings(settings);
        settings.spriteMeshType = SpriteMeshType.FullRect;
        importer.SetTextureSettings(settings);
        importer.SaveAndReimport();
        var factory = new SpriteDataProviderFactories();
        factory.Init();
        var provider = factory.GetSpriteEditorDataProviderFromObject(importer);
        if (provider == null) throw new Exception("No hay proveedor de sprites: " + path);
        provider.InitSpriteEditorDataProvider();
        var capability = provider.GetDataProvider<ISpriteFrameEditCapability>();
        if (capability == null) throw new Exception("El importador no declara capacidades.");
        foreach (var needed in new[] { EEditCapability.CreateAndDeleteSprite, EEditCapability.EditSpriteName, EEditCapability.EditSpriteRect, EEditCapability.EditPivot })
            if (!capability.GetEditCapability().HasCapability(needed)) throw new Exception("Capacidad no disponible: " + needed);
        var rects = Enumerable.Range(0, 8).Select(i => new SpriteRect {
            name = name + "_" + i, rect = new Rect(i * 48, 0, 48, 64),
            alignment = SpriteAlignment.BottomCenter, pivot = new Vector2(0.5f, 0), spriteID = GUID.Generate()
        }).ToArray();
        var ids = provider.GetDataProvider<ISpriteNameFileIdDataProvider>();
        if (ids == null) throw new Exception("No hay proveedor de identificadores.");
        provider.SetSpriteRects(rects);
        ids.SetNameFileIdPairs(rects.Select(r => new SpriteNameFileIdPair(r.name, r.spriteID)));
        provider.Apply();
        importer.SaveAndReimport();
    }
}
