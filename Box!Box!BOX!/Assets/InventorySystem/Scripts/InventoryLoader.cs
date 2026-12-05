
using UnityEngine;

public class InventoryLoader : MonoBehaviour
{
    [Header("Inventories")]
    [SerializeField] private Inventory playerInventory;
    [SerializeField] private Inventory pitInventory;

    private void Start()
    {
        if (InventoryTransfer.Instance == null)
            return;

        if (playerInventory != null)
            InventoryTransfer.Instance.LoadInventory(playerInventory);

        if (pitInventory != null)
            InventoryTransfer.Instance.LoadPitInventory(pitInventory);
    }
}
