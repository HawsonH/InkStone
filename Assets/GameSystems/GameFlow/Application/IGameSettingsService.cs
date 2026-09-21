namespace InkStone.GameSystems.GameFlow.Application
{
public interface IGameSettingsService
{
    float MusicVolume { get; }
    float SoundEffectsVolume { get; }
    float MasterVolume { get; }

    void SaveAudioVolumes(float musicVolume, float soundEffectsVolume);
    void SaveMasterVolume(float masterVolume);
}
}