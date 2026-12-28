using UnityEngine.EventSystems;
using UnityEngine.UI;

public sealed class FitPressButton : Button
{
    public override void OnPointerDown(PointerEventData eventData)
    {
        base.OnPointerDown(eventData);
        if (eventData.button == PointerEventData.InputButton.Left && IsActive() && IsInteractable())
            onClick.Invoke();
    }

    // Only the timing button fires on press. Do not fire again on release.
    public override void OnPointerClick(PointerEventData eventData) { }
}
