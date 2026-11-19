using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class GameAudioSetup
{
    private const string Project = "Assets/_Project/";
    private const string PrefabPath = Project + "Prefabs/Managers/AudioManager.prefab";
    private static readonly string[] Scenes = { "MainMenu", "Map1", "Map2", "BossFinal" };
    private static readonly (string asset, SoundCue cue)[] PowerSounds =
    {
        ("Water/WaterSphere_Power", SoundCue.WaterShot),
        ("Water/WaterTornado_Power", SoundCue.WaterWhirl),
        ("Water/PiranhaPool_Power", SoundCue.WaterPool),
        ("Fire/Estallido_Power", SoundCue.FireShot),
        ("Fire/Lanzallamas_Power", SoundCue.FireStream),
        ("Fire/Meteoro_Power", SoundCue.MeteorCast)
    };

    [MenuItem("Tools/Audio/Generar e integrar audio del juego")]
    public static void Apply()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Sal de Play antes de integrar el audio.");

        foreach (var scene in EditorSceneManager.GetSceneManagerSetup())
        {
            if (Array.Exists(Scenes, name => scene.path == ScenePath(name)) &&
                UnityEngine.SceneManagement.SceneManager.GetSceneByPath(scene.path).isDirty)
                throw new InvalidOperationException($"Guarda la escena '{scene.path}' antes de integrar el audio.");
        }

        var tracks = (AudioManager.Track[])Enum.GetValues(typeof(AudioManager.Track));
        var effects = (SoundCue[])Enum.GetValues(typeof(SoundCue));
        var musicClips = new AudioClip[tracks.Length];
        var soundClips = new AudioClip[effects.Length];
        foreach (var track in tracks)
        {
            string path = Project + $"Audio/Music/{track}.wav";
            if (!File.Exists(path)) GameAudioSynthesis.WriteMusic(track, path);
            musicClips[(int)track] = Import(path, music: true);
        }
        foreach (var cue in effects)
        {
            if (cue == SoundCue.None) continue;
            string path = Project + $"Audio/SFX/{cue}.wav";
            if (!File.Exists(path)) GameAudioSynthesis.WriteEffect(cue, path);
            soundClips[(int)cue] = Import(path, music: false);
        }

        foreach (var (asset, cue) in PowerSounds)
        {
            var power = AssetDatabase.LoadAssetAtPath<PowerData>(Project + $"ScriptableObjects/Powers/{asset}.asset");
            if (power == null) throw new InvalidOperationException($"No se encontró el poder '{asset}'.");
            if (power.castSound == SoundCue.None)
            {
                power.castSound = cue;
                EditorUtility.SetDirty(power);
                AssetDatabase.SaveAssetIfDirty(power);
            }
        }

        var prefab = BuildPrefab(musicClips, soundClips);
        foreach (string scene in Scenes) BindScene(ScenePath(scene), prefab);
        Debug.Log($"Audio del juego integrado: {musicClips.Length} pistas y {soundClips.Length - 1} efectos.");
    }

    private static AudioClip Import(string path, bool music)
    {
        var importer = AssetImporter.GetAtPath(path) as AudioImporter;
        if (importer == null)
        {
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            importer = AssetImporter.GetAtPath(path) as AudioImporter;
        }
        if (importer == null) throw new InvalidOperationException($"No se pudo importar '{path}'.");
        var settings = importer.defaultSampleSettings;
        var loadType = music ? AudioClipLoadType.Streaming : AudioClipLoadType.DecompressOnLoad;
        var format = music ? AudioCompressionFormat.Vorbis : AudioCompressionFormat.PCM;
        if (settings.loadType != loadType || settings.compressionFormat != format ||
            settings.sampleRateSetting != AudioSampleRateSetting.PreserveSampleRate)
        {
            settings.loadType = loadType;
            settings.compressionFormat = format;
            settings.sampleRateSetting = AudioSampleRateSetting.PreserveSampleRate;
            settings.quality = .8f;
            importer.defaultSampleSettings = settings;
            importer.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<AudioClip>(path)
            ?? throw new InvalidOperationException($"Unity no devolvió un AudioClip para '{path}'.");
    }

    private static GameObject BuildPrefab(AudioClip[] tracks, AudioClip[] effects)
    {
        bool exists = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath) != null;
        var root = exists ? PrefabUtility.LoadPrefabContents(PrefabPath) : new GameObject("AudioManager");
        try
        {
            var manager = root.GetComponent<AudioManager>() ?? root.AddComponent<AudioManager>();
            var serialized = new SerializedObject(manager);
            AssignClips(serialized.FindProperty("tracks"), tracks);
            AssignClips(serialized.FindProperty("effects"), effects);
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return PrefabUtility.SaveAsPrefabAsset(root, PrefabPath)
                ?? throw new InvalidOperationException($"No se pudo guardar '{PrefabPath}'.");
        }
        finally
        {
            if (exists) PrefabUtility.UnloadPrefabContents(root);
            else UnityEngine.Object.DestroyImmediate(root);
        }
    }

    private static void AssignClips(SerializedProperty property, AudioClip[] clips)
    {
        property.arraySize = clips.Length;
        for (int i = 0; i < clips.Length; i++) property.GetArrayElementAtIndex(i).objectReferenceValue = clips[i];
    }

    private static string ScenePath(string name) => Project + $"Scenes/{name}.unity";

    private static void BindScene(string path, GameObject prefab)
    {
        var scene = UnityEngine.SceneManagement.SceneManager.GetSceneByPath(path);
        bool wasOpen = scene.isLoaded;
        if (!wasOpen) scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
        try
        {
            foreach (var root in scene.GetRootGameObjects())
                if (root.TryGetComponent<AudioManager>(out _)) return;
            PrefabUtility.InstantiatePrefab(prefab, scene);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene))
                throw new InvalidOperationException($"No se pudo guardar el audio en '{path}'.");
        }
        finally
        {
            if (!wasOpen && !scene.isDirty) EditorSceneManager.CloseScene(scene, true);
        }
    }
}
