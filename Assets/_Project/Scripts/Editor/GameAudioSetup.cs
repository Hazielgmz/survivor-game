using System;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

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
        ("Fire/FireSphere_Power", SoundCue.FireShot),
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

    [MenuItem("Tools/Audio/Integrar controles de volumen")]
    public static void ConfigureVolumeControls()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Sal de Play antes de configurar el audio.");

        const string path = Project + "Prefabs/UI/PauseMenu.prefab";
        var root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            var panel = (RectTransform)root.GetComponent<PauseMenu>().optionsPanel.transform;
            ConfigureVolumePanel(panel, panel);
            PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }

        var template = AssetDatabase.LoadAssetAtPath<GameObject>(path).GetComponent<PauseMenu>().optionsPanel.transform;
        ConfigureSceneVolume("MainMenu", template, scene => scene.GetRootGameObjects()
            .SelectMany(obj => obj.GetComponentsInChildren<MainMenuScreen>(true)).Single().options
            .GetComponentInChildren<GameplayOptions>(true).transform);
        ConfigureSceneVolume("BossFinal", template, scene => scene.GetRootGameObjects()
            .SelectMany(obj => obj.GetComponentsInChildren<PauseMenu>(true)).Single().optionsPanel.transform);
    }

    private static void ConfigureSceneVolume(string name, Transform template, Func<Scene, Transform> findPanel)
    {
        string path = ScenePath(name);
        var scene = SceneManager.GetSceneByPath(path);
        bool opened = !scene.isLoaded;
        if (opened) scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
        try
        {
            if (scene.isDirty) throw new InvalidOperationException($"Guarda {name} antes de configurar el audio.");
            ConfigureVolumePanel((RectTransform)findPanel(scene), template);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException($"No se pudo guardar {name}.");
        }
        finally { if (opened && !scene.isDirty) EditorSceneManager.CloseScene(scene, true); }
    }

    private static void ConfigureVolumePanel(RectTransform panel, Transform template)
    {
        panel.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, 900f);
        AddVolumeRow(panel, template, "MasterVolume", "Volumen general", MasterVolumeSlider.Channel.Master, 0f);
        AddVolumeRow(panel, template, "EffectsVolume", "Efectos de sonido (SFX)", MasterVolumeSlider.Channel.Effects, -72f);
        AddVolumeRow(panel, template, "MusicVolume", "Música ambiental", MasterVolumeSlider.Channel.Music, -144f);
    }

    private static void AddVolumeRow(Transform panel, Transform template, string name, string label,
        MasterVolumeSlider.Channel channel, float offset)
    {
        RectTransform Copy(string suffix)
        {
            var source = (RectTransform)template.Find("MasterVolume" + suffix);
            var target = (RectTransform)panel.Find(name + suffix);
            if (target == null)
                target = UnityEngine.Object.Instantiate(source, panel, false);
            target.name = name + suffix;
            target.anchoredPosition = source.anchoredPosition + Vector2.up * offset;
            return target;
        }

        Copy("Label").GetComponent<TMP_Text>().text = label;
        var percentage = Copy("Percent").GetComponent<TMP_Text>();
        var slider = Copy("").GetComponent<MasterVolumeSlider>();
        var serialized = new SerializedObject(slider);
        serialized.FindProperty("channel").enumValueIndex = (int)channel;
        serialized.FindProperty("percentage").objectReferenceValue = percentage;
        serialized.ApplyModifiedPropertiesWithoutUndo();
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
