using UnityEngine;
using FMODUnity;

public class PauseKeySound : MonoBehaviour
{
    public EventReference pauseEvent;

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.P) && !pauseEvent.IsNull)
        {
            RuntimeManager.PlayOneShot(pauseEvent);
        }
    }
}
