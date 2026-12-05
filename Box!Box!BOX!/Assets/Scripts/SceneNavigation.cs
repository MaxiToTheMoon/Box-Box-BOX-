using UnityEngine;

public class SceneNavigation : MonoBehaviour
{

    [Header("Inventory Transfer")]
    [SerializeField] private Inventory playerInventory;

    [SerializeField] private Inventory pitInventory;

    public void GoToDriving()
    {
        if (SceneFader.Instance.IsTransitioning) return;

        RaceManager race = RaceManager.Instance;
        if (race != null)
        {
            if (race.IsRaceFinished) return;

            if (race.IsFinalPit)
            {
                race.FinishRaceFromPit();
                return;
            }
        }

        // Save inventory before entering DrivingScene.
        /*if (playerInventory != null &&
            InventoryTransfer.Instance != null)
        {
            InventoryTransfer.Instance.SaveInventory(playerInventory);
        }*/

        if (InventoryTransfer.Instance != null)
        {
            InventoryTransfer.Instance.SaveInventory(playerInventory);
            InventoryTransfer.Instance.SavePitInventory(pitInventory);
        }

        SceneFader.Instance.LoadScene("DrivingScene");
    }


    public void GoToShop()
    {
        if (SceneFader.Instance.IsTransitioning) return;

        if (playerInventory == null)
        {
            Debug.LogError("Player Inventory reference is missing!");
            return;
        }

        if (InventoryTransfer.Instance == null)
        {
            Debug.LogError("InventoryTransfer instance not found!");
            return;
        }

        //InventoryTransfer.Instance.SaveInventory(playerInventory);

        if (InventoryTransfer.Instance != null)
        {
            InventoryTransfer.Instance.SaveInventory(playerInventory);
            InventoryTransfer.Instance.SavePitInventory(pitInventory);
        }

        SceneFader.Instance.LoadScene("ShopScene");
    }

    public void GoToPits()
    {
        if (SceneFader.Instance.IsTransitioning) return;

        if (InventoryTransfer.Instance == null)
        {
            Debug.LogError("InventoryTransfer instance not found!");
            return;
        }

        if (playerInventory == null)
        {
            Debug.LogError("Player Inventory reference is missing!");
            return;
        }

        // Save only the player inventory.
        // The pit inventory is already saved.
        InventoryTransfer.Instance.SaveInventory(playerInventory);

        SceneFader.Instance.LoadScene("PitScene");
    }

    public void GoToMainMenu()
    {
        SceneFader.Instance.LoadScene("MainMenu");
    }
}
