using TMPro;
using UnityEngine;

[DefaultExecutionOrder(100)]
public class HudController : MonoBehaviour
{
    [SerializeField] private Health health;
    [SerializeField] private PlayerExperience experience;
    [SerializeField] private RunStats runStats;
    [SerializeField] private UnityEngine.UI.Image healthFill;
    [SerializeField] private TMP_Text healthText;
    [SerializeField, Min(0f), Tooltip("Margen transparente bajo los pies en el sprite del jugador.")]
    private float healthBarSpritePadding = 21f / 32f;
    [SerializeField] private UnityEngine.UI.Image experienceFill;
    [SerializeField] private TMP_Text levelText;
    [SerializeField] private TMP_Text timerText;
    [SerializeField] private TMP_Text killText;
    [SerializeField] private TMP_Text moneyText;
    [SerializeField] private Color timerFinishedColor = new Color(224f / 255f, 64f / 255f, 64f / 255f, 1f);
    private int displayedMoney = -1;
    private bool subscribed;
    private int displayedSecond = -1;
    private int displayedKills = -1;
    private bool displayedOvertime;
    private Color normalTimerColor;
    private RectTransform healthBar;
    private RectTransform healthBarParent;
    private Canvas hudCanvas;
    private Transform playerVisual;
    private Camera gameplayCamera;

    private void Awake() => normalTimerColor = timerText.color;

    private void Start()
    {
        Unsubscribe();
        if (health == null || experience == null)
        {
            var player = GameObject.FindGameObjectWithTag("Player");
            if (player != null)
            {
                if (health == null) health = player.GetComponent<Health>();
                if (experience == null) experience = player.GetComponent<PlayerExperience>();
            }
        }
        // Se conserva la búsqueda única solicitada, obsoleta desde Unity 6.4.
#pragma warning disable CS0618
        if (runStats == null) runStats = FindFirstObjectByType<RunStats>();
#pragma warning restore CS0618
        healthBar = (RectTransform)healthFill.transform.parent;
        healthBarParent = (RectTransform)healthBar.parent;
        hudCanvas = GetComponentInParent<Canvas>().rootCanvas;
        healthBar.pivot = new Vector2(.5f, 1f);
        healthBar.localScale = new Vector3(.55f, .55f, 1f);
        healthText.fontSize = 28f;
        if (health != null)
            playerVisual = health.transform.Find("Visual");
        healthBar.gameObject.SetActive(false);
        Subscribe();
    }

    private void LateUpdate()
    {
        if (gameplayCamera == null || !gameplayCamera.isActiveAndEnabled)
            gameplayCamera = Camera.main;

        bool visible = health != null && health.isActiveAndEnabled && gameplayCamera != null;
        if (visible)
        {
            Vector3 feet = playerVisual != null
                ? playerVisual.TransformPoint(Vector3.up * healthBarSpritePadding)
                : health.transform.position;
            Vector3 screenPoint = gameplayCamera.WorldToScreenPoint(feet);
            Camera canvasCamera = hudCanvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : hudCanvas.worldCamera;
            visible = false;
            if (screenPoint.z > 0f && gameplayCamera.pixelRect.Contains(screenPoint)
                && RectTransformUtility.ScreenPointToLocalPointInRectangle(healthBarParent, screenPoint, canvasCamera, out var point))
            {
                healthBar.localPosition = point + Vector2.down * 6f;
                visible = true;
            }
        }

        if (healthBar.gameObject.activeSelf != visible)
            healthBar.gameObject.SetActive(visible);
    }

    private void OnEnable() => Subscribe();
    private void OnDisable() => Unsubscribe();

    private void Subscribe()
    {
        if (subscribed) return;
        subscribed = true;
        if (health != null)
        {
            health.OnHealthChanged += UpdateHealth;
            UpdateHealth(health.Current, health.Max);
        }
        if (experience != null)
        {
            experience.OnExperienceChanged += UpdateExperience;
            experience.OnLevelUp += UpdateLevel;
            UpdateExperience(experience.CurrentXp, experience.RequiredXp);
            UpdateLevel(experience.Level);
        }
        if (runStats != null)
        {
            runStats.OnSecondChanged += UpdateTimer;
            runStats.OnKillsChanged += UpdateKills;
            runStats.OnMoneyChanged += UpdateMoney;
            runStats.OnTimerFinished += FinishTimer;
            UpdateTimer(runStats.DisplayedSecond);
            UpdateMoney(runStats.Money);
            UpdateKills(runStats.Kills);
        }
    }

    private void Unsubscribe()
    {
        if (!subscribed) return;
        subscribed = false;
        if (health != null) health.OnHealthChanged -= UpdateHealth;
        if (experience != null)
        {
            experience.OnExperienceChanged -= UpdateExperience;
            experience.OnLevelUp -= UpdateLevel;
        }
        if (runStats != null)
        {
            runStats.OnSecondChanged -= UpdateTimer;
            runStats.OnKillsChanged -= UpdateKills;
            runStats.OnMoneyChanged -= UpdateMoney;
            runStats.OnTimerFinished -= FinishTimer;
        }
    }

    private void UpdateHealth(float current, float max)
    {
        healthFill.fillAmount = max > 0f ? Mathf.Clamp01(current / max) : 0f;
        healthText.SetText("{0} / {1}", Mathf.CeilToInt(current), Mathf.CeilToInt(max));
    }

    private void UpdateExperience(float current, float required) =>
        experienceFill.fillAmount = required > 0f ? Mathf.Clamp01(current / required) : 0f;

    private void UpdateLevel(int level) => levelText.SetText("NIVEL {0}", level);

    private void UpdateTimer(int second)
    {
        bool overtime = runStats.TimerFinished;
        if (second == displayedSecond && overtime == displayedOvertime) return;
        displayedSecond = second;
        displayedOvertime = overtime;
        timerText.color = overtime ? timerFinishedColor : normalTimerColor;
        timerText.text = $"{(overtime ? "+" : "")}{second / 60:00}:{second % 60:00}";
    }

    private void FinishTimer() => UpdateTimer(runStats.DisplayedSecond);

    private void UpdateMoney(int total)
    {
        if (total == displayedMoney) return;
        displayedMoney = total;
        moneyText.SetText("Dinero: {0}", total);
    }

    private void UpdateKills(int kills)
    {
        if (kills == displayedKills) return;
        displayedKills = kills;
        killText.SetText("Bajas: {0}", kills);
    }
}
