using TMPro;
using UnityEngine;

public sealed class GameplayOptions : MonoBehaviour
{
    [SerializeField] private TMP_Dropdown fpsLimit;
    [SerializeField] private UnityEngine.UI.Toggle hideAttacks, hideNumbers;
    private void OnEnable()
    {
        Sync(); GameSettings.Changed += Sync;
        fpsLimit.onValueChanged.AddListener(SetFps);
        hideAttacks.onValueChanged.AddListener(SetAttacks); hideNumbers.onValueChanged.AddListener(SetNumbers);
    }
    private void OnDisable()
    {
        GameSettings.Changed -= Sync;
        fpsLimit.onValueChanged.RemoveListener(SetFps);
        hideAttacks.onValueChanged.RemoveListener(SetAttacks); hideNumbers.onValueChanged.RemoveListener(SetNumbers);
    }
    private void Sync()
    {
        fpsLimit.SetValueWithoutNotify(System.Array.IndexOf(GameSettings.FrameRateChoices,GameSettings.FrameRateLimit));
        hideAttacks.SetIsOnWithoutNotify(GameSettings.HidePlayerAttacks); hideNumbers.SetIsOnWithoutNotify(GameSettings.HideDamageNumbers);
    }
    private void SetFps(int index) { if(index>=0&&index<GameSettings.FrameRateChoices.Length) GameSettings.FrameRateLimit=GameSettings.FrameRateChoices[index]; }
    private void SetAttacks(bool value) => GameSettings.HidePlayerAttacks=value;
    private void SetNumbers(bool value) => GameSettings.HideDamageNumbers=value;
}
