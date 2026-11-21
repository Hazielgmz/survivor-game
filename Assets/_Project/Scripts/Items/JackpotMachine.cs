using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

public sealed class JackpotMachine : MonoBehaviour, IMapInteraction
{
    internal enum Outcome { Jackpot, Heal, Item, Money, BadLuck, Ambush, Loss }

    internal const int SymbolCount = (int)Outcome.Loss;

    [SerializeField] private Transform cabinet;
    [SerializeField] private Sprite[] symbols;
    [SerializeField, Min(1)] private int basePrice = 15;
    [SerializeField, Min(1f)] private float priceMultiplier = 1.2f;
    [SerializeField, Min(1)] private int lossesBeforeItem = 6;
    [SerializeField, Min(1)] private int jackpotItems = 3;
    [SerializeField, Range(0f, 1f)] private float healFraction = .25f;
    [SerializeField, Min(1)] private int payoutMultiplier = 3;
    [SerializeField, Min(0f)] private float difficultyBonus = .05f;
    [SerializeField, Min(1)] private int ambushEnemies = 6;
    [SerializeField, Min(.1f)] private float spinSeconds = 1.5f;
    [SerializeField, Min(.1f)] private float interactionRange = 3.5f;
    [SerializeField, Min(0f)] private float jackpotWeight = 5f, healWeight = 19f, itemWeight = 26f,
        moneyWeight = 12.5f, badLuckWeight = 23.5f, ambushWeight = 14f, lossWeight = 50f;

    private readonly int[] reelSymbols = new int[3];
    private readonly List<ChestItemData> eligible = new List<ChestItemData>();
    private Transform player;
    private Health health;
    private ChestSpawner chests;
    private PlayerStats stats;
    private RunStats run;
    private GolemSpawner enemies;
    private JackpotPanel panel;
    private int rolls, losses, wager;
    private Outcome outcome;
    private Quaternion cabinetRest;

    private double NextPrice => Math.Ceiling(basePrice * Math.Pow((double)(decimal)priceMultiplier, rolls));
    internal int Price => (int)Math.Min(NextPrice, int.MaxValue);
    internal int Balance => run.Money;
    internal bool CanAfford => NextPrice <= run.Money;
    internal bool CanUse => health != null && !health.IsDead && !run.IsStopped && !MapTransition.IsActive;
    internal float SpinSeconds => spinSeconds;
    internal bool IsSpinning => wager != 0;
    internal int ReelSymbol(int reel) => reelSymbols[reel];
    internal Sprite Symbol(int index) => symbols[index];
    internal Outcome? LastOutcome { get; private set; }
    internal string LastResult { get; private set; }

    internal void Bind(Transform target, ChestSpawner owner, PlayerStats targetStats,
        RunStats runStats, GolemSpawner spawner, JackpotPanel ui)
    {
        player = target;
        health = player.GetComponent<Health>();
        chests = owner;
        stats = targetStats;
        run = runStats;
        enemies = spawner;
        panel = ui;
        if (cabinet != null) cabinetRest = cabinet.localRotation;
    }

    private void Update()
    {
        if (!CanUse || PauseManager.IsPaused) return;
        float distance = (player.position - transform.position).sqrMagnitude;
        if (distance <= interactionRange * interactionRange)
            InteractionPrompt.Offer(this, distance, "Usar jackpot", $"Tirada · {Price:N0} $");
    }

    bool IMapInteraction.TryInteract() => CanUse && panel.Open(this);

    internal string Status()
    {
        if (!HasAvailableItem()) return "Catálogo de objetos completado";
        if (losses >= lossesBeforeItem) return "Próxima tirada · objeto asegurado";
        return $"Tiradas sin premio · {losses}/{lossesBeforeItem}";
    }

    private bool HasAvailableItem()
    {
        foreach (var item in chests.Rewards)
            if (chests.AvailableCopies(item) > 0) return true;
        return false;
    }

    internal bool BeginSpin()
    {
        if (IsSpinning || !CanUse || !CanAfford) return false;
        int price = Price;
        if (!run.SpendMoney(price)) return false;
        wager = price;
        rolls++;
        outcome = RollOutcome();
        if (outcome == Outcome.Loss)
        {
            for (int i = 0; i < reelSymbols.Length; i++) reelSymbols[i] = Random.Range(0, SymbolCount);
            if (reelSymbols[0] == reelSymbols[1] && reelSymbols[1] == reelSymbols[2])
                reelSymbols[2] = (reelSymbols[2] + Random.Range(1, SymbolCount)) % SymbolCount;
        }
        else Array.Fill(reelSymbols, (int)outcome);
        return true;
    }

