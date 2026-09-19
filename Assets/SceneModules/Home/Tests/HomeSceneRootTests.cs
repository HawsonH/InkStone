using System;
using System.Threading;
using InkStone.Global.Contracts.Navigation;
using InkStone.SceneModules.Home.Contracts;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace InkStone.SceneModules.Home.Tests
{

public sealed class HomeSceneRootTests
{
    private GameObject _owner = null!;
    private HomeSceneRoot _root = null!;
    private Text _title = null!;
    private Text _subtitle = null!;
    private Text _instructions = null!;
    private Text _feedback = null!;
    private Button _enterMap = null!;
    private Button _openWarehouse = null!;
    private Button _exitGame = null!;

    [SetUp]
    public void SetUp()
    {
        _owner = new GameObject("HomeSceneRoot");
        _root = _owner.AddComponent<HomeSceneRoot>();
        _title = CreateText("TitleText");
        _subtitle = CreateText("SubtitleText");
        _instructions = CreateText("InstructionsText");
        _feedback = CreateText("FeedbackText");
        _enterMap = CreateButton("EnterMapButton");
        _openWarehouse = CreateButton("OpenWarehouseButton");
        _exitGame = CreateButton("ExitGameButton");

        var serialized = new SerializedObject(_root);
        serialized.FindProperty("_titleText").objectReferenceValue = _title;
        serialized.FindProperty("_subtitleText").objectReferenceValue = _subtitle;
        serialized.FindProperty("_instructionsText").objectReferenceValue = _instructions;
        serialized.FindProperty("_feedbackText").objectReferenceValue = _feedback;
        serialized.FindProperty("_enterMapButton").objectReferenceValue = _enterMap;
        serialized.FindProperty("_openWarehouseButton").objectReferenceValue = _openWarehouse;
        serialized.FindProperty("_exitGameButton").objectReferenceValue = _exitGame;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    [TearDown]
    public void TearDown()
    {
        UnityEngine.Object.DestroyImmediate(_owner);
    }

    [Test]
    public void Start_DisplaysCallerRequestInsteadOfDemoConstants()
    {
        StartModule(new HomeRequest("Caller Title", "Caller Subtitle"));

        Assert.That(_title.text, Is.EqualTo("Caller Title"));
        Assert.That(_subtitle.text, Is.EqualTo("Caller Subtitle"));
        Assert.That(_instructions.text, Is.EqualTo("Choose what you want to do next."));
        Assert.That(_title.text, Is.Not.EqualTo("InkStone"));
        Assert.That(_subtitle.text, Is.Not.EqualTo("从一块原石开始，完成属于你的端砚。"));
    }

    [TestCase("EnterMapButton", HomeAction.OpenMap, "Selected action: Open Map.")]
    [TestCase("OpenWarehouseButton", HomeAction.OpenWarehouse, "Selected action: Open Warehouse.")]
    [TestCase("ExitGameButton", HomeAction.QuitRequested, "Selected action: Quit Requested.")]
    public void ActionButton_ReturnsExpectedResultAndDisablesEveryButton(
        string buttonName,
        HomeAction expectedAction,
        string expectedFeedback)
    {
        StartModule(new HomeRequest("Title", "Subtitle"));

        Button(buttonName).onClick.Invoke();
        var result = _root.Completion.GetAwaiter().GetResult();

        Assert.That(result.Action, Is.EqualTo(expectedAction));
        Assert.That(_feedback.text, Is.EqualTo(expectedFeedback));
        AssertAllButtonsDisabled();
    }

    [Test]
    public void RepeatedClicks_DoNotReplaceTheFirstResultOrFeedback()
    {
        StartModule(new HomeRequest("Title", "Subtitle"));

        _enterMap.onClick.Invoke();
        _openWarehouse.onClick.Invoke();
        _exitGame.onClick.Invoke();

        Assert.That(_root.Completion.Result.Action, Is.EqualTo(HomeAction.OpenMap));
        Assert.That(_feedback.text, Is.EqualTo("Selected action: Open Map."));
        AssertAllButtonsDisabled();
    }

    [Test]
    public void Dispose_RemovesEveryListenerAndIsIdempotent()
    {
        using var cancellation = new CancellationTokenSource();
        StartModule(new HomeRequest("Title", "Subtitle"), cancellation.Token);

        Assert.DoesNotThrow(() =>
        {
            _root.Dispose();
            _root.Dispose();
            cancellation.Cancel();
        });
        _enterMap.onClick.Invoke();
        _openWarehouse.onClick.Invoke();
        _exitGame.onClick.Invoke();

        Assert.That(_root.Completion.IsCompleted, Is.False);
    }

    private void StartModule(HomeRequest request, CancellationToken cancellationToken = default)
    {
        var context = new SceneModuleContext(HomeSceneId.Value, cancellationToken, new SilentLogger());
        _root.Initialize(context);
        _root.Initialize(context, request);
        ((ISceneModule)_root).Start();
    }

    private Text CreateText(string name)
    {
        var owner = new GameObject(name, typeof(RectTransform), typeof(Text));
        owner.transform.SetParent(_owner.transform);
        return owner.GetComponent<Text>();
    }

    private Button CreateButton(string name)
    {
        var owner = new GameObject(name, typeof(RectTransform), typeof(Button));
        owner.transform.SetParent(_owner.transform);
        return owner.GetComponent<Button>();
    }

    private Button Button(string name) => name switch
    {
        "EnterMapButton" => _enterMap,
        "OpenWarehouseButton" => _openWarehouse,
        "ExitGameButton" => _exitGame,
        _ => throw new ArgumentOutOfRangeException(nameof(name), name, null)
    };

    private void AssertAllButtonsDisabled()
    {
        Assert.That(_enterMap.interactable, Is.False);
        Assert.That(_openWarehouse.interactable, Is.False);
        Assert.That(_exitGame.interactable, Is.False);
    }

    private sealed class SilentLogger : ISceneModuleLogger
    {
        public void Info(SceneId sceneId, string message) { }
        public void Error(SceneId sceneId, string message, Exception exception) { }
    }
}
}