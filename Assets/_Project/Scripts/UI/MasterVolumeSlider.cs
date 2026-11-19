using TMPro;
using UnityEngine;

[RequireComponent(typeof(UnityEngine.UI.Slider))]
public sealed class MasterVolumeSlider : MonoBehaviour
{
    public enum Channel { Master, Effects, Music }

    [SerializeField] private TMP_Text percentage;
    [SerializeField] private Channel channel;
    private UnityEngine.UI.Slider slider;
    private bool changed;

    private void Awake() => slider = GetComponent<UnityEngine.UI.Slider>();

    private void OnEnable()
    {
        float saved = channel switch
        {
            Channel.Effects => GameSettings.EffectsVolume,
            Channel.Music => GameSettings.MusicVolume,
            _ => GameSettings.MasterVolume
        };
        slider.SetValueWithoutNotify(saved);
        ShowPercentage(saved);
        slider.onValueChanged.AddListener(ChangeVolume);
    }

    private void OnDisable()
    {
        slider.onValueChanged.RemoveListener(ChangeVolume);
        if (!changed) return;
        PlayerPrefs.Save();
        changed = false;
    }

    private void ChangeVolume(float value)
    {
        switch (channel)
        {
            case Channel.Effects: GameSettings.EffectsVolume = value; break;
            case Channel.Music: GameSettings.MusicVolume = value; break;
            default: GameSettings.MasterVolume = value; break;
        }
        ShowPercentage(value);
        changed = true;
    }

    private void ShowPercentage(float value) => percentage.SetText("{0}%", Mathf.RoundToInt(value * 100f));
}
