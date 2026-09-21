using System;
using System.Threading;
using InkStone.Global.Contracts.Navigation;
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
    private Button _save;
    private Button _back;
    private Button _help;
    private Button _about;
    private Button _exit;

    [SetUp]
    public void SetUp()
    {
        _owner = new GameObject("SettingsSceneRoot");
        _root = _owner.AddComponent<SettingsSceneRoot>();
        _music = new GameObject("MusicVolumeSlider", typeof(Slider)).GetComponent<Slider>();
        _soundEffects = new GameObject("SoundEffectsVolumeSlider", typeof(Slider)).GetComponent<Slider>();
        _musicValue = new GameObject("MusicVolumeValue", typeof(Text)).GetComponent<Text>();
        _soundEffectsValue = new GameObject("SoundEffectsVolumeValue", typeof(Text)).GetComponent<Text>();
        _save = CreateButton("SaveButton");
        _back = CreateButton("BackButton");
        _help = CreateButton("HelpButton");
        _about = CreateButton("AboutButton");
        _exit = CreateButton("ExitButton");
        var serialized = new UnityEditor.SerializedObject(_root);
        serialized.FindProperty("musicVolumeSlider").objectReferenceValue = _music;
        serialized.FindProperty("soundEffectsVolumeSlider").objectReferenceValue = _soundEffects;
        serialized.FindProperty("musicVolumeValueText").objectReferenceValue = _musicValue;
        serialized.FindProperty("soundEffectsVolumeValueText").objectReferenceValue = _soundEffectsValue;
        serialized.FindProperty("saveButton").objectReferenceValue = _save;
        serialized.FindProperty("backButton").objectReferenceValue = _back;
        serialized.FindProperty("helpButton").objectReferenceValue = _help;
        serialized.FindProperty("aboutButton").objectReferenceValue = _about;
        serialized.FindProperty("exitButton").objectReferenceValue = _exit;
        serialized.ApplyModifiedPropertiesWithoutUndo();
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

        var result = _root.Completion.GetAwaiter().GetResult();
        Assert.That(result.Outcome, Is.EqualTo(SettingsOutcome.SaveRequested));
        Assert.That(result.MusicVolume, Is.EqualTo(.345f));
        Assert.That(result.SoundEffectsVolume, Is.EqualTo(.675f));
        Assert.That(_music.interactable && _soundEffects.interactable && _save.interactable && _back.interactable, Is.False);
    }

    [Test]
    public void Back_ReturnsCancelledAndLeavesNoEditedValues()
    {
        Start(.6f, .8f);
        _music.value = .2f;
        _back.onClick.Invoke();

        var result = _root.Completion.GetAwaiter().GetResult();
        Assert.That(result.Outcome, Is.EqualTo(SettingsOutcome.Cancelled));
        Assert.That(result.MusicVolume, Is.Null);
        Assert.That(result.SoundEffectsVolume, Is.Null);
    }

    [Test]
    public void PlaceholderButtons_AreDisabled()
    {
        Start(.5f, .5f);
        Assert.That(_help.interactable && _about.interactable && _exit.interactable, Is.False);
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