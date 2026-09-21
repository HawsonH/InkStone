using InkStone.GameSystems.GameFlow.Unity;
using NUnit.Framework;
using UnityEngine;

namespace InkStone.GameSystems.GameFlow.Tests
{
public sealed class PlayerPrefsGameSettingsServiceTests
{
    private const string LegacyKey = "InkStone.Settings.MasterVolume";
    private const string MusicKey = "InkStone.Settings.MusicVolume";
    private const string SoundEffectsKey = "InkStone.Settings.SoundEffectsVolume";

    [SetUp]
    public void SetUp()
    {
        PlayerPrefs.DeleteKey(LegacyKey);
        PlayerPrefs.DeleteKey(MusicKey);
        PlayerPrefs.DeleteKey(SoundEffectsKey);
    }

    [TearDown]
    public void TearDown()
    {
        PlayerPrefs.DeleteKey(LegacyKey);
        PlayerPrefs.DeleteKey(MusicKey);
        PlayerPrefs.DeleteKey(SoundEffectsKey);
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