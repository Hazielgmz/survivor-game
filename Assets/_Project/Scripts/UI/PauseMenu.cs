using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.EventSystems;
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
using UnityEngine.InputSystem;
#endif
[DefaultExecutionOrder(50)]
public class PauseMenu : MonoBehaviour
{
    public GameObject content, optionsPanel, confirmPanel, overlayBlocker;
    public UITheme theme;
    public InventoryPanel inventoryPanel;
    public StatsPanel statsPanel;
    public TooltipUI tooltip;
    public TMP_Text summary, confirmMessage, sensitivityPercent, zoomPercent;
    public UnityEngine.UI.Button continueButton, optionsButton, restartButton, exitButton, backButton, yesButton, noButton;
    public UnityEngine.UI.Slider sensitivitySlider, zoomSlider;
    [SerializeField] private string mainMenuSceneName = "MainMenu", restartSceneName = "Map1", mapDisplayName;
    private PlayerExperience experience;
    private RunStats runStats;
    private string pendingScene;
    private bool opened;
    private void Awake()
    {
        inventoryPanel.Build(tooltip, theme); statsPanel.Build(); ApplyTheme();
        content.SetActive(false);
        continueButton.onClick.AddListener(Close);
        optionsButton.onClick.AddListener(ShowOptions);
        backButton.onClick.AddListener(ShowMain);
        restartButton.onClick.AddListener(() => Confirm(restartSceneName, "¿Reiniciar la partida? Empezarás desde el Mapa 1 y perderás todo el progreso"));
        exitButton.onClick.AddListener(() => Confirm(mainMenuSceneName, "¿Salir al menú principal? Perderás la partida"));
        noButton.onClick.AddListener(ShowMain); yesButton.onClick.AddListener(LoadConfirmed);
        sensitivitySlider.onValueChanged.AddListener(value => { GameSettings.CameraSensitivity = value; UpdatePercentages(); });
        zoomSlider.onValueChanged.AddListener(value => { GameSettings.ZoomSpeed = value; UpdatePercentages(); });
    }
    private void Start()
    {
        var player = GameObject.FindGameObjectWithTag("Player");
        if (player != null)
        {
            experience = player.GetComponent<PlayerExperience>();
            inventoryPanel.Bind(player.GetComponent<PlayerInventory>());
            statsPanel.Bind(player.GetComponent<PlayerStats>());
        }
#pragma warning disable CS0618
        runStats = FindFirstObjectByType<RunStats>();
#pragma warning restore CS0618
    }
    private void Update()
    {
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
        bool escape = Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;
#else
        bool escape = Input.GetKeyDown(KeyCode.Escape);
#endif
        if (!escape) return;
        if (!opened) { if (!PauseManager.IsPaused) Open(); }
        else if (optionsPanel.activeSelf || confirmPanel.activeSelf) ShowMain();
        else Close();
    }
    public void Open()
    {
        if (opened || PauseManager.IsPaused) return;
        opened = true; PauseManager.Request(this); content.SetActive(true); ShowMain();
        inventoryPanel.Refresh(); statsPanel.Refresh();
        int seconds = runStats != null ? runStats.DisplayedSeconds : 0;
        string timerLabel = runStats != null && runStats.TimerFinished ? "Tiempo extra" : "Tiempo restante";
        summary.text = (string.IsNullOrEmpty(mapDisplayName) ? SceneManager.GetActiveScene().name : mapDisplayName)
            + $"\nNivel: {(experience != null ? experience.Level : 1)}\n{timerLabel}: {seconds/60:00}:{seconds%60:00}\nBajas: {(runStats != null ? runStats.Kills : 0)}\nDinero: {(runStats != null ? runStats.Money : 0)}";
    }
    public void Close()
    {
        tooltip.Hide(); content.SetActive(false);
        if (!opened) return;
        opened = false; PauseManager.Release(this);
    }
    private void ShowMain()
    {
        tooltip.Hide(); optionsPanel.SetActive(false); confirmPanel.SetActive(false); overlayBlocker.SetActive(false); pendingScene = null;
        Select(continueButton.gameObject);
    }
    private void ShowOptions()
    {
        tooltip.Hide(); overlayBlocker.SetActive(true); optionsPanel.SetActive(true); confirmPanel.SetActive(false);
        sensitivitySlider.SetValueWithoutNotify(GameSettings.CameraSensitivity); zoomSlider.SetValueWithoutNotify(GameSettings.ZoomSpeed); UpdatePercentages(); Select(sensitivitySlider.gameObject);
    }
    private void UpdatePercentages()
    {
        sensitivityPercent.SetText("{0}%", Mathf.RoundToInt(sensitivitySlider.value * 100));
        zoomPercent.SetText("{0}%", Mathf.RoundToInt(zoomSlider.value * 100));
    }
    private void Confirm(string scene, string message)
    {
        tooltip.Hide(); pendingScene = scene; confirmMessage.text = message;
        overlayBlocker.SetActive(true); optionsPanel.SetActive(false); confirmPanel.SetActive(true); Select(noButton.gameObject);
    }
    private void LoadConfirmed()
    {
        if (string.IsNullOrEmpty(pendingScene)) return;
        string scene = pendingScene;
        var character = GameSession.Ensure().Character;
        GameSession.NewRun();
        if (scene == restartSceneName) GameSession.Ensure().Character = character;
        Close(); PauseManager.ClearAll(); SceneManager.LoadScene(scene);
    }
    private static void Select(GameObject obj) { if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(obj); }
    [ContextMenu("Aplicar tema")]
    public void ApplyTheme()
    {
        foreach (var image in GetComponentsInChildren<ThemedImage>(true)) image.Apply(theme);
        foreach (var text in GetComponentsInChildren<ThemedText>(true)) text.Apply(theme);
    }
    private void OnDisable() { if (opened) Close(); }
    private void OnDestroy() { if (opened) Close(); }
}
