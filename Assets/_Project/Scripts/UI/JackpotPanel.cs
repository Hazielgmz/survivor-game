using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public sealed class JackpotPanel : MonoBehaviour
{
    private static readonly string[] OutcomeNames = { "Jackpot", "Cura", "Objeto", "Triple apuesta", "Mala suerte", "Emboscada", "Sin premio" };
    private static readonly Color Gold = new Color32(249, 188, 79, 255);
    private static readonly Color Paper = new Color32(255, 241, 212, 255);
    private static readonly Color Warning = new Color32(255, 141, 125, 255);

    private const float ReelStep = 72f;
    private const float ReelIconSize = 62f;
    private const float ReelWindowHeight = 222f;
    private readonly Image[,] reels = new Image[3, 4];
    private readonly Image[,] legendIcons = new Image[JackpotMachine.SymbolCount, 3];
    private readonly TMP_Text[] legendDescriptions = new TMP_Text[JackpotMachine.SymbolCount];
    private TMP_Text result, status, funds, price;
    private Button spinButton, exitButton;
    private JackpotMachine machine;
    private ChestSpawner chests;
    private CameraFollow cameraRig;
    private UITheme theme;
    private float spinStarted, readyAt;
    private int openedFrame;
    private bool closeAfterSpin;
    private bool repeatWithInteract;

    internal static JackpotPanel Create(Canvas canvas, ChestSpawner owner)
    {
        var root = GameUiLayout.CreateRect("PanelJackpot", canvas.transform);
        var panel = root.gameObject.AddComponent<JackpotPanel>();
        panel.chests = owner;
        panel.cameraRig = FindAnyObjectByType<CameraFollow>();
        var pause = FindAnyObjectByType<PauseMenu>();
        panel.theme = pause != null ? pause.theme : null;
        panel.Build(root);
        root.gameObject.SetActive(false);
        return panel;
    }

    internal bool Open(JackpotMachine target)
    {
        if (machine != null || PauseManager.IsPaused) return false;
        machine = target;
        openedFrame = Time.frameCount;
        readyAt = Time.unscaledTime;
        closeAfterSpin = false;
        repeatWithInteract = false;
        transform.SetAsLastSibling();
        gameObject.SetActive(true);
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
        for (int index = 0; index < JackpotMachine.SymbolCount; index++)
        {
            legendDescriptions[index].text = machine.DescribeCombination((JackpotMachine.Outcome)index);
            for (int column = 0; column < 3; column++) legendIcons[index, column].sprite = machine.Symbol(index);
        }
        RenderOutcome();
        RefreshButtons();
        if (cameraRig != null) cameraRig.SetJackpotFocus(machine.transform);
        PauseManager.Request(this);
        return true;
    }

    private void Update()
    {
        if (machine == null) { Close(); return; }
        if (!machine.CanUse) { Close(); return; }
        if (Time.frameCount == openedFrame) return;

        if (ExitPressed()) RequestExit();
        if (machine == null) return;

        repeatWithInteract = InteractHeld() && (repeatWithInteract || InteractionPrompt.InteractPressed());
        float now = Time.unscaledTime;
        if (machine.IsSpinning)
        {
            float progress = Mathf.Clamp01((now - spinStarted) / machine.SpinSeconds);
            machine.Animate(progress);
            AnimateReels(progress);
            if (progress < 1f) return;

            machine.FinishSpin();
            if (closeAfterSpin)
            {
                Close();
                return;
            }
            readyAt = now + .55f;
            RenderOutcome();
        }

        RefreshButtons();
        if (repeatWithInteract) TrySpin();
    }

    private void TrySpin()
    {
        if (machine == null || Time.unscaledTime < readyAt || !machine.BeginSpin()) return;
        spinStarted = Time.unscaledTime;
        result.color = Paper;
        result.text = "Girando…";
        AudioManager.PlayUi(SoundCue.Chest, .6f);
        RefreshButtons();
        AnimateReels(0f);
    }

    private void RequestExit()
    {
        if (machine == null) return;
        if (machine.IsSpinning)
        {
            closeAfterSpin = true;
            exitButton.interactable = false;
            return;
        }
        Close();
    }

    private void Close()
    {
        if (machine != null)
        {
            machine.Animate(1f);
            if (machine.CanUse) chests.PresentJackpotRewards();
        }
        machine = null;
        gameObject.SetActive(false);
    }

    private void OnDisable()
    {
        if (machine != null) machine.Animate(1f);
        machine = null;
        if (cameraRig != null) cameraRig.SetJackpotFocus(null);
        PauseManager.Release(this);
    }

    private void RefreshButtons()
    {
        price.text = $"Tirar  ·  {machine.Price:N0} $";
        funds.text = $"Saldo  {machine.Balance:N0} $";
        bool available = machine.CanAfford;
        status.text = machine.IsSpinning ? "Mantén E para repetir" : available ? machine.Status() : "Saldo insuficiente";
        spinButton.interactable = available && !machine.IsSpinning && Time.unscaledTime >= readyAt;
        exitButton.interactable = !closeAfterSpin;
    }

    private void RenderOutcome()
    {
        var outcome = machine.LastOutcome;
        int index = outcome.HasValue ? (int)outcome.Value : -1;
        var color = index >= (int)JackpotMachine.Outcome.BadLuck ? Warning : Gold;
        for (int i = 0; i < 3; i++) SetReel(i, index < 0 ? i : machine.ReelSymbol(i), 0f);
        for (int i = 0; i < legendDescriptions.Length; i++) legendDescriptions[i].color = i == index ? color : Paper;
        result.color = color;
        if (index < 0) result.text = "Pulsa E para tirar · Mantén E para repetir";
        else result.text = string.IsNullOrEmpty(machine.LastResult)
            ? OutcomeNames[index]
            : $"{OutcomeNames[index]}  ·  {machine.LastResult}";
    }

    private void AnimateReels(float progress)
    {
        for (int i = 0; i < 3; i++)
        {
            int finalSymbol = machine.ReelSymbol(i);
            float stop = .62f + .19f * i;
            if (progress >= stop)
            {
                SetReel(i, finalSymbol, 0f);
                continue;
            }
            int cycles = 9 + i * 3;
            float turns = cycles * (1f - Mathf.Pow(1f - progress / stop, 2f));
            int step = Mathf.FloorToInt(turns);
            int index = (finalSymbol + step - cycles + 3 * JackpotMachine.SymbolCount) % JackpotMachine.SymbolCount;
            SetReel(i, index, turns - step);
        }
    }

    private void SetReel(int index, int symbol, float offset)
    {
        // The fourth icon enters from below during the scroll and sits outside the mask at rest.
        for (int row = 0; row < reels.GetLength(1); row++)
        {
            var image = reels[index, row];
            int icon = (symbol + row + JackpotMachine.SymbolCount - 1) % JackpotMachine.SymbolCount;
            float distanceFromCenter = offset + 1 - row;
            image.sprite = machine.Symbol(icon);
            image.color = new Color(1f, 1f, 1f, Mathf.Lerp(1f, .65f, Mathf.Abs(distanceFromCenter)));
            image.rectTransform.anchoredPosition = Vector2.up * (distanceFromCenter * ReelStep);
        }
    }

    private void Build(RectTransform root)
    {
        GameUiLayout.Surface(root, new Color(0f, 0f, 0f, .35f), raycast: true);
        var board = GameUiLayout.CreateRect("Máquina", root);
        GameUiLayout.Position(board, new Vector2(.5f, 0f), new Vector2(.5f, 0f), new Vector2(0f, 30f), new Vector2(890f, 605f));
        GameUiLayout.Surface(board, new Color32(28, 19, 30, 255), theme != null ? theme.panel : null);
        var trim = GameUiLayout.CreateRect("Marco superior", board);
        GameUiLayout.Position(trim, new Vector2(.5f, 1f), new Vector2(.5f, 1f), Vector2.zero, new Vector2(842f, 4f));
        GameUiLayout.Surface(trim, Gold);

        var title = Label("Título", board, 29, Gold, 0, 268, 400, 47, FontStyles.Bold);
        title.text = "JACKPOT";
        funds = Label("Saldo", board, 20, Paper, 303, 268, 210, 43);
        for (int i = 0; i < 3; i++)
        {
            var window = GameUiLayout.CreateRect($"Rodillo {i + 1}", board);
            GameUiLayout.Position(window, new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2((i - 1) * 187, 133f), new Vector2(169f, ReelWindowHeight));
            GameUiLayout.Surface(window, new Color32(55, 34, 48, 255), theme != null ? theme.slot : null);
            window.gameObject.AddComponent<RectMask2D>();
            for (int row = 0; row < reels.GetLength(1); row++)
                reels[i, row] = Icon(window, 0, 0, ReelIconSize);
            var frame = GameUiLayout.CreateRect("Línea central", board);
            GameUiLayout.Position(frame, new Vector2(.5f, .5f), new Vector2(.5f, .5f),
                new Vector2((i - 1) * 187, 133f), new Vector2(169f, ReelStep));
            for (int edge = -1; edge <= 1; edge += 2)
            {
                var line = GameUiLayout.CreateRect("Borde", frame);
                GameUiLayout.Position(line, new Vector2(.5f, .5f), new Vector2(.5f, .5f),
                    new Vector2(0, edge * ReelStep / 2f), new Vector2(163, 2));
                GameUiLayout.Surface(line, new Color32(218, 159, 72, 170));
            }
        }

        result = Label("Resultado", board, 27, Gold, 0, 2, 818, 45, FontStyles.Bold);
        status = Label("Estado", board, 21, Paper, 0, -36, 818, 30);
        BuildGlossary(board);
        spinButton = CreateButton(board, "Tirar", -139, Gold, new Color32(35, 22, 28, 255), out price);
        exitButton = CreateButton(board, "Salir", 139, new Color32(67, 46, 62, 255), Paper, out _);
        spinButton.onClick.AddListener(TrySpin);
        exitButton.onClick.AddListener(RequestExit);
    }

    private void BuildGlossary(RectTransform board)
    {
        var glossary = GameUiLayout.CreateRect("Glosario", board);
        GameUiLayout.Position(glossary, new Vector2(.5f, .5f), new Vector2(.5f, .5f),
            new Vector2(0, -138f), new Vector2(842, 154));
        GameUiLayout.Surface(glossary, new Color32(42, 29, 40, 255), theme != null ? theme.slot : null);
        Label("Encabezado", glossary, 21, Gold, 0, 55, 800, 32, FontStyles.Bold).text = "Combinaciones de tres símbolos iguales";
        for (int i = 0; i < legendDescriptions.Length; i++)
        {
            float x = -405 + (i % 2) * 423;
            float y = 19 - (i / 2) * 35;
            for (int j = 0; j < 3; j++) legendIcons[i, j] = Icon(glossary, x + 15 + 28 * j, y, 25);
            var label = Label($"Combinación {i + 1}", glossary, 20, Paper, x + 247, y, 306, 35);
            label.alignment = TextAlignmentOptions.MidlineLeft;
            legendDescriptions[i] = label;
        }
    }

    private static Image Icon(RectTransform parent, float x, float y, float size)
    {
        var rect = GameUiLayout.CreateRect("Símbolo", parent);
        var center = new Vector2(.5f, .5f);
        GameUiLayout.Position(rect, center, center, new Vector2(x, y), new Vector2(size, size));
        var image = GameUiLayout.Surface(rect, Color.white);
        image.preserveAspect = true;
        return image;
    }

    private TMP_Text Label(string name, RectTransform parent, int size, Color color, float x, float y,
        float width, float height, FontStyles style = FontStyles.Normal)
    {
        var rect = GameUiLayout.CreateRect(name, parent);
        var center = new Vector2(.5f, .5f);
        GameUiLayout.Position(rect, center, center, new Vector2(x, y), new Vector2(width, height));
        var label = GameUiLayout.Text(rect, theme, size, color, TextAlignmentOptions.Center, style);
        label.enableAutoSizing = true;
        label.fontSizeMin = size * .65f;
        label.fontSizeMax = size;
        return label;
    }

    private Button CreateButton(RectTransform parent, string text, float x, Color background, Color foreground, out TMP_Text label)
    {
        var rect = GameUiLayout.CreateRect(text, parent);
        var center = new Vector2(.5f, .5f);
        GameUiLayout.Position(rect, center, center, new Vector2(x, -254f), new Vector2(252f, 57f));
        var surface = GameUiLayout.Surface(rect, background, theme != null ? theme.button : null, true);
        var button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = surface;
        label = Label(text, rect, 23, foreground, 0, 0, 236, 53, FontStyles.Bold);
        label.text = text;
        return button;
    }

    private static bool InteractHeld()
    {
#if ENABLE_INPUT_SYSTEM
        return Keyboard.current != null && Keyboard.current.eKey.isPressed;
#else
        return Input.GetKey(KeyCode.E);
#endif
    }

    private static bool ExitPressed()
    {
#if ENABLE_INPUT_SYSTEM
        return Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;
#else
        return Input.GetKeyDown(KeyCode.Escape);
#endif
    }
}
