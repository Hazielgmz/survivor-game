using UnityEngine;

public static class GameSettings
{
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
    private static float Read(string key) => Mathf.Clamp(PlayerPrefs.GetFloat(key, 1f), .25f, 2f);
    private static void Write(string key, float value)
    {
        PlayerPrefs.SetFloat(key, Mathf.Clamp(value, .25f, 2f));
        PlayerPrefs.Save();
    }
}
