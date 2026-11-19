using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

public static class FinalBossSetup
{
    private const string Root = "Assets/_Project/";
    private const string Arena = Root + "Scenes/BossFinal.unity";
    private const string SpriteFolder = Root + "Art/Sprites/Enemies/CrimsonGuardian";
    private const string AnimFolder = Root + "Animations/Enemies/CrimsonGuardian";
    private const string PrefabPath = Root + "Prefabs/Enemies/CrimsonGuardian.prefab";
    private const int Cell = 64;
    private const int Frames = 12;

    public static void Apply(string sourcePath)
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Sal de Play Mode antes de configurar el jefe.");
        var scene = SceneManager.GetSceneByPath(Arena);
        bool opened = !scene.isLoaded;
        if (opened) scene = EditorSceneManager.OpenScene(Arena, OpenSceneMode.Additive);
        try
        {
            if (scene.isDirty) throw new InvalidOperationException("Guarda BossFinal antes de configurar el jefe.");
            var altar = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<MinotaurAltar>(true)).Single();
            var bindings = new SerializedObject(altar);
            if (bindings.FindProperty("victoryPanel").objectReferenceValue == null)
                throw new InvalidOperationException("El altar de BossFinal debe estar conectado a la victoria.");

            EnsureFolder(SpriteFolder);
            EnsureFolder(AnimFolder);
            var sprites = ImportSprites(sourcePath);
            var controller = BuildAnimation(sprites);
            var prefab = BuildPrefab(sprites[0], controller);
            bindings.FindProperty("bossPrefab").objectReferenceValue = prefab;
            bindings.FindProperty("summonName").stringValue = "Guardián Carmesí";
            bindings.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("No se guardó BossFinal.");
        }
        finally { if (opened && !scene.isDirty) EditorSceneManager.CloseScene(scene, true); }
    }

    private static Sprite[] ImportSprites(string sourcePath)
    {
        var source = new Texture2D(2, 2);
        var atlas = new Texture2D(Cell * Frames, Cell, TextureFormat.RGBA32, false);
        string path = SpriteFolder + "/GuardianPoses.png";
        try
        {
            if (!ImageConversion.LoadImage(source, File.ReadAllBytes(sourcePath)) || source.width != 1200 || source.height != 1200)
                throw new InvalidOperationException("Se esperaba la hoja adjunta de 1200 × 1200.");
            var pixels = source.GetPixels32();
            var poses = new Color32[8][];
            for (int i = 0; i < poses.Length; i++)
            {
                poses[i] = ReadPose(pixels, i);
                atlas.SetPixels32(i * Cell, 0, Cell, Cell, poses[i]);
            }
            for (int i = 0; i < 4; i++)
                atlas.SetPixels32((8 + i) * Cell, 0, Cell, Cell, Footstep(poses[i % 2], i));
            atlas.Apply();
            File.WriteAllBytes(path, atlas.EncodeToPNG());
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(source);
            UnityEngine.Object.DestroyImmediate(atlas);
        }
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Multiple;
        importer.spritePixelsPerUnit = 16;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.npotScale = TextureImporterNPOTScale.None;
        importer.filterMode = FilterMode.Point;
        importer.mipmapEnabled = false;
        importer.alphaIsTransparency = true;
        var settings = new TextureImporterSettings();
        importer.ReadTextureSettings(settings);
        settings.spriteMeshType = SpriteMeshType.FullRect;
        importer.SetTextureSettings(settings);
        importer.SaveAndReimport();

        var factory = new SpriteDataProviderFactories();
        factory.Init();
        var provider = factory.GetSpriteEditorDataProviderFromObject(importer);
        provider.InitSpriteEditorDataProvider();
        var capability = provider.GetDataProvider<ISpriteFrameEditCapability>();
        if (capability == null ||
            !capability.GetEditCapability().HasCapability(EEditCapability.CreateAndDeleteSprite) ||
            !capability.GetEditCapability().HasCapability(EEditCapability.EditPivot))
            throw new InvalidOperationException("El importador no admite corte y pivote personalizado.");
        var ids = provider.GetDataProvider<ISpriteNameFileIdDataProvider>();
        if (ids == null) throw new InvalidOperationException("Falta el proveedor de identificadores de sprites.");
        var old = provider.GetSpriteRects();
        var rects = new SpriteRect[Frames];
        for (int i = 0; i < Frames; i++)
        {
            string name = "Guardian_" + i.ToString("00");
            var previous = old.FirstOrDefault(r => r.name == name);
            rects[i] = new SpriteRect
            {
                name = name, rect = new Rect(i * Cell, 0, Cell, Cell),
                alignment = SpriteAlignment.Custom, pivot = new Vector2(.52f, 2f / Cell),
                spriteID = previous != null ? previous.spriteID : GUID.Generate()
            };
        }
        provider.SetSpriteRects(rects);
        ids.SetNameFileIdPairs(rects.Select(r => new SpriteNameFileIdPair(r.name, r.spriteID)));
        provider.Apply();
        importer.SaveAndReimport();
        var result = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().OrderBy(s => s.name).ToArray();
        if (result.Length != Frames) throw new InvalidOperationException("El corte de las poses quedó incompleto.");
        return result;
    }

    private static Color32[] ReadPose(Color32[] source, int pose)
    {
        var frame = new Color32[Cell * Cell];
        int left = 24 + pose % 3 * 384;
        int top = 24 + pose / 3 * 384;
        // The bottom rows contain a shared platform. Keep boot-colored pixels connected to the legs.
        for (int y = 0; y <= 59; y++)
        for (int x = 0; x < 62; x++)
        {
            var color = source[(1199 - top - 6 * y - 2) * 1200 + left + 6 * x + 2];
            if (color.r >= 248 && color.g >= 248 && color.b >= 248) continue;
            int outputY = 61 - y;
            if (y >= 54)
            {
                if (x < 17 || x > 53 || color.r >= 90 || color.r - color.b > 19) continue;
                bool linked = false;
                for (int dx = -1; dx <= 1; dx++)
                    linked |= frame[(outputY + 1) * Cell + x + dx].a != 0;
                if (!linked) continue;
            }
            frame[outputY * Cell + x] = color;
        }
        return frame;
    }

    private static Color32[] Footstep(Color32[] pose, int step)
    {
        var frame = new Color32[Cell * Cell];
        int stride = step == 0 ? -2 : step == 2 ? 2 : 0;
        for (int y = 2; y < Cell - 1; y++)
        for (int x = 3; x < Cell - 3; x++)
        {
            var pixel = pose[y * Cell + x];
            if (pixel.a == 0) continue;
            int foot = x < 33 ? -1 : 1;
            int shift = Mathf.RoundToInt(stride * foot * Mathf.InverseLerp(20, 3, y));
            if (step % 2 == 1 && y > 20) frame[(y + 1) * Cell + x] = pixel;
            else frame[y * Cell + x + shift] = pixel;
        }
        return frame;
    }

    private static AnimatorController BuildAnimation(Sprite[] frames)
    {
        string path = AnimFolder + "/Guardian.controller";
        var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(path)
            ?? AnimatorController.CreateAnimatorControllerAtPath(path);
        var machine = controller.layers[0].stateMachine;
        Add("Idle", .22f, true, 0, 1, 7, 1);
        Add("Walk", .10f, true, 8, 9, 10, 11);
        Add("PunchWindup", .18f, false, 0, 2, 3);
        Add("Punch", .11f, false, 5, 6, 7, 0);
        Add("ShockWindup", .26f, false, 1, 3, 4);
        Add("Shock", .14f, false, 5, 6, 7, 1);
        Add("EmberWindup", .24f, false, 1, 3, 4);
        Add("Ember", .14f, false, 3, 5, 6, 7);
        Add("Hit", .16f, false, 6, 7);
        Add("Death", .26f, false, 2, 4, 6, 7);
        EditorUtility.SetDirty(controller);
        return controller;

        void Add(string name, float interval, bool loop, params int[] poses)
        {
            string clipPath = AnimFolder + "/" + name + ".anim";
            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(clipPath);
            if (clip == null)
            {
                clip = new AnimationClip { name = name };
                AssetDatabase.CreateAsset(clip, clipPath);
            }
            var keys = poses.Select((pose, i) => new ObjectReferenceKeyframe { time = i * interval, value = frames[pose] }).ToList();
            float duration = poses.Length * interval;
            keys.Add(new ObjectReferenceKeyframe { time = duration, value = frames[poses.Last()] });
            AnimationUtility.SetObjectReferenceCurve(clip,
                EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite"), keys.ToArray());
            clip.SetCurve("", typeof(Transform), "localEulerAnglesRaw.z",
                name == "Death" ? AnimationCurve.EaseInOut(0, 0, duration, 83) : AnimationCurve.Constant(0, duration, 0));
            clip.SetCurve("", typeof(Transform), "m_LocalScale.x", AnimationCurve.Constant(0, duration, 1));
            clip.SetCurve("", typeof(Transform), "m_LocalScale.y", name == "Death"
                ? AnimationCurve.EaseInOut(0, 1, duration, .17f) : AnimationCurve.Constant(0, duration, 1));
            var settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = loop;
            AnimationUtility.SetAnimationClipSettings(clip, settings);
            var state = machine.states.FirstOrDefault(s => s.state.name == name).state ?? machine.AddState(name);
            state.motion = clip;
            if (name == "Idle") machine.defaultState = state;
            EditorUtility.SetDirty(clip);
        }
    }

    private static GameObject BuildPrefab(Sprite idle, AnimatorController controller)
    {
        var existing = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
        var root = existing == null
            ? (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Root + "Prefabs/Enemies/Minotaur.prefab"))
            : PrefabUtility.LoadPrefabContents(PrefabPath);
        try
        {
            root.name = "CrimsonGuardian";
            var sprite = root.GetComponentInChildren<SpriteRenderer>();
            sprite.sprite = idle;
            sprite.GetComponent<Animator>().runtimeAnimatorController = controller;
            var body = root.GetComponent<CharacterController>();
            body.height = 3.05f;
            body.center = new Vector3(0, body.height / 2, 0);
            body.radius = .68f;
            var attacks = root.GetComponent<FinalBossAttacks>() ?? root.AddComponent<FinalBossAttacks>();
            var material = LineMaterial();
            var fields = new SerializedObject(attacks);
            fields.FindProperty("warning").objectReferenceValue = Line("Aviso de ataque");
            fields.FindProperty("effect").objectReferenceValue = Line("Efecto de ataque");
            fields.ApplyModifiedPropertiesWithoutUndo();
            ConfigureAttackArt(root);
            return PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);

            LineRenderer Line(string name)
            {
                var child = root.transform.Find(name);
                var line = child != null ? child.GetComponent<LineRenderer>() : new GameObject(name).AddComponent<LineRenderer>();
                line.transform.SetParent(root.transform, false);
                line.sharedMaterial = material;
                line.useWorldSpace = true;
                line.enabled = false;
                line.shadowCastingMode = ShadowCastingMode.Off;
                line.receiveShadows = false;
                line.numCapVertices = 3;
                return line;
            }
        }
        finally
        {
            if (existing == null) UnityEngine.Object.DestroyImmediate(root);
            else PrefabUtility.UnloadPrefabContents(root);
        }
    }

    [MenuItem("Tools/Enemies/Upgrade Guardian Attack Effects")]
    public static void ApplyAttackArt()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Sal de Play Mode antes de editar el prefab.");
        var root = PrefabUtility.LoadPrefabContents(PrefabPath);
        try
        {
            ConfigureAttackArt(root);
            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            AssetDatabase.SaveAssets();
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
    }

    private static void ConfigureAttackArt(GameObject root)
    {
        if (!root.TryGetComponent<FinalBossAttackVisuals>(out var visuals))
            visuals = root.AddComponent<FinalBossAttackVisuals>();
        string materialPath = Root + "Art/Materials/CrimsonGuardianGlow.mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
        if (material == null)
        {
            material = new Material(Shader.Find("Project/Guardian Attack Glow"));
            AssetDatabase.CreateAsset(material, materialPath);
        }
        var accent = MakeLine("Halo del ataque");
        var flash = MakeLine("Núcleo luminoso");
        var emitter = Child("Chispas de impacto");
        if (!emitter.TryGetComponent<ParticleSystem>(out var sparks))
            sparks = emitter.AddComponent<ParticleSystem>();
        var main = sparks.main;
        main.playOnAwake = false;
        main.loop = false;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 110;
        main.gravityModifier = .9f;
        main.scalingMode = ParticleSystemScalingMode.Local;
        var emission = sparks.emission;
        emission.enabled = false;
        var shape = sparks.shape;
        shape.enabled = false;
        var color = sparks.colorOverLifetime;
        color.enabled = true;
        var fade = new Gradient();
        fade.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
            new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(.8f, .4f), new GradientAlphaKey(0, 1) });
        color.color = fade;
        var renderer = emitter.GetComponent<ParticleSystemRenderer>();
        renderer.renderMode = ParticleSystemRenderMode.Stretch;
        renderer.lengthScale = 1.3f;
        renderer.velocityScale = .14f;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        renderer.sharedMaterial = material;
        // URP consumes only position, vertex color and UV in the glow pass.
        renderer.SetActiveVertexStreams(new List<ParticleSystemVertexStream>
        {
            ParticleSystemVertexStream.Position, ParticleSystemVertexStream.Color, ParticleSystemVertexStream.UV
        });
        var fields = new SerializedObject(visuals);
        fields.FindProperty("accent").objectReferenceValue = accent;
        fields.FindProperty("flash").objectReferenceValue = flash;
        fields.FindProperty("sparks").objectReferenceValue = sparks;
        fields.ApplyModifiedPropertiesWithoutUndo();
        var attacks = new SerializedObject(root.GetComponent<FinalBossAttacks>());
        attacks.FindProperty("visuals").objectReferenceValue = visuals;
        attacks.ApplyModifiedPropertiesWithoutUndo();

        GameObject Child(string name)
        {
            var child = root.transform.Find(name);
            if (child != null) return child.gameObject;
            var created = new GameObject(name);
            created.transform.SetParent(root.transform, false);
            return created;
        }

        LineRenderer MakeLine(string name)
        {
            var child = Child(name);
            if (!child.TryGetComponent<LineRenderer>(out var line))
                line = child.AddComponent<LineRenderer>();
            line.useWorldSpace = true;
            line.enabled = false;
            line.numCapVertices = 4;
            line.numCornerVertices = 2;
            line.sharedMaterial = material;
            line.shadowCastingMode = ShadowCastingMode.Off;
            line.receiveShadows = false;
            return line;
        }
    }

    private static Material LineMaterial()
    {
        const string path = Root + "Art/Materials/CrimsonGuardianAttack.mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material != null) return material;
        material = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
        AssetDatabase.CreateAsset(material, path);
        return material;
    }

    private static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        int slash = path.LastIndexOf('/');
        AssetDatabase.CreateFolder(path.Substring(0, slash), path.Substring(slash + 1));
    }
}
