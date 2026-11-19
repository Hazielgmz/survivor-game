using TMPro;
using UnityEngine;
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
    private bool achievementCardsBuilt;

    private void Start()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        kills.text = RunRecords.HasRecord ? RunRecords.BestKills.ToString() : "—";
        int seconds = RunRecords.BestSeconds;
        time.text = RunRecords.HasRecord ? $"{seconds / 60:00}:{seconds % 60:00}" : "—:—";
        waterPortrait = portrait.sprite;
        RefreshSelection();
    }

    private void BuildAchievementCards()
    {
        var gold = new Color32(255, 205, 112, 255);
        var muted = new Color32(193, 199, 214, 255);
        for (int i = 0; i < achievementRows.Length; i++)
        {
            var item = RunRecords.Achievements[i];
            bool unlocked = RunRecords.IsUnlocked(i);
            bool hidden = item.Hidden && !unlocked;
            Color32 accent = unlocked ? gold : muted;
            Color32 badgeColor = unlocked ? new Color32(89, 64, 34, 255) : new Color32(49, 58, 76, 255);
            var title = achievementRows[i];
            var card = title.transform.parent.GetComponent<Image>();
            card.color = unlocked ? new Color32(53, 43, 29, 255) : new Color32(34, 40, 53, 255);

            var stripe = GameUiLayout.CreateRect("Borde de estado", card.transform);
            stripe.anchorMax = Vector2.up;
            stripe.offsetMax = new Vector2(4f, 0f);
            GameUiLayout.Surface(stripe, unlocked ? gold : new Color32(105, 115, 136, 255));

            var icon = GameUiLayout.CreateRect("Icono de estado", card.transform);
            GameUiLayout.Position(icon, new Vector2(0f, .5f), new Vector2(.5f, .5f),
                new Vector2(32f, 0f), new Vector2(38f, 38f));
            GameUiLayout.Surface(icon, badgeColor);
            if (unlocked)
            {
                AddIconShape(icon, "Marca corta", -4f, -3f, 8f, 3f, -45f, accent);
                AddIconShape(icon, "Marca larga", 4f, 1f, 15f, 3f, 45f, accent);
            }
            else if (hidden)
            {
                var symbol = GameUiLayout.CreateRect("Interrogación", icon);
                GameUiLayout.Text(symbol, null, 25, accent, TextAlignmentOptions.Center, FontStyles.Bold).text = "?";
            }
            else
            {
                AddIconShape(icon, "Arco", 0f, 5f, 11f, 10f, 0f, accent);
                AddIconShape(icon, "Hueco", 0f, 4f, 5f, 6f, 0f, badgeColor);
                AddIconShape(icon, "Cerradura", 0f, -4f, 16f, 11f, 0f, accent);
            }

            GameUiLayout.Stretch(title.rectTransform, new Vector2(60f, 32f), new Vector2(-166f, -7f));
            title.text = hidden ? "???" : item.Name;
            title.fontSize = 19f;
            title.fontStyle = FontStyles.Bold;
            title.alignment = TextAlignmentOptions.MidlineLeft;
            title.color = unlocked ? gold : Color.white;

            var description = GameUiLayout.CreateRect("Descripción", card.transform);
            GameUiLayout.Stretch(description, new Vector2(60f, 8f), new Vector2(-16f, -40f));
            GameUiLayout.Text(description, null, 17, muted, TextAlignmentOptions.MidlineLeft).text =
                hidden ? "Logro oculto" : item.Hint;

            var status = GameUiLayout.CreateRect("Estado", card.transform);
            GameUiLayout.Position(status, Vector2.one, Vector2.one,
                new Vector2(-12f, -11f), new Vector2(142f, 23f));
            GameUiLayout.Surface(status, badgeColor);
            var statusLabel = GameUiLayout.CreateRect("Etiqueta", status);
            GameUiLayout.Text(statusLabel, null, 14, accent, TextAlignmentOptions.Center, FontStyles.Bold).text =
                unlocked ? "DESBLOQUEADO" : "BLOQUEADO";
        }
    }

    private static void AddIconShape(RectTransform parent, string name, float x, float y,
        float width, float height, float angle, Color color)
    {
        var shape = GameUiLayout.CreateRect(name, parent);
        var center = new Vector2(.5f, .5f);
        GameUiLayout.Position(shape, center, center, new Vector2(x, y), new Vector2(width, height));
        shape.localRotation = Quaternion.Euler(0f, 0f, angle);
        GameUiLayout.Surface(shape, color);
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
        if (Selected != null) MapTransition.StartRun("Map1", Selected);
    }
    public void ShowOptions() => Show(options);
    public void ShowAchievements()
    {
        if (!achievementCardsBuilt)
        {
            BuildAchievementCards();
            achievementCardsBuilt = true;
        }
        Show(achievements);
    }
    public void ShowCredits() => Show(credits);
    public void Back() => Show(home);
    public void Quit() => Application.Quit();
    private void Show(GameObject panel)
    {
        foreach (var page in new[] { home, options, achievements, credits }) page.SetActive(page == panel);
    }
}
