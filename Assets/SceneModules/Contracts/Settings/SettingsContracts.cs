using System;
using InkStone.Global.Contracts.Navigation;

namespace InkStone.SceneModules.Settings.Contracts
{
public static class SettingsSceneId
{
    public static readonly SceneId Value = new SceneId("module.settings");
}

public sealed class SettingsRequest : SceneRequest
{
    public SettingsRequest(float musicVolume, float soundEffectsVolume)
    {
        MusicVolume = RequireVolume(musicVolume, nameof(musicVolume));
        SoundEffectsVolume = RequireVolume(soundEffectsVolume, nameof(soundEffectsVolume));
    }

    public SettingsRequest(float masterVolume) : this(masterVolume, masterVolume) { }

    public float MusicVolume { get; }
    public float SoundEffectsVolume { get; }
    public float MasterVolume => MusicVolume;

    internal static float RequireVolume(float value, string parameterName)
    {
        if (float.IsNaN(value) || float.IsInfinity(value) || value < 0f || value > 1f)
        {
            throw new ArgumentOutOfRangeException(parameterName);
        }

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
    private SettingsResult(SettingsOutcome outcome, float? musicVolume, float? soundEffectsVolume)
    {
        Outcome = outcome;
        MusicVolume = musicVolume;
        SoundEffectsVolume = soundEffectsVolume;
    }

    public SettingsOutcome Outcome { get; }
    public float? MusicVolume { get; }
    public float? SoundEffectsVolume { get; }
    public float MasterVolume => MusicVolume ?? 0f;

    public static SettingsResult SaveRequested(float musicVolume, float soundEffectsVolume) =>
        new SettingsResult(
            SettingsOutcome.SaveRequested,
            SettingsRequest.RequireVolume(musicVolume, nameof(musicVolume)),
            SettingsRequest.RequireVolume(soundEffectsVolume, nameof(soundEffectsVolume)));

    public static SettingsResult SaveRequested(float masterVolume) =>
        SaveRequested(masterVolume, masterVolume);

    public static SettingsResult Cancelled() =>
        new SettingsResult(SettingsOutcome.Cancelled, null, null);
}
}