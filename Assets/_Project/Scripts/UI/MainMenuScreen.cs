using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public sealed class MainMenuScreen : MonoBehaviour
{
    public CharacterData playableCharacter;
    public CharacterData fireCharacter;
    private Sprite waterPortrait;
    private CharacterData Selected => selection == 0 ? playableCharacter : selection == 1 ? fireCharacter : null;
    public Image portrait;
    public TMP_Text characterName, kills, time;
    public TMP_Text[] achievementRows;
    public Button play;
    public GameObject home, options, achievements, credits;
    private int selection;

    private void Start()
    {
        PauseManager.ClearAll();
        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        kills.text = RunRecords.HasRecord ? RunRecords.BestKills.ToString() : "—";
        int seconds = RunRecords.BestSeconds;
        time.text = RunRecords.HasRecord ? $"{seconds / 60:00}:{seconds % 60:00}" : "—:—";
        for (int i = 0; i < achievementRows.Length; i++)
        {
            var item = RunRecords.Achievements[i];
            bool unlocked = RunRecords.IsUnlocked(i);
            achievementRows[i].text = item.Hidden && !unlocked
                ? "???\nLogro oculto"
                : $"{item.Name}{(unlocked ? "  ·  Desbloqueado" : "")}\n{item.Hint}";
        }
        waterPortrait = portrait.sprite;
        RefreshSelection();
    }

    public void Previous() { selection = (selection + 2) % 3; RefreshSelection(); }
    public void Next() { selection = (selection + 1) % 3; RefreshSelection(); }
    private void RefreshSelection()
    {
        portrait.sprite = selection == 0 ? waterPortrait : Selected?.portrait;
        portrait.enabled = portrait.sprite != null;
        characterName.text = selection == 0 ? "Mago de agua" : Selected != null ? Selected.displayName : $"Personaje {selection + 1}\nPróximamente";
        play.interactable = Selected != null;
    }
    public void Play()
    {
        if (Selected == null) return;
        GameSession.NewRun();
        GameSession.Ensure().Character = Selected;
        SceneManager.LoadScene("Map1");
    }
    public void ShowOptions() => Show(options);
    public void ShowAchievements() => Show(achievements);
    public void ShowCredits() => Show(credits);
    public void Back() => Show(home);
    public void Quit() => Application.Quit();
    private void Show(GameObject panel)
    {
        foreach (var page in new[] { home, options, achievements, credits }) page.SetActive(page == panel);
    }
}
