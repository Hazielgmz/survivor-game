using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.EventSystems;

public sealed class GameOverPanel : MonoBehaviour
{
    [SerializeField] private GameObject summaryPanel, optionsPanel;
    [SerializeField] private TMP_Text timeText, levelText, killsText;
    [SerializeField] private TMP_Text summaryTitle;
    [SerializeField] private Button continueButton, menuButton, restartButton;
    [SerializeField] private string menuScene = "MainMenu", restartScene = "Map1";
    private Health health;
    private RunStats stats;
    private bool handled;

    // The controller stays active; both visual panels start inactive to receive OnDied.
    private void Start()
    {
        summaryPanel.SetActive(false); optionsPanel.SetActive(false);
        var player = GameObject.FindGameObjectWithTag("Player");
        health = player != null ? player.GetComponent<Health>() : null;
        stats = FindAnyObjectByType<RunStats>();
        if (health != null) health.OnDied += HandleDeath;
        else Debug.LogError("GameOverPanel: no se encontró Health en Player.", this);
        continueButton.onClick.AddListener(Continue);
        menuButton.onClick.AddListener(GoToMenu);
        restartButton.onClick.AddListener(Restart);
        if (health != null && health.IsDead) HandleDeath();
    }

    private void HandleDeath() => FinishRun(false);
    public void ShowVictory() => FinishRun(true);

    private void FinishRun(bool victory)
    {
        if (handled) return;
        handled = true;
        AudioManager.EndRun(victory);
        stats?.StopRun();
        var experience = health.GetComponent<PlayerExperience>();
        stats?.ReportLevel(experience != null ? experience.Level : 1);
        if (stats != null) RunRecords.SaveCompletedRun(stats);
        var movement = health.GetComponent<PlayerMovement>();
        if (movement != null) movement.enabled = false;
        foreach (var camera in FindObjectsByType<CameraFollow>(FindObjectsSortMode.None)) camera.enabled = false;
        foreach (var pause in FindObjectsByType<PauseMenu>(FindObjectsSortMode.None))
        { pause.Close(); pause.enabled = false; }
        if (victory && summaryTitle != null) summaryTitle.text = "¡VICTORIA!";
        if (!victory) health.GetComponent<PlayerAnimationDriver>()?.Die();
        PauseManager.Request(this);
        Time.timeScale = 0f;
        float duration = 0f;
        if (!victory)
        {
            foreach (var animator in health.GetComponentsInChildren<Animator>())
            {
                animator.updateMode = AnimatorUpdateMode.UnscaledTime;
                if (animator.gameObject.name != "Visual") continue;
                animator.Update(0f);
                var clips = animator.GetCurrentAnimatorClipInfo(0);
                foreach (var clip in clips) duration = Mathf.Max(duration, clip.clip.length);
            }
        }
        Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
        StartCoroutine(ShowSummary(duration));
    }

    private IEnumerator ShowSummary(float duration)
    {
        yield return new WaitForSecondsRealtime(duration);
        int seconds = Mathf.FloorToInt(stats != null ? stats.ElapsedTime : 0f);
        string time = seconds >= 3600 ? $"{seconds / 3600}:{seconds / 60 % 60:00}:{seconds % 60:00}"
            : $"{seconds / 60:00}:{seconds % 60:00}";
        timeText.text = "Tiempo total: " + time;
        levelText.text = "Nivel alcanzado: " + (stats != null ? stats.HighestLevel : 1);
        killsText.text = "Bajas: " + (stats != null ? stats.Kills : 0);
        transform.SetAsLastSibling(); summaryPanel.SetActive(true);
        Select(continueButton);
    }
    private static void Select(Button button)
    { if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(button.gameObject); }
    private void Continue()
    { summaryPanel.SetActive(false); optionsPanel.SetActive(true); Select(menuButton); }
    private void GoToMenu() => Load(menuScene);
    private void Restart() => Load(restartScene);
    private void Load(string scene)
    {
        if (!Application.CanStreamedLevelBeLoaded(scene))
        { Debug.LogError($"Game over: la escena '{scene}' no existe o no está habilitada en Build Settings.", this); return; }
        var character = GameSession.Ensure().Character;
        GameSession.NewRun();
        if (scene == restartScene) GameSession.Ensure().Character = character;
        stats?.ResetRun(); PauseManager.ClearAll(); Time.timeScale = 1f;
        SceneManager.LoadScene(scene);
    }
    private void OnDisable()
    {
        if (health != null) health.OnDied -= HandleDeath;
        StopAllCoroutines();
        if (continueButton != null) continueButton.onClick.RemoveListener(Continue);
        if (menuButton != null) menuButton.onClick.RemoveListener(GoToMenu);
        if (restartButton != null) restartButton.onClick.RemoveListener(Restart);
    }
}
