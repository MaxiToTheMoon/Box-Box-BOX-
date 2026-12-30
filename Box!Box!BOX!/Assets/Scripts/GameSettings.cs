using System;
using UnityEngine;

public static class GameSettings
{
    public enum Volume { Master, Engine, Effects }
    private const string Prefix = "Box.Options.";
    public static event Action Changed;
    public static float Get(Volume channel) => Mathf.Clamp01(PlayerPrefs.GetFloat(Prefix + channel, 1f));
    public static bool Mute => PlayerPrefs.GetInt(Prefix + "Mute", 0) != 0;
    public static bool ShowControls => PlayerPrefs.GetInt(Prefix + "Controls", 0) != 0;

    public static void Set(Volume channel, float value)
    {
        PlayerPrefs.SetFloat(Prefix + channel, Mathf.Clamp01(value));
        Changed?.Invoke();
    }

    public static void ToggleMute()
    {
        PlayerPrefs.SetInt(Prefix + "Mute", Mute ? 0 : 1);
        Changed?.Invoke();
    }

    public static void ToggleControls()
    {
        PlayerPrefs.SetInt(Prefix + "Controls", ShowControls ? 0 : 1);
        Changed?.Invoke();
    }

    public static void Defaults()
    {
        foreach (Volume channel in Enum.GetValues(typeof(Volume)))
            PlayerPrefs.DeleteKey(Prefix + channel);
        PlayerPrefs.DeleteKey(Prefix + "Mute");
        PlayerPrefs.DeleteKey(Prefix + "Controls");
        PlayerPrefs.Save();
        Changed?.Invoke();
    }
}
