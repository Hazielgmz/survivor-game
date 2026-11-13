using System.Text;
using TMPro;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
using UnityEngine.InputSystem;
#endif

public sealed class ChestRewardPanel : MonoBehaviour
{
    [SerializeField] private TMP_Text heading, cardText, takeText, sellText;
    [SerializeField] private UnityEngine.UI.Image cardBackground;
    [SerializeField] private UnityEngine.UI.Outline cardOutline;
    [SerializeField] private UnityEngine.UI.Button takeButton, sellButton;
    private ChestSpawner spawner;
    private ChestItemData pending;
    private int saleValue;
    private int shownFrame;
    public bool HasPending => pending != null;

    private void Awake()
    {
        takeButton.onClick.AddListener(Take);
        sellButton.onClick.AddListener(Sell);
    }
    public void Bind(ChestSpawner owner) => spawner = owner;
    public bool Show(ChestItemData item, int value)
    {
        if (item == null || spawner == null || HasPending) return false;
        pending = item;
        saleValue = value;
        var balance = GameSession.Ensure().Balance;
        var rarity = balance.rarities[(int)item.rarity];
        heading.text = "¡COFRE ABIERTO!  Elige qué hacer";
        cardBackground.color = Color.Lerp(new Color(.08f,.09f,.14f), rarity.color, .22f);
        cardOutline.effectColor = rarity.color;
        cardText.text = Describe(item, rarity);
        takeText.text = "Tomar [E]";
        sellText.text = $"Vender [V] · +{value} $";
        shownFrame = Time.frameCount;
        gameObject.SetActive(true);
        PauseManager.Request(this);
        if (UnityEngine.EventSystems.EventSystem.current != null)
            UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(takeButton.gameObject);
        return true;
    }
    private void Update()
    {
        if (!HasPending || Time.frameCount == shownFrame) return;
        if (MinotaurAltar.InteractPressed()) { Take(); return; }
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
        if (Keyboard.current != null && Keyboard.current.vKey.wasPressedThisFrame) Sell();
#else
        if (Input.GetKeyDown(KeyCode.V)) Sell();
#endif
    }
    private string Describe(ChestItemData item, RarityBalance rarity)
    {
        var text = new StringBuilder();
        text.AppendLine($"<color=#{ColorUtility.ToHtmlStringRGB(rarity.color)}><b>{rarity.label.ToUpperInvariant()}</b></color>");
        text.AppendLine($"<size=125%><b>{item.displayName}</b></size>");
        text.AppendLine(item.description);
        var inventory = FindAnyObjectByType<PlayerInventory>();
        int owned = inventory != null ? inventory.ChestItemCount(item) : 0;
        text.AppendLine($"\nCopias: {owned} → {owned+1}/{item.maxCopies}");
        if (item.modifiers != null && item.modifiers.Length > 0)
        {
            text.AppendLine("\nEstadísticas por copia:");
            foreach (var mod in item.modifiers)
            {
                bool percent = mod.type == StatModifierType.Percent || StatLabels.Ratio(mod.stat);
                float amount = mod.value * (percent ? 100f : 1f);
                text.AppendLine($"{(amount >= 0 ? "+" : "−")}{Mathf.Abs(amount):0.##}{(percent ? "%" : "")} {StatLabels.Name(mod.stat)}");
            }
        }
        if (item.effect != ChestItemEffect.None)
            text.AppendLine("\nEfecto especial descrito arriba.");
        return text.ToString();
    }
    public void Take()
    {
        if (!HasPending || spawner == null) return;
        if (!spawner.AcceptReward(pending)) return;
        Close();
    }
    public void Sell()
    {
        if (!HasPending || spawner == null) return;
        spawner.SellReward(pending, saleValue);
        Close();
    }
    private void Close()
    {
        pending = null;
        PauseManager.Release(this);
        gameObject.SetActive(false);
    }
    private void OnDisable() => PauseManager.Release(this);
    private void OnDestroy() => PauseManager.Release(this);
}
