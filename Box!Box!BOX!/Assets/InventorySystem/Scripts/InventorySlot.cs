
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

public class InventorySlot : MonoBehaviour,
    IBeginDragHandler,
    IDragHandler,
    IEndDragHandler,
    IDropHandler
{
    public Item item;

    [SerializeField] private Image itemIcon;

    private TextMeshProUGUI itemLabel;

    public Inventory Owner { get; private set; }
    public int SlotIndex { get; private set; }

    private InventoryDragController dragController;
    public InventoryDragController DragController => dragController;

    public void Initialize(
        Inventory owner,
        int index,
        InventoryDragController controller)
    {
        Owner = owner;
        SlotIndex = index;
        dragController = controller;

        Clear();
    }

    public void SetItem(Item newItem)
    {
        item = newItem;

        if (itemIcon != null)
        {
            itemIcon.sprite = item != null ? item.icon : null;
            if (item != null) itemIcon.color = Color.white;
        }

        if (item != null)
        {
            if (itemLabel == null) CreateItemLabel();
            itemLabel.text = item.itemName?.Replace('_', ' ') ?? string.Empty;
        }

        SetIconVisible(true);
    }

    private void CreateItemLabel()
    {
        const float inset = 6f;
        const float labelHeight = 24f;

        GameObject backing = new GameObject("ItemLabel", typeof(RectTransform), typeof(UnityEngine.UI.Image));
        backing.layer = gameObject.layer;
        RectTransform backingRect = (RectTransform)backing.transform;
        backingRect.SetParent(transform, false);
        backingRect.anchorMin = Vector2.zero;
        backingRect.anchorMax = Vector2.right;
        backingRect.offsetMin = new Vector2(inset, inset);
        backingRect.offsetMax = new Vector2(-inset, inset + labelHeight);

        UnityEngine.UI.Image background = backing.GetComponent<UnityEngine.UI.Image>();
        background.color = new Color(0f, 0f, 0f, 0.78f);
        background.raycastTarget = false;

        GameObject textObject = new GameObject("Name", typeof(RectTransform), typeof(TextMeshProUGUI));
        textObject.layer = gameObject.layer;
        RectTransform textRect = (RectTransform)textObject.transform;
        textRect.SetParent(backingRect, false);
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = new Vector2(4f, 0f);
        textRect.offsetMax = new Vector2(-4f, 0f);

        itemLabel = textObject.GetComponent<TextMeshProUGUI>();
        itemLabel.alignment = TextAlignmentOptions.Center;
        itemLabel.color = Color.white;
        itemLabel.fontStyle = FontStyles.Bold;
        itemLabel.enableAutoSizing = true;
        itemLabel.fontSizeMin = 12f;
        itemLabel.fontSizeMax = 19f;
        itemLabel.textWrappingMode = TextWrappingModes.NoWrap;
        itemLabel.overflowMode = TextOverflowModes.Ellipsis;
        itemLabel.richText = false;
        itemLabel.raycastTarget = false;

        if (itemIcon != null)
        {
            RectTransform iconRect = itemIcon.rectTransform;
            iconRect.anchorMin = Vector2.zero;
            iconRect.anchorMax = Vector2.one;
            iconRect.offsetMin = new Vector2(inset, 2f * inset + labelHeight);
            iconRect.offsetMax = new Vector2(-inset, -inset);
            itemIcon.preserveAspect = true;
        }
    }

    public void Clear()
    {
        SetItem(null);
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        if (item != null && dragController != null)
            dragController.BeginDrag(this, eventData);
    }

    public void OnDrag(PointerEventData eventData)
    {
        dragController?.Drag(eventData);
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        dragController?.EndDrag();
    }

    public void OnDrop(PointerEventData eventData)
    {
        // Use the source controller even when moving between different canvases.
        InventorySlot source = eventData.pointerDrag != null
            ? eventData.pointerDrag.GetComponent<InventorySlot>() : null;
        source?.DragController?.DropOn(this);
    }

    public void SetIconVisible(bool visible)
    {
        if (itemIcon != null)
            itemIcon.enabled = visible && itemIcon.sprite != null;

        if (itemLabel != null)
            itemLabel.transform.parent.gameObject.SetActive(
                visible && item != null && !string.IsNullOrWhiteSpace(itemLabel.text));
    }
}
