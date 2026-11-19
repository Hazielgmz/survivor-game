using TMPro;
using UnityEngine;

public sealed class BossEncounterUI : MonoBehaviour
{
    [SerializeField] private GameObject healthGroup;
    [SerializeField] private UnityEngine.UI.Image healthFill;
    [SerializeField] private TMP_Text healthText, prompt;
    private MinotaurBoss boss;
    private void Awake()
    {
        healthGroup.SetActive(false);
        if (prompt != null) prompt.gameObject.SetActive(false);
    }
    public void Bind(MinotaurBoss value)
    {
        if (boss != null) boss.HealthChanged -= UpdateHealth;
        boss = value; boss.HealthChanged += UpdateHealth;
        UpdateHealth(boss.CurrentHealth, boss.MaxHealth);
    }
    private void UpdateHealth(float current, float maximum)
    {
        healthGroup.SetActive(current > 0);
        healthFill.fillAmount = maximum > 0 ? current / maximum : 0;
        healthText.text = $"{boss.DisplayName}   {Mathf.CeilToInt(current)} / {Mathf.CeilToInt(maximum)}";
    }
    private void OnDestroy() { if (boss != null) boss.HealthChanged -= UpdateHealth; }
}
