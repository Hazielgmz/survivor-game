using System.Text;
using TMPro;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public sealed class LevelUpPanel : MonoBehaviour
{
    public UnityEngine.UI.Button[] cards;
    public TMP_Text[] cardTexts;
    public TMP_Text[] cardCategories, cardRanks, cardNames;
    public UnityEngine.UI.Image[] cardIcons, cardBands;
    public TMP_Text heading;
    public UnityEngine.UI.Button refresh, skip, banish, continueEmpty;
    public TMP_Text refreshText, skipText, banishText;
    internal static readonly Color CardPaper = new Color(.96f, .93f, .85f);

    internal static void RenderRank(TMP_Text text, UpgradeRarity rank, RarityBalance rarity)
    {
        text.color = rarity.color;
        int bars = Mathf.Clamp((int)rank + 1, 1, 5);
        text.text = new string('|', bars) + "<color=#77727C>" + new string('|', 5 - bars)
            + "</color>  " + rarity.label.ToUpperInvariant();
    }

    private LevelUpManager manager;
    private int renderedFrame;

    private void Update()
    {
        if (manager == null || Time.frameCount == renderedFrame) return;
        int index = ReadCardShortcut();
        if (index < 0 || index >= cards.Length) return;
        var card = cards[index];
        if (card.isActiveAndEnabled && card.IsInteractable()) card.onClick.Invoke();
    }

    internal static int ReadCardShortcut()
    {
#if ENABLE_INPUT_SYSTEM
        var keyboard = Keyboard.current;
        if (keyboard == null) return -1;
        if (keyboard.digit1Key.wasPressedThisFrame || keyboard.numpad1Key.wasPressedThisFrame) return 0;
        if (keyboard.digit2Key.wasPressedThisFrame || keyboard.numpad2Key.wasPressedThisFrame) return 1;
        if (keyboard.digit3Key.wasPressedThisFrame || keyboard.numpad3Key.wasPressedThisFrame) return 2;
        if (keyboard.digit4Key.wasPressedThisFrame || keyboard.numpad4Key.wasPressedThisFrame) return 3;
#else
        if (Input.GetKeyDown(KeyCode.Alpha1) || Input.GetKeyDown(KeyCode.Keypad1)) return 0;
        if (Input.GetKeyDown(KeyCode.Alpha2) || Input.GetKeyDown(KeyCode.Keypad2)) return 1;
        if (Input.GetKeyDown(KeyCode.Alpha3) || Input.GetKeyDown(KeyCode.Keypad3)) return 2;
        if (Input.GetKeyDown(KeyCode.Alpha4) || Input.GetKeyDown(KeyCode.Keypad4)) return 3;
#endif
        return -1;
    }
    public void Bind(LevelUpManager value)
    {
        manager=value;
        refresh.onClick.AddListener(manager.RefreshOptions); skip.onClick.AddListener(manager.Skip);
        banish.onClick.AddListener(manager.ToggleBanish); continueEmpty.onClick.AddListener(manager.ContinueEmpty);
    }
    public void Render()
    {
        renderedFrame = Time.frameCount;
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
                string category = offer.power != null ? (offer.newPower ? "PODER NUEVO" : "PODER")
                    : offer.reserve ? "RESERVA" : "HERRAMIENTA";
                cardCategories[i].text = $"[{i + 1}]  {category}";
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
    public static bool AmountAsPercent(StatModifier mod) => mod.type == StatModifierType.Percent || Ratio(mod.stat);
    public static string Benefit(StatModifier mod) => $"+{mod.value * (AmountAsPercent(mod) ? 100 : 1):0.##}{(AmountAsPercent(mod) ? "%" : "")} {Name(mod.stat)}";
}
