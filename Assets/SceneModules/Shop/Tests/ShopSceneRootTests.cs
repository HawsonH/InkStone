using System;
using System.Linq;
using System.Threading;
using InkStone.Global.Contracts.Navigation;
using InkStone.SceneModules.Contracts.Common;
using InkStone.SceneModules.Shop.Contracts;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace InkStone.SceneModules.Shop.Tests
{

public sealed class ShopSceneRootTests
{
    private GameObject? _rootObject;
    private ShopSceneRoot? _root;
    private RectTransform? _container;
    private Text? _selectedText;
    private Text? _feedbackText;
    private Text? _emptyText;
    private Button? _confirmButton;
    private Button? _returnButton;

    [SetUp]
    public void SetUp()
    {
        _rootObject = new GameObject("ShopSceneRoot");
        _root = _rootObject.AddComponent<ShopSceneRoot>();
        _container = new GameObject("FinishedInkstonesContainer", typeof(RectTransform)).GetComponent<RectTransform>();
        _container.SetParent(_rootObject.transform);
        var template = CreateRowTemplate();
        _selectedText = CreateText("SelectedInkstoneText");
        _feedbackText = CreateText("FeedbackText");
        _emptyText = CreateText("EmptyInkstonesText");
        _confirmButton = CreateButton("ConfirmButton");
        _returnButton = CreateButton("ReturnButton");

        var serialized = new UnityEditor.SerializedObject(_root);
        serialized.FindProperty("_inkstonesContainer").objectReferenceValue = _container;
        serialized.FindProperty("_inkstoneRowTemplate").objectReferenceValue = template;
        serialized.FindProperty("_selectedInkstoneText").objectReferenceValue = _selectedText;
        serialized.FindProperty("_feedbackText").objectReferenceValue = _feedbackText;
        serialized.FindProperty("_emptyInkstonesText").objectReferenceValue = _emptyText;
        serialized.FindProperty("_confirmButton").objectReferenceValue = _confirmButton;
        serialized.FindProperty("_returnButton").objectReferenceValue = _returnButton;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    [TearDown]
    public void TearDown()
    {
        if (_rootObject != null) UnityEngine.Object.DestroyImmediate(_rootObject);
    }

    [Test]
    public void Start_RendersCallerInkstoneAndEmptyListCorrectly()
    {
        StartModule(Request(Inkstone("caller", "Caller Inkstone", "Fine Design", 88)));
        var row = ActiveRows().Single();
        Assert.That(row.name, Is.EqualTo("FinishedInkstoneRow-caller"));
        var texts = row.GetComponentsInChildren<Text>(true);
        Assert.That(texts.Single(x => x.name == "InkstoneNameText").text, Is.EqualTo("Caller Inkstone"));
        Assert.That(texts.Single(x => x.name == "InkstoneRouteText").text, Is.EqualTo("Design: Fine Design"));
        Assert.That(texts.Single(x => x.name == "InkstoneTotalScoreText").text, Is.EqualTo("Total Score: 88"));
        Assert.That(texts.Single(x => x.name == "InkstoneSalePriceText").text, Is.EqualTo("Sale Price: 88 coins"));
        Assert.That(_emptyText!.gameObject.activeSelf, Is.False);

        TearDown();
        SetUp();
        StartModule(new ShopRequest(Array.Empty<ShopItemSnapshot>(), 0));
        Assert.That(ActiveRows(), Is.Empty);
        Assert.That(_emptyText!.gameObject.activeSelf, Is.True);
        Assert.That(_emptyText.text, Is.EqualTo("No finished inkstones available for sale."));
    }

    [Test]
    public void ConfirmWithoutSelection_DoesNotComplete()
    {
        StartModule(Request(Inkstone("one", "One", "Design", 10)));
        _confirmButton!.onClick.Invoke();
        Assert.That(_root!.Completion.IsCompleted, Is.False);
        Assert.That(_feedbackText!.text, Is.EqualTo("Select a finished inkstone first."));
    }

    [Test]
    public void SelectAndConfirm_ReturnsSaleIntentAndDisablesInteraction()
    {
        var item = Inkstone("one", "One", "Design", 75);
        StartModule(Request(item));
        ActiveRows().Single().SelectButton.onClick.Invoke();
        Assert.That(_selectedText!.text, Does.Contain("One").And.Contain("Design").And.Contain("75").And.Contain("75 coins"));
        _confirmButton!.onClick.Invoke();
        var result = _root!.Completion.GetAwaiter().GetResult();
        Assert.That(result.Outcome, Is.EqualTo(ShopOutcome.SaleRequested));
        Assert.That(result.InkstoneId, Is.EqualTo(item.Inkstone.InkstoneId));
        Assert.That(ActiveRows().All(row => !row.SelectButton.interactable), Is.True);
        Assert.That(_confirmButton.interactable, Is.False);
        Assert.That(_returnButton!.interactable, Is.False);
    }

    [Test]
    public void Return_ReturnsCancelledAndDisablesInteraction()
    {
        StartModule(Request(Inkstone("one", "One", "Design", 10)));
        _returnButton!.onClick.Invoke();
        Assert.That(_root!.Completion.GetAwaiter().GetResult().Outcome, Is.EqualTo(ShopOutcome.Cancelled));
        Assert.That(ActiveRows().All(row => !row.SelectButton.interactable), Is.True);
        Assert.That(_confirmButton!.interactable, Is.False);
        Assert.That(_returnButton.interactable, Is.False);
    }

    [Test]
    public void Dispose_IsIdempotentRemovesListenersAndDoesNotComplete()
    {
        StartModule(Request(Inkstone("one", "One", "Design", 10)));
        var select = ActiveRows().Single().SelectButton;
        _root!.Dispose();
        _root.Dispose();
        select.onClick.Invoke();
        _confirmButton!.onClick.Invoke();
        _returnButton!.onClick.Invoke();
        Assert.That(_root.Completion.IsCompleted, Is.False);
        Assert.That(_selectedText!.text, Is.EqualTo("Selected Inkstone: None"));
    }

    private void StartModule(ShopRequest request)
    {
        var context = new SceneModuleContext(ShopSceneId.Value, CancellationToken.None, new SilentLogger());
        _root!.Initialize(context);
        _root.Initialize(context, request);
        ((ISceneModule)_root).Start();
    }

    private ShopFinishedInkstoneRowView[] ActiveRows() =>
        _container!.GetComponentsInChildren<ShopFinishedInkstoneRowView>(false);

    private ShopFinishedInkstoneRowView CreateRowTemplate()
    {
        var rowObject = new GameObject("FinishedInkstoneRowTemplate", typeof(RectTransform), typeof(ShopFinishedInkstoneRowView));
        rowObject.transform.SetParent(_container);
        var row = rowObject.GetComponent<ShopFinishedInkstoneRowView>();
        var serialized = new UnityEditor.SerializedObject(row);
        serialized.FindProperty("_nameText").objectReferenceValue = CreateText("InkstoneNameText", rowObject.transform);
        serialized.FindProperty("_routeText").objectReferenceValue = CreateText("InkstoneRouteText", rowObject.transform);
        serialized.FindProperty("_totalScoreText").objectReferenceValue = CreateText("InkstoneTotalScoreText", rowObject.transform);
        serialized.FindProperty("_salePriceText").objectReferenceValue = CreateText("InkstoneSalePriceText", rowObject.transform);
        serialized.FindProperty("_selectButton").objectReferenceValue = CreateButton("SelectButton", rowObject.transform);
        serialized.ApplyModifiedPropertiesWithoutUndo();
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

    private static ShopRequest Request(params ShopItemSnapshot[] items) => new(items, 0);

    private static ShopItemSnapshot Inkstone(string id, string name, string designName, int score) => new(
        new FinishedInkstoneSnapshot(
            id,
            name,
            new StoneSnapshot(
                "stone-source", "测试原石", "shape.rectangle", "长方形",
                "material.duan", "端石", "grade.common", "普通", 10),
            "design-id",
            designName,
            Array.Empty<ProcessScoreSnapshot>(),
            score));

    private sealed class SilentLogger : ISceneModuleLogger
    {
        public void Info(SceneId sceneId, string message) { }
        public void Error(SceneId sceneId, string message, Exception exception) { }
    }
}
}