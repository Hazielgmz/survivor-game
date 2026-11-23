using System.Collections.Generic;
using UnityEngine;

public sealed class UpgradeOffer
{
    public PowerData power;
    public ItemData item;
    public bool newPower;
    public UpgradeRarity rarity;
    public PowerStat[] stats;
}

[DefaultExecutionOrder(-100)]
public sealed class LevelUpManager : MonoBehaviour
{
    public ProgressionBalance balance;
    public LevelUpPanel panel;
    private PlayerInventory inventory;
    private PlayerStats stats;
    private PlayerExperience experience;
    private Health health;
    private readonly List<UpgradeOffer> offers = new List<UpgradeOffer>();
    private int pending, generation;
    private bool choosingBanish;
    public IReadOnlyList<UpgradeOffer> Offers => offers;
    public int Pending => pending;
    public int Generation => generation;
    public bool ChoosingBanish => choosingBanish;
    public GameSession Session => GameSession.Ensure();
    private void Awake() { Session.Balance=balance; }
    private void Start()
    {
        var player=GameObject.FindGameObjectWithTag("Player");
        if(player == null || balance == null || panel == null) { Debug.LogError("Faltan referencias de LevelUpManager.",this); enabled=false; return; }
        inventory=player.GetComponent<PlayerInventory>(); stats=player.GetComponent<PlayerStats>();
        experience=player.GetComponent<PlayerExperience>(); health=player.GetComponent<Health>();
        experience.OnLevelUp+=Queue; health.OnDied+=Cancel;
        panel.Bind(this); panel.gameObject.SetActive(false);
    }
    private void Queue(int level)
    {
        if(health.IsDead) return;
        pending++;
        if(pending == 1)
        {
            AudioManager.PlayUi(SoundCue.LevelUp, .9f);
            Generate();
        }
    }
    private void Cancel() { pending=0; generation++; if(panel != null) panel.gameObject.SetActive(false); PauseManager.Release(this); }
    private void OnDestroy()
    {
        if(experience != null) experience.OnLevelUp-=Queue;
        if(health != null) health.OnDied-=Cancel;
        PauseManager.Release(this);
    }
    public void Generate()
    {
        if (pending <= 0) return;
        choosingBanish=false; offers.Clear(); generation++;
        var candidates=new List<UpgradeOffer>();
        var seenPowers=new HashSet<PowerData>();
        foreach(var entry in inventory.Powers)
            if(entry.data != null && entry.level < entry.data.LevelLimit && seenPowers.Add(entry.data))
                candidates.Add(new UpgradeOffer { power=entry.data });
        if(inventory.CanAddPower() && balance.powers != null)
            foreach(var power in balance.powers)
                if(power != null && power.powerPrefab != null && stats.CharacterData != null && power.element == stats.CharacterData.element &&
                    inventory.FindPower(power) == null && seenPowers.Add(power)) candidates.Add(new UpgradeOffer { power=power, newPower=true });
        AddItems(candidates,balance.items,false);
        if (candidates.Count == 0)
        {
            ApplyReserveRewards();
            return;
        }
        while(offers.Count<3 && candidates.Count>0) {
            int index=Random.Range(0,candidates.Count);
            var offer=candidates[index]; candidates.RemoveAt(index);
            offer.rarity=balance.Roll(stats.Get(StatType.Luck));
            if(offer.power != null && !offer.newPower) {
                var eligible=CompatibleStats(offer.power);
                if (eligible.Count == 2 && offer.rarity >= UpgradeRarity.Epic) offer.rarity = UpgradeRarity.Rare;
                int count=offer.rarity >= UpgradeRarity.Epic ? 3 : 2;
                if(eligible.Count<count) continue;
                var selected=new List<PowerStat>();
                while(selected.Count<count) { int pick=Random.Range(0,eligible.Count); selected.Add(eligible[pick]); eligible.RemoveAt(pick); }
                offer.stats=selected.ToArray();
            }
            offers.Add(offer);
        }
        if (offers.Count == 0)
        {
            ApplyReserveRewards();
            return;
        }
        PauseManager.Request(this);
        panel.gameObject.SetActive(true); panel.Render();
    }

