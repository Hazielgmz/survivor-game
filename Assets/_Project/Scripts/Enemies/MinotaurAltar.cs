using UnityEngine;
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
using UnityEngine.InputSystem;
#endif

public sealed class MinotaurAltar : MonoBehaviour
{
    [SerializeField] private GameObject bossPrefab;
    [SerializeField] private Transform spawnPoint, enemyContainer;
    [SerializeField] private BossEncounterUI ui;
    [SerializeField] private BossPortal portal;
    [SerializeField] private GameOverPanel victoryPanel;
    [SerializeField, Min(1f)] private float interactionRadius = 4f;
    [SerializeField] private string summonName;
    private Transform player;
    private MinotaurBoss boss;
    public bool Summoned { get; private set; }
    private void Start()
    {
        var obj = GameObject.FindGameObjectWithTag("Player"); player = obj != null ? obj.transform : null;
        if (portal != null) portal.gameObject.SetActive(false);
    }
    private void Update()
    {
        if (Summoned || player == null) return;
        bool near = Vector3.Distance(player.position, transform.position) <= interactionRadius;
        string title = !string.IsNullOrEmpty(summonName) ? summonName :
            bossPrefab.GetComponent<ForestEnemyVisual>() != null ? "Roble Hueco" : "Minotauro";
        ui.SetPrompt(near && !PauseManager.IsPaused ? $"[E] Invocar al {title}" : "");
        if (near && InteractPressed()) TrySummon(player);
    }
    public bool TrySummon(Transform target)
    {
        if (Summoned || PauseManager.IsPaused || target == null || !target.CompareTag("Player") ||
            Vector3.Distance(target.position, transform.position) > interactionRadius ||
            !target.TryGetComponent<Health>(out var health) || health.IsDead) return false;
        if (PoolManager.Instance == null || !BossGround.TrySample(spawnPoint.position, out var ground))
        { Debug.LogError("Altar: falta PoolManager o terreno válido para invocar.", this); return false; }
        Summoned = true; ui.SetPrompt("");
        var instance = PoolManager.Instance.Get(bossPrefab, ground, Quaternion.identity);
        instance.transform.SetParent(enemyContainer, true);
        boss = instance.GetComponent<MinotaurBoss>(); boss.Initialize(target, endsRun: victoryPanel != null);
        boss.Defeated += HandleDefeat; ui.Bind(boss);
        AudioManager.BeginBoss();
        AudioManager.PlayAt(SoundCue.BossSummon, ground);
        return true;
    }
    private void HandleDefeat(Vector3 position)
    {
        boss.Defeated -= HandleDefeat;
        if (victoryPanel != null)
        {
            victoryPanel.ShowVictory();
            return;
        }
        AudioManager.ResumeMapMusic();
        if (portal == null) return;
        portal.transform.position = position;
        portal.gameObject.SetActive(true);
        portal.Initialize(ui);
    }
    private void OnDestroy() { if (boss != null) boss.Defeated -= HandleDefeat; }
    public static bool InteractPressed()
    {
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
        return Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame;
#else
        return Input.GetKeyDown(KeyCode.E);
#endif
    }
}
