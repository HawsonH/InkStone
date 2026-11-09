using System.Collections;
using System.Collections.Generic;
using System.Threading;
using InkStone.Global.Contracts.Localization;
using InkStone.Global.Contracts.Navigation;
using InkStone.SceneModules.Settings.Contracts;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace InkStone.SceneModules.Settings.PlayModeTests
{
public sealed class SettingsPhysicalInputTests : InputTestFixture
{
    private const string ScenePath = "Assets/SceneModules/Settings/Scenes/Settings.unity";

    [UnityTest]
    public IEnumerator SaveButton_ReceivesAnInputSystemMouseClick()
    {
        yield return LoadAndStart(new SettingsRequest(.6f, .8f, GameLanguage.ChineseSimplified));
        yield return FitPanelForBatchViewport();
        var root = Object.FindAnyObjectByType<SettingsSceneRoot>();
        var save = GameObject.Find("SaveButton").GetComponent<Button>();
        var mouse = InputSystem.AddDevice<Mouse>();

        yield return Click(mouse, save.GetComponent<RectTransform>());

        Assert.That(root.Completion.IsCompleted, Is.True);
        Assert.That(root.Completion.GetAwaiter().GetResult().Outcome, Is.EqualTo(SettingsOutcome.SaveRequested));
    }

    [UnityTest]
    public IEnumerator BackButton_ReceivesAnInputSystemMouseClick()
    {
        yield return LoadAndStart(new SettingsRequest(.6f, .8f, GameLanguage.ChineseSimplified));
        yield return FitPanelForBatchViewport();
        var root = Object.FindAnyObjectByType<SettingsSceneRoot>();
        var back = GameObject.Find("BackButton").GetComponent<Button>();
        var mouse = InputSystem.AddDevice<Mouse>();

        yield return Click(mouse, back.GetComponent<RectTransform>());

        Assert.That(root.Completion.IsCompleted, Is.True);
        Assert.That(root.Completion.GetAwaiter().GetResult().Outcome, Is.EqualTo(SettingsOutcome.Cancelled));
    }

    private IEnumerator LoadAndStart(SettingsRequest request)
    {
        Screen.SetResolution(1080, 1920, false);
        yield return SceneManager.LoadSceneAsync(ScenePath, LoadSceneMode.Single);
        // InputTestFixture resets Input System between tests; do not reuse the imported asset's runtime state.
        var input = Object.FindAnyObjectByType<InputSystemUIInputModule>();
        input.actionsAsset = Object.Instantiate(input.actionsAsset);
        var root = Object.FindAnyObjectByType<SettingsSceneRoot>();
        Assert.That(root, Is.Not.Null);
        var context = new SceneModuleContext(SettingsSceneId.Value, CancellationToken.None, new SilentLogger());
        root.Initialize(context);
        root.Initialize(context, request);
        ((ISceneModule)root).Start();
        yield return null;
    }

    private static IEnumerator FitPanelForBatchViewport()
    {
        GameObject.Find("SettingsPanel").GetComponent<RectTransform>().localScale = Vector3.one * .25f;
        Canvas.ForceUpdateCanvases();
        yield return null;
    }

    private IEnumerator Click(Mouse mouse, RectTransform target)
    {
        var position = RectTransformUtility.WorldToScreenPoint(null, target.position);
        AssertUiRaycastHits(target.gameObject, position);
        Set(mouse.position, position);
        var module = (InputSystemUIInputModule)EventSystem.current.currentInputModule;
        Assert.That(module.leftClick.action.enabled, Is.True);
        Assert.That(module.leftClick.action.controls, Does.Contain(mouse.leftButton));
        ProcessUiInput();
        yield return null;
        Press(mouse.leftButton);
        ProcessUiInput();
        yield return null;
        Release(mouse.leftButton);
        ProcessUiInput();
        yield return null;
    }

    private static void ProcessUiInput()
    {
        var eventSystem = EventSystem.current;
        Assert.That(eventSystem, Is.Not.Null);
        eventSystem.UpdateModules();
        eventSystem.currentInputModule.Process();
    }

    private static void AssertUiRaycastHits(GameObject expected, Vector2 position)
    {
        var raycaster = Object.FindAnyObjectByType<GraphicRaycaster>();
        Assert.That(raycaster, Is.Not.Null);
        var results = new List<RaycastResult>();
        raycaster.Raycast(new PointerEventData(EventSystem.current) { position = position }, results);
        var names = string.Join(", ", results.ConvertAll(result => result.gameObject.name));
        var rect = expected.GetComponent<RectTransform>();
        Assert.That(results.Exists(result => result.gameObject == expected), Is.True,
            $"screen={Screen.width}x{Screen.height}; point={position}; targetPosition={rect.position}; targetRect={rect.rect}; hits={names}");
        Assert.That(ExecuteEvents.GetEventHandler<IPointerClickHandler>(results[0].gameObject), Is.SameAs(expected),
            "The first raycast target must route to the requested button. Hits: " + names);
    }

    private sealed class SilentLogger : ISceneModuleLogger
    {
        public void Info(SceneId sceneId, string message) { }
        public void Error(SceneId sceneId, string message, System.Exception exception) { }
    }
}
}
