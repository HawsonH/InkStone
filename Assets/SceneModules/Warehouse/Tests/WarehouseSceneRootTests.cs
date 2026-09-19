using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using InkStone.Global.Contracts.Navigation;
using InkStone.SceneModules.Contracts.Common;
using InkStone.SceneModules.Warehouse.Contracts;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace InkStone.SceneModules.Warehouse.Tests
{

public sealed class WarehouseSceneRootTests
{
    private GameObject? _rootObject;
    private WarehouseSceneRoot? _root;
    private RectTransform? _container;
    private Button? _returnButton;
    private Text? _emptyText;
    private Text? _feedbackText;

    [SetUp]
    public void SetUp()
    {
        _rootObject = new GameObject("WarehouseSceneRoot");
        _root = _rootObject.AddComponent<WarehouseSceneRoot>();
        _container = new GameObject("ItemsContainer", typeof(RectTransform)).GetComponent<RectTransform>();
        _container.SetParent(_rootObject.transform);
        var template = CreateRowTemplate();
        _emptyText = CreateText("EmptyText");
        _feedbackText = CreateText("FeedbackText");
        _returnButton = CreateButton("ReturnButton");

        var serializedRoot = new UnityEditor.SerializedObject(_root);
        serializedRoot.FindProperty("_itemsContainer").objectReferenceValue = _container;
        serializedRoot.FindProperty("_itemRowTemplate").objectReferenceValue = template;
        serializedRoot.FindProperty("_emptyText").objectReferenceValue = _emptyText;
        serializedRoot.FindProperty("_feedbackText").objectReferenceValue = _feedbackText;
        serializedRoot.FindProperty("_returnButton").objectReferenceValue = _returnButton;
        serializedRoot.ApplyModifiedPropertiesWithoutUndo();
    }

    [TearDown]
    public void TearDown()
    {
        if (_rootObject != null)
        {
            UnityEngine.Object.DestroyImmediate(_rootObject);
        }
    }

    [Test]
    public void Start_DynamicallyRendersRequestItemsAndOnlyFinishedItemScore()
    {
        StartModule(CreateThreeItems("test"));
        var rows = ActiveRows();

        Assert.That(rows, Has.Length.EqualTo(3));
        AssertRow(rows[0], "测试原石", WarehouseItemKind.Stone, null);
        AssertRow(rows[1], "测试半成品", WarehouseItemKind.InProgressInkstone, null);
        AssertRow(rows[2], "测试成品", WarehouseItemKind.FinishedInkstone, 321);
        Assert.That(_emptyText!.gameObject.activeSelf, Is.False);
    }

    [TestCase(0, WarehouseItemKind.Stone)]
    [TestCase(1, WarehouseItemKind.InProgressInkstone)]
    [TestCase(2, WarehouseItemKind.FinishedInkstone)]
    public void Select_CompletesWithSelectedItemAndDisablesAllActions(int index, WarehouseItemKind expectedKind)
    {
        var items = CreateThreeItems("select");
        StartModule(items);
        var rows = ActiveRows();

        rows[index].SelectButton.onClick.Invoke();
        _returnButton!.onClick.Invoke();
        var result = _root!.Completion.GetAwaiter().GetResult();

        Assert.That(result.Outcome, Is.EqualTo(WarehouseOutcome.ItemSelected));
        Assert.That(result.ItemId, Is.EqualTo(items[index].ItemId));
        Assert.That(result.Kind, Is.EqualTo(expectedKind));
        Assert.That(rows.All(row => !row.SelectButton.interactable), Is.True);
        Assert.That(_returnButton.interactable, Is.False);
        Assert.That(_feedbackText!.text, Is.EqualTo($"Selected: {items[index].DisplayName}"));
    }

    [Test]
    public void Return_CompletesCancelledAndDisablesAllActions()
    {
        StartModule(CreateThreeItems("cancel"));
        _returnButton!.onClick.Invoke();
        var result = _root!.Completion.GetAwaiter().GetResult();

        Assert.That(result.Outcome, Is.EqualTo(WarehouseOutcome.Cancelled));
        Assert.That(result.ItemId, Is.Null);
        Assert.That(result.Kind, Is.Null);
        Assert.That(ActiveRows().All(row => !row.SelectButton.interactable), Is.True);
        Assert.That(_returnButton.interactable, Is.False);
        Assert.That(_feedbackText!.text, Is.EqualTo("Warehouse selection cancelled."));
    }

    [Test]
    public void EmptyRequest_ShowsMessageAndCanReturnCancelled()
    {
        StartModule(Array.Empty<WarehouseItemSnapshot>());

        Assert.That(ActiveRows(), Is.Empty);
        Assert.That(_emptyText!.gameObject.activeSelf, Is.True);
        Assert.That(_emptyText.text, Is.EqualTo("Warehouse is empty."));
        Assert.That(_returnButton!.interactable, Is.True);
        _returnButton.onClick.Invoke();
        Assert.That(_root!.Completion.GetAwaiter().GetResult().Outcome, Is.EqualTo(WarehouseOutcome.Cancelled));
    }

    [Test]
    public void Dispose_RemovesListenersAndIsIdempotent()
    {
        StartModule(CreateThreeItems("dispose"));
        var firstSelect = ActiveRows()[0].SelectButton;

        _root!.Dispose();
        _root.Dispose();
        firstSelect.onClick.Invoke();
        _returnButton!.onClick.Invoke();

        Assert.That(_root.Completion.IsCompleted, Is.False);
    }

    private void StartModule(IReadOnlyList<WarehouseItemSnapshot> items)
    {
        var context = new SceneModuleContext(WarehouseSceneId.Value, CancellationToken.None, new SilentLogger());
        _root!.Initialize(context);
        _root.Initialize(context, new WarehouseRequest(items));
        ((ISceneModule)_root).Start();
    }

    private WarehouseItemRowView[] ActiveRows() => _container!.GetComponentsInChildren<WarehouseItemRowView>(false);

    private WarehouseItemRowView CreateRowTemplate()
    {
        var rowObject = new GameObject("ItemRowTemplate", typeof(RectTransform), typeof(WarehouseItemRowView));
        rowObject.transform.SetParent(_container);
        var row = rowObject.GetComponent<WarehouseItemRowView>();
        var serializedRow = new UnityEditor.SerializedObject(row);
        serializedRow.FindProperty("_nameText").objectReferenceValue = CreateText("ItemNameText", rowObject.transform);
        serializedRow.FindProperty("_stateText").objectReferenceValue = CreateText("ItemStateText", rowObject.transform);
        serializedRow.FindProperty("_scoreText").objectReferenceValue = CreateText("ItemScoreText", rowObject.transform);
        serializedRow.FindProperty("_selectButton").objectReferenceValue = CreateButton("SelectButton", rowObject.transform);
        serializedRow.ApplyModifiedPropertiesWithoutUndo();
        rowObject.SetActive(false);
        return row;
    }

    private Text CreateText(string name, Transform? parent = null)
    {
        var gameObject = new GameObject(name, typeof(RectTransform), typeof(Text));
        gameObject.transform.SetParent(parent ?? _rootObject!.transform);
        return gameObject.GetComponent<Text>();
    }

    private Button CreateButton(string name, Transform? parent = null)
    {
        var gameObject = new GameObject(name, typeof(RectTransform), typeof(Button));
        gameObject.transform.SetParent(parent ?? _rootObject!.transform);
        return gameObject.GetComponent<Button>();
    }

    private static IReadOnlyList<WarehouseItemSnapshot> CreateThreeItems(string prefix) => new[]
    {
        new WarehouseItemSnapshot(prefix + "-raw", "测试原石", WarehouseItemKind.Stone, null, null),
        new WarehouseItemSnapshot(prefix + "-work", "测试半成品", WarehouseItemKind.InProgressInkstone, ProductionStep.Carving, null),
        new WarehouseItemSnapshot(prefix + "-done", "测试成品", WarehouseItemKind.FinishedInkstone, null, 321)
    };

    private static void AssertRow(WarehouseItemRowView row, string name, WarehouseItemKind kind, int? score)
    {
        var texts = row.GetComponentsInChildren<Text>(true);
        Assert.That(texts.Single(text => text.gameObject.name == "ItemNameText").text, Is.EqualTo(name));
        Assert.That(texts.Single(text => text.gameObject.name == "ItemStateText").text,
            Does.StartWith($"State: {kind}"));
        var scoreText = texts.Single(text => text.gameObject.name == "ItemScoreText");
        Assert.That(scoreText.gameObject.activeSelf, Is.EqualTo(score.HasValue));
        Assert.That(scoreText.text, Is.EqualTo(score.HasValue ? $"Score: {score.Value}" : string.Empty));
    }

    private sealed class SilentLogger : ISceneModuleLogger
    {
        public void Info(SceneId sceneId, string message) { }
        public void Error(SceneId sceneId, string message, Exception exception) { }
    }
}
}