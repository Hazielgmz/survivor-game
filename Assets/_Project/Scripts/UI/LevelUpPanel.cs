using System.Text;
using TMPro;
using UnityEngine;

public sealed class LevelUpPanel : MonoBehaviour
{
    internal static readonly Color CardPaper = new Color(.96f, .93f, .85f);
    public UnityEngine.UI.Button[] cards;
    public TMP_Text[] cardTexts;
    public TMP_Text[] cardCategories, cardRanks, cardNames;
    public UnityEngine.UI.Image[] cardIcons, cardBands;
    public TMP_Text heading;
    public UnityEngine.UI.Button refresh, skip, banish, continueEmpty;
    public TMP_Text refreshText, skipText, banishText;
    private LevelUpManager manager;
    public void Bind(LevelUpManager value)
    {
        manager=value;
        refresh.onClick.AddListener(manager.RefreshOptions); skip.onClick.AddListener(manager.Skip);
        banish.onClick.AddListener(manager.ToggleBanish); continueEmpty.onClick.AddListener(manager.ContinueEmpty);
    }
    public void Render()
    {
        var balance=manager.balance; var session=manager.Session;
        heading.text=manager.ChoosingBanish ? "DESTERRAR HERRAMIENTA" : "ELIGE UNA MEJORA";
        for(int i=0;i<cards.Length;i++) {
            cards[i].gameObject.SetActive(i<manager.Offers.Count);
            if(i>=manager.Offers.Count) continue;
            var offer=manager.Offers[i]; var rarity=balance.rarities[(int)offer.rarity];
            bool styled = cardCategories != null && i < cardCategories.Length;
            cards[i].GetComponent<UnityEngine.UI.Image>().color = styled
                ? CardPaper : Color.Lerp(new Color(.08f,.09f,.14f),rarity.color,.22f);
            if (styled)
            {
                var icon = offer.power != null ? offer.power.icon : offer.item.icon;
                cardIcons[i].sprite = icon;
                cardIcons[i].enabled = icon != null;
                cardBands[i].color = offer.power != null ? new Color(.97f,.70f,.26f)
                    : offer.reserve ? new Color(.78f,.64f,.95f) : new Color(.38f,.84f,.92f);
                cardCategories[i].text = offer.power != null ? (offer.newPower ? "PODER NUEVO" : "PODER")
                    : offer.reserve ? "RESERVA" : "HERRAMIENTA";
                RenderRank(cardRanks[i], offer.rarity, rarity);
            }
            bool separateName = cardNames != null && i < cardNames.Length && cardNames[i] != null;
            if (separateName)
                cardNames[i].text = offer.power != null ? offer.power.displayName : offer.item.displayName;
            cardTexts[i].text=Describe(offer,rarity,styled,separateName);
            cards[i].GetComponent<UnityEngine.UI.Outline>().effectColor=rarity.color;
            cards[i].interactable=!manager.ChoosingBanish || (offer.item!=null && !offer.reserve);
            cards[i].onClick.RemoveAllListeners(); int index=i, generation=manager.Generation;
            cards[i].onClick.AddListener(()=>manager.Select(index,generation));
        }
        refreshText.text=$"Refrescar ({balance.refreshUses-session.Refreshes})";
        skipText.text=$"Saltar ({balance.skipUses-session.Skips})";
        banishText.text=manager.ChoosingBanish ? "Cancelar destierro" : $"Desterrar ({balance.banishUses-session.Banishes})";
        refresh.interactable=session.Refreshes<balance.refreshUses;
        skip.interactable=session.Skips<balance.skipUses;
        bool hasItem=false;
        foreach(var offer in manager.Offers) if(offer.item!=null && !offer.reserve) hasItem=true;
        banish.interactable=hasItem && session.Banishes<balance.banishUses;
        continueEmpty.gameObject.SetActive(manager.Offers.Count==0);
        if(manager.Offers.Count==0) heading.text="No quedan mejoras disponibles";
        if(UnityEngine.EventSystems.EventSystem.current != null)
            UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(null);
    }
    internal static void RenderRank(TMP_Text label, UpgradeRarity rarity, RarityBalance balance)
    {
        int rank = Mathf.Clamp((int)rarity + 1, 1, 5);
        label.color = balance.color;
        label.text = new string('|', rank) + "<color=#77727C>" + new string('|', 5 - rank)
            + "</color>  " + balance.label.ToUpperInvariant();
    }

