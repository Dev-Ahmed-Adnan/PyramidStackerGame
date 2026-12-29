using UnityEngine;

/// <summary>Player choices that survive closing the game.</summary>
public static class GameSettings
{
    private const string SoundKey = "SoundOn";
    private const string VibrationKey = "VibrationOn";

    public static bool Sound
    {
        get { return PlayerPrefs.GetInt(SoundKey, 1) == 1; }
        set { Save(SoundKey, value); Apply(); }
    }

    public static bool Vibration
    {
        get { return PlayerPrefs.GetInt(VibrationKey, 1) == 1; }
        set { Save(VibrationKey, value); }
    }

    /// <summary>Call once at startup so a saved "sound off" takes effect.</summary>
    public static void Apply()
    {
        AudioListener.volume = Sound ? 1f : 0f;
    }

    private static void Save(string key, bool value)
    {
        PlayerPrefs.SetInt(key, value ? 1 : 0);
        PlayerPrefs.Save();
    }
}
