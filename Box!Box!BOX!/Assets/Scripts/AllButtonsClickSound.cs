using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using FMODUnity;

public class AllButtonsClickSound : MonoBehaviour
{
    public EventReference clickEvent;
    public EventReference hoverEvent;

    void Start()
    {
        Button[] buttons = FindObjectsByType<Button>(
            FindObjectsInactive.Include,
            FindObjectsSortMode.None
        );

        foreach (Button btn in buttons)
        {
            btn.onClick.AddListener(PlayClick);

            EventTrigger trigger = btn.GetComponent<EventTrigger>();
            if (trigger == null)
                trigger = btn.gameObject.AddComponent<EventTrigger>();

            EventTrigger.Entry entry = new EventTrigger.Entry
            {
                eventID = EventTriggerType.PointerEnter
            };

            Button targetBtn = btn;
            entry.callback.AddListener(_ =>
            {
                if (targetBtn != null && targetBtn.interactable)
                    PlayHover();
            });

            trigger.triggers.Add(entry);
        }
    }

    public void PlayClick()
    {
        if (clickEvent.IsNull) return;
        RuntimeManager.PlayOneShot(clickEvent);
    }

    public void PlayHover()
    {
        if (hoverEvent.IsNull) return;
        RuntimeManager.PlayOneShot(hoverEvent);
    }
}
