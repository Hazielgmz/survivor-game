using TMPro;
using UnityEngine;
using Image = UnityEngine.UI.Image;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public interface IMapInteraction
{
    bool TryInteract();
}

public sealed class InteractionPrompt : MonoBehaviour
{
    private static InteractionPrompt instance;
    private UITheme theme;
    private Image badge;
    private TMP_Text action, detail;
    private IMapInteraction target;
    private float distance;
    private int submittedFrame = -1;
    private string actionText, detailText;
    private bool available;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetInstance() => instance = null;

    internal static void Offer(IMapInteraction candidate, float squaredDistance, string title, string subtitle, bool canInteract = true)
    {
        if (PauseManager.IsPaused || MapTransition.IsActive) return;
        var prompt = instance != null ? instance : Create();
        if (prompt == null || (prompt.submittedFrame == Time.frameCount && squaredDistance >= prompt.distance)) return;
        prompt.submittedFrame = Time.frameCount;
        prompt.target = candidate;
        prompt.distance = squaredDistance;
        prompt.actionText = title;
        prompt.detailText = subtitle;
        prompt.available = canInteract;
        prompt.gameObject.SetActive(true);
    }

    internal static bool InteractPressed()
    {
#if ENABLE_INPUT_SYSTEM
        return Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame;
#else
        return Input.GetKeyDown(KeyCode.E);
#endif
    }

    private static InteractionPrompt Create()
    {
        var hud = FindAnyObjectByType<HudController>();
        var canvas = hud != null ? hud.GetComponentInParent<Canvas>() : null;
        if (canvas == null) return null;

        var rect = GameUiLayout.CreateRect("Aviso de interacción", canvas.transform);
        instance = rect.gameObject.AddComponent<InteractionPrompt>();
        var pause = FindAnyObjectByType<PauseMenu>();
        instance.theme = pause != null ? pause.theme : null;
        instance.Build(rect);
        return instance;
    }

    private void Build(RectTransform rect)
    {
        var ink = theme != null ? theme.headerColor : new Color(.09f, .08f, .1f);
        var paper = theme != null ? theme.textColor : Color.white;
        var dim = theme != null ? theme.dimTextColor : new Color(.78f, .76f, .75f);
        var plate = theme != null ? theme.slot : null;
        GameUiLayout.Position(rect, new Vector2(.5f, 0f), new Vector2(.5f, .5f), new Vector2(0f, 132f), new Vector2(492f, 76f));
        GameUiLayout.Surface(rect, ink, plate);

        var key = GameUiLayout.CreateRect("Tecla de interacción", rect);
        GameUiLayout.Position(key, new Vector2(0f, .5f), new Vector2(0f, .5f), new Vector2(13f, 0f), new Vector2(52f, 50f));
        badge = GameUiLayout.Surface(key, paper, plate);
        GameUiLayout.Text(GameUiLayout.CreateRect("E", key), theme, 32, ink, TextAlignmentOptions.Center, FontStyles.Bold).text = "E";

        var actionRect = GameUiLayout.CreateRect("Acción", rect);
        GameUiLayout.Stretch(actionRect, new Vector2(81f, 30f), new Vector2(-14f, -5f));
        action = GameUiLayout.Text(actionRect, theme, 25, paper, TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
        action.enableAutoSizing = true;
        action.fontSizeMin = 18;
        action.fontSizeMax = 25;
        action.textWrappingMode = TextWrappingModes.NoWrap;

        var detailRect = GameUiLayout.CreateRect("Detalle", rect);
        GameUiLayout.Stretch(detailRect, new Vector2(81f, 7f), new Vector2(-14f, -45f));
        detail = GameUiLayout.Text(detailRect, theme, 18, dim, TextAlignmentOptions.MidlineLeft);
    }

    private void LateUpdate()
    {
        if (submittedFrame != Time.frameCount || PauseManager.IsPaused || MapTransition.IsActive)
        {
            Hide();
            return;
        }

        action.text = actionText;
        detail.text = detailText;
        badge.color = available
            ? theme != null ? theme.accentColor : new Color(1f, .76f, .33f)
            : theme != null ? theme.dimTextColor : Color.gray;
        if (available && InteractPressed() && target.TryInteract()) Hide();
    }

    private void Hide()
    {
        target = null;
        gameObject.SetActive(false);
    }

    private void OnDestroy()
    {
        if (instance == this) instance = null;
    }
}
