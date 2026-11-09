using InkStone.Global.Contracts.Localization;

namespace InkStone.GameSystems.GameFlow.Application
{
public interface IGameSettingsService
{
    float MusicVolume { get; }
    float SoundEffectsVolume { get; }
    float MasterVolume { get; }
    GameLanguage Language { get; }
    bool HapticsEnabled { get; }

    void SaveAudioVolumes(float musicVolume, float soundEffectsVolume);
    void Save(float musicVolume, float soundEffectsVolume, GameLanguage language);
    void Save(float musicVolume, float soundEffectsVolume, GameLanguage language, bool hapticsEnabled);
    void SaveMasterVolume(float masterVolume);
}
}
