using System;
using InkStone.GameSystems.GameFlow.Application;
using InkStone.Global.Contracts.Localization;
using UnityEngine;

namespace InkStone.GameSystems.GameFlow.Unity
{
/// <summary>Persists independent audio levels, language and the haptics preference.</summary>
public sealed class PlayerPrefsGameSettingsService : IGameSettingsService
{
    private const string LegacyMasterVolumeKey = "InkStone.Settings.MasterVolume";
    private const string MusicVolumeKey = "InkStone.Settings.MusicVolume";
    private const string SoundEffectsVolumeKey = "InkStone.Settings.SoundEffectsVolume";
    private const string LanguageKey = "InkStone.Settings.Language";
    private const string HapticsKey = "InkStone.Settings.HapticsEnabled";
    private const float DefaultVolume = 1f;

    public PlayerPrefsGameSettingsService()
    {
        var legacyValue = Validate(PlayerPrefs.GetFloat(LegacyMasterVolumeKey, DefaultVolume));
        MusicVolume = Validate(PlayerPrefs.GetFloat(MusicVolumeKey, legacyValue));
        SoundEffectsVolume = Validate(PlayerPrefs.GetFloat(SoundEffectsVolumeKey, legacyValue));
        Language = ValidateLanguage(PlayerPrefs.GetInt(LanguageKey, (int)GameLanguage.ChineseSimplified));
        HapticsEnabled = PlayerPrefs.GetInt(HapticsKey, 1) != 0;
    }

    public float MusicVolume { get; private set; }
    public float SoundEffectsVolume { get; private set; }
    public float MasterVolume => MusicVolume;
    public GameLanguage Language { get; private set; }
    public bool HapticsEnabled { get; private set; }

    public void SaveAudioVolumes(float musicVolume, float soundEffectsVolume)
        => Save(musicVolume, soundEffectsVolume, Language);

    public void Save(float musicVolume, float soundEffectsVolume, GameLanguage language)
        => Save(musicVolume, soundEffectsVolume, language, HapticsEnabled);

    public void Save(float musicVolume, float soundEffectsVolume, GameLanguage language, bool hapticsEnabled)
    {
        MusicVolume = Validate(musicVolume);
        SoundEffectsVolume = Validate(soundEffectsVolume);
        Language = ValidateLanguage((int)language);
        HapticsEnabled = hapticsEnabled;
        PlayerPrefs.SetFloat(MusicVolumeKey, MusicVolume);
        PlayerPrefs.SetFloat(SoundEffectsVolumeKey, SoundEffectsVolume);
        PlayerPrefs.SetInt(LanguageKey, (int)Language);
        PlayerPrefs.SetInt(HapticsKey, HapticsEnabled ? 1 : 0);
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

    private static GameLanguage ValidateLanguage(int value) =>
        Enum.IsDefined(typeof(GameLanguage), value)
            ? (GameLanguage)value
            : GameLanguage.ChineseSimplified;
}
}
