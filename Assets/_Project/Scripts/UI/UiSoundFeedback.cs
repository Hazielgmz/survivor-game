using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[RequireComponent(typeof(Button))]
public sealed class UiSoundFeedback : MonoBehaviour, IPointerClickHandler, ISubmitHandler
{
    private Button button;

    private void Awake() => button = GetComponent<Button>();

    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.button == PointerEventData.InputButton.Left) Click();
    }

    public void OnSubmit(BaseEventData eventData) => Click();

    private void Click()
    {
        if (button.IsInteractable()) AudioManager.PlayUi(SoundCue.Ui);
    }
}