    private void ApplyReserveRewards()
    {
        panel.gameObject.SetActive(false);
        var reserves = new List<UpgradeOffer>();
        while (pending > 0 && !health.IsDead)
        {
            reserves.Clear();
            AddItems(reserves, balance.reserveRewards, true);
            if (reserves.Count == 0) break;

            var reward = reserves[Random.Range(0, reserves.Count)].item;
            pending--;
            reward.Apply(stats, balance.Roll(stats.Get(StatType.Luck)));
        }
        pending = 0;
        PauseManager.Release(this);
    }
    private void AddItems(List<UpgradeOffer> list, ItemData[] items, bool reserve)
    {
        if(items == null) return;
        var seen=new HashSet<ItemData>();
        foreach(var item in items)
            if(item != null && seen.Add(item) && item.HasBenefit(stats,balance) &&
                (reserve || (!Session.Banished.Contains(item) && inventory.CanAddItem(item))))
                list.Add(new UpgradeOffer { item=item });
    }
    public List<PowerStat> CompatibleStats(PowerData power)
    {
        var eligible=new List<PowerStat>();
        var entry=inventory.FindPower(power);
        foreach(var stat in power.upgradeStats) {
            if(eligible.Contains(stat)) continue;
            if(stat == PowerStat.Area && !(power is GroundAreaPowerData) &&
                (!(power is ProjectilePowerData projectile) || projectile.projectile == null ||
                 (!projectile.projectile.piercing && projectile.projectile.explosionRadius <= 0))) continue;
            if(stat == PowerStat.Projectiles && !(power is ProjectilePowerData)) continue;
            if(stat == PowerStat.Cooldown && entry.bonuses.cooldown>=balance.maxCooldownReduction) continue;
            if(stat == PowerStat.CriticalChance && stats.EffectiveCriticalChance+power.intrinsicCriticalChance+entry.bonuses.criticalChance>=1) continue;
            eligible.Add(stat);
        }
        return eligible;
    }
    public void Select(int index, int expectedGeneration)
    {
        if(pending<=0 || health.IsDead || generation!=expectedGeneration || index<0 || index>=offers.Count) return;
        var offer=offers[index];
        if(choosingBanish) {
            if(offer.item == null || Session.Banishes>=balance.banishUses) return;
            Session.Banished.Add(offer.item); Session.Banishes++; Generate(); return;
        }
        bool applied;
        if(offer.power != null) applied=offer.newPower ? inventory.AddPower(offer.power)
            : inventory.UpgradePower(offer.power,offer.stats,balance.rarities[(int)offer.rarity]);
        else applied=inventory.AddItem(offer.item,offer.rarity);
        if(applied) Complete(); else Generate();
    }
    private void Complete()
    {
        pending--; generation++; choosingBanish=false;
        if(pending>0) Generate(); else { panel.gameObject.SetActive(false); offers.Clear(); PauseManager.Release(this); }
    }
    public void RefreshOptions()
    {
        if(pending<=0 || Session.Refreshes>=balance.refreshUses) return;
        Session.Refreshes++; Generate();
    }
    public void Skip()
    {
        if(pending<=0 || Session.Skips>=balance.skipUses) return;
        Session.Skips++; Complete();
    }
    public void ToggleBanish()
    {
        if(pending<=0 || Session.Banishes>=balance.banishUses) return;
        choosingBanish=!choosingBanish; panel.Render();
    }
    public void ContinueEmpty() { if(pending>0 && offers.Count==0) Complete(); }
    public int ToolLevel(ItemData data) => inventory.ToolLevel(data);
    public int PowerLevel(PowerData data) => inventory.FindPower(data)?.level ?? 0;
}