    private Outcome RollOutcome()
    {
        bool hasItem = false;
        long uncommonCopies = 0;
        foreach (var item in chests.Rewards)
        {
            int copies = chests.AvailableCopies(item);
            if (copies <= 0) continue;
            hasItem = true;
            if (item.rarity >= UpgradeRarity.Uncommon)
                uncommonCopies += copies;
        }
        if (hasItem && losses >= lossesBeforeItem) return Outcome.Item;

        float jackpot = uncommonCopies >= jackpotItems ? jackpotWeight : 0f;
        float singleItem = hasItem ? itemWeight : 0f;
        float roll = Random.value * (jackpot + healWeight + singleItem + moneyWeight + badLuckWeight + ambushWeight + lossWeight);
        if ((roll -= jackpot) < 0f) return Outcome.Jackpot;
        if ((roll -= healWeight) < 0f) return Outcome.Heal;
        if ((roll -= singleItem) < 0f) return Outcome.Item;
        if ((roll -= moneyWeight) < 0f) return Outcome.Money;
        if ((roll -= badLuckWeight) < 0f) return Outcome.BadLuck;
        if ((roll -= ambushWeight) < 0f) return Outcome.Ambush;
        return Outcome.Loss;
    }

    internal void Animate(float progress)
    {
        if (cabinet == null) return;
        float sway = progress >= 1f ? 0f : Mathf.Sin(progress * Mathf.PI * 10f) * Mathf.Sin(progress * Mathf.PI) * 4f;
        cabinet.localRotation = cabinetRest * Quaternion.Euler(0f, 0f, sway);
    }

    internal void FinishSpin()
    {
        if (!IsSpinning) return;
        int amount = wager;
        wager = 0;
        Animate(1f);
        LastOutcome = outcome;
        LastResult = null;
        losses = outcome >= Outcome.BadLuck ? Mathf.Min(lossesBeforeItem, losses + 1) : 0;
        switch (outcome)
        {
            case Outcome.Jackpot:
                QueueItems(jackpotItems, UpgradeRarity.Uncommon);
                break;
            case Outcome.Item:
                QueueItems(1, UpgradeRarity.Common);
                break;
            case Outcome.Heal:
                float previous = health.Current;
                health.Heal(health.Max * healFraction);
                LastResult = $"+{health.Current - previous:0.#} PS recuperados";
                break;
            case Outcome.Money:
                int payout = (int)Math.Min((long)amount * payoutMultiplier, int.MaxValue - run.Money);
                run.AddMoney(payout);
                LastResult = $"+{payout:N0} $";
                break;
            case Outcome.BadLuck:
                GameSession.Ensure().JackpotDifficultyBonus += difficultyBonus;
                LastResult = $"+{difficultyBonus:P0} enemigos y dificultad";
                break;
            case Outcome.Ambush:
                int spawned = enemies.SpawnAmbush(ambushEnemies);
                LastResult = $"{spawned} enemigos a tu alrededor";
                break;
            case Outcome.Loss:
                LastResult = $"Perdiste la apuesta de {amount:N0} $";
                break;
        }
        var cue = outcome switch
        {
            Outcome.Loss => SoundCue.Ui,
            Outcome.BadLuck or Outcome.Ambush => SoundCue.BossSummon,
            _ => SoundCue.Reward
        };
        AudioManager.PlayUi(cue, .7f);
    }

    internal string DescribeCombination(Outcome combination) => combination switch
    {
        Outcome.Jackpot => $"{jackpotItems} objetos · Poco común o mejor",
        Outcome.Heal => $"Cura · +{healFraction * 100f:0.#}% de PS máximos",
        Outcome.Item => "1 objeto · Cualquier rareza",
        Outcome.Money => $"Dinero · ×{payoutMultiplier} la apuesta",
        Outcome.BadLuck => $"Mala suerte · +{difficultyBonus * 100f:0.#}% enemigos y dificultad",
        Outcome.Ambush => $"Emboscada · {ambushEnemies} enemigos alrededor",
        _ => string.Empty
    };

    private void QueueItems(int count, UpgradeRarity minimum)
    {
        var balance = GameSession.Ensure().Balance;
        for (int i = 0; i < count; i++)
        {
            eligible.Clear();
            foreach (var item in chests.Rewards)
                if (item != null && item.rarity >= minimum && chests.AvailableCopies(item) > 0)
                    eligible.Add(item);
            if (eligible.Count == 0) break;
            var itemWon = ChestSpawner.RollReward(eligible, balance, stats.Get(StatType.Luck))
                ?? eligible[Random.Range(0, eligible.Count)];
            chests.QueueJackpotReward(itemWon);
        }
    }
}
