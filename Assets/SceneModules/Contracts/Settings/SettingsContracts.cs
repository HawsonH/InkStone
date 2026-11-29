using System;
using InkStone.Global.Contracts.Navigation;
using InkStone.Global.Contracts.Localization;

namespace InkStone.SceneModules.Settings.Contracts
{
public static class SettingsSceneId
{
    public static readonly SceneId Value = new SceneId("module.settings");
}

public sealed class SettingsRequest : SceneRequest
{
    public SettingsRequest(
        float musicVolume,
        float soundEffectsVolume,
        GameLanguage language = GameLanguage.ChineseSimplified,
        bool hapticsEnabled = true)
    {
        MusicVolume = RequireVolume(musicVolume, nameof(musicVolume));
        SoundEffectsVolume = RequireVolume(soundEffectsVolume, nameof(soundEffectsVolume));
        Language = RequireLanguage(language, nameof(language));
        HapticsEnabled = hapticsEnabled;
    }

    public SettingsRequest(float masterVolume) : this(masterVolume, masterVolume) { }

    public float MusicVolume { get; }
    public float SoundEffectsVolume { get; }
    public float MasterVolume => MusicVolume;
    public GameLanguage Language { get; }
    public bool HapticsEnabled { get; }

    internal static float RequireVolume(float value, string parameterName)
    {
        if (float.IsNaN(value) || float.IsInfinity(value) || value < 0f || value > 1f)
        {
            throw new ArgumentOutOfRangeException(parameterName);
        }

        return value;
    }

    internal static GameLanguage RequireLanguage(GameLanguage value, string parameterName)
    {
        if (!Enum.IsDefined(typeof(GameLanguage), value))
            throw new ArgumentOutOfRangeException(parameterName);
        return value;
    }
}

public enum SettingsOutcome
{
    SaveRequested,
    Cancelled
}

public sealed class SettingsResult : SceneResult
{
    private SettingsResult(
        SettingsOutcome outcome,
        float? musicVolume,
        float? soundEffectsVolume,
        GameLanguage? language,
        bool? hapticsEnabled)
    {
        Outcome = outcome;
        MusicVolume = musicVolume;
        SoundEffectsVolume = soundEffectsVolume;
        Language = language;
        HapticsEnabled = hapticsEnabled;
    }

    public SettingsOutcome Outcome { get; }
    public float? MusicVolume { get; }
    public float? SoundEffectsVolume { get; }
    public float MasterVolume => MusicVolume ?? 0f;
    public GameLanguage? Language { get; }
    public bool? HapticsEnabled { get; }

    public static SettingsResult SaveRequested(
        float musicVolume,
        float soundEffectsVolume,
        GameLanguage language = GameLanguage.ChineseSimplified,
        bool? hapticsEnabled = null) =>
        new SettingsResult(
            SettingsOutcome.SaveRequested,
            SettingsRequest.RequireVolume(musicVolume, nameof(musicVolume)),
            SettingsRequest.RequireVolume(soundEffectsVolume, nameof(soundEffectsVolume)),
            SettingsRequest.RequireLanguage(language, nameof(language)),
            hapticsEnabled);

    public static SettingsResult SaveRequested(float masterVolume) =>
        SaveRequested(masterVolume, masterVolume);

    public static SettingsResult Cancelled() =>
        new SettingsResult(SettingsOutcome.Cancelled, null, null, null, null);
}
}
