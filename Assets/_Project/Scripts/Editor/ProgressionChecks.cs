using System;
using System.Linq;
using UnityEngine;

// Integration checks run against the current Play session; stop Play to discard rewards.
public static class ProgressionChecks
{
    private static int checks;
    private static void Check(bool condition,string message)
    { if(!condition) throw new InvalidOperationException(message); checks++; }
    private static bool Near(float a,float b) => Mathf.Abs(a-b)<.001f;
    public static string Run()
    {
        if(!Application.isPlaying) throw new InvalidOperationException("Run in Play mode.");
        var manager=UnityEngine.Object.FindAnyObjectByType<LevelUpManager>();
        var original=manager.balance;
        var temporary=UnityEngine.Object.Instantiate(original);
        var randomState=UnityEngine.Random.state;
        try {
            manager.balance=temporary; manager.Session.Balance=temporary;
            UnityEngine.Random.InitState(178);
            return RunCore();
        } finally {
            manager.balance=original; manager.Session.Balance=original;
            UnityEngine.Random.state=randomState;
            UnityEngine.Object.Destroy(temporary);
            if(manager.Pending>0) manager.Generate();
        }
    }
    private static string RunCore()
    {
        if(!Application.isPlaying) throw new InvalidOperationException("Run in Play mode.");
        checks=0;
        var manager=UnityEngine.Object.FindAnyObjectByType<LevelUpManager>();
        var player=GameObject.FindGameObjectWithTag("Player");
        var stats=player.GetComponent<PlayerStats>(); var inventory=player.GetComponent<PlayerInventory>();
        var xp=player.GetComponent<PlayerExperience>(); var balance=manager.balance; var session=manager.Session;
        Check(balance.items.Length==16,"Expected 16 items");
        float baseCritical = 1f + stats.CharacterData.baseStats.CriticalChance;
        Check(Near(stats.Get(StatType.CriticalChance), baseCritical) && Near(stats.EffectiveCriticalChance, baseCritical - 1f),"Initial critical baseline");
        var crit=new StatModifier(StatType.CriticalChance,StatModifierType.Flat,.25f); stats.AddModifier(crit);
        Check(Near(stats.Get(StatType.CriticalChance), baseCritical + .25f) && Near(stats.EffectiveCriticalChance, baseCritical - .75f),"Effective critical chance includes added modifier");
        var cap=new StatModifier(StatType.CriticalChance,StatModifierType.Flat,2); stats.AddModifier(cap);
        Check(Near(stats.Get(StatType.CriticalChance),2) && Near(stats.EffectiveCriticalChance,1),"Critical cap");
        stats.RemoveModifier(cap); stats.RemoveModifier(crit);
        var negative=new StatModifier(StatType.CriticalChance,StatModifierType.Flat,-.5f); stats.AddModifier(negative);
        Check(Near(stats.Get(StatType.CriticalChance), baseCritical - .5f) && Near(stats.EffectiveCriticalChance,0),"Negative effective chance prevented"); stats.RemoveModifier(negative);
        var dodge=new StatModifier(StatType.Evasion,StatModifierType.Flat,5); stats.AddModifier(dodge);
        Check(Near(stats.Get(StatType.Evasion),.6f),"Evasion cap"); stats.RemoveModifier(dodge);
        Check(inventory.Powers.Count==1,"Initial power");
        var water=(ProjectilePowerData)inventory.Powers[0].data;
        for(int i=1;i<10;i++) Check(water.GetLevel(i+1).damage>water.GetLevel(i).damage,"Guaranteed damage at every level");
        Check(Near(water.GetLevel(1).cooldown,water.GetLevel(10).cooldown) && water.GetLevel(1).projectileCount==water.GetLevel(10).projectileCount,"No automatic cooldown/projectile upgrades");
        xp.AddExperience(25);
        Check(manager.Pending==2 && Time.timeScale==0,"Queue multiple levels and pause");
        for(int i=0;i<manager.Offers.Count;i++)
            if(manager.Offers[i].item!=null) Check(manager.panel.cardTexts[i].text.Contains("Nueva herramienta"),"Unowned tool card label");
        int commonCards=0, epicCards=0;
        for(int trial=0;trial<200;trial++) {
            manager.Generate();
            Check(manager.Offers.Count==3,"Three eligible cards");
            Check(manager.Offers.Select(o=>o.power!=null ? (UnityEngine.Object)o.power : o.item).Distinct().Count()==3,"Distinct cards");
            foreach(var offer in manager.Offers.Where(o=>o.power!=null && !o.newPower)) {
                int expected=offer.rarity>=UpgradeRarity.Epic ? 3 : 2;
                Check(offer.stats.Length==expected && offer.stats.Distinct().Count()==expected,"Rarity stat count and uniqueness");
                Check(!offer.stats.Contains(PowerStat.Area),"Water excludes area");
                if(expected==3) epicCards++; else commonCards++;
            }
        }
        for(int rarity=0;rarity<5;rarity++) {
            foreach(var row in balance.rarities) row.weight=0;
            balance.rarities[rarity].weight=1;
            bool found=false;
            for(int attempt=0;attempt<100 && !found;attempt++) {
                manager.Generate();
                var powerOffer=manager.Offers.FirstOrDefault(o=>o.power==water);
                if(powerOffer==null) continue;
                found=true;
                Check((int)powerOffer.rarity==rarity && powerOffer.stats.Length==(rarity>=3 ? 3 : 2),"Forced rarity stat count");
            }
            Check(found,"Generated power for each rarity");
        }
        float[] weights={55,28,12,4,1};
        for(int i=0;i<5;i++) balance.rarities[i].weight=weights[i];
        int waterIndex=-1;
        for(int attempt=0;attempt<100 && waterIndex<0;attempt++) { manager.Generate(); waterIndex=manager.Offers.ToList().FindIndex(o=>o.power==water); }
        Check(waterIndex>=0,"Water offer generated");
        int generation=manager.Generation; var selected=manager.Offers[waterIndex];
        manager.Select(waterIndex,generation);
        Check(inventory.Powers[0].level==2 && manager.Pending==1,"Power choice grants one level");
        manager.Select(waterIndex,generation);
        Check(inventory.Powers[0].level==2 && manager.Pending==1,"Stale/double selection ignored");
        var bonuses=inventory.Powers[0].bonuses;
        foreach(var stat in selected.stats) {
            var field=typeof(PowerBonuses).GetField(stat==PowerStat.Projectiles ? "projectiles" : char.ToLowerInvariant(stat.ToString()[0])+stat.ToString().Substring(1));
            float actual=Convert.ToSingle(field.GetValue(bonuses));
            Check(Near(actual,balance.rarities[(int)selected.rarity].Get(stat)),"Correct rarity magnitude: "+stat);
        }
        for(int i=0;i<5;i++) manager.RefreshOptions();
        int afterRefresh=manager.Generation; manager.RefreshOptions();
        Check(session.Refreshes==5 && manager.Generation==afterRefresh,"Five refreshes maximum");
        ItemData firstBanished=null;
        for(int i=0;i<5;i++) {
            int index=manager.Offers.ToList().FindIndex(o=>o.item!=null);
            Check(index>=0,"Banishable item exists"); var item=manager.Offers[index].item;
            if(firstBanished==null) firstBanished=item;
            int pending=manager.Pending; manager.ToggleBanish(); manager.Select(index,manager.Generation);
            Check(session.Banished.Contains(item) && manager.Pending==pending,"Banish preserves choice");
            Check(manager.Offers.All(o=>o.item!=item),"Banished object absent");
        }
        manager.ToggleBanish(); Check(!manager.ChoosingBanish && session.Banishes==5,"Five banishes maximum");
        Check(inventory.AddItem(firstBanished),"Map collection bypasses card banishment");
        xp.AddExperience(500);
        for(int i=0;i<4;i++) manager.Skip();
        int pendingAfter=manager.Pending; manager.Skip();
        Check(session.Skips==4 && manager.Pending==pendingAfter,"Four skips maximum");
        while(inventory.LevelUpPower(water)) {}
        Check(inventory.Powers[0].level==10,"Power level cap");
        foreach(var item in balance.items.Where(i=>!session.Banished.Contains(i))) {
            if(inventory.Items.Count >= inventory.MaxTools) break;
            if(inventory.ToolLevel(item)==0) Check(inventory.AddItem(item),"Acquire new tool below capacity");
        }
        Check(inventory.Items.Count==4,"Four distinct tools");
        var fifth=balance.items.First(i=>inventory.ToolLevel(i)==0);
        int modifiersBefore=session.Modifiers.Count;
        Check(!inventory.CanAddItem(fifth) && !inventory.AddItem(fifth) && session.Modifiers.Count==modifiersBefore,"Fifth tool rejected without granting stats");
        var owned=inventory.Items.First(i=>!session.Banished.Contains(i.data)).data;
        Check(inventory.AddItem(owned) && inventory.ToolLevel(owned)==2,"Owned tool can level up at capacity");
        manager.Generate();
        Check(manager.Offers.All(o=>o.item==null || inventory.ToolLevel(o.item)>0),"Full inventory excludes new tool cards");
        for(int i=0;i<manager.Offers.Count;i++) {
            var offer=manager.Offers[i];
            if(offer.item!=null)
                Check(manager.panel.cardTexts[i].text.Contains($"Nivel actual: {inventory.ToolLevel(offer.item)}/"),"Tool card shows current level");
        }
        foreach(var entry in inventory.Items) {
            while(inventory.AddItem(entry.data)) {}
            Check(inventory.IsItemAtMax(entry.data) && !inventory.AddItem(entry.data),"Tool level cap: "+entry.data.name);
        }
        int queued = manager.Pending;
        int modifiersAtCap = session.Modifiers.Count;
        manager.Generate();
        Check(queued > 0 && session.Modifiers.Count == modifiersAtCap + queued,
            "Queued levels each grant a reserve when normal upgrades are exhausted");
        Check(manager.Pending == 0 && manager.Offers.Count == 0 && !manager.panel.gameObject.activeSelf && !PauseManager.IsPaused,
            "Automatic reserves close the panel and release the pause");
        var clone=new GameObject("Session rebind test");
        clone.AddComponent<Health>(); var rebound=clone.AddComponent<PlayerStats>(); var reboundInventory=clone.AddComponent<PlayerInventory>();
        Check(reboundInventory.Powers.Count==inventory.Powers.Count && reboundInventory.Powers[0].level==10,"Power state rebind");
        Check(reboundInventory.Items.Count==inventory.Items.Count && Near(rebound.Get(StatType.Damage),stats.Get(StatType.Damage)),"Item/modifier state rebind");
        UnityEngine.Object.Destroy(clone);
        var originalReserves=balance.reserveRewards;
        try {
            balance.reserveRewards = new[]{originalReserves[0]};
            int before = session.Modifiers.Count;
            xp.GrantLevels(2);
            Check(session.Modifiers.Count == before + 2 && manager.Pending == 0 && !PauseManager.IsPaused,
                "A single eligible reserve is awarded once per level without pausing");
            balance.reserveRewards = new ItemData[0];
            xp.GrantLevels(1);
            Check(session.Modifiers.Count == before + 2 && manager.Pending == 0 && !manager.panel.gameObject.activeSelf && !PauseManager.IsPaused,
                "An empty reserve pool does not interrupt the game");
        } finally { balance.reserveRewards=originalReserves; }
        return $"Passed {checks} integration assertions; common/rare power cards={commonCards}, epic/legendary={epicCards}. Stop Play to discard test progression.";
    }
}
