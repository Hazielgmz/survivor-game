using UnityEngine;

public sealed class MinotaurAltar : MonoBehaviour, IMapInteraction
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
    private string bossName;
    public bool Summoned { get; private set; }
    private void Start()
    {
        var obj = GameObject.FindGameObjectWithTag("Player"); player = obj != null ? obj.transform : null;
        if (portal != null) portal.gameObject.SetActive(false);
        bossName = !string.IsNullOrEmpty(summonName) ? summonName :
            bossPrefab.GetComponent<ForestEnemyVisual>() != null ? "Roble Hueco" : "Minotauro";
        MapLandmark.Track(this, MapLandmark.Kind.Boss);
    }
    private void Update()
    {
        if (Summoned || player == null || PauseManager.IsPaused) return;
        float distance = (player.position - transform.position).sqrMagnitude;
        if (distance <= interactionRadius * interactionRadius)
            InteractionPrompt.Offer(this, distance, "Invocar a " + bossName, "Altar del jefe");
    }

    bool IMapInteraction.TryInteract() => TrySummon(player);

    public bool TrySummon(Transform target)
    {
        if (Summoned || PauseManager.IsPaused || target == null || !target.CompareTag("Player") ||
            Vector3.Distance(target.position, transform.position) > interactionRadius ||
            !target.TryGetComponent<Health>(out var health) || health.IsDead) return false;
        if (PoolManager.Instance == null || !BossGround.TrySample(spawnPoint.position, out var ground))
        { Debug.LogError("Altar: falta PoolManager o terreno válido para invocar.", this); return false; }
        Summoned = true;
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
        portal.Initialize();
        FindAnyObjectByType<ChestSpawner>()?.SpawnBossRewards(portal.transform);
    }
    private void OnDestroy() { if (boss != null) boss.Defeated -= HandleDefeat; }
}
