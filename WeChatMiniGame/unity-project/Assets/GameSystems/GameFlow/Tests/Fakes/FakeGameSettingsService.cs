using InkStone.GameSystems.GameFlow.Application;
using InkStone.Global.Contracts.Localization;

namespace InkStone.GameSystems.GameFlow.Tests.Fakes
{
internal sealed class FakeGameSettingsService : IGameSettingsService
{
    public float MusicVolume { get; private set; } = 1f;
    public float SoundEffectsVolume { get; private set; } = 1f;
    public GameLanguage Language { get; private set; } = GameLanguage.ChineseSimplified;
    public bool HapticsEnabled { get; private set; } = true;
public float MasterVolume
    {
        get => MusicVolume;
        set
        {
            MusicVolume = value;
            SoundEffectsVolume = value;
        }
    }
    public int SaveCallCount { get; private set; }
    public float LastSavedMasterVolume => LastSavedMusicVolume;
    public float LastSavedMusicVolume { get; private set; }
    public float LastSavedSoundEffectsVolume { get; private set; }

    public void SaveAudioVolumes(float musicVolume, float soundEffectsVolume)
        => Save(musicVolume, soundEffectsVolume, Language);

    public void Save(float musicVolume, float soundEffectsVolume, GameLanguage language)
        => Save(musicVolume, soundEffectsVolume, language, HapticsEnabled);

    public void Save(float musicVolume, float soundEffectsVolume, GameLanguage language, bool hapticsEnabled)
    {
        SaveCallCount++;
        MusicVolume = musicVolume;
        SoundEffectsVolume = soundEffectsVolume;
        LastSavedMusicVolume = musicVolume;
        LastSavedSoundEffectsVolume = soundEffectsVolume;
        Language = language;
        HapticsEnabled = hapticsEnabled;
    }

    public void SaveMasterVolume(float masterVolume) =>
        SaveAudioVolumes(masterVolume, masterVolume);
}
}
