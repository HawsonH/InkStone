using System;
using System.Collections;
using System.Linq;
using System.Threading.Tasks;
using InkStone.Global.Contracts.Navigation;
using InkStone.Global.Runtime.Navigation;
using InkStone.SceneModules.Contracts.Common;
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
    private const string OrderPath = "Assets/SceneModules/Order/Scenes/Order.unity";
    private const int TimeoutFrames = 600;

    [UnityTest]
    public IEnumerator EmptyRequest_ReturnsCancelledThroughNavigatorAndUnloads()
    {
        var request = new OrderRequest(
            Array.Empty<OrderOfferSnapshot>(),
            Array.Empty<FinishedInkstoneSnapshot>());
        var navigation = Navigate(request);
        yield return WaitForSceneRoot();

        var scene = SceneManager.GetSceneByPath(OrderPath);
        Assert.That(FindRows<OrderItemRowView>(scene).Where(row => row.gameObject.activeInHierarchy), Is.Empty);
        Assert.That(FindRows<OrderInkstoneRowView>(scene).Where(row => row.gameObject.activeInHierarchy), Is.Empty);
        Find<Button>(scene, "ReturnButton").onClick.Invoke();
        yield return WaitForTask(navigation);

        Assert.That(navigation.IsFaulted, Is.False, navigation.Exception?.ToString());
        Assert.That(navigation.Result.Outcome, Is.EqualTo(OrderOutcome.Cancelled));
        Assert.That(navigation.Result.OrderId, Is.Null);
        Assert.That(navigation.Result.InkstoneId, Is.Null);
        AssertSceneUnloaded();
    }

    [UnityTearDown]
    public IEnumerator TearDown()
    {
        var scene = SceneManager.GetSceneByPath(OrderPath);
        if (scene.IsValid() && scene.isLoaded) yield return SceneManager.UnloadSceneAsync(scene);
    }

    private static Task<OrderResult> Navigate(OrderRequest request)
    {
        var registrations = new SceneRegistrationRegistry();
        registrations.Register(new SceneRegistration(OrderSceneId.Value, OrderPath));
        var logger = new UnitySceneModuleLogger();
        var navigator = new SceneNavigator(registrations, new SceneManagerSceneLoader(),
            new DefaultSceneModuleScopeFactory(logger), logger);
        return navigator.NavigateAsync<OrderRequest, OrderResult>(OrderSceneId.Value, request);
    }

    private static IEnumerator WaitForSceneRoot()
    {
        for (var frame = 0; frame < TimeoutFrames; frame++)
        {
            var scene = SceneManager.GetSceneByPath(OrderPath);
            if (scene.IsValid() && scene.isLoaded && FindRows<OrderSceneRoot>(scene).Length == 1)
            {
                // Scene loading completes before SceneNavigator's asynchronous continuation initializes
                // and starts the discovered root. Allow that continuation to bind the button listeners.
                yield return null;
                yield return null;
                yield break;
            }
            yield return null;
        }
        Assert.Fail("Order scene was not initialized through SceneNavigator within the timeout.");
    }

    private static IEnumerator WaitForTask(Task task)
    {
        for (var frame = 0; frame < TimeoutFrames && !task.IsCompleted; frame++) yield return null;
        Assert.That(task.IsCompleted, Is.True, "Navigation did not complete within the timeout.");
    }

    private static void AssertSceneUnloaded()
    {
        var scene = SceneManager.GetSceneByPath(OrderPath);
        Assert.That(!scene.IsValid() || !scene.isLoaded, Is.True);
    }

    private static T[] FindRows<T>(Scene scene) where T : Component => scene.GetRootGameObjects()
        .SelectMany(root => root.GetComponentsInChildren<T>(true)).ToArray();

    private static T Find<T>(Scene scene, string name) where T : Component => FindRows<T>(scene)
        .Single(component => component.gameObject.name == name);
}
}