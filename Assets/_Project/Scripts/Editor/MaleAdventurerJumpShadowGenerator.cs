using System;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Sprites;

public static class MaleAdventurerJumpShadowGenerator
{
    public const float JumpFps = 12f;
    public const float ShadowJumpFps = 12f;
    public const float ShadowDeathFps = 10f;
    private const string Root = "Assets/_Project/Art/Sprites/Characters/MaleAdventurer/";
    private const string Anim = "Assets/_Project/Animations/Characters/MaleAdventurer/";
    private const string Source = "/Users/hazielgmz/Downloads/The Male adventurer - Free/";
    private static readonly string[] Directions = { "Down", "Up", "LeftDown", "LeftUp", "RightDown", "RightUp" };
    private static readonly string[] JumpFiles = { "Down", "Up", "Left_Down", "Left_Up", "Right_Down", "Right_Up" };
    private static readonly string[] DeathFiles = { "down", "up", "left_down", "left_up", "right_down", "right_up" };

    public static string ImportOne(int index)
    {
        string source, destination, clipName;
        int frames = 8;
        float fps;
        bool loop = false;
        if (index < 6)
        {
            string name = "Jump_" + JumpFiles[index] + ".png";
            source = "Jump - NEW/Normal/" + name;
            destination = "Jump/" + name;
            clipName = "Jump_" + Directions[index]; fps = JumpFps;
        }
        else if (index == 6)
        {
            source = "Shadow.png"; destination = "Shadow/Shadow.png";
            clipName = "Shadow_Default"; frames = 1; fps = 12f; loop = true;
        }
        else if (index == 7)
        {
            source = "Jump - NEW/Jump_Shadow.png"; destination = "Shadow/Jump_Shadow.png";
            clipName = "Shadow_Jump"; fps = ShadowJumpFps;
        }
        else
        {
            int d = index - 8;
            string name = "death_normal_" + DeathFiles[d] + ".png";
            source = "Death Shadow/" + name; destination = "Shadow/Death/" + name;
            clipName = "ShadowDeath_" + Directions[d]; fps = ShadowDeathFps;
        }
        string path = Root + destination;
        Folder(Path.GetDirectoryName(path).Replace('\\', '/'));
        if (!File.Exists(path)) File.Copy(Source + source, path);
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
        Slice(path, Path.GetFileNameWithoutExtension(path), frames);
        var sprites = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>()
            .OrderBy(s => int.Parse(s.name.Substring(s.name.LastIndexOf('_') + 1))).ToArray();
        if (sprites.Length != frames) throw new Exception("Corte incompleto: " + path);
        string clipPath = Anim + clipName + ".anim";
        var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(clipPath);
        if (clip == null) { clip = new AnimationClip(); AssetDatabase.CreateAsset(clip, clipPath); }
        clip.name = clipName; clip.frameRate = fps;
        AnimationUtility.SetObjectReferenceCurve(clip, EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite"),
            sprites.Select((s, i) => new ObjectReferenceKeyframe { time = i / fps, value = s }).ToArray());
        var settings = AnimationUtility.GetAnimationClipSettings(clip); settings.loopTime = loop;
        AnimationUtility.SetAnimationClipSettings(clip, settings);
        EditorUtility.SetDirty(clip); AssetDatabase.SaveAssets();
        return clipName + ": " + frames + " frames";
    }

    public static string Configure()
    {
        var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        if (Application.isPlaying || scene.path != "Assets/_Project/Scenes/Map1.unity") throw new Exception("Abre Map1 fuera de Play.");
        var main = AssetDatabase.LoadAssetAtPath<AnimatorController>(Anim + "MaleAdventurer.controller");
        foreach (string d in Directions) AddState(main, "Jump_" + d);
        var shadow = AssetDatabase.LoadAssetAtPath<AnimatorController>(Anim + "MaleAdventurerShadow.controller");
        if (shadow == null) shadow = AnimatorController.CreateAnimatorControllerAtPath(Anim + "MaleAdventurerShadow.controller");
        AddState(shadow, "Shadow_Default"); AddState(shadow, "Shadow_Jump");
        foreach (string d in Directions) AddState(shadow, "ShadowDeath_" + d);
        shadow.layers[0].stateMachine.defaultState = shadow.layers[0].stateMachine.states.Single(s => s.state.name == "Shadow_Default").state;
        var player = scene.GetRootGameObjects().Single(g => g.CompareTag("Player"));
        Undo.RegisterFullObjectHierarchyUndo(player, "Agregar salto y sombra");
        var child = player.transform.Find("Shadow");
        var go = child != null ? child.gameObject : new GameObject("Shadow");
        go.transform.SetParent(player.transform, false);
        var cc = player.GetComponent<CharacterController>();
        go.transform.localPosition = new Vector3(0, cc.center.y - cc.height / 2f + 0.02f, 0);
        go.transform.rotation = Quaternion.Euler(90f, Camera.main != null ? Camera.main.transform.eulerAngles.y : 0f, 0f);
        var sr = go.GetComponent<SpriteRenderer>(); if (sr == null) sr = go.AddComponent<SpriteRenderer>();
        sr.sortingOrder = -1;
        sr.sprite = AssetDatabase.LoadAllAssetsAtPath(Root + "Shadow/Shadow.png").OfType<Sprite>().Single();
        var animator = go.GetComponent<Animator>(); if (animator == null) animator = go.AddComponent<Animator>();
        animator.runtimeAnimatorController = shadow; animator.applyRootMotion = false;
        if (go.GetComponent<ShadowFollow>() == null) go.AddComponent<ShadowFollow>();
        PrefabUtility.SaveAsPrefabAssetAndConnect(player, "Assets/_Project/Prefabs/Characters/Player.prefab", InteractionMode.AutomatedAction);
        AssetDatabase.SaveAssets(); EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
        Selection.activeGameObject = player;
        return "24 estados de personaje y 8 de sombra; prefab y escena guardados.";
    }

    private static void AddState(AnimatorController controller, string name)
    {
        var machine = controller.layers[0].stateMachine;
        if (machine.states.Any(s => s.state.name == name)) return;
        var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(Anim + name + ".anim");
        if (clip == null) throw new Exception("Falta " + name);
        machine.AddState(name).motion = clip;
        EditorUtility.SetDirty(controller);
    }

    private static void Folder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string parent = Path.GetDirectoryName(path).Replace('\\', '/');
        Folder(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
    }

    private static void Slice(string path, string name, int count)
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
        var rects = Enumerable.Range(0, count).Select(i => new SpriteRect {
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