    private string Describe(UpgradeOffer offer,RarityBalance rarity,bool styled,bool separateName)
    {
        var text=new StringBuilder();
        if (!styled) text.AppendLine($"<color=#{ColorUtility.ToHtmlStringRGB(rarity.color)}><b>{rarity.label.ToUpperInvariant()}</b></color>");
        if (!separateName)
            text.AppendLine($"<size=125%><b>{(offer.power!=null ? offer.power.displayName : offer.item.displayName)}</b></size>");
        text.AppendLine(offer.power!=null ? offer.power.description : offer.item.description);
        if(offer.power!=null) {
            int level=manager.PowerLevel(offer.power);
            text.AppendLine(offer.newPower ? "\nNuevo poder · Nivel 1" : $"\nNivel {level} → {level+1}");
            if(!offer.newPower && offer.power is ProjectilePowerData data && data.guaranteedDamagePerLevel)
                text.AppendLine($"Daño base garantizado: {data.GetLevel(level).damage:0.##} → {data.GetLevel(level+1).damage:0.##}");
            if(offer.stats!=null) foreach(var stat in offer.stats) {
                float amount=rarity.Get(stat);
                string benefit=stat==PowerStat.Projectiles ? $"+{amount:0} proyectiles" :
                    stat==PowerStat.Cooldown ? $"−{amount*100:0}% recarga" : $"+{amount*100:0}% {PowerLabel(stat)}";
                text.AppendLine(benefit);
            }
        } else {
            int level=manager.ToolLevel(offer.item);
            text.AppendLine(offer.reserve ? "\nMejora de reserva" : level == 0
                ? "\nNueva herramienta · Nivel 1"
                : $"\nHerramienta · Nivel actual: {level}/{FindAnyObjectByType<PlayerInventory>().ToolLimit(offer.item)} → Nivel {level+1}");
            foreach(var mod in offer.item.GetModifiers(offer.rarity)) text.AppendLine(StatLabels.Benefit(mod));
        }
        return text.ToString();
    }
    private string PowerLabel(PowerStat stat)
    {
        switch(stat) { case PowerStat.Area:return "área"; case PowerStat.Damage:return "daño";
            case PowerStat.CriticalChance:return "crítico (puntos)"; default:return "velocidad de ataque"; }
    }
}

public static class StatLabels
{
    public static string Name(StatType stat)
    {
        switch(stat) {
            case StatType.MaxHealth:return "Vida máxima"; case StatType.HealthRegen:return "Regeneración/s";
            case StatType.MoveSpeed:return "Movimiento"; case StatType.Damage:return "Daño";
            case StatType.AttackSpeed:return "Velocidad de ataque"; case StatType.PickupRange:return "Alcance de recogida";
            case StatType.ExperienceGain:return "Experiencia"; case StatType.ExtraProjectiles:return "Proyectiles adicionales";
            case StatType.Armor:return "Armadura"; case StatType.LifeSteal:return "Chupavidas";
            case StatType.Area:return "Área"; case StatType.Evasion:return "Evasión"; case StatType.SpawnRate:return "Aparición de enemigos";
            case StatType.Thorns:return "Espinas"; case StatType.CriticalChance:return "Crítico";
            case StatType.ProjectileSpeed:return "Velocidad de proyectiles"; case StatType.Luck:return "Suerte";
            case StatType.MoneyGain:return "Dinero"; default:return "Daño crítico adicional";
        }
    }
    public static bool Ratio(StatType stat) => stat==StatType.CriticalChance || stat==StatType.LifeSteal || stat==StatType.Evasion || stat==StatType.CriticalDamage;
    public static string Benefit(StatModifier mod) => $"+{mod.value * (mod.type==StatModifierType.Percent || Ratio(mod.stat) ? 100 : 1):0.##}{(mod.type==StatModifierType.Percent || Ratio(mod.stat) ? "%" : "")} {Name(mod.stat)}";
}
