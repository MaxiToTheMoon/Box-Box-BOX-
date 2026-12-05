using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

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
        if (Time.timeScale == 0f || SceneFader.Instance.IsTransitioning ||
            (RaceManager.Instance != null && RaceManager.Instance.IsRaceFinished))
        {
            carHandler.SetInput(Vector2.zero);
            return;
        }

        Vector2 input = Vector2.zero;

        //Keyboard input
        if (Keyboard.current != null) {
            if (Keyboard.current.aKey.isPressed || Keyboard.current.leftArrowKey.isPressed)
                input.x -= 1;
            if (Keyboard.current.dKey.isPressed || Keyboard.current.rightArrowKey.isPressed)
                input.x += 1;

            if (Keyboard.current.rKey.wasPressedThisFrame)
                SceneFader.Instance.LoadScene(SceneManager.GetActiveScene().name);

            if (Mouse.current != null)
            {
                if (Mouse.current.leftButton.wasPressedThisFrame || Keyboard.current.wKey.wasPressedThisFrame || Keyboard.current.upArrowKey.wasPressedThisFrame)
                    carHandler.ShiftUp();
                    
                if (Mouse.current.rightButton.isPressed || Keyboard.current.sKey.isPressed || Keyboard.current.spaceKey.isPressed || Keyboard.current.downArrowKey.isPressed)
                    input.y -= 1;
            }
        }

        carHandler.SetInput(input);
    }
}
