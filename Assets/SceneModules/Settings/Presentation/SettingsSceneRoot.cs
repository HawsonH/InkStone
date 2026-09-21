using System;
using System.Threading;
using System.Threading.Tasks;
using InkStone.Global.Contracts.Navigation;
using InkStone.SceneModules.Settings.Contracts;
using UnityEngine;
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
    [SerializeField] private Button saveButton;
    [SerializeField] private Button backButton;
    [SerializeField] private Button helpButton;
    [SerializeField] private Button aboutButton;
    [SerializeField] private Button exitButton;

    private readonly TaskCompletionSource<SettingsResult> _completion = new();
    private bool _initialized;
    private bool _started;
    private bool _completed;
    private bool _disposed;

    public SceneId Id => SettingsSceneId.Value;
    public Task<SettingsResult> Completion => _completion.Task;

    public void Initialize(SceneModuleContext context)
    {
        if (context == null) throw new ArgumentNullException(nameof(context));
        context.CancellationToken.Register(() => _completion.TrySetCanceled(context.CancellationToken));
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
        _initialized = true;
    }

    public void Start()
    {
        if (_started) return;
if (!_initialized) throw new InvalidOperationException("SettingsSceneRoot requires a request before Start.");

        _started = true;
        musicVolumeSlider.onValueChanged.AddListener(RefreshMusicVolumeText);
        soundEffectsVolumeSlider.onValueChanged.AddListener(RefreshSoundEffectsVolumeText);
        saveButton.onClick.AddListener(Save);
        backButton.onClick.AddListener(Cancel);
        helpButton.interactable = false;
        aboutButton.interactable = false;
        exitButton.interactable = false;
    }

    private void Update()
    {
        if (!_completed && Input.GetKeyDown(KeyCode.Escape))
        {
            Cancel();
        }
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        musicVolumeSlider.onValueChanged.RemoveListener(RefreshMusicVolumeText);
        soundEffectsVolumeSlider.onValueChanged.RemoveListener(RefreshSoundEffectsVolumeText);
        saveButton.onClick.RemoveListener(Save);
        backButton.onClick.RemoveListener(Cancel);
    }

    private void OnDestroy() => Dispose();

    private void RefreshMusicVolumeText(float value) =>
        musicVolumeValueText.text = $"{Mathf.RoundToInt(Mathf.Clamp01(value) * 100f)}%";

    private void RefreshSoundEffectsVolumeText(float value) =>
        soundEffectsVolumeValueText.text = $"{Mathf.RoundToInt(Mathf.Clamp01(value) * 100f)}%";

    private void Save() =>
        Complete(SettingsResult.SaveRequested(musicVolumeSlider.value, soundEffectsVolumeSlider.value));

    private void Cancel() => Complete(SettingsResult.Cancelled());

    private void Complete(SettingsResult result)
    {
        if (_completed) return;
        _completed = true;
        musicVolumeSlider.interactable = false;
        soundEffectsVolumeSlider.interactable = false;
        saveButton.interactable = false;
        backButton.interactable = false;
        _completion.TrySetResult(result);
    }
}
}