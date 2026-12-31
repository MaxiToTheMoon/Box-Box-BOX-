using UnityEngine;
using FMODUnity;
using FMOD.Studio;

public class UISoundController : MonoBehaviour
{
    [Header("UI Events")]
    [SerializeField] private EventReference goButtonEvent;

    public void PlayGoClick()
    {
        if (goButtonEvent.IsNull) return;

        EventInstance instance = RuntimeManager.CreateInstance(goButtonEvent);
        GameAudioSettings.Track(instance, GameSettings.Volume.Effects);
        instance.start();
        instance.release();
    }
}
