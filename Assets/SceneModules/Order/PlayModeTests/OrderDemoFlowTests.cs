using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using InkStone.Bootstrap;
using InkStone.SceneModules.Order.Contracts;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace InkStone.SceneModules.Order.PlayModeTests
{

public sealed class OrderDemoFlowTests
{
    private const string OrderScenePath = "Assets/SceneModules/Order/Scenes/Order.unity";
    private const int TimeoutFrames = 600;
    private readonly List<string> _unexpectedErrors = new();

    [UnitySetUp]
    public IEnumerator SetUp()
    {
        _unexpectedErrors.Clear();
        Application.logMessageReceived += CaptureUnexpectedError;
        yield return LoadBootstrapAndWaitForOrder();
    }

    [UnityTest]
    public IEnumerator MatchingClassicDelivery_ReturnsSuccessLogsAndUnloads()
    {
        var scene = SceneManager.GetSceneByPath(OrderScenePath);
        AssertDemoRequest(scene);
        FindOrderRow(scene, "OrderRow-order-classic-001").SelectButton.onClick.Invoke();
        FindInkstoneRow(scene, "InkstoneRow-finished-classic-001").SelectButton.onClick.Invoke();
        var expected = "Order delivery succeeded. Order: '经典端砚委托'. Delivered: '经典端砚成品'. " +
                       "Reward pending: 100 金币. A future OrderSystem, InventorySystem and CurrencySystem will apply the actual changes.";
        yield return ClickAndWaitForLog(FindComponent<Button>(scene, "ConfirmButton"), expected);
        yield return WaitForOrderToUnload();
        Assert.That(_unexpectedErrors, Is.Empty);
    }

    [UnityTest]
    public IEnumerator MismatchedDelivery_DoesNotCompleteAndSceneRemainsLoaded()
    {
        var scene = SceneManager.GetSceneByPath(OrderScenePath);
        var root = FindComponent<OrderSceneRoot>(scene, "OrderSceneRoot");
        FindOrderRow(scene, "OrderRow-order-classic-001").SelectButton.onClick.Invoke();
        FindInkstoneRow(scene, "InkstoneRow-finished-landscape-001").SelectButton.onClick.Invoke();
        FindComponent<Button>(scene, "ConfirmButton").onClick.Invoke();
        yield return null;
        Assert.That(root.Completion.IsCompleted, Is.False);
        Assert.That(FindComponent<Text>(scene, "FeedbackText").text,
            Does.StartWith("The selected inkstone does not meet this order requirement."));
        Assert.That(SceneManager.GetSceneByPath(OrderScenePath).isLoaded, Is.True);
        FindComponent<Button>(scene, "ReturnButton").onClick.Invoke();
        yield return WaitForOrderToUnload();
        Assert.That(_unexpectedErrors, Is.Empty);
    }

    [UnityTest]
    public IEnumerator Return_ReturnsCancelledLogsAndUnloads()
    {
        var scene = SceneManager.GetSceneByPath(OrderScenePath);
        const string expected = "Order completed with outcome 'Cancelled'. No order was fulfilled and no inventory or currency was changed.";
        yield return ClickAndWaitForLog(FindComponent<Button>(scene, "ReturnButton"), expected);
        yield return WaitForOrderToUnload();
        Assert.That(_unexpectedErrors, Is.Empty);
    }

    [UnityTearDown]
    public IEnumerator TearDown()
    {
        Application.logMessageReceived -= CaptureUnexpectedError;
        foreach (var bootstrapper in Object.FindObjectsByType<Bootstrapper>(FindObjectsSortMode.None))
            Object.Destroy(bootstrapper.gameObject);
        yield return null;
    }

    private void CaptureUnexpectedError(string condition, string stackTrace, LogType type)
    {
        if (type is LogType.Error or LogType.Exception || condition.Contains("NullReferenceException") ||
            condition.Contains("MissingReferenceException"))
            _unexpectedErrors.Add(condition + "\n" + stackTrace);
    }

    private static IEnumerator LoadBootstrapAndWaitForOrder()
    {
        StartIsolatedDemo<OrderDemoInstaller>();
        for (var frame = 0; frame < TimeoutFrames; frame++)
        {
            var scene = SceneManager.GetSceneByPath(OrderScenePath);
            if (scene.IsValid() && scene.isLoaded && FindRows<OrderItemRowView>(scene).Length == 2 &&
                FindRows<OrderInkstoneRowView>(scene).Length == 2)
                yield break;
            yield return null;
        }
        Assert.Fail("Order scene did not load through Bootstrap and Navigator within the timeout.");
    }

    private static void StartIsolatedDemo<TInstaller>() where TInstaller : MonoBehaviour
    {
        var host = new GameObject($"Isolated{typeof(TInstaller).Name}");
        host.SetActive(false);
        var installer = host.AddComponent<TInstaller>();
        var bootstrapper = host.AddComponent<Bootstrapper>();
        typeof(Bootstrapper).GetField("_installers", BindingFlags.Instance | BindingFlags.NonPublic)!
            .SetValue(bootstrapper, new List<MonoBehaviour> { installer });
        host.SetActive(true);
    }

    private static void AssertDemoRequest(Scene scene)
    {
        Assert.That(FindRows<OrderItemRowView>(scene).Select(x => x.name), Is.EqualTo(new[]
        {
            "OrderRow-order-classic-001", "OrderRow-order-landscape-001"
        }));
        Assert.That(FindRows<OrderInkstoneRowView>(scene).Select(x => x.name), Is.EqualTo(new[]
        {
            "InkstoneRow-finished-classic-001", "InkstoneRow-finished-landscape-001"
        }));
    }

    private static IEnumerator ClickAndWaitForLog(Button button, string expected)
    {
        var received = false;
        void Capture(string condition, string stackTrace, LogType type)
        {
            if (type == LogType.Log && condition == expected) received = true;
        }
        Application.logMessageReceived += Capture;
        try
        {
            button.onClick.Invoke();
            for (var frame = 0; frame < TimeoutFrames && !received; frame++) yield return null;
        }
        finally
        {
            Application.logMessageReceived -= Capture;
        }
        Assert.That(received, Is.True, $"Expected log was not emitted: {expected}");
    }

    private static IEnumerator WaitForOrderToUnload()
    {
        for (var frame = 0; frame < TimeoutFrames; frame++)
        {
            var scene = SceneManager.GetSceneByPath(OrderScenePath);
            if (!scene.IsValid() || !scene.isLoaded) yield break;
            yield return null;
        }
        Assert.Fail("Order scene did not unload within the timeout.");
    }

    private static OrderItemRowView FindOrderRow(Scene scene, string name) => FindRows<OrderItemRowView>(scene).Single(x => x.name == name);
    private static OrderInkstoneRowView FindInkstoneRow(Scene scene, string name) => FindRows<OrderInkstoneRowView>(scene).Single(x => x.name == name);
    private static T[] FindRows<T>(Scene scene) where T : Component => scene.GetRootGameObjects().SelectMany(x => x.GetComponentsInChildren<T>(false)).ToArray();
    private static T FindComponent<T>(Scene scene, string name) where T : Component => scene.GetRootGameObjects().SelectMany(x => x.GetComponentsInChildren<T>(true)).Single(x => x.gameObject.name == name);
}
}