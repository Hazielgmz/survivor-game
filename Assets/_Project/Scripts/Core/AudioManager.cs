using UnityEngine;
using UnityEngine.SceneManagement;

public enum SoundCue
{
    None, Ui, Pause, Jump, Step, Land, WaterShot, WaterWhirl, WaterPool,
    FireShot, FireStream, MeteorCast, MeteorImpact, Hit, Critical, Hurt,
    EnemyAttack, EnemyDefeat, LevelUp, Chest, Reward, Portal, BossSummon,
    BossWindup, BossMelee, BossRoots, BossLaunch, BossShock, BossExplosion, BossDefeat,
    Victory, Defeat
}

[DisallowMultipleComponent]
public sealed class AudioManager : MonoBehaviour
{
    public enum Track { Menu, Forest, Desert, Arena, Boss, FinalBoss }

    [SerializeField] private AudioClip[] tracks;
    [SerializeField] private AudioClip[] effects;
    [SerializeField, Range(0, 1)] private float musicVolume = .41f;
    [SerializeField, Range(0, 1)] private float effectsVolume = .68f;
    [SerializeField, Min(.1f)] private float fadeSeconds = .85f;

    private const int VoiceCount = 14;
    private const int UiVoiceCount = 4;
    private static AudioManager instance;
    private readonly AudioSource[] music = new AudioSource[2];
    private readonly float[] musicFades = new float[2];
    private readonly float[] voiceGains = new float[VoiceCount];
    private float musicLevel;
    private float effectsLevel;
    private readonly AudioSource[] voices = new AudioSource[VoiceCount];
    private readonly float[] voiceEnds = new float[VoiceCount];
    private readonly int[] priorities = new int[VoiceCount];
    private readonly float[] lastPlayed = new float[(int)SoundCue.Defeat + 1];
    private int currentMusic;
    private AudioClip requestedTrack;
    private Track sceneTrack;
    private bool finalScene;
    private readonly System.Random pitchRandom = new System.Random();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetInstance() => instance = null;

    private void Awake()
    {
        if (instance != null && instance != this) { Destroy(gameObject); return; }
        instance = this;
        DontDestroyOnLoad(gameObject);
        for (int i = 0; i < music.Length; i++)
        {
            music[i] = NewSource("Música " + (i + 1), true);
            music[i].loop = true;
        }
        for (int i = 0; i < voices.Length; i++)
            voices[i] = NewSource("Efecto " + (i + 1), i >= VoiceCount - UiVoiceCount);
        for (int i = 0; i < lastPlayed.Length; i++) lastPlayed[i] = float.NegativeInfinity;
        ApplyVolumeSettings();
        GameSettings.AudioLevelsChanged += ApplyVolumeSettings;
        SceneManager.sceneLoaded += OnSceneLoaded;
        PlayerDamage.EnemyHit += OnEnemyHit;
    }

    private void Start()
    {
        if (instance == this && requestedTrack == null) OnSceneLoaded(SceneManager.GetActiveScene(), LoadSceneMode.Single);
    }

    private void Update()
    {
        if (instance != this) return;
        // Menu and music fades work while gameplay is paused.
        for (int i = 0; i < music.Length; i++)
        {
            var source = music[i];
            float target = i == currentMusic && requestedTrack != null ? 1f : 0f;
            musicFades[i] = Mathf.MoveTowards(musicFades[i], target, Time.unscaledDeltaTime / fadeSeconds);
            source.volume = musicFades[i] * musicLevel;
            if (target == 0f && musicFades[i] == 0f && source.isPlaying) source.Stop();
        }
    }

    private void ApplyVolumeSettings()
    {
        musicLevel = musicVolume * GameSettings.MusicVolume;
        effectsLevel = effectsVolume * GameSettings.EffectsVolume;
        for (int i = 0; i < music.Length; i++) music[i].volume = musicFades[i] * musicLevel;
        for (int i = 0; i < voices.Length; i++) voices[i].volume = voiceGains[i] * effectsLevel;
    }

