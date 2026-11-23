using UnityEngine;

public sealed class BossPortal : MonoBehaviour, IMapInteraction
{
    [SerializeField] private string nextScene = "Map2";
    private bool loading;
    private Collider player;
    public void Initialize()
    {
        loading = false;
        player = null;
        MapLandmark.Track(this, MapLandmark.Kind.Portal);
    }
    private void OnTriggerStay(Collider other)
    { if (other.CompareTag("Player")) player = other; }
    private void OnTriggerExit(Collider other)
    { if (other == player) player = null; }
    private void Update()
    {
        if (player == null || loading || PauseManager.IsPaused) return;
        bool available = Application.CanStreamedLevelBeLoaded(nextScene);
        float distance = (player.transform.position - transform.position).sqrMagnitude;
        InteractionPrompt.Offer(this, distance, "Viajar al siguiente mapa",
            available ? "Portal de salida" : "El siguiente mapa todavía no está disponible", available);
    }
    bool IMapInteraction.TryInteract() => Travel();

    public bool Travel()
    {
        if (loading || PauseManager.IsPaused) return false;
        if (!Application.CanStreamedLevelBeLoaded(nextScene))
        {
            Debug.LogError($"Portal: habilita '{nextScene}' en Build Settings para continuar. La partida se conserva.", this);
            return false;
        }
        loading = true;
        // GameSession already retains powers/tools. Do not reset it at a map transition.
        loading = MapTransition.Travel(nextScene);
        if (loading) AudioManager.PlayUi(SoundCue.Portal, .9f);
        return loading;
    }
    private void OnDisable() => player = null;
}
