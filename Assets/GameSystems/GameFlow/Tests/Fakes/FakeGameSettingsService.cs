using InkStone.GameSystems.GameFlow.Application;

namespace InkStone.GameSystems.GameFlow.Tests.Fakes
{
internal sealed class FakeGameSettingsService : IGameSettingsService
{
    public float MusicVolume { get; private set; } = 1f;
    public float SoundEffectsVolume { get; private set; } = 1f;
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
    {
        SaveCallCount++;
        MusicVolume = musicVolume;
        SoundEffectsVolume = soundEffectsVolume;
        LastSavedMusicVolume = musicVolume;
        LastSavedSoundEffectsVolume = soundEffectsVolume;
    }

    public void SaveMasterVolume(float masterVolume) =>
        SaveAudioVolumes(masterVolume, masterVolume);
}
}