using System;
using System.Threading;
using InkStone.Global.Contracts.Navigation;
using InkStone.Global.Contracts.Localization;
using InkStone.SceneModules.Settings.Contracts;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace InkStone.SceneModules.Settings.Tests
{
public sealed class SettingsSceneRootTests
{
    private GameObject _owner;
    private SettingsSceneRoot _root;
    private Slider _music;
    private Slider _soundEffects;
    private Text _musicValue;
    private Text _soundEffectsValue;
    private Toggle _chineseLanguage;
    private Toggle _englishLanguage;
    private Toggle _haptics;
    private Button _save;
    private Button _back;

    [SetUp]
    public void SetUp()
    {
        _owner = new GameObject("SettingsSceneRoot");
        _root = _owner.AddComponent<SettingsSceneRoot>();
        _music = new GameObject("MusicVolumeSlider", typeof(Slider)).GetComponent<Slider>();
        _soundEffects = new GameObject("SoundEffectsVolumeSlider", typeof(Slider)).GetComponent<Slider>();
        _musicValue = new GameObject("MusicVolumeValue", typeof(Text)).GetComponent<Text>();
        _soundEffectsValue = new GameObject("SoundEffectsVolumeValue", typeof(Text)).GetComponent<Text>();
        _chineseLanguage = new GameObject("ChineseLanguageToggle", typeof(Toggle)).GetComponent<Toggle>();
        _englishLanguage = new GameObject("EnglishLanguageToggle", typeof(Toggle)).GetComponent<Toggle>();
        _haptics = new GameObject("HapticsToggle", typeof(Toggle)).GetComponent<Toggle>();
        _save = CreateButton("SaveButton");
        _back = CreateButton("BackButton");
        var serialized = new UnityEditor.SerializedObject(_root);
        serialized.FindProperty("musicVolumeSlider").objectReferenceValue = _music;
        serialized.FindProperty("soundEffectsVolumeSlider").objectReferenceValue = _soundEffects;
        serialized.FindProperty("musicVolumeValueText").objectReferenceValue = _musicValue;
        serialized.FindProperty("soundEffectsVolumeValueText").objectReferenceValue = _soundEffectsValue;
        serialized.FindProperty("chineseLanguageToggle").objectReferenceValue = _chineseLanguage;
        serialized.FindProperty("englishLanguageToggle").objectReferenceValue = _englishLanguage;
        serialized.FindProperty("hapticsToggle").objectReferenceValue = _haptics;
        serialized.FindProperty("saveButton").objectReferenceValue = _save;
        serialized.FindProperty("backButton").objectReferenceValue = _back;
        serialized.ApplyModifiedPropertiesWithoutUndo();
        foreach (var component in new Component[] { _music, _soundEffects, _musicValue, _soundEffectsValue,
                     _chineseLanguage, _englishLanguage, _haptics, _save, _back })
            component.transform.SetParent(_owner.transform);
    }

    [TearDown]
    public void TearDown() => UnityEngine.Object.DestroyImmediate(_owner);

    [Test]
    public void Save_ReturnsBothVolumesAndDisplaysRoundedPercentages()
    {
        Start(.6f, .8f);
        _music.value = .345f;
        _soundEffects.value = .675f;

        Assert.That(_musicValue.text, Is.EqualTo("35%"));
        Assert.That(_soundEffectsValue.text, Is.EqualTo("68%"));
        _save.onClick.Invoke();

        Assert.That(_root.Completion.IsCompleted, Is.True);
        var result = _root.Completion.GetAwaiter().GetResult();
        Assert.That(result.Outcome, Is.EqualTo(SettingsOutcome.SaveRequested));
        Assert.That(result.MusicVolume, Is.EqualTo(.345f));
        Assert.That(result.SoundEffectsVolume, Is.EqualTo(.675f));
        Assert.That(result.Language, Is.EqualTo(GameLanguage.ChineseSimplified));
        Assert.That(result.HapticsEnabled, Is.True);
        Assert.That(_music.interactable && _soundEffects.interactable && _save.interactable && _back.interactable, Is.False);
    }

    [Test]
    public void Save_ReturnsSelectedEnglishLanguage()
    {
        var context = new SceneModuleContext(SettingsSceneId.Value, CancellationToken.None, new SilentLogger());
        _root.Initialize(context);
        _root.Initialize(context, new SettingsRequest(.6f, .8f, GameLanguage.English));
        ((ISceneModule)_root).Start();
        _englishLanguage.isOn = true;
        _chineseLanguage.isOn = false;
        _save.onClick.Invoke();

        Assert.That(_root.Completion.IsCompleted, Is.True);
        var result = _root.Completion.GetAwaiter().GetResult();
        Assert.That(result.Language, Is.EqualTo(GameLanguage.English));
    }

    [Test]
    public void Back_ReturnsCancelledAndLeavesNoEditedValues()
    {
        Start(.6f, .8f);
        _music.value = .2f;
        _back.onClick.Invoke();

        Assert.That(_root.Completion.IsCompleted, Is.True);
        var result = _root.Completion.GetAwaiter().GetResult();
        Assert.That(result.Outcome, Is.EqualTo(SettingsOutcome.Cancelled));
        Assert.That(result.MusicVolume, Is.Null);
        Assert.That(result.SoundEffectsVolume, Is.Null);
        Assert.That(result.HapticsEnabled, Is.Null);
    }

    [Test]
    public void SaveAndRapidBackSubmitHapticsOnlyOnce()
    {
        Start(.6f, .8f);
        Assert.That(_haptics.isOn, Is.True);
        _haptics.isOn = false;
        _save.onClick.Invoke();
        _back.onClick.Invoke();
        Assert.That(_root.Completion.Result.Outcome, Is.EqualTo(SettingsOutcome.SaveRequested));
        Assert.That(_root.Completion.Result.HapticsEnabled, Is.False);
        Assert.That(_haptics.interactable, Is.False);
    }

    [Test]
    public void BackDiscardsHapticsEdit()
    {
        Start(.6f, .8f);
        _haptics.isOn = false;
        _back.onClick.Invoke();
        Assert.That(_root.Completion.Result.HapticsEnabled, Is.Null);
    }

    [Test]
    public void LegacySaveLeavesHapticsUnchangedAndLegacyRequestDefaultsOn()
    {
        Assert.That(new SettingsRequest(.5f).HapticsEnabled, Is.True);
        Assert.That(SettingsResult.SaveRequested(.5f).HapticsEnabled, Is.Null);
    }

    private void Start(float music, float soundEffects)
    {
        var context = new SceneModuleContext(SettingsSceneId.Value, CancellationToken.None, new SilentLogger());
        _root.Initialize(context);
        _root.Initialize(context, new SettingsRequest(music, soundEffects));
        ((ISceneModule)_root).Start();
    }

    private static Button CreateButton(string name) =>
        new GameObject(name, typeof(Button)).GetComponent<Button>();

    private sealed class SilentLogger : ISceneModuleLogger
    {
        public void Info(SceneId sceneId, string message) { }
        public void Error(SceneId sceneId, string message, Exception exception) { }
    }
}
}
