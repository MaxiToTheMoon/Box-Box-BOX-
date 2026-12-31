using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using FMODUnity;

public class ButtonHoverSound : MonoBehaviour, IPointerEnterHandler
{
    public EventReference hoverEvent;
    private Button button;

    void Awake()
    {
        button = GetComponent<Button>();
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (hoverEvent.IsNull) return;
        if (button != null && !button.interactable) return;

        RuntimeManager.PlayOneShot(hoverEvent);
    }
}
