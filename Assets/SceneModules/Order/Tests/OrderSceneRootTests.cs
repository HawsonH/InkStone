using System;
using System.Linq;
using System.Threading;
using InkStone.Global.Contracts.Navigation;
using InkStone.SceneModules.Contracts.Common;
using InkStone.SceneModules.Order.Contracts;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace InkStone.SceneModules.Order.Tests
{

public sealed class OrderSceneRootTests
{
    private GameObject _owner = null!;
    private OrderSceneRoot _root = null!;
    private RectTransform _orders = null!;
    private RectTransform _stones = null!;
    private Text _selectedOrder = null!;
    private Text _selectedStone = null!;
    private Text _feedback = null!;
    private Text _emptyOrders = null!;
    private Text _emptyStones = null!;
    private Button _confirm = null!;
    private Button _return = null!;

    [SetUp]
    public void SetUp()
    {
        _owner = new GameObject("Owner"); _root = _owner.AddComponent<OrderSceneRoot>();
        _orders = Rect("Orders", _owner.transform); _stones = Rect("Stones", _owner.transform);
        var orderTemplate = OrderTemplate(); var stoneTemplate = StoneTemplate();
        _selectedOrder = Text("SelectedOrder"); _selectedStone = Text("SelectedStone"); _feedback = Text("Feedback");
        _emptyOrders = Text("EmptyOrders"); _emptyStones = Text("EmptyStones");
        _confirm = Button("Confirm"); _return = Button("Return");
        var serialized = new UnityEditor.SerializedObject(_root);
        Set(serialized, "_ordersContainer", _orders); Set(serialized, "_orderRowTemplate", orderTemplate);
        Set(serialized, "_inkstonesContainer", _stones); Set(serialized, "_inkstoneRowTemplate", stoneTemplate);
        Set(serialized, "_selectedOrderText", _selectedOrder); Set(serialized, "_selectedInkstoneText", _selectedStone);
        Set(serialized, "_feedbackText", _feedback); Set(serialized, "_emptyOrdersText", _emptyOrders);
        Set(serialized, "_emptyInkstonesText", _emptyStones); Set(serialized, "_confirmButton", _confirm);
        Set(serialized, "_returnButton", _return); serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    [TearDown] public void TearDown() => UnityEngine.Object.DestroyImmediate(_owner);

    [Test]
    public void Start_RendersCallerRequestAndEmptyStates()
    {
        Start(Offer("caller-order", "caller-design", 77), Stone("caller-stone", "caller-design", 88));
        Assert.That(OrderRows(), Has.Length.EqualTo(1)); Assert.That(StoneRows(), Has.Length.EqualTo(1));
        Assert.That(OrderRows()[0].GetComponentsInChildren<Text>(true).Single(x => x.name == "OrderNameText").text, Is.EqualTo("caller-order"));
        Assert.That(StoneRows()[0].GetComponentsInChildren<Text>(true).Single(x => x.name == "InkstoneNameText").text, Is.EqualTo("caller-stone"));
        Assert.That(_emptyOrders.gameObject.activeSelf, Is.False); Assert.That(_emptyStones.gameObject.activeSelf, Is.False);
    }

    [Test]
    public void Confirm_RequiresBothSelectionsAndRejectsMismatch()
    {
        Start(Offer("order", "design.required", 10), Stone("stone", "design.other", 99));
        _confirm.onClick.Invoke(); Assert.That(_feedback.text, Is.EqualTo("Select an order first.")); Assert.That(_root.Completion.IsCompleted, Is.False);
        OrderRows()[0].SelectButton.onClick.Invoke(); _confirm.onClick.Invoke();
        Assert.That(_feedback.text, Is.EqualTo("Select a finished inkstone first.")); Assert.That(_root.Completion.IsCompleted, Is.False);
        StoneRows()[0].SelectButton.onClick.Invoke(); _confirm.onClick.Invoke();
        Assert.That(_feedback.text, Does.StartWith("The selected inkstone does not meet this order requirement."));
        Assert.That(_root.Completion.IsCompleted, Is.False);
    }

    [Test]
    public void MatchingConfirm_CompletesOnceAndDisablesEveryAction()
    {
        var order = Offer("order", "design.route", 10); var stone = Stone("stone", "design.route", 10);
        Start(order, stone); OrderRows()[0].SelectButton.onClick.Invoke(); StoneRows()[0].SelectButton.onClick.Invoke(); _confirm.onClick.Invoke();
        var first = _root.Completion.GetAwaiter().GetResult(); var feedback = _feedback.text;
        _return.onClick.Invoke(); OrderRows()[0].SelectButton.onClick.Invoke();
        Assert.That(first.Outcome, Is.EqualTo(OrderOutcome.DeliveryRequested));
        Assert.That(first.OrderId, Is.EqualTo(order.OrderId));
        Assert.That(first.InkstoneId, Is.EqualTo(stone.InkstoneId));
        Assert.That(_root.Completion.Result, Is.SameAs(first)); Assert.That(_feedback.text, Is.EqualTo(feedback));
        Assert.That(OrderRows().All(row => !row.SelectButton.interactable), Is.True);
        Assert.That(StoneRows().All(row => !row.SelectButton.interactable), Is.True);
        Assert.That(_confirm.interactable, Is.False); Assert.That(_return.interactable, Is.False);
    }

    [Test]
    public void Return_CompletesCancelledAndLocksActions()
    {
        Start(Offer("order", "design.route", 10), Stone("stone", "design.route", 10));
        _return.onClick.Invoke(); var result = _root.Completion.Result; var feedback = _feedback.text; _confirm.onClick.Invoke();
        Assert.That(result.Outcome, Is.EqualTo(OrderOutcome.Cancelled)); Assert.That(_root.Completion.Result, Is.SameAs(result));
        Assert.That(_feedback.text, Is.EqualTo(feedback)); Assert.That(_confirm.interactable, Is.False); Assert.That(_return.interactable, Is.False);
    }

    [Test]
    public void EmptyRequest_ShowsBothMessagesAndCanReturn()
    {
        Start(new OrderRequest(Array.Empty<OrderOfferSnapshot>(), Array.Empty<FinishedInkstoneSnapshot>()));
        Assert.That(_emptyOrders.gameObject.activeSelf, Is.True); Assert.That(_emptyStones.gameObject.activeSelf, Is.True);
        _return.onClick.Invoke(); Assert.That(_root.Completion.Result.Outcome, Is.EqualTo(OrderOutcome.Cancelled));
    }

    [Test]
    public void Dispose_IsIdempotentAndRemovesAllListeners()
    {
        Start(Offer("order", "design.route", 10), Stone("stone", "design.route", 10));
        var orderButton = OrderRows()[0].SelectButton; var stoneButton = StoneRows()[0].SelectButton;
        _root.Dispose(); _root.Dispose(); orderButton.onClick.Invoke(); stoneButton.onClick.Invoke(); _confirm.onClick.Invoke(); _return.onClick.Invoke();
        Assert.That(_root.Completion.IsCompleted, Is.False);
    }

    private void Start(OrderOfferSnapshot order, FinishedInkstoneSnapshot stone) =>
        Start(new OrderRequest(new[] { order }, new[] { stone }));

    private static OrderOfferSnapshot Offer(string id, string designId, int minimumScore) => new(
        id,
        id,
        "测试订单",
        new OrderRequirementSnapshot(
            designId: designId,
            designDisplayName: designId,
            minimumTotalScore: minimumScore),
        100);

    private static FinishedInkstoneSnapshot Stone(string id, string designId, int score) => new(
        id,
        id,
        new StoneSnapshot(
            "stone-source", "测试原石", "shape.rectangle", "长方形",
            "material.duan", "端石", "grade.common", "普通", 10),
        designId,
        designId,
        Array.Empty<ProcessScoreSnapshot>(),
        score);
    private void Start(OrderRequest request)
    {
        var context = new SceneModuleContext(OrderSceneId.Value, CancellationToken.None, new SilentLogger());
        _root.Initialize(context); _root.Initialize(context, request); ((ISceneModule)_root).Start();
    }
    private OrderItemRowView[] OrderRows() => _orders.GetComponentsInChildren<OrderItemRowView>(false);
    private OrderInkstoneRowView[] StoneRows() => _stones.GetComponentsInChildren<OrderInkstoneRowView>(false);
    private OrderItemRowView OrderTemplate()
    {
        var owner = new GameObject("OrderTemplate", typeof(RectTransform), typeof(OrderItemRowView)); owner.transform.SetParent(_orders);
        var row = owner.GetComponent<OrderItemRowView>(); var serialized = new UnityEditor.SerializedObject(row);
        Set(serialized, "_nameText", Text("OrderNameText", owner.transform)); Set(serialized, "_descriptionText", Text("Description", owner.transform));
        Set(serialized, "_requirementText", Text("Requirement", owner.transform)); Set(serialized, "_rewardText", Text("Reward", owner.transform));
        Set(serialized, "_selectButton", Button("SelectOrder", owner.transform)); serialized.ApplyModifiedPropertiesWithoutUndo(); owner.SetActive(false); return row;
    }
    private OrderInkstoneRowView StoneTemplate()
    {
        var owner = new GameObject("StoneTemplate", typeof(RectTransform), typeof(OrderInkstoneRowView)); owner.transform.SetParent(_stones);
        var row = owner.GetComponent<OrderInkstoneRowView>(); var serialized = new UnityEditor.SerializedObject(row);
        Set(serialized, "_nameText", Text("InkstoneNameText", owner.transform)); Set(serialized, "_routeText", Text("Route", owner.transform));
        Set(serialized, "_scoreText", Text("Score", owner.transform)); Set(serialized, "_selectButton", Button("SelectStone", owner.transform));
        serialized.ApplyModifiedPropertiesWithoutUndo(); owner.SetActive(false); return row;
    }
    private Text Text(string name, Transform? parent = null) { var value = new GameObject(name, typeof(RectTransform), typeof(Text)); value.transform.SetParent(parent ?? _owner.transform); return value.GetComponent<Text>(); }
    private Button Button(string name, Transform? parent = null) { var value = new GameObject(name, typeof(RectTransform), typeof(Button)); value.transform.SetParent(parent ?? _owner.transform); return value.GetComponent<Button>(); }
    private static RectTransform Rect(string name, Transform parent) { var value = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>(); value.SetParent(parent); return value; }
    private static void Set(UnityEditor.SerializedObject target, string name, UnityEngine.Object value) => target.FindProperty(name).objectReferenceValue = value;
    private sealed class SilentLogger : ISceneModuleLogger { public void Info(SceneId sceneId, string message) { } public void Error(SceneId sceneId, string message, Exception exception) { } }
}
}