using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class FireCharacterSetup
{
    private const string Root = "Assets/_Project/";
    private const string FireData = Root + "ScriptableObjects/Powers/Fire/";
    private const string ActorArt = Root + "Art/Sprites/Characters/FireAdventurer/";
    private const string Effects = Root + "Art/Sprites/Projectiles/Fire/";
    private const string Animations = Root + "Animations/Characters/FireAdventurer/";

    [MenuItem("Tools/Progression/Install fire character")]
    public static void Install()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        AssetDatabase.Refresh();
        Folder(FireData.TrimEnd('/'));
        Folder(Animations.TrimEnd('/'));

        var starting = MakeStartingShot();
        var burst = MakeProjectile("Estallido", "burst", 10f, 2f);
        burst.explosionRadius = 1.6f;
        burst.explosionDamageMultiplier = 1f;
        burst.impactFrames = Frames(Effects + "blast");
        var meteor = MakeProjectile("Meteoro", "meteor", 0f, 1f);
        meteor.targetedStrike = true;
        meteor.rotateToDirection = false;
        meteor.framesPerSecond = 20f;
        meteor.explosionRadius = 2.2f;
        meteor.visualScale = 1.55f;
        meteor.strikeWarning = 0.72f;
        meteor.strikeFall = 0.32f;
        meteor.strikeHeight = 8f;
        meteor.strikeMarker = Import(Effects + "meteor_warning.png");
        meteor.impactFramesPerSecond = 12f;
        meteor.impactFrames = Frames(Effects + "meteor_impact", bottomAligned: true);

        var impact = MakePower("Estallido", "Un proyectil que explota al golpear a un enemigo.", burst, 14f, 3.3f, 12f,
            PowerStat.Damage, PowerStat.Cooldown, PowerStat.Projectiles, PowerStat.CriticalChance, PowerStat.AttackSpeed, PowerStat.Area);
        var strike = MakePower("Meteoro", "Marca una zona y deja caer un rayo de fuego que explota.", meteor, 20f, 5f, 12f,
            PowerStat.Damage, PowerStat.Cooldown, PowerStat.Projectiles, PowerStat.Area);
        var character = Asset<CharacterData>(Root + "ScriptableObjects/Characters/FireAdventurer.asset");
        var water = AssetDatabase.LoadAssetAtPath<CharacterData>(Root + "ScriptableObjects/Characters/MaleAdventurer.asset");
        character.baseStats = water.baseStats;
        character.displayName = "Mago de fuego";
        character.element = starting.element;
        character.startingPower = starting;
        character.animationController = BuildAnimator();
        character.portrait = Import(ActorArt + "Idle/RightDown_1.png", true);
        EditorUtility.SetDirty(character);

        var balance = AssetDatabase.LoadAssetAtPath<ProgressionBalance>(ProgressionSetup.BalancePath);
        var powers = new List<PowerData>(balance.powers);
        foreach (var power in new[] { starting, impact, strike })
            if (!powers.Contains(power)) powers.Add(power);
        balance.powers = powers.ToArray();
        EditorUtility.SetDirty(balance);

        string path = Root + "Scenes/MainMenu.unity";
        var scene = SceneManager.GetSceneByPath(path);
        if (!scene.isLoaded) scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
        var menu = scene.GetRootGameObjects().SelectMany(obj => obj.GetComponentsInChildren<MainMenuScreen>(true)).Single();
        menu.fireCharacter = character;
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene))
            throw new System.InvalidOperationException("No se pudo guardar MainMenu.");
        AssetDatabase.SaveAssets();
        Debug.Log("Mago de fuego y tres poderes instalados.");
    }

    private static ProjectilePowerData MakeStartingShot()
    {
        var water = AssetDatabase.LoadAssetAtPath<CharacterData>(Root + "ScriptableObjects/Characters/MaleAdventurer.asset");
        if (water?.startingPower is not ProjectilePowerData shot || shot.projectile == null)
            throw new System.InvalidOperationException("Falta el Disparo de agua que sirve de base al Disparo de fuego.");

        var frames = Frames(Effects + "fireball");
        var projectile = StartingShotAsset<ProjectileData>("Projectile");
        EditorUtility.CopySerialized(shot.projectile, projectile);
        projectile.name = "FireSphere_Projectile";
        projectile.frames = frames;
        projectile.speed = 9f;
        EditorUtility.SetDirty(projectile);

        var power = StartingShotAsset<ProjectilePowerData>("Power");
        EditorUtility.CopySerialized(shot, power);
        power.name = "FireSphere_Power";
        power.displayName = "Disparo de fuego";
        power.description = "Lanza esferas de fuego al enemigo más cercano.";
        power.element = AssetDatabase.LoadAssetAtPath<ElementData>(Root + "ScriptableObjects/Powers/Elements/Element_Fire.asset");
        power.projectile = projectile;
        power.icon = frames[0];
        power.castSound = SoundCue.FireShot;
        EditorUtility.SetDirty(power);
        return power;
    }

    private static T StartingShotAsset<T>(string kind) where T : ScriptableObject
    {
        string path = FireData + $"FireSphere_{kind}.asset";
        string previous = FireData + $"Lanzallamas_{kind}.asset";
        if (AssetDatabase.LoadAssetAtPath<T>(path) == null && AssetDatabase.LoadAssetAtPath<T>(previous) != null)
        {
            string error = AssetDatabase.MoveAsset(previous, path);
            if (!string.IsNullOrEmpty(error)) throw new System.InvalidOperationException(error);
        }
        return Asset<T>(path);
    }

    private static AnimatorController BuildAnimator()
    {
        string path = Animations + "FireAdventurer.controller";
        var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
        if (controller == null) controller = AnimatorController.CreateAnimatorControllerAtPath(path);
        var machine = controller.layers[0].stateMachine;
        foreach (string action in new[] { "Idle", "Walk", "Jump", "Death" })
        foreach (string direction in new[] { "Down", "Up", "LeftDown", "LeftUp", "RightDown", "RightUp" })
        {
            string name = action + "_" + direction;
            bool idle = action == "Idle";
            string spritePrefix = ActorArt + action + "/" + direction;
            var sprites = idle ? new[] { Import(spritePrefix + "_1.png", true) } : Frames(spritePrefix, true);
            var clip = AssetClip(Animations + name + ".anim");
            clip.name = name;
            float duration = idle ? 1f : action == "Death" ? 0.8f : 0.67f;
            clip.frameRate = 6f / duration;
            var keys = sprites.Select((sprite, i) => new ObjectReferenceKeyframe
                { time = i * duration / 6f, value = sprite }).ToList();
            if (!idle) keys.Add(new ObjectReferenceKeyframe { time = duration, value = sprites[5] });
            AnimationUtility.SetObjectReferenceCurve(clip,
                EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite"), keys.ToArray());
            var settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = action == "Idle" || action == "Walk";
            AnimationUtility.SetAnimationClipSettings(clip, settings);
            EditorUtility.SetDirty(clip);
            var state = machine.states.FirstOrDefault(entry => entry.state.name == name).state ?? machine.AddState(name);
            state.motion = clip;
            EditorUtility.SetDirty(state);
            if (name == "Idle_Down") machine.defaultState = state;
        }
        EditorUtility.SetDirty(machine);
        EditorUtility.SetDirty(controller);
        return controller;
    }

    private static ProjectileData MakeProjectile(string name, string art, float speed, float lifetime)
    {
        var projectile = Asset<ProjectileData>(FireData + name + "_Projectile.asset");
        projectile.frames = Frames(Effects + art, bottomAligned: art == "meteor");
        projectile.speed = speed;
        projectile.lifetime = lifetime;
        EditorUtility.SetDirty(projectile);
        return projectile;
    }

    private static ProjectilePowerData MakePower(string name, string description, ProjectileData projectile,
        float damage, float cooldown, float range, params PowerStat[] upgrades)
    {
        var power = Asset<ProjectilePowerData>(FireData + name + "_Power.asset");
        power.displayName = name;
        power.description = description;
        power.upgradeStats = upgrades;
        power.element = AssetDatabase.LoadAssetAtPath<ElementData>(Root + "ScriptableObjects/Powers/Elements/Element_Fire.asset");
        power.projectile = projectile;
        power.icon = projectile.frames[2];
        power.targetLayers = LayerMask.GetMask("Enemy");
        power.targetingRange = range;
        power.spreadAngle = projectile.targetedStrike ? 24f : 9f;
        power.randomUpgrades = true;
        power.levels[0] = new ProjectilePowerData.Level { damage = damage, cooldown = cooldown, projectileCount = 1 };
        var root = new GameObject(name);
        try
        {
            var serialized = new SerializedObject(root.AddComponent<ProjectilePower>());
            serialized.FindProperty("projectilePrefab").objectReferenceValue =
                AssetDatabase.LoadAssetAtPath<GameObject>(Root + "Prefabs/Projectiles/WaterSphere.prefab");
            serialized.ApplyModifiedPropertiesWithoutUndo();
            power.powerPrefab = PrefabUtility.SaveAsPrefabAsset(root, Root + "Prefabs/Powers/" + name + ".prefab");
        }
        finally { Object.DestroyImmediate(root); }
        EditorUtility.SetDirty(power);
        return power;
    }

    private static Sprite[] Frames(string prefix, bool actor = false, bool bottomAligned = false) =>
        Enumerable.Range(1, 6).Select(i => Import($"{prefix}_{i}.png", actor, bottomAligned)).ToArray();

    private static Sprite Import(string path, bool actor = false, bool bottomAligned = false)
    {
        var importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer == null) throw new System.InvalidOperationException("Falta " + path);
        var alignment = actor || bottomAligned ? SpriteAlignment.BottomCenter : SpriteAlignment.Center;
        var settings = new TextureImporterSettings();
        importer.ReadTextureSettings(settings);
        if (importer.textureType == TextureImporterType.Sprite &&
            importer.spriteImportMode == SpriteImportMode.Single &&
            importer.spritePixelsPerUnit == (actor ? 32 : 64) &&
            importer.filterMode == FilterMode.Point && !importer.mipmapEnabled &&
            importer.textureCompression == TextureImporterCompression.Uncompressed &&
            settings.spriteMeshType == SpriteMeshType.FullRect && settings.spriteAlignment == (int)alignment)
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);

        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.spritePixelsPerUnit = actor ? 32 : 64;
        importer.filterMode = FilterMode.Point;
        importer.mipmapEnabled = false;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.ReadTextureSettings(settings);
        settings.spriteMeshType = SpriteMeshType.FullRect;
        settings.spriteAlignment = (int)alignment;
        importer.SetTextureSettings(settings);
        importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    private static T Asset<T>(string path) where T : ScriptableObject
    {
        var existing = AssetDatabase.LoadAssetAtPath<T>(path);
        if (existing != null) return existing;
        var asset = ScriptableObject.CreateInstance<T>();
        AssetDatabase.CreateAsset(asset, path);
        return asset;
    }

    private static AnimationClip AssetClip(string path)
    {
        var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
        if (clip != null) return clip;
        clip = new AnimationClip();
        AssetDatabase.CreateAsset(clip, path);
        return clip;
    }

    private static void Folder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string parent = System.IO.Path.GetDirectoryName(path);
        Folder(parent);
        AssetDatabase.CreateFolder(parent, System.IO.Path.GetFileName(path));
    }
}
