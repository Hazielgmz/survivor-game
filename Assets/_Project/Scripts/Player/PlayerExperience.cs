using System;
using UnityEngine;

[RequireComponent(typeof(PlayerStats))]
public class PlayerExperience : MonoBehaviour
{
    [SerializeField] private float currentXp;
    [SerializeField, Min(1)] private int level = 1;
    [SerializeField, Min(0.001f)] private float baseXp = 10f;
    [SerializeField, Min(0f)] private float incremento = 5f;
    private PlayerStats stats;

    public float CurrentXp => currentXp;
    public int Level => level;
    public float RequiredXp => Mathf.Max(0.001f, baseXp + (level - 1) * incremento);
    public event Action<float, float> OnExperienceChanged;
    public event Action<int> OnLevelUp;

    private void Awake()
    {
        stats = GetComponent<PlayerStats>();
        var session = GameSession.Ensure();
        if (session.HasMapProgress) { level = session.SavedLevel; currentXp = session.SavedXp; }
    }

    public void AddExperience(float cantidad)
    {
        if (cantidad <= 0f) return;
        if (stats == null) stats = GetComponent<PlayerStats>();
        float gained = cantidad * stats.Get(StatType.ExperienceGain);
        if (gained <= 0f || float.IsNaN(gained) || float.IsInfinity(gained)) return;
        currentXp += gained;
        while (currentXp >= RequiredXp)
        {
            currentXp -= RequiredXp;
            level++;
            OnLevelUp?.Invoke(level);
        }
        OnExperienceChanged?.Invoke(currentXp, RequiredXp);
    }
    public void GrantLevels(int count)
    {
        for (int i=0; i<count; i++) { level++; OnLevelUp?.Invoke(level); }
        OnExperienceChanged?.Invoke(currentXp, RequiredXp);
    }

    [ContextMenu("Probar +5 experiencia")]
    private void TestExperience() => AddExperience(5f);
}
