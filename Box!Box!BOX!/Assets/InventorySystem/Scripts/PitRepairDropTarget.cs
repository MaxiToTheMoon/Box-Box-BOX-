using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>Consumes a spare part only after the race car accepts its replacement.</summary>
public class PitRepairDropTarget : MonoBehaviour, IDropHandler
{
    public void OnDrop(PointerEventData eventData)
    {
        InventorySlot slot = eventData.pointerDrag != null
            ? eventData.pointerDrag.GetComponent<InventorySlot>() : null;
        InventoryDragController controller = slot != null ? slot.DragController : null;
        if (controller == null || controller.SourceSlot != slot || slot.item == null) return;

        controller.TryRepairOnCar();
    }
}
