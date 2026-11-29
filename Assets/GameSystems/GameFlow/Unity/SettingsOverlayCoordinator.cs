using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using InkStone.GameSystems.GameFlow.Application;
using InkStone.Global.Contracts.Navigation;
using InkStone.SceneModules.Settings.Contracts;
using InkStone.Shared;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace InkStone.GameSystems.GameFlow.Unity
{
public sealed class SettingsOverlayCoordinator : MonoBehaviour
{
    private const string SettingsSceneName = "Settings";
    private readonly List<SettingsOverlayButton> _launchers = new();
    private ISceneOverlayNavigator _navigator;
    private IGameSettingsService _settings;
    private bool _initialized;
    private bool _opening;

    public void Initialize(ISceneOverlayNavigator navigator, IGameSettingsService settings)
    {
        if (_initialized) return;
        _navigator = navigator ?? throw new ArgumentNullException(nameof(navigator));
        _settings = settings ?? throw new ArgumentNullException(nameof(settings));
        _initialized = true;
        SceneManager.sceneLoaded += OnSceneLoaded;

        for (var index = 0; index < SceneManager.sceneCount; index++)
        {
            BindScene(SceneManager.GetSceneAt(index));
        }
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode) => BindScene(scene);

    private void BindScene(Scene scene)
    {
        if (!scene.IsValid() || scene.name == SettingsSceneName || scene.name == "Bootstrap") return;

        var existing = FindNamedButton(scene, "SettingsButton") ?? FindNamedButton(scene, "SettingsOverlayButton");
        if (existing != null)
        {
            BindLauncher(existing.gameObject);
            return;
        }

        BindLauncher(CreateSceneEntry(scene));
    }

    private void BindLauncher(GameObject owner)
    {
        var launcher = owner.GetComponent<SettingsOverlayButton>() ?? owner.AddComponent<SettingsOverlayButton>();
        launcher.Initialize(OpenAsync);
        if (!_launchers.Contains(launcher)) _launchers.Add(launcher);
    }

    private static Button FindNamedButton(Scene scene, string name)
    {
        foreach (var root in scene.GetRootGameObjects())
        {
            foreach (var button in root.GetComponentsInChildren<Button>(true))
            {
                if (button.name == name) return button;
            }
        }

        return null;
    }

    private static GameObject CreateSceneEntry(Scene scene)
    {
        var canvasOwner = new GameObject("SettingsOverlayEntryCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        SceneManager.MoveGameObjectToScene(canvasOwner, scene);
        var canvas = canvasOwner.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.overrideSorting = true;
        canvas.sortingOrder = 100;
        var scaler = canvasOwner.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080f, 1920f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        scaler.matchWidthOrHeight = .5f;

        var safeArea = new GameObject("SafeArea", typeof(RectTransform), typeof(InkStone.Shared.SafeAreaRect));
        safeArea.transform.SetParent(canvasOwner.transform, false);
        var safeAreaRect = safeArea.GetComponent<RectTransform>();
        safeAreaRect.anchorMin = Vector2.zero;
        safeAreaRect.anchorMax = Vector2.one;
        safeAreaRect.offsetMin = Vector2.zero;
        safeAreaRect.offsetMax = Vector2.zero;

        var prefab = Resources.Load<GameObject>("SettingsOverlayButton");
        var owner = prefab == null
            ? CreateFallbackEntry()
            : Instantiate(prefab, safeArea.transform);
        owner.name = "SettingsButton";
        owner.transform.SetParent(safeArea.transform, false);
        if (prefab == null)
        {
            var rect = owner.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.one;
            rect.anchorMax = Vector2.one;
            rect.pivot = Vector2.one;
            rect.anchoredPosition = new Vector2(-48f, -48f);
            rect.sizeDelta = new Vector2(192f, 192f);
        }
        return owner;
    }

    private static GameObject CreateFallbackEntry()
    {
        var owner = new GameObject("SettingsButton", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        var image = owner.GetComponent<Image>();
        image.sprite = Resources.Load<Sprite>("Settings/icon_settings_gear");
        image.color = Color.white;
        var button = owner.GetComponent<Button>();
        button.targetGraphic = image;
        return owner;
    }
    private async Task OpenAsync()
    {
        if (!_initialized || _opening) return;
        _opening = true;
        var previousTimeScale = Time.timeScale;
        var previousSelection = EventSystem.current == null ? null : EventSystem.current.currentSelectedGameObject;
        var eventSystems = CaptureEventSystems();
        DisableLaunchers();
        DisableEventSystems(eventSystems);
        Time.timeScale = 0f;
        var feedback = GetComponent<InkStone.Feedback.GameFeedbackController>();
        feedback?.SetOverlayOpen(true);

        try
        {
            var result = await _navigator.NavigateOverlayAsync<SettingsRequest, SettingsResult>(
                SettingsSceneId.Value,
                new SettingsRequest(_settings.MusicVolume, _settings.SoundEffectsVolume, _settings.Language, _settings.HapticsEnabled),
                CancellationToken.None);
            if (result.Outcome == SettingsOutcome.SaveRequested &&
                result.MusicVolume.HasValue &&
                result.SoundEffectsVolume.HasValue &&
                result.Language.HasValue)
            {
                _settings.Save(
                    result.MusicVolume.Value,
                    result.SoundEffectsVolume.Value,
                    result.Language.Value,
                    result.HapticsEnabled ?? _settings.HapticsEnabled);
                feedback?.ApplySettings(_settings.MusicVolume, _settings.SoundEffectsVolume, _settings.HapticsEnabled);
                LocalizationService.SetLanguage(result.Language.Value);
            }
        }
        catch (Exception exception)
        {
            Debug.LogException(exception, this);
        }
        finally
        {
            Time.timeScale = previousTimeScale;
            feedback?.SetOverlayOpen(false);
            RestoreEventSystems(eventSystems);
            RestoreSelection(previousSelection);
            EnableLaunchers();
            _opening = false;
        }
    }

    private void DisableLaunchers()
    {
        PruneLaunchers();
        foreach (var launcher in _launchers) launcher.Button.interactable = false;
    }

    private void EnableLaunchers()
    {
        PruneLaunchers();
        foreach (var launcher in _launchers) launcher.Button.interactable = true;
    }

    private void PruneLaunchers() => _launchers.RemoveAll(launcher => launcher == null || launcher.Button == null);

    private static List<EventSystemState> CaptureEventSystems()
    {
        var eventSystems = FindObjectsByType<EventSystem>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        var states = new List<EventSystemState>(eventSystems.Length);
        foreach (var eventSystem in eventSystems)
        {
            states.Add(new EventSystemState(eventSystem, eventSystem.enabled));
        }

        return states;
    }

    private static void DisableEventSystems(IReadOnlyList<EventSystemState> eventSystems)
    {
        foreach (var state in eventSystems)
        {
            if (state.EventSystem != null) state.EventSystem.enabled = false;
        }
    }

    private static void RestoreEventSystems(IReadOnlyList<EventSystemState> eventSystems)
    {
        foreach (var state in eventSystems)
        {
            if (state.EventSystem != null) state.EventSystem.enabled = state.Enabled;
        }
    }

    private readonly struct EventSystemState
    {
        public EventSystemState(EventSystem eventSystem, bool enabled)
        {
            EventSystem = eventSystem;
            Enabled = enabled;
        }

        public EventSystem EventSystem { get; }
        public bool Enabled { get; }
    }
    private static void RestoreSelection(GameObject selection)
    {
        if (selection == null || EventSystem.current == null) return;
        EventSystem.current.SetSelectedGameObject(selection);
    }

    private void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }
}
}
