using System;
using System.Threading;
using System.Threading.Tasks;
using InkStone.Global.Contracts.Navigation;
using InkStone.Global.Contracts.Localization;
using InkStone.SceneModules.Settings.Contracts;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace InkStone.SceneModules.Settings
{
/// <summary>Edits a temporary audio-settings copy; persistence is owned by the overlay coordinator.</summary>
public sealed class SettingsSceneRoot : MonoBehaviour, ISceneModule<SettingsRequest, SettingsResult>
{
    [SerializeField] private Slider musicVolumeSlider;
    [SerializeField] private Slider soundEffectsVolumeSlider;
    [SerializeField] private Text musicVolumeValueText;
    [SerializeField] private Text soundEffectsVolumeValueText;
    [SerializeField] private Toggle chineseLanguageToggle;
    [SerializeField] private Toggle englishLanguageToggle;
    [SerializeField] private Toggle hapticsToggle;
    [SerializeField] private Button saveButton;
    [SerializeField] private Button backButton;

    private readonly TaskCompletionSource<SettingsResult> _completion =
        new(TaskCreationOptions.RunContinuationsAsynchronously);
    private CancellationTokenRegistration _cancellationRegistration;
    private bool _initialized;
    private bool _started;
    private bool _controlsBound;
    private bool _completed;
    private bool _disposed;
    private bool _initialHapticsEnabled = true;

    public SceneId Id => SettingsSceneId.Value;
    public Task<SettingsResult> Completion => _completion.Task;

    public void Initialize(SceneModuleContext context)
    {
        if (context == null) throw new ArgumentNullException(nameof(context));
        _cancellationRegistration = context.CancellationToken.Register(
            () => _completion.TrySetCanceled(context.CancellationToken));
    }

    public void Initialize(SceneModuleContext context, SettingsRequest request)
    {
        if (context == null) throw new ArgumentNullException(nameof(context));
        if (request == null) throw new ArgumentNullException(nameof(request));
        if (_initialized) throw new InvalidOperationException("SettingsSceneRoot has already been initialized.");

        musicVolumeSlider.SetValueWithoutNotify(request.MusicVolume);
        soundEffectsVolumeSlider.SetValueWithoutNotify(request.SoundEffectsVolume);
        RefreshMusicVolumeText(request.MusicVolume);
        RefreshSoundEffectsVolumeText(request.SoundEffectsVolume);
        chineseLanguageToggle.SetIsOnWithoutNotify(request.Language == GameLanguage.ChineseSimplified);
        englishLanguageToggle.SetIsOnWithoutNotify(request.Language == GameLanguage.English);
        _initialHapticsEnabled = request.HapticsEnabled;
        if (hapticsToggle != null) hapticsToggle.SetIsOnWithoutNotify(request.HapticsEnabled);
        _initialized = true;
    }

    private void Awake() => AutoBind();

    private void OnEnable()
    {
        AutoBind();
        BindControls();
    }

    // Supports authored scene previews as well as navigator-owned module startup.
    private void Start() => BindControls();

    void ISceneModule.Start()
    {
        if (_started) return;
        if (!_initialized) throw new InvalidOperationException("SettingsSceneRoot requires a request before Start.");

        _started = true;
        BindControls();
    }

    private void Update()
    {
        if (!_completed && Keyboard.current?.escapeKey.wasPressedThisFrame == true)
        {
            Cancel();
        }
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        _cancellationRegistration.Dispose();
        UnbindControls();
    }

    private void OnDestroy() => Dispose();

    private void RefreshMusicVolumeText(float value) =>
        InkStone.Shared.LocalizedText.Set(musicVolumeValueText, FormatVolumePercent(value));

    private void RefreshSoundEffectsVolumeText(float value) =>
        InkStone.Shared.LocalizedText.Set(soundEffectsVolumeValueText, FormatVolumePercent(value));

    private static string FormatVolumePercent(float value)
    {
        var percentage = Mathf.FloorToInt(Mathf.Clamp01(value) * 100f + .5001f);
        return $"{percentage}%";
    }

    private void Save()
    {
        if (!_initialized || _completed) return;
        Complete(SettingsResult.SaveRequested(
            musicVolumeSlider.value,
            soundEffectsVolumeSlider.value,
            englishLanguageToggle.isOn ? GameLanguage.English : GameLanguage.ChineseSimplified,
            hapticsToggle != null ? hapticsToggle.isOn : _initialHapticsEnabled));
    }

    private void Cancel()
    {
        if (!_initialized || _completed) return;
        Complete(SettingsResult.Cancelled());
    }

    private void BindControls()
    {
        if (_controlsBound || musicVolumeSlider == null || soundEffectsVolumeSlider == null ||
            saveButton == null || backButton == null) return;
        musicVolumeSlider.onValueChanged.AddListener(RefreshMusicVolumeText);
        soundEffectsVolumeSlider.onValueChanged.AddListener(RefreshSoundEffectsVolumeText);
        saveButton.onClick.AddListener(Save);
        backButton.onClick.AddListener(Cancel);
        _controlsBound = true;
    }

    private void UnbindControls()
    {
        if (!_controlsBound) return;
        if (musicVolumeSlider != null) musicVolumeSlider.onValueChanged.RemoveListener(RefreshMusicVolumeText);
        if (soundEffectsVolumeSlider != null) soundEffectsVolumeSlider.onValueChanged.RemoveListener(RefreshSoundEffectsVolumeText);
        if (saveButton != null) saveButton.onClick.RemoveListener(Save);
        if (backButton != null) backButton.onClick.RemoveListener(Cancel);
        _controlsBound = false;
    }

    private void AutoBind()
    {
        if (musicVolumeSlider == null) musicVolumeSlider = FindNamed<Slider>("MusicVolumeSlider");
        if (soundEffectsVolumeSlider == null) soundEffectsVolumeSlider = FindNamed<Slider>("SoundEffectsVolumeSlider");
        if (musicVolumeValueText == null) musicVolumeValueText = FindNamed<Text>("MusicVolumeValue");
        if (soundEffectsVolumeValueText == null) soundEffectsVolumeValueText = FindNamed<Text>("SoundEffectsVolumeValue");
        if (chineseLanguageToggle == null) chineseLanguageToggle = FindNamed<Toggle>("ChineseLanguageToggle");
        if (englishLanguageToggle == null) englishLanguageToggle = FindNamed<Toggle>("EnglishLanguageToggle");
        if (hapticsToggle == null) hapticsToggle = FindNamed<Toggle>("HapticsToggle");
        if (saveButton == null) saveButton = FindNamed<Button>("SaveButton");
        if (backButton == null) backButton = FindNamed<Button>("BackButton");
    }

    private static T FindNamed<T>(string objectName) where T : Component
    {
        foreach (var component in FindObjectsByType<T>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (component.name == objectName) return component;
        return null;
    }

    private void Complete(SettingsResult result)
    {
        if (_completed) return;
        _completed = true;
        musicVolumeSlider.interactable = false;
        soundEffectsVolumeSlider.interactable = false;
        chineseLanguageToggle.interactable = false;
        englishLanguageToggle.interactable = false;
        if (hapticsToggle != null) hapticsToggle.interactable = false;
        saveButton.interactable = false;
        backButton.interactable = false;
        _completion.TrySetResult(result);
    }
}
}
