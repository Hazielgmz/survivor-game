using UnityEngine;

public static class GameSettings
{
    private const string MasterVolumeKey = "opt_master_volume";
    public static event System.Action Changed;
    public static event System.Action AudioLevelsChanged;
    public static readonly int[] FrameRateChoices = { 30, 60, 90, 120, 144, -1 };
    public static int FrameRateLimit
    {
        get { int v = PlayerPrefs.GetInt("opt_fps_limit", 60); return System.Array.IndexOf(FrameRateChoices,v)>=0?v:60; }
        set { if(System.Array.IndexOf(FrameRateChoices,value)<0) return; PlayerPrefs.SetInt("opt_fps_limit",value); ApplyFrameRate(); Save(); }
    }
    public static bool HidePlayerAttacks
    { get => PlayerPrefs.GetInt("opt_hide_attacks",0)!=0; set { PlayerPrefs.SetInt("opt_hide_attacks",value?1:0); Save(); } }
    public static bool HideDamageNumbers
    { get => PlayerPrefs.GetInt("opt_hide_damage",0)!=0; set { PlayerPrefs.SetInt("opt_hide_damage",value?1:0); Save(); } }
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetEvents()
    {
        Changed = null;
        AudioLevelsChanged = null;
    }
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Apply()
    {
        ApplyFrameRate();
        AudioListener.volume = MasterVolume;
    }
    private static void ApplyFrameRate()
    {
        // Unlimited also disables vSync, otherwise it would remain limited by the monitor.
        QualitySettings.vSyncCount = 0;
        Application.targetFrameRate = FrameRateLimit;
    }
    private static void Save() { PlayerPrefs.Save(); Changed?.Invoke(); }
    public static float CameraSensitivity
    {
        get => Read("opt_camera_sensitivity");
        set => Write("opt_camera_sensitivity", value);
    }
    public static float ZoomSpeed
    {
        get => Read("opt_zoom_speed");
        set => Write("opt_zoom_speed", value);
    }
    public static float MasterVolume
    {
        get => ReadVolume(MasterVolumeKey);
        set
        {
            float volume = Mathf.Clamp01(value);
            AudioListener.volume = volume;
            PlayerPrefs.SetFloat(MasterVolumeKey, volume);
        }
    }
    public static float EffectsVolume
    {
        get => ReadVolume("opt_sfx_volume");
        set => WriteVolume("opt_sfx_volume", value);
    }
    public static float MusicVolume
    {
        get => ReadVolume("opt_music_volume");
        set => WriteVolume("opt_music_volume", value);
    }
    private static float ReadVolume(string key) => Mathf.Clamp01(PlayerPrefs.GetFloat(key, 1f));
    private static void WriteVolume(string key, float value)
    {
        PlayerPrefs.SetFloat(key, Mathf.Clamp01(value));
        AudioLevelsChanged?.Invoke();
    }
    private static float Read(string key) => Mathf.Clamp(PlayerPrefs.GetFloat(key, 1f), .25f, 2f);
    private static void Write(string key, float value)
    {
        PlayerPrefs.SetFloat(key, Mathf.Clamp(value, .25f, 2f));
        Save();
    }
}
