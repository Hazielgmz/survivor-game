using UnityEngine;
using UnityEngine.SceneManagement;

public sealed class BossPortal : MonoBehaviour
{
    [SerializeField] private string nextScene = "Map2";
    private BossEncounterUI ui;
    private bool loading;
    private Collider player;
    private bool unavailable;
    public void Initialize(BossEncounterUI value) { ui = value; loading = false; player = null; }
    private void OnTriggerStay(Collider other)
    { if (other.CompareTag("Player")) player = other; }
    private void OnTriggerExit(Collider other)
    { if (other == player) { player = null; if (ui != null) ui.SetPrompt(""); } }
    private void Update()
    {
        if (player == null || loading || PauseManager.IsPaused) return;
        if (ui != null) ui.SetPrompt(unavailable ? "El siguiente mapa todavía no está disponible" : "[E] Viajar al siguiente mapa");
        if (MinotaurAltar.InteractPressed()) Travel();
    }
    public bool Travel()
    {
        if (loading || PauseManager.IsPaused) return false;
        if (!Application.CanStreamedLevelBeLoaded(nextScene))
        {
            unavailable = true;
            if (ui != null) ui.SetPrompt("El siguiente mapa todavía no está disponible");
            Debug.LogError($"Portal: habilita '{nextScene}' en Build Settings para continuar. La partida se conserva.", this);
            return false;
        }
        loading = true;
        // GameSession already retains powers/tools. Do not reset it at a map transition.
        loading = MapTransition.Travel(nextScene);
        if (loading) AudioManager.PlayUi(SoundCue.Portal, .9f);
        return loading;
    }
    private void OnDisable() { player = null; if (ui != null) ui.SetPrompt(""); }
}
