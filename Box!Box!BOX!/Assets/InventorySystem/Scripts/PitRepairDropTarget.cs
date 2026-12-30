using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>Starts a fitting attempt when a compatible spare is dropped on the car.</summary>
public class PitRepairDropTarget : MonoBehaviour, IDropHandler
{
    [SerializeField] private TMP_FontAsset repairFont;

    private TextMeshProUGUI preview;
    private PitRepairMinigame minigame;

    public void ShowPreview(Item item)
    {
        RaceManager race = RaceManager.Instance;
        if (race == null || item == null) return;

        CarPartCondition part = race.GetRepairablePart(item.itemName);
        if (preview == null) CreatePreview();

        preview.text = part == null
            ? "<color=#FFC26B><b>CANNOT FIX WITH THIS SPARE</b></color>"
            : "<size=70%><color=#69DE91><b>RELEASE TO FIX</b></color></size>\n" +
              $"{part.partName}   |   {part.condition}% condition";
        preview.transform.parent.gameObject.SetActive(true);
    }

    public void HidePreview()
    {
        if (preview != null) preview.transform.parent.gameObject.SetActive(false);
    }

    private void CreatePreview()
    {
        GameObject backing = new("Repair preview", typeof(RectTransform), typeof(Image));
        RectTransform panel = (RectTransform)backing.transform;
        panel.SetParent(transform, false);
        panel.anchorMin = panel.anchorMax = new Vector2(0.5f, 1f);
        panel.pivot = new Vector2(0.5f, 0f);
        panel.anchoredPosition = new Vector2(0f, 12f);
        panel.sizeDelta = new Vector2(440f, 56f);
        Image background = backing.GetComponent<Image>();
        background.color = new Color(0.08f, 0.09f, 0.115f, 0.94f);
        background.raycastTarget = false;

        preview = new GameObject("Repair details", typeof(RectTransform), typeof(TextMeshProUGUI))
            .GetComponent<TextMeshProUGUI>();
        RectTransform rect = preview.rectTransform;
        rect.SetParent(panel, false);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = new Vector2(8f, 0f);
        rect.offsetMax = new Vector2(-8f, 0f);
        preview.alignment = TextAlignmentOptions.Center;
        preview.enableAutoSizing = true;
        preview.fontSizeMin = 14f;
        preview.fontSizeMax = 20f;
        preview.textWrappingMode = TextWrappingModes.NoWrap;
        preview.richText = true;
        preview.raycastTarget = false;
    }

    public void OnDrop(PointerEventData eventData)
    {
        InventorySlot slot = eventData.pointerDrag != null
            ? eventData.pointerDrag.GetComponent<InventorySlot>() : null;
        InventoryDragController controller = slot != null ? slot.DragController : null;
        if (controller == null || controller.SourceSlot != slot || slot.item == null) return;

        if (minigame == null) minigame = gameObject.AddComponent<PitRepairMinigame>();
        if (minigame.TryOpen(slot, repairFont))
            controller.EndDrag();
    }
}
