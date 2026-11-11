using System.Collections.Generic;
using TMPro;
using UnityEngine;

public sealed class DamageTextManager : MonoBehaviour
{
    [SerializeField] private GameObject damageTextPrefab;
    [SerializeField] private TMP_FontAsset font;
    [SerializeField] private Color normalColor = Color.white, criticalColor = Color.yellow;
    [SerializeField, Min(0.1f)] private float fontSize = 5f;
    [SerializeField, Min(0f)] private float riseSpeed = 0.8f;
    [SerializeField, Min(0.05f)] private float duration = 0.85f;
    [SerializeField, Min(1)] private int maximumActive = 60;
    [SerializeField, Min(0f)] private float horizontalSpread = 0.3f, heightOffset = 0.25f;
    private readonly List<DamageText> active = new List<DamageText>(60);
    public int ActiveCount => active.Count;
    private void OnEnable() { PlayerDamage.EnemyHit += Show; GameSettings.Changed += SettingsChanged; }
    private void OnDisable() { PlayerDamage.EnemyHit -= Show; GameSettings.Changed -= SettingsChanged; Clear(); }
    private void SettingsChanged() { if (GameSettings.HideDamageNumbers) Clear(); }
    private void Show(Vector3 position, float amount, bool critical)
    {
        if (GameSettings.HideDamageNumbers || damageTextPrefab == null || PoolManager.Instance == null) return;
        int cap = Mathf.Max(1, maximumActive);
        while (active.Count > cap) Release(0);
        DamageText text;
        if (active.Count >= cap) { text = active[0]; active.RemoveAt(0); }
        else text = PoolManager.Instance.Get(damageTextPrefab, position, Quaternion.identity).GetComponent<DamageText>();
        text.transform.SetParent(transform, true);
        Vector3 right = Camera.main != null ? Camera.main.transform.right : Vector3.right;
        text.transform.position = position + Vector3.up * heightOffset + right * Random.Range(-horizontalSpread, horizontalSpread);
        text.Show(amount, font, fontSize, critical ? criticalColor : normalColor, duration, riseSpeed);
        active.Add(text);
    }
    private void Update()
    { for (int i = active.Count - 1; i >= 0; i--) if (!active[i].Tick(Time.deltaTime)) Release(i); }
    private void Release(int index)
    {
        var text = active[index]; active.RemoveAt(index);
        if (text == null) return;
        if (PoolManager.Instance != null) PoolManager.Instance.Release(text.gameObject);
        else text.gameObject.SetActive(false);
    }
    private void Clear() { while (active.Count > 0) Release(active.Count - 1); }
}
