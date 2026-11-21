using System;
using UnityEngine;

public class RunStats : MonoBehaviour
{
    [SerializeField] private float elapsedTime;
    [SerializeField] private int kills;
    [SerializeField, Min(0f)] private float startSeconds = 600f;
    [SerializeField] private int money;
    private int lastSecond;
    private float moneyRemainder;
    private float timeRemaining;
    public int HighestLevel { get; private set; } = 1;
    public bool IsStopped { get; private set; }
    public void StopRun() => IsStopped = true;
    public void ReportLevel(int level) => HighestLevel = Mathf.Max(HighestLevel, level);
    public void Capture(GameSession session)
    {
        session.SavedElapsed = elapsedTime; session.SavedMoney = money;
        session.SavedMoneyRemainder = moneyRemainder; session.SavedKills = kills;
        session.SavedHighestLevel = HighestLevel;
    }
    public void ResetRun()
    {
        elapsedTime = 0f; kills = money = 0; HighestLevel = 1; IsStopped = false;
        TimerFinished = false; OvertimeElapsed = 0f; timeRemaining = Mathf.Max(0f, startSeconds);
        lastSecond = DisplayedSecond;
        OnSecondChanged?.Invoke(lastSecond);
        OnKillsChanged?.Invoke(kills); OnMoneyChanged?.Invoke(money);
    }

    public float TimeRemaining => timeRemaining;
    public float OvertimeElapsed { get; private set; }
    public int DisplayedSecond => TimerFinished ? Mathf.FloorToInt(OvertimeElapsed) : Mathf.CeilToInt(timeRemaining);
    public float Duration => startSeconds;
    public bool TimerFinished { get; private set; }
    public int Money => money;
    public event Action OnTimerFinished;
    public event Action<int> OnMoneyChanged;

    private void Awake()
    {
        var session = GameSession.Ensure();
        if (session.HasMapProgress)
        {
            elapsedTime = session.SavedElapsed; money = session.SavedMoney;
            moneyRemainder = session.SavedMoneyRemainder; kills = session.SavedKills;
            HighestLevel = Mathf.Max(session.SavedHighestLevel, session.SavedLevel);
        }
        timeRemaining = Mathf.Max(0f, startSeconds);
        lastSecond = DisplayedSecond;
    }

    public float ElapsedTime => elapsedTime;
    public int Kills => kills;
    public event Action<int> OnSecondChanged;
    public event Action<int> OnKillsChanged;

    private void Update()
    {
        if (IsStopped || PauseManager.IsPaused) return;
        float delta = Time.deltaTime;
        elapsedTime += delta;
        if (TimerFinished)
        {
            OvertimeElapsed += delta;
        }
        else
        {
            timeRemaining -= delta;
            if (timeRemaining <= 0f)
            {
                OvertimeElapsed = -timeRemaining;
                timeRemaining = 0f;
                TimerFinished = true;
                OnTimerFinished?.Invoke();
            }
        }
        PublishSecond();
    }

    private void PublishSecond()
    {
        int second = DisplayedSecond;
        if (second == lastSecond) return;
        lastSecond = second;
        OnSecondChanged?.Invoke(second);
    }

    public void AddMoneyReward(float amount)
    {
        moneyRemainder+=Mathf.Max(0,amount);
        int whole=Mathf.FloorToInt(moneyRemainder); moneyRemainder-=whole;
        AddMoney(whole);
    }
    public void AddMoney(int cantidad)
    {
        if (cantidad <= 0) return;
        money += Mathf.Min(cantidad, int.MaxValue - money);
        OnMoneyChanged?.Invoke(money);
    }
    public bool SpendMoney(int amount)
    {
        if (amount < 0 || money < amount) return false;
        money -= amount;
        var session = GameSession.Ensure();
        session.MoneySpent += Mathf.Min(amount, int.MaxValue - session.MoneySpent);
        OnMoneyChanged?.Invoke(money);
        return true;
    }

    [ContextMenu("Probar: saltar a los últimos 5 segundos")]
    private void TestLastSeconds()
    {
        // Una partida terminada no vuelve a disparar su evento de finalización.
        if (TimerFinished) return;
        timeRemaining = 5f;
        PublishSecond();
    }

    [ContextMenu("Probar +10 dinero")]
    private void TestMoney() => AddMoney(10);

    [ContextMenu("Probar +1 baja")]
    private void TestKill() => AddKill();

    public void AddKill()
    {
        if (IsStopped) return;
        kills++;
        OnKillsChanged?.Invoke(kills);
    }
}
