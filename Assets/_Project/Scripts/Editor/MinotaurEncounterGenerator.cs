using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class MinotaurEncounterGenerator
{
    private const string Source = "Assets/_Project/Animations/Enemies/mino_v1.1_free";
    private const string Output = "Assets/_Project/Animations/Enemies/Minotaur";
    private const string BossPath = "Assets/_Project/Prefabs/Enemies/Minotaur.prefab";
    private const string AltarSource = "Assets/Altar_Ruins_FREE/Prefabs/";
    private const string PortalSource = "Assets/PolitePenguin/LPMagicalForest/Prefabs/Trees/Blue/Tree_Portal_Blue_01.prefab";
    private static readonly Dictionary<Material, Material> materials = new Dictionary<Material, Material>();

    [MenuItem("Tools/Enemies/Build Minotaur Encounter")]
    public static void Build()
    {
        if (EditorApplication.isPlaying) throw new InvalidOperationException("Sal de Play antes de construir el encuentro.");
        var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        if (scene.name != "Map1") throw new InvalidOperationException("Abre Map1 antes de ejecutar el generador.");
        if (UnityEngine.Object.FindAnyObjectByType<MinotaurAltar>() != null)
            throw new InvalidOperationException("Map1 ya tiene un altar; no se duplica ni se sobrescribe.");
        Folder(Output); Folder("Assets/_Project/Art/Materials/MinotaurEncounter");
        materials.Clear();
        var player = GameObject.FindGameObjectWithTag("Player");
        var environment = GameObject.Find("Environment");
        var enemies = GameObject.Find("Enemies") ?? GameObject.Find("Enimies");
        var canvas = UnityEngine.Object.FindObjectsByType<Canvas>().First(x => x.isRootCanvas);
        if (player == null || environment == null || enemies == null) throw new InvalidOperationException("Falta Player, Environment o Enemies.");
        var prefab = BuildBoss();
        var hudPrefab = BuildUI();
        var hud = ((GameObject)PrefabUtility.InstantiatePrefab(hudPrefab, canvas.transform)).GetComponent<BossEncounterUI>();
        Vector3 position = player.transform.position + new Vector3(12, 0, 12);
        if (!BossGround.TrySample(position, out position)) throw new InvalidOperationException("No hay terreno para el altar.");
        var altar = new GameObject("MinotaurAltar"); altar.transform.SetParent(environment.transform, false);
        altar.transform.position = position;
        var platform = Piece("Platform_circle", altar.transform, new Vector3(0.2f, -0.1f, 0.37f), 0.5f);
        var altarStone = Piece("Altar_2", altar.transform, new Vector3(0, 0.22f, 0), 1.4f);
        Piece("Arch_1", altar.transform, new Vector3(0, 0.22f, 2.5f), 0.65f);
        AddSolid(altarStone);
        var platformCollider = platform.AddComponent<MeshCollider>();
        platformCollider.sharedMesh = platform.GetComponent<MeshFilter>().sharedMesh;
        var rb = altar.AddComponent<Rigidbody>(); rb.isKinematic = true; rb.useGravity = false;
        var trigger = altar.AddComponent<SphereCollider>(); trigger.isTrigger = true; trigger.radius = 4f;
        var spawn = new GameObject("BossSpawn").transform; spawn.SetParent(altar.transform, false); spawn.localPosition = new Vector3(0, 0, -6);
        var portal = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(PortalSource), environment.transform);
        portal.name = "Tree_Portal_Blue_01_BossExit"; portal.transform.localScale = Vector3.one * 0.55f;
        ConvertMaterials(portal);
        foreach (var collider in portal.GetComponentsInChildren<Collider>()) collider.enabled = false;
        var portalBody = portal.GetComponent<Rigidbody>();
        if (portalBody == null) portalBody = portal.AddComponent<Rigidbody>();
        portalBody.isKinematic = true; portalBody.useGravity = false;
        var portalTrigger = portal.AddComponent<BoxCollider>(); portalTrigger.isTrigger = true;
        portalTrigger.center = new Vector3(0, 3, 0); portalTrigger.size = new Vector3(5, 6, 4);
        var portalLogic = portal.AddComponent<BossPortal>(); portal.SetActive(false);
        var encounter = altar.AddComponent<MinotaurAltar>();
        var so = new SerializedObject(encounter);
        Set(so, "bossPrefab", prefab); Set(so, "spawnPoint", spawn); Set(so, "enemyContainer", enemies.transform);
        Set(so, "ui", hud); Set(so, "portal", portalLogic); so.ApplyModifiedPropertiesWithoutUndo();
        EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene); AssetDatabase.SaveAssets();
        Debug.Log("Minotauro: altar, prefab, UI y portal conectados en Map1. Map2 debe habilitarse para viajar.");
    }

    private static GameObject BuildBoss()
    {
        var existing = AssetDatabase.LoadAssetAtPath<GameObject>(BossPath);
        if (existing != null) return existing;
        var idle = Frames("idle"); var walk = Frames("walk"); var attack = Frames("atk_1");
        var controller = AnimatorController.CreateAnimatorControllerAtPath(Output + "/Minotaur.controller");
        var machine = controller.layers[0].stateMachine;
        foreach (var entry in new[] { ("Idle", idle, true), ("Walk", walk, true), ("Attack", attack, false) })
        {
            var clip = new AnimationClip { name = entry.Item1, frameRate = 16 };
            var keys = entry.Item2.Select((sprite, i) => new ObjectReferenceKeyframe { time = i / 16f, value = sprite }).ToList();
            keys.Add(new ObjectReferenceKeyframe { time = entry.Item2.Length / 16f, value = entry.Item2[entry.Item2.Length - 1] });
            AnimationUtility.SetObjectReferenceCurve(clip, EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite"), keys.ToArray());
            clip.SetCurve("", typeof(SpriteRenderer), "m_Color.a", AnimationCurve.Constant(0, keys.Last().time, 1));
            var settings = AnimationUtility.GetAnimationClipSettings(clip); settings.loopTime = entry.Item3; AnimationUtility.SetAnimationClipSettings(clip, settings);
            AssetDatabase.CreateAsset(clip, Output + "/" + clip.name + ".anim");
            var state = machine.AddState(clip.name); state.motion = clip; if (clip.name == "Idle") machine.defaultState = state;
        }
        // Free pack has no Hit/Death frames: animate the existing sprite instead.
        var death = new AnimationClip { name = "Death", frameRate = 16 };
        AnimationUtility.SetObjectReferenceCurve(death, EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite"),
            new[] { new ObjectReferenceKeyframe { time = 0, value = idle[0] } });
        death.SetCurve("", typeof(Transform), "localEulerAnglesRaw.z", AnimationCurve.EaseInOut(0, 0, 0.7f, -85));
        death.SetCurve("", typeof(SpriteRenderer), "m_Color.a", new AnimationCurve(new Keyframe(0, 1), new Keyframe(0.7f, 1), new Keyframe(1.2f, 0)));
        AssetDatabase.CreateAsset(death, Output + "/Death.anim"); machine.AddState("Death").motion = death;
        var hit = new AnimationClip { name = "Hit", frameRate = 16 };
        hit.SetCurve("", typeof(SpriteRenderer), "m_Color.g", new AnimationCurve(new Keyframe(0, 0.3f), new Keyframe(0.18f, 1)));
        AssetDatabase.CreateAsset(hit, Output + "/Hit.anim"); machine.AddState("Hit").motion = hit;
        string dataPath = "Assets/_Project/ScriptableObjects/Enemies/Minotaur.asset";
        var data = AssetDatabase.LoadAssetAtPath<EnemyData>(dataPath);
        if (data == null)
        {
            data = ScriptableObject.CreateInstance<EnemyData>(); data.maxHealth = 320; data.moveSpeed = 3.2f;
            data.contactDamage = 16; data.attackCooldown = 2f; data.attackRange = 2.1f;
            data.experienceReward = 30; data.moneyReward = 15;
            AssetDatabase.CreateAsset(data, dataPath);
        }
        var root = new GameObject("Minotaur"); root.layer = LayerMask.NameToLayer("Enemy");
        if (root.layer < 0) throw new InvalidOperationException("Falta la layer Enemy.");
        root.transform.localScale = Vector3.one * 1.2f;
        var cc = root.AddComponent<CharacterController>(); cc.height = 2.2f; cc.radius = 0.55f;
        cc.center = new Vector3(0, 1.1f, 0); cc.skinWidth = 0.03f; cc.stepOffset = 0.3f; cc.slopeLimit = 65;
        var visual = new GameObject("Visual"); visual.transform.SetParent(root.transform, false); visual.AddComponent<SpriteBillboard>();
        var art = new GameObject("Art"); art.transform.SetParent(visual.transform, false);
        var sprite = art.AddComponent<SpriteRenderer>(); sprite.sprite = idle[0];
        var animator = art.AddComponent<Animator>(); animator.runtimeAnimatorController = controller; animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        var boss = root.AddComponent<MinotaurBoss>(); var so = new SerializedObject(boss);
        Set(so, "data", data); Set(so, "animator", animator); Set(so, "sprite", sprite); so.ApplyModifiedPropertiesWithoutUndo();
        root.AddComponent<PooledObject>();
        var prefab = PrefabUtility.SaveAsPrefabAsset(root, BossPath); UnityEngine.Object.DestroyImmediate(root); return prefab;
    }
    private static Sprite[] Frames(string action)
    {
        return Directory.GetFiles(Source + "/animations/" + action, "*.png")
            .OrderBy(p => int.Parse(Path.GetFileNameWithoutExtension(p).Split('_').Last()))
            .Select(p => ImportSprite(p.Replace('\\', '/'), 48, new Vector2(0.5f, 0.1f))).ToArray();
    }
    private static Sprite ImportSprite(string path, float ppu, Vector2 pivot)
    {
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType = TextureImporterType.Sprite; importer.spriteImportMode = SpriteImportMode.Single;
        importer.spritePixelsPerUnit = ppu; importer.mipmapEnabled = false; importer.filterMode = FilterMode.Point;
        importer.textureCompression = TextureImporterCompression.Uncompressed; importer.alphaIsTransparency = true;
        var settings = new TextureImporterSettings(); importer.ReadTextureSettings(settings);
        settings.spriteAlignment = (int)SpriteAlignment.Custom; settings.spritePivot = pivot;
        importer.SetTextureSettings(settings); importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }
    private static GameObject Piece(string name, Transform parent, Vector3 position, float scale)
    {
        var obj = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(AltarSource + name + ".prefab"), parent);
        obj.transform.localPosition = position; obj.transform.localScale = Vector3.one * scale;
        ConvertMaterials(obj); return obj;
    }
    private static void AddSolid(GameObject obj)
    {
        if (obj.GetComponent<Collider>() != null) return;
        var mesh = obj.GetComponent<MeshFilter>();
        if (mesh != null) { var box = obj.AddComponent<BoxCollider>(); box.center = mesh.sharedMesh.bounds.center; box.size = mesh.sharedMesh.bounds.size; }
    }
    private static void ConvertMaterials(GameObject obj)
    {
        foreach (var renderer in obj.GetComponentsInChildren<Renderer>())
        {
            var array = renderer.sharedMaterials;
            for (int i = 0; i < array.Length; i++)
            {
                var original = array[i]; if (original == null) continue;
                if (!materials.TryGetValue(original, out var material))
                {
                    string path = "Assets/_Project/Art/Materials/MinotaurEncounter/" + original.name + "_URP.mat";
                    material = AssetDatabase.LoadAssetAtPath<Material>(path);
                    if (material == null)
                    {
                        material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                        var texture = original.HasProperty("_BaseMap") ? original.GetTexture("_BaseMap") : original.mainTexture;
                        if (texture == null && original.HasProperty("_MainTex")) texture = original.GetTexture("_MainTex");
                        if (texture == null && original.name == "Trim") texture = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Altar_Ruins_FREE/Art/Textures/Trim_Sheet/Trim_Sheet_Diffuse.png");
                        if (texture == null && original.name == "MAT_LowPoly_MAIN_01") texture = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/PolitePenguin/LPMagicalForest/Textures/T_ColorAtlas_LowPoly_01.png");
                        material.SetTexture("_BaseMap", texture);
                        material.SetColor("_BaseColor", original.HasProperty("_BaseColor") ? original.GetColor("_BaseColor") : original.HasProperty("_Color") ? original.color : Color.white);
                        material.SetFloat("_Smoothness", 0.15f); AssetDatabase.CreateAsset(material, path);
                    }
                    materials.Add(original, material);
                }
                array[i] = material;
            }
            renderer.sharedMaterials = array;
        }
    }
    private static GameObject BuildUI()
    {
        var existing = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/UI/BossEncounterUI.prefab");
        if (existing != null) return existing;
        var root = Rect("BossEncounterUI", null, Vector2.one * 0.5f, Vector2.zero, Vector2.zero);
        var rect = (RectTransform)root.transform; rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one; rect.offsetMin = rect.offsetMax = Vector2.zero;
        var hud = root.AddComponent<BossEncounterUI>();
        var group = Rect("MinotaurHealth", root.transform, new Vector2(0.5f, 1), new Vector2(640, 128), new Vector2(0, -140));
        string path = Source + "/bonus_mino_healthbar_UI/";
        var under = UIFrame("Under", group.transform, ImportSprite(path + "mino_health_under.png", 100, Vector2.one * 0.5f));
        var fill = UIFrame("Fill", group.transform, ImportSprite(path + "mino_health_progress.png", 100, Vector2.one * 0.5f));
        fill.type = UnityEngine.UI.Image.Type.Filled; fill.fillMethod = UnityEngine.UI.Image.FillMethod.Horizontal;
        UIFrame("Frame", group.transform, ImportSprite(path + "mino_health_over.png", 100, Vector2.one * 0.5f));
        var label = Label("HealthText", group.transform, new Vector2(0, -52), "MINOTAURO", 22);
        var prompt = Label("InteractionPrompt", root.transform, new Vector2(0, -330), "", 26);
        var so = new SerializedObject(hud); Set(so, "healthGroup", group); Set(so, "healthFill", fill);
        Set(so, "healthText", label); Set(so, "prompt", prompt); so.ApplyModifiedPropertiesWithoutUndo();
        group.SetActive(false); prompt.gameObject.SetActive(false);
        var prefab = PrefabUtility.SaveAsPrefabAsset(root, "Assets/_Project/Prefabs/UI/BossEncounterUI.prefab");
        UnityEngine.Object.DestroyImmediate(root); return prefab;
    }
    private static UnityEngine.UI.Image UIFrame(string name, Transform parent, Sprite sprite)
    {
        var obj = Rect(name, parent, Vector2.one * 0.5f, new Vector2(640, 128), Vector2.zero);
        var image = obj.AddComponent<UnityEngine.UI.Image>(); image.sprite = sprite; image.raycastTarget = false; return image;
    }
    private static TMP_Text Label(string name, Transform parent, Vector2 position, string text, float fontSize)
    {
        var obj = Rect(name, parent, Vector2.one * 0.5f, new Vector2(760, 50), position);
        var label = obj.AddComponent<TextMeshProUGUI>(); label.font = TMP_Settings.defaultFontAsset;
        label.fontSize = fontSize; label.alignment = TextAlignmentOptions.Center; label.text = text; label.raycastTarget = false; return label;
    }
    private static GameObject Rect(string name, Transform parent, Vector2 anchor, Vector2 size, Vector2 position)
    {
        var obj = new GameObject(name, typeof(RectTransform)); var rect = (RectTransform)obj.transform;
        rect.SetParent(parent, false); rect.anchorMin = rect.anchorMax = anchor; rect.sizeDelta = size; rect.anchoredPosition = position; return obj;
    }
    private static void Set(SerializedObject so, string name, UnityEngine.Object value) => so.FindProperty(name).objectReferenceValue = value;

    [MenuItem("Tools/Enemies/Update Minotaur Presentation")]
    public static void UpdatePresentation()
    {
        if (EditorApplication.isPlaying) throw new InvalidOperationException("Sal de Play.");
        Frames("idle"); Frames("walk"); Frames("atk_1");
        var root = PrefabUtility.LoadPrefabContents(BossPath);
        try
        {
            var cc = root.GetComponent<CharacterController>(); cc.height = 2.2f; cc.center = new Vector3(0, 1.1f, 0); cc.radius = 0.55f;
            PrefabUtility.SaveAsPrefabAsset(root, BossPath);
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
        foreach (var pair in new[] {
            ("Trim", "Assets/Altar_Ruins_FREE/Art/Textures/Trim_Sheet/Trim_Sheet_Diffuse.png"),
            ("MAT_LowPoly_MAIN_01", "Assets/PolitePenguin/LPMagicalForest/Textures/T_ColorAtlas_LowPoly_01.png") })
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Art/Materials/MinotaurEncounter/" + pair.Item1 + "_URP.mat");
            mat.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(pair.Item2)); EditorUtility.SetDirty(mat);
        }
        var platform = GameObject.Find("Environment/MinotaurAltar/Platform_circle");
        if (platform != null && platform.GetComponent<Collider>() == null)
            platform.AddComponent<MeshCollider>().sharedMesh = platform.GetComponent<MeshFilter>().sharedMesh;
        AssetDatabase.SaveAssets();
        var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene(); EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
    }
    private static void Folder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string parent = Path.GetDirectoryName(path).Replace('\\', '/'); Folder(parent); AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
    }
}
