using UnityEngine;
using UnityEngine.InputSystem;

public class InputHandler : MonoBehaviour
{
    [SerializeField] CarHandler carHandler;

    private void Awake()
    {
        if(!CompareTag("Player"))
        {
        Destroy(this);
        return;
        }
    }

    void Update()
    {
        if (PauseMenuController.BlockDrivingInput || Time.timeScale == 0f || SceneFader.Instance.IsTransitioning ||
            (RaceManager.Instance != null && RaceManager.Instance.IsRaceFinished))
        {
            carHandler.SetInput(Vector2.zero);
            return;
        }

        Vector2 input = Vector2.zero;

        Keyboard keyboard = Keyboard.current;
        if (keyboard != null)
        {
            if (keyboard.rKey.wasPressedThisFrame)
                carHandler.TrySelfDestruct();

            if (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed)
                input.x -= 1;
            if (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed)
                input.x += 1;

            if (keyboard.leftShiftKey.wasPressedThisFrame)
                carHandler.ShiftUp();

            if (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed || keyboard.spaceKey.isPressed)
                input.y = -1f;
            else if (keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed)
                input.y = 1f;
        }

        carHandler.SetInput(input);
    }
}
