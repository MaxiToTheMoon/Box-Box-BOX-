using System.Collections.Generic;
using FMOD.Studio;
using FMODUnity;
using UnityEngine;

// The shipped banks expose the master bus, but no engine/effects sub-buses.
// Keep category gains on the original Studio instances, including released one-shots.
public static class GameAudioSettings
{
    private static readonly List<(EventInstance sound, GameSettings.Volume channel)> voices = new();
    private static bool paused;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Initialize()
    {
        voices.Clear();
        paused = false;
        GameSettings.Changed -= Apply;
        GameSettings.Changed += Apply;
        Apply();
    }

    public static void Track(EventInstance sound, GameSettings.Volume channel)
    {
        if (!sound.isValid()) return;
        voices.RemoveAll(entry => !entry.sound.isValid());
        voices.Add((sound, channel));
        sound.setVolume(GameSettings.Get(channel));
        sound.setPaused(paused);
    }

    public static void Apply()
    {
        if (RuntimeManager.StudioSystem.getBus("bus:/", out Bus master) == FMOD.RESULT.OK)
        {
            master.setVolume(GameSettings.Get(GameSettings.Volume.Master));
            master.setMute(GameSettings.Mute);
        }
        foreach (var entry in voices)
            if (entry.sound.isValid()) entry.sound.setVolume(GameSettings.Get(entry.channel));
    }

    public static void PauseGameplay(bool value)
    {
        paused = value;
        foreach (var entry in voices)
            if (entry.sound.isValid()) entry.sound.setPaused(value);
    }
}
