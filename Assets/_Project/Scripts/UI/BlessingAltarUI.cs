using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public sealed class BlessingAltarUI : MonoBehaviour
{
    [SerializeField] private GameObject chargePanel, choicePanel;
    [SerializeField] private TMP_Text chargeText, receivedText;
    [SerializeField] private Image chargeFill;
    [SerializeField] private Button[] choiceButtons;
    [SerializeField] private TMP_Text[] choiceNames, choiceValues, choiceCategories, choiceRanks;
    [SerializeField] private Image[] choiceBands, choiceIcons;
    [SerializeField] private Sprite[] statIcons;
    private readonly int[] picked = new int[2];
    private StatModifier[] offers;
    private Action<StatModifier> grant;
    private Health health;
    private int pickedCount, requiredChoices, shownFrame;
    private RarityBalance activeRarity;
    private float receivedUntil;

    public void Bind(Health target)
    {
        health = target;
        health.OnDied += Cancel;
        HideCharge();
        HideReceived();
        choicePanel.SetActive(false);
        for (int i = 0; i < choiceButtons.Length; i++)
        {
            int index = i;
            choiceButtons[i].onClick.AddListener(() => Pick(index));
        }
    }

    public void ShowCharge(RarityBalance rarity, float charge, float duration)
    {
        chargeText.text = $"Altar {rarity.label.ToLowerInvariant()}  ·  {Mathf.CeilToInt(duration - charge)} s";
        chargeFill.color = rarity.color;
        chargeFill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(charge / duration), 1f);
        chargePanel.SetActive(true);
    }

    public void HideCharge() => chargePanel.SetActive(false);

    private void OnEnable() => PauseManager.OnPauseChanged += HandlePauseChanged;

    private void HandlePauseChanged(bool paused)
    {
        if (paused) HideReceived();
    }

    private void HideReceived() => receivedText.transform.parent.gameObject.SetActive(false);

    private void ShowReceived(RarityBalance rarity, StatModifier modifier)
    {
        receivedText.color = rarity.color;
        receivedText.text = $"Bendición recibida  ·  {StatLabels.Benefit(modifier)}";
        receivedText.transform.parent.gameObject.SetActive(true);
        receivedUntil = Time.time + 4f;
    }

    public bool ShowChoices(UpgradeRarity rank, RarityBalance rarity, StatModifier[] choices, Action<StatModifier> onGrant)
    {
        if (offers != null || PauseManager.IsPaused || health == null || health.IsDead) return false;
        requiredChoices = rank == UpgradeRarity.Legendary ? 2 : 1;
        offers = choices;
        grant = onGrant;
        activeRarity = rarity;
        pickedCount = 0;
        shownFrame = Time.frameCount;
        for (int i = 0; i < choiceButtons.Length; i++)
        {
            var button = choiceButtons[i];
            button.gameObject.SetActive(i < offers.Length);
            if (i >= offers.Length) continue;

            var offer = offers[i];
            button.interactable = true;
            button.image.color = LevelUpPanel.CardPaper;
            choiceCategories[i].text = $"[{i + 1}]  BENDICIÓN";
            choiceNames[i].text = StatLabels.Name(offer.stat);
            bool percent = StatLabels.AmountAsPercent(offer);
            float amount = percent ? offer.value * 100f : offer.value;
            choiceValues[i].text = $"+{amount:0.##}{(percent ? "%" : "")}";
            choiceBands[i].color = rarity.color;
            button.GetComponent<Outline>().effectColor = rarity.color;
            LevelUpPanel.RenderRank(choiceRanks[i], rank, rarity);
            choiceIcons[i].sprite = statIcons[(int)offer.stat];
            choiceIcons[i].enabled = choiceIcons[i].sprite != null;
        }
        transform.SetAsLastSibling();
        choicePanel.SetActive(true);
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
        PauseManager.Request(this);
        return true;
    }

    private void Update()
    {
        if (receivedText.transform.parent.gameObject.activeSelf && Time.time >= receivedUntil)
            HideReceived();
        if (offers == null || Time.frameCount == shownFrame) return;
        int index = LevelUpPanel.ReadCardShortcut();
        if (index >= 0 && index < offers.Length && choiceButtons[index].IsInteractable())
            choiceButtons[index].onClick.Invoke();
    }

    private void Pick(int index)
    {
        if (offers == null || health.IsDead || index >= offers.Length || !choiceButtons[index].IsInteractable()) return;
        picked[pickedCount++] = index;
        choiceButtons[index].interactable = false;
        choiceValues[index].text += "\nElegida";
        if (pickedCount < requiredChoices) return;

        for (int i = 0; i < requiredChoices; i++) grant(offers[picked[i]]);
        if (requiredChoices == 1) ShowReceived(activeRarity, offers[index]);
        AudioManager.PlayUi(SoundCue.Reward);
        Cancel();
    }

    private void Cancel()
    {
        offers = null;
        grant = null;
        choicePanel.SetActive(false);
        PauseManager.Release(this);
    }

    private void OnDisable()
    {
        PauseManager.OnPauseChanged -= HandlePauseChanged;
        HideReceived();
        Cancel();
    }

    private void OnDestroy()
    {
        if (health != null) health.OnDied -= Cancel;
    }
}
