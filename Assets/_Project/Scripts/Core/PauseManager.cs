using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class PauseManager
{
    private static readonly HashSet<object> owners = new HashSet<object>();
    public static bool IsPaused => owners.Count > 0;
    public static event Action<bool> OnPauseChanged;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Reset()
    {
        SceneManager.sceneLoaded -= SceneLoaded;
        owners.Clear();
        OnPauseChanged = null;
        Time.timeScale = 1f;
        SceneManager.sceneLoaded += SceneLoaded;
    }
    private static void SceneLoaded(Scene scene, LoadSceneMode mode) => ClearAll();
    public static void Request(object owner)
    {
        bool wasPaused = IsPaused;
        if (owner != null) owners.Add(owner);
        Apply(wasPaused);
    }
    public static void Release(object owner)
    {
        bool wasPaused = IsPaused;
        if (owner != null) owners.Remove(owner);
        Apply(wasPaused);
    }
    public static void ClearAll()
    {
        bool wasPaused = IsPaused;
        owners.Clear();
        Time.timeScale = 1f;
        Apply(wasPaused);
    }
    private static void Apply(bool wasPaused)
    {
        if (wasPaused == IsPaused) return;
        Time.timeScale = IsPaused ? 0f : 1f;
        OnPauseChanged?.Invoke(IsPaused);
    }
}