    private AudioSource NewSource(string label, bool isFlat)
    {
        var child = new GameObject(label);
        child.transform.SetParent(transform, false);
        var source = child.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.spatialBlend = isFlat ? 0 : .64f;
        source.dopplerLevel = 0;
        source.minDistance = 4;
        source.maxDistance = 24;
        source.rolloffMode = AudioRolloffMode.Linear;
        return source;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (mode == LoadSceneMode.Additive) return;
        sceneTrack = scene.name switch
        {
            "Map1" => Track.Forest,
            "Map2" => Track.Desert,
            "BossFinal" => Track.Arena,
            _ => Track.Menu
        };
        finalScene = sceneTrack == Track.Arena;
        for (int i = 0; i < voices.Length - UiVoiceCount; i++) voices[i].Stop();
        Request(sceneTrack);
        foreach (var root in scene.GetRootGameObjects())
        foreach (var button in root.GetComponentsInChildren<UnityEngine.UI.Button>(true))
            if (!button.TryGetComponent<UiSoundFeedback>(out _)) button.gameObject.AddComponent<UiSoundFeedback>();
    }

    private void Request(Track track)
    {
        int index = (int)track;
        SetTrack(tracks != null && index < tracks.Length ? tracks[index] : null);
    }

    private void SetTrack(AudioClip clip)
    {
        if (requestedTrack == clip) return;
        requestedTrack = clip;
        if (clip == null) return;
        int other = 1 - currentMusic;
        if (music[other].clip != clip || !music[other].isPlaying)
        {
            music[other].Stop();
            music[other].clip = clip;
            musicFades[other] = 0f;
            music[other].volume = 0f;
            music[other].Play();
        }
        currentMusic = other;
    }

    public static void BeginBoss()
    {
        if (instance != null) instance.Request(instance.finalScene ? Track.FinalBoss : Track.Boss);
    }

    public static void ResumeMapMusic()
    {
        if (instance != null) instance.Request(instance.sceneTrack);
    }

    public static void EndRun(bool victory)
    {
        if (instance == null) return;
        instance.SetTrack(null);
        for (int i = 0; i < VoiceCount - UiVoiceCount; i++) instance.voices[i].Stop();
        PlayUi(victory ? SoundCue.Victory : SoundCue.Defeat, 1f);
    }

    public static void PlayUi(SoundCue cue, float gain = .65f)
        => instance?.Play(cue, Vector3.zero, gain, true);

    public static void PlayAt(SoundCue cue, Vector3 position, float gain = 1)
        => instance?.Play(cue, position, gain, false);

    private void OnEnemyHit(Vector3 position, float damage, bool critical)
        => Play(critical ? SoundCue.Critical : SoundCue.Hit, position, critical ? .89f : .62f, false);

    private void Play(SoundCue cue, Vector3 position, float gain, bool ui)
    {
        int index = (int)cue;
        if (index <= 0 || effects == null || index >= effects.Length || effects[index] == null) return;
        float now = Time.unscaledTime;
        float minInterval = cue == SoundCue.EnemyAttack || cue == SoundCue.EnemyDefeat ? .12f : .055f;
        if (now - lastPlayed[index] < minInterval) return;
        int priority = cue switch
        {
            SoundCue.Victory or SoundCue.Defeat or SoundCue.BossSummon or SoundCue.BossDefeat => 3,
            SoundCue.EnemyAttack or SoundCue.EnemyDefeat or SoundCue.Step or SoundCue.Hit => 0,
            SoundCue.Ui => 0,
            _ => 1
        };
        int start = ui ? VoiceCount - UiVoiceCount : 0;
        int end = ui ? VoiceCount : VoiceCount - UiVoiceCount;
        int selected = -1;
        for (int i = start; i < end; i++)
        {
            if (!voices[i].isPlaying || voiceEnds[i] <= now) { selected = i; break; }
            if (priorities[i] <= priority && (selected == -1 || priorities[i] < priorities[selected]
                || (priorities[i] == priorities[selected] && voiceEnds[i] < voiceEnds[selected])))
                selected = i;
        }
        if (selected < 0) return;
        lastPlayed[index] = now;
        var source = voices[selected];
        source.Stop();
        source.clip = effects[index];
        source.transform.position = position;
        source.pitch = priority >= 3 ? 1 : .94f + (float)pitchRandom.NextDouble() * .12f;
        voiceGains[selected] = Mathf.Clamp01(gain);
        source.volume = effectsLevel * voiceGains[selected];
        priorities[selected] = priority;
        voiceEnds[selected] = now + source.clip.length / source.pitch;
        source.Play();
    }

    private void OnDestroy()
    {
        if (instance != this) return;
        GameSettings.AudioLevelsChanged -= ApplyVolumeSettings;
        SceneManager.sceneLoaded -= OnSceneLoaded;
        PlayerDamage.EnemyHit -= OnEnemyHit;
        instance = null;
    }
}
