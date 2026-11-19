using TMPro;
using UnityEngine;

[RequireComponent(typeof(UnityEngine.UI.Slider))]
public sealed class MasterVolumeSlider : MonoBehaviour
{
    [SerializeField] private TMP_Text percentage;
    private UnityEngine.UI.Slider slider;
    private bool changed;

    private void Awake() => slider = GetComponent<UnityEngine.UI.Slider>();

    private void OnEnable()
    {
        float saved = GameSettings.MasterVolume;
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
        GameSettings.MasterVolume = value;
        ShowPercentage(value);
        changed = true;
    }

    private void ShowPercentage(float value) => percentage.SetText("{0}%", Mathf.RoundToInt(value * 100f));
}
