
using UnityEngine;

public class InventoryTransfer : MonoBehaviour
{
    public static InventoryTransfer Instance;

    private Item[] savedPlayerItems;
    private Item[] savedPitItems;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    // PLAYER INVENTORY

    public void SaveInventory(Inventory inventory)
    {
        if (inventory == null) return;

        savedPlayerItems = inventory.GetItems();

        Debug.Log("Player inventory saved!");
    }

    public void LoadInventory(Inventory inventory)
    {
        if (inventory == null || savedPlayerItems == null) return;

        inventory.LoadItems(savedPlayerItems);

        Debug.Log("Player inventory restored!");
    }

    // PIT INVENTORY

    public void SavePitInventory(Inventory inventory)
    {
        if (inventory == null) return;

        savedPitItems = inventory.GetItems();

        Debug.Log("Pit inventory saved!");
    }

    public void LoadPitInventory(Inventory inventory)
    {
        if (inventory == null || savedPitItems == null) return;

        inventory.LoadItems(savedPitItems);

        Debug.Log("Pit inventory restored!");
    }

    // RESET BOTH INVENTORIES

    public void ClearInventory()
    {
        savedPlayerItems = null;
        savedPitItems = null;

        Debug.Log("Player and pit inventories cleared!");
    }
}
