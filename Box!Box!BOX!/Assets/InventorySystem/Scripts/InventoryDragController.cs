
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

public class InventoryDragController : MonoBehaviour
{
    [SerializeField] private Image dragIcon;

    private InventorySlot sourceSlot;
    private PitRepairDropTarget previewTarget;

    public InventorySlot SourceSlot => sourceSlot;

    private void Awake()
    {
        // A dragged image must never intercept the drop target below it.
        dragIcon.raycastTarget = false;
        dragIcon.gameObject.SetActive(false);
    }

    public void BeginDrag(
        InventorySlot source,
        PointerEventData eventData)
    {
        if (source == null || source.item == null || dragIcon == null ||
            eventData.button != PointerEventData.InputButton.Left)
            return;

        EndDrag();
        sourceSlot = source;

        // Hide the original item icon.
        source.SetIconVisible(false);

        // Display the dragged item.
        dragIcon.sprite = source.item.icon;
        dragIcon.color = Color.white;
        dragIcon.preserveAspect = true;
        dragIcon.enabled = true;
        dragIcon.gameObject.SetActive(true);

        Canvas canvas = dragIcon.GetComponentInParent<Canvas>().rootCanvas;
        dragIcon.transform.SetParent(canvas.transform, false);
        MoveIcon(eventData);
        UpdateRepairPreview(eventData);
        dragIcon.transform.SetAsLastSibling();
    }

    public void Drag(PointerEventData eventData)
    {
        if (sourceSlot == null)
            return;

        MoveIcon(eventData);
        UpdateRepairPreview(eventData);
    }

    private void UpdateRepairPreview(PointerEventData eventData)
    {
        GameObject hit = ExecuteEvents.GetEventHandler<IDropHandler>(eventData.pointerCurrentRaycast.gameObject);
        PitRepairDropTarget target = hit != null ? hit.GetComponent<PitRepairDropTarget>() : null;
        if (target == previewTarget) return;

        if (previewTarget != null) previewTarget.HidePreview();
        previewTarget = target;
        if (previewTarget != null) previewTarget.ShowPreview(sourceSlot.item);
    }

    private void MoveIcon(PointerEventData eventData)
    {
        RectTransform parent = dragIcon.rectTransform.parent as RectTransform;
        Canvas canvas = dragIcon.GetComponentInParent<Canvas>();
        Camera camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        if (RectTransformUtility.ScreenPointToWorldPointInRectangle(parent, eventData.position, camera, out Vector3 position))
            dragIcon.rectTransform.position = position;
    }

    public bool TryRepairOnCar()
    {
        if (sourceSlot == null || sourceSlot.item == null || RaceManager.Instance == null)
            return false;

        if (!RaceManager.Instance.TryRepairPart(sourceSlot.item.itemName))
            return false;

        sourceSlot.Clear();
        EndDrag();
        return true;
    }

    public void DropOn(InventorySlot destination)
    {
        if (sourceSlot == null || destination == null)
            return;

        bool success = Inventory.TransferItem(
            sourceSlot,
            destination
        );

        // If the transfer failed, restore the original icon.
        if (!success)
        {
            sourceSlot.SetIconVisible(true);
        }
        else EndDrag();
    }

    public void EndDrag()
    {
        if (previewTarget != null) previewTarget.HidePreview();
        previewTarget = null;

        // Restore the original icon if the item wasn't moved.
        if (sourceSlot != null && sourceSlot.item != null)
        {
            sourceSlot.SetIconVisible(true);
        }

        sourceSlot = null;

        if (dragIcon == null) return;
        dragIcon.sprite = null;
        dragIcon.color = Color.white;
        dragIcon.gameObject.SetActive(false);
    }

    private void OnDisable() => EndDrag();
}
