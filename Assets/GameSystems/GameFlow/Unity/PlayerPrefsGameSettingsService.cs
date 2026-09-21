using System;
using InkStone.GameSystems.GameFlow.Application;
using UnityEngine;

namespace InkStone.GameSystems.GameFlow.Unity
{
/// <summary>Persists independent music and sound-effects levels. Audio routing is intentionally deferred.</summary>
public sealed class PlayerPrefsGameSettingsService : IGameSettingsService
{
    private const string LegacyMasterVolumeKey = "InkStone.Settings.MasterVolume";
    private const string MusicVolumeKey = "InkStone.Settings.MusicVolume";
    private const string SoundEffectsVolumeKey = "InkStone.Settings.SoundEffectsVolume";
    private const float DefaultVolume = 1f;

    public PlayerPrefsGameSettingsService()
    {
        var legacyValue = Validate(PlayerPrefs.GetFloat(LegacyMasterVolumeKey, DefaultVolume));
        MusicVolume = Validate(PlayerPrefs.GetFloat(MusicVolumeKey, legacyValue));
        SoundEffectsVolume = Validate(PlayerPrefs.GetFloat(SoundEffectsVolumeKey, legacyValue));
    }

    public float MusicVolume { get; private set; }
    public float SoundEffectsVolume { get; private set; }
    public float MasterVolume => MusicVolume;

    public void SaveAudioVolumes(float musicVolume, float soundEffectsVolume)
    {
        MusicVolume = Validate(musicVolume);
        SoundEffectsVolume = Validate(soundEffectsVolume);
        PlayerPrefs.SetFloat(MusicVolumeKey, MusicVolume);
        PlayerPrefs.SetFloat(SoundEffectsVolumeKey, SoundEffectsVolume);
        PlayerPrefs.Save();
    }

    public void SaveMasterVolume(float masterVolume) =>
        SaveAudioVolumes(masterVolume, masterVolume);

    private static float Validate(float value)
    {
        if (float.IsNaN(value) || float.IsInfinity(value) || value < 0f || value > 1f)
        {
            throw new ArgumentOutOfRangeException(nameof(value));
        }

        return value;
    }
}
}