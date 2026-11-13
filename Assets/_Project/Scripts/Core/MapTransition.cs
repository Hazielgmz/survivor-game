using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public sealed class MapTransition : MonoBehaviour
{
    [SerializeField, Min(0.01f)] private float fadeSeconds = 0.45f;
    private static MapTransition active;
    private CanvasGroup curtain;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatic() => active = null;
    public static bool Travel(string scene)
    {
        if (active != null || !Application.CanStreamedLevelBeLoaded(scene)) return false;
        var player = GameObject.FindGameObjectWithTag("Player");
        if (player == null || player.GetComponent<Health>().IsDead) return false;
        active = new GameObject("MapTransition").AddComponent<MapTransition>();
        DontDestroyOnLoad(active.gameObject);
        active.StartCoroutine(active.Load(scene));
        return true;
    }
    private IEnumerator Load(string scene)
    {
        var overlay = new GameObject("TransitionCanvas", typeof(Canvas), typeof(CanvasGroup));
        overlay.transform.SetParent(transform, false);
        var canvas = overlay.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 32767;
        curtain = overlay.GetComponent<CanvasGroup>(); curtain.alpha = 0;
        var image = new GameObject("Fade", typeof(RectTransform), typeof(UnityEngine.UI.Image));
        image.transform.SetParent(overlay.transform, false);
        var rect = (RectTransform)image.transform;
        rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        image.GetComponent<UnityEngine.UI.Image>().color = Color.black;
        PauseManager.Request(this);
        GameSession.Ensure().CaptureMapProgress();
        yield return Fade(0, 1);
        yield return SceneManager.LoadSceneAsync(scene);
        PauseManager.Request(this);
        yield return null; // let scene references and HUD initialize under the curtain
        yield return Fade(1, 0);
        PauseManager.Release(this);
        active = null; Destroy(gameObject);
    }
    private IEnumerator Fade(float from, float to)
    {
        for (float t = 0; t < fadeSeconds; t += Time.unscaledDeltaTime)
        { curtain.alpha = Mathf.Lerp(from, to, t / fadeSeconds); yield return null; }
        curtain.alpha = to;
    }
    private void OnDestroy() { PauseManager.Release(this); if (active == this) active = null; }
}
