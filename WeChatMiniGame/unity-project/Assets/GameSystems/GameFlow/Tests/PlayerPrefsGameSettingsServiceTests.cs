using InkStone.GameSystems.GameFlow.Unity;
using InkStone.Global.Contracts.Localization;
using NUnit.Framework;
using UnityEngine;

namespace InkStone.GameSystems.GameFlow.Tests
{
public sealed class PlayerPrefsGameSettingsServiceTests
{
    private const string LegacyKey = "InkStone.Settings.MasterVolume";
    private const string MusicKey = "InkStone.Settings.MusicVolume";
    private const string SoundEffectsKey = "InkStone.Settings.SoundEffectsVolume";
    private const string LanguageKey = "InkStone.Settings.Language";
    private const string HapticsKey = "InkStone.Settings.HapticsEnabled";

    [SetUp]
    public void SetUp()
    {
        PlayerPrefs.DeleteKey(LegacyKey);
        PlayerPrefs.DeleteKey(MusicKey);
        PlayerPrefs.DeleteKey(SoundEffectsKey);
        PlayerPrefs.DeleteKey(LanguageKey);
        PlayerPrefs.DeleteKey(HapticsKey);
    }

    [TearDown]
    public void TearDown()
    {
        PlayerPrefs.DeleteKey(LegacyKey);
        PlayerPrefs.DeleteKey(MusicKey);
        PlayerPrefs.DeleteKey(SoundEffectsKey);
        PlayerPrefs.DeleteKey(LanguageKey);
        PlayerPrefs.DeleteKey(HapticsKey);
    }

    [Test]
    public void Haptics_DefaultOnAndIndependentOfLegacyAudioSave()
    {
        var service = new PlayerPrefsGameSettingsService();
        Assert.That(service.HapticsEnabled, Is.True);
        service.Save(0f, 0f, GameLanguage.English, false);
        var restored = new PlayerPrefsGameSettingsService();
        Assert.That(restored.HapticsEnabled, Is.False);
        restored.SaveAudioVolumes(.4f, .7f);
        Assert.That(new PlayerPrefsGameSettingsService().HapticsEnabled, Is.False);
    }

    [Test]
    public void Save_PersistsLanguageWithAudioValues()
    {
        var service = new PlayerPrefsGameSettingsService();

        service.Save(.4f, .7f, GameLanguage.English);
        var restored = new PlayerPrefsGameSettingsService();

        Assert.That(restored.MusicVolume, Is.EqualTo(.4f));
        Assert.That(restored.SoundEffectsVolume, Is.EqualTo(.7f));
        Assert.That(restored.Language, Is.EqualTo(GameLanguage.English));
    }

    [Test]
    public void Constructor_UsesLegacyMasterVolumeForBothChannelsWhenNewKeysAreMissing()
    {
        PlayerPrefs.SetFloat(LegacyKey, .65f);

        var service = new PlayerPrefsGameSettingsService();

        Assert.That(service.MusicVolume, Is.EqualTo(.65f));
        Assert.That(service.SoundEffectsVolume, Is.EqualTo(.65f));
    }

    [Test]
    public void SaveAudioVolumes_PersistsIndependentValues()
    {
        var service = new PlayerPrefsGameSettingsService();

        service.SaveAudioVolumes(.25f, .8f);
        var restored = new PlayerPrefsGameSettingsService();

        Assert.That(restored.MusicVolume, Is.EqualTo(.25f));
        Assert.That(restored.SoundEffectsVolume, Is.EqualTo(.8f));
    }
}
}
