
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
            if (item != null)
            {
                itemIcon.sprite = item.icon;
                itemIcon.color = Color.white;
                itemIcon.enabled = item.icon != null;
            }
            else
            {
                itemIcon.sprite = null;
                itemIcon.enabled = false;
            }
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
            itemIcon.enabled = visible && item != null;
    }
}
