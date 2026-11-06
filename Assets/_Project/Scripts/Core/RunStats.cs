using System;
using UnityEngine;

public class RunStats : MonoBehaviour
{
    [SerializeField] private float elapsedTime;
    [SerializeField] private int kills;
    [SerializeField, Min(0f)] private float startSeconds = 600f;
    [SerializeField] private int money;
    private int lastSecond;
    private float timeRemaining;

    public float TimeRemaining => timeRemaining;
    public bool TimerFinished { get; private set; }
    public int Money => money;
    public event Action OnTimerFinished;
    public event Action<int> OnMoneyChanged;

    private void Awake()
    {
        timeRemaining = Mathf.Max(0f, startSeconds);
        lastSecond = Mathf.CeilToInt(timeRemaining);
    }

    public float ElapsedTime => elapsedTime;
    public int Kills => kills;
    public event Action<int> OnSecondChanged;
    public event Action<int> OnKillsChanged;

    private void Update()
    {
        elapsedTime += Time.deltaTime;
        if (TimerFinished) return;
        timeRemaining = Mathf.Max(0f, timeRemaining - Time.deltaTime);
        PublishSecond();
        if (timeRemaining <= 0f)
        {
            TimerFinished = true;
            Debug.Log("Tiempo agotado", this);
            OnTimerFinished?.Invoke();
        }
    }

    private void PublishSecond()
    {
        int second = Mathf.CeilToInt(timeRemaining);
        if (second == lastSecond) return;
        lastSecond = second;
        OnSecondChanged?.Invoke(second);
    }

    public void AddMoney(int cantidad)
    {
        if (cantidad <= 0) return;
        money += cantidad;
        OnMoneyChanged?.Invoke(money);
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
        kills++;
        OnKillsChanged?.Invoke(kills);
    }
}
