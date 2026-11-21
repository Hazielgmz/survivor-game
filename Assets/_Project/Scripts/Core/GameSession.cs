using System.Collections.Generic;
using UnityEngine;

// Owns runtime state only. Configuration assets are never mutated during a run.
public sealed class GameSession : MonoBehaviour
{
    public static GameSession Instance { get; private set; }
    public ProgressionBalance Balance { get; set; }
    public List<PlayerInventory.PowerEntry> Powers = new List<PlayerInventory.PowerEntry>();
    public List<PlayerInventory.ItemEntry> Items = new List<PlayerInventory.ItemEntry>();
    public List<ChestItemEntry> ChestItems = new List<ChestItemEntry>();
    public int CrownedOpened;
    public float JackpotDifficultyBonus;
    public float EnemyDifficultyMultiplier => 1f + JackpotDifficultyBonus;
    public int MoneySpent;
    public int FatalSavesUsed;
    public List<StatModifier> Modifiers = new List<StatModifier>();
    public HashSet<ItemData> Banished = new HashSet<ItemData>();
    public CharacterData Character;
    public bool HasMapProgress;
    public float SavedHealth, SavedXp, SavedElapsed, SavedMoneyRemainder;
    public int SavedLevel = 1, SavedMoney, SavedKills, SavedHighestLevel = 1;
    public void CaptureMapProgress()
    {
        var player = GameObject.FindGameObjectWithTag("Player");
        if (player == null) return;
        SavedHealth = player.GetComponent<Health>().Current;
        var xp = player.GetComponent<PlayerExperience>();
        SavedXp = xp.CurrentXp; SavedLevel = xp.Level;
        var run = FindAnyObjectByType<RunStats>();
        if (run != null) run.Capture(this);
        HasMapProgress = true;
    }
    public int Refreshes, Skips, Banishes;
    public static GameSession Ensure()
    {
        if (Instance == null) new GameObject("GameSession").AddComponent<GameSession>();
        return Instance;
    }
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatic() => Instance = null;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Bootstrap() => Ensure();
    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance=this; DontDestroyOnLoad(gameObject);
    }
    public static void NewRun()
    {
        var session=Ensure();
        session.Powers=new List<PlayerInventory.PowerEntry>();
        session.Items=new List<PlayerInventory.ItemEntry>();
        session.ChestItems=new List<ChestItemEntry>();
        session.JackpotDifficultyBonus = 0f;
        session.CrownedOpened=session.MoneySpent=session.FatalSavesUsed=0;
        session.Modifiers=new List<StatModifier>();
        session.Banished.Clear(); session.Refreshes=session.Skips=session.Banishes=0;
        session.Character=null; session.HasMapProgress=false;
    }
}
