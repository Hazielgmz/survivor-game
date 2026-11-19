using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public sealed class MapTransition : MonoBehaviour
{
    [SerializeField, Min(0.01f)] private float fadeSeconds = 0.45f;
    private static MapTransition active;
    private CanvasGroup curtain;

    public static bool IsActive => active != null;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatic() => active = null;

    public static bool Travel(string scene)
    {
        var player = GameObject.FindGameObjectWithTag("Player");
        return player != null && player.TryGetComponent<Health>(out var health) && !health.IsDead
            && Begin(scene, () => GameSession.Ensure().CaptureMapProgress());
    }

    public static bool StartRun(string scene, CharacterData character = null)
    {
        return Begin(scene, () =>
        {
            GameSession.NewRun();
            GameSession.Ensure().Character = character;
        });
    }

    private static bool Begin(string scene, Action prepareSession)
    {
        if (IsActive) return false;
        if (string.IsNullOrEmpty(scene) || !Application.CanStreamedLevelBeLoaded(scene))
        {
            Debug.LogError($"Transición: la escena '{scene}' no está habilitada.");
            return false;
        }

        active = new GameObject("MapTransition").AddComponent<MapTransition>();
        DontDestroyOnLoad(active.gameObject);
        active.StartCoroutine(active.Load(scene, prepareSession));
        return true;
    }

    private IEnumerator Load(string scene, Action prepareSession)
    {
        var overlay = new GameObject("TransitionCanvas", typeof(Canvas), typeof(CanvasGroup),
            typeof(UnityEngine.UI.GraphicRaycaster));
        overlay.transform.SetParent(transform, false);
        var canvas = overlay.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 32767;
        curtain = overlay.GetComponent<CanvasGroup>();
        curtain.alpha = 0f;
        var image = new GameObject("Fade", typeof(RectTransform), typeof(UnityEngine.UI.Image));
        image.transform.SetParent(overlay.transform, false);
        var rect = (RectTransform)image.transform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        image.GetComponent<UnityEngine.UI.Image>().color = Color.black;

        UnityEngine.EventSystems.EventSystem.current?.SetSelectedGameObject(null);
        PauseManager.Request(this);
        yield return Fade(0f, 1f);

        // Hold the destination under the curtain while its objects initialize.
        SceneManager.sceneLoaded += HoldDestination;
        var loading = SceneManager.LoadSceneAsync(scene);
        if (loading != null)
        {
            prepareSession();
            yield return loading;
            yield return null;
        }

        yield return Fade(1f, 0f);
        Destroy(gameObject);
    }

    private void HoldDestination(Scene scene, LoadSceneMode mode)
    {
        if (mode == LoadSceneMode.Single) PauseManager.Request(this);
    }

    private IEnumerator Fade(float from, float to)
    {
        for (float t = 0f; t < fadeSeconds; t += Time.unscaledDeltaTime)
        {
            curtain.alpha = Mathf.Lerp(from, to, t / fadeSeconds);
            yield return null;
        }
        curtain.alpha = to;
    }

    private void OnDestroy()
    {
        SceneManager.sceneLoaded -= HoldDestination;
        if (active == this) active = null;
        PauseManager.Release(this);
    }
}
