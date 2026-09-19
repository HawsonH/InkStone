using System;
using System.Collections;
using System.Linq;
using System.Threading.Tasks;
using InkStone.Global.Contracts.Navigation;
using InkStone.Global.Runtime.Navigation;
using InkStone.SceneModules.Contracts.Common;
using InkStone.SceneModules.Shop.Contracts;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace InkStone.SceneModules.Shop.PlayModeTests
{
public sealed class ShopDemoFlowTests
{
    private const string ShopPath = "Assets/SceneModules/Shop/Scenes/Shop.unity";
    private const int TimeoutFrames = 600;

    [UnityTest]
    public IEnumerator Sale_ReturnsStableInkstoneIdAndUnloads()
    {
        var item = CreateItem();
        var navigation = Navigate(new ShopRequest(new[] { item }, 25));
        yield return WaitForRows(1);

        var scene = SceneManager.GetSceneByPath(ShopPath);
        Rows(scene).Single().SelectButton.onClick.Invoke();
        Find<Button>(scene, "ConfirmButton").onClick.Invoke();
        yield return WaitForTask(navigation);

        Assert.That(navigation.IsFaulted, Is.False, navigation.Exception?.ToString());
        Assert.That(navigation.Result.Outcome, Is.EqualTo(ShopOutcome.SaleRequested));
        Assert.That(navigation.Result.InkstoneId, Is.EqualTo(item.Inkstone.InkstoneId));
        AssertSceneUnloaded();
    }

    [UnityTest]
    public IEnumerator Return_ReturnsCancelledAndUnloads()
    {
        var navigation = Navigate(new ShopRequest(Array.Empty<ShopItemSnapshot>(), 25));
        yield return WaitForRoot();
        Find<Button>(SceneManager.GetSceneByPath(ShopPath), "ReturnButton").onClick.Invoke();
        yield return WaitForTask(navigation);

        Assert.That(navigation.IsFaulted, Is.False, navigation.Exception?.ToString());
        Assert.That(navigation.Result.Outcome, Is.EqualTo(ShopOutcome.Cancelled));
        Assert.That(navigation.Result.InkstoneId, Is.Null);
        AssertSceneUnloaded();
    }

    [UnityTearDown]
    public IEnumerator TearDown()
    {
        var scene = SceneManager.GetSceneByPath(ShopPath);
        if (scene.IsValid() && scene.isLoaded) yield return SceneManager.UnloadSceneAsync(scene);
    }

    private static ShopItemSnapshot CreateItem() => new(new FinishedInkstoneSnapshot(
        "inkstone-1",
        "经典端砚",
        new StoneSnapshot(
            "stone-1", "端砚原石", "shape.rectangle", "长方形",
            "material.duan", "端石", "grade.common", "普通", 10),
        "design.classic",
        "经典端砚",
        Array.Empty<ProcessScoreSnapshot>(),
        88));

    private static Task<ShopResult> Navigate(ShopRequest request)
    {
        var registrations = new SceneRegistrationRegistry();
        registrations.Register(new SceneRegistration(ShopSceneId.Value, ShopPath));
        var logger = new UnitySceneModuleLogger();
        var navigator = new SceneNavigator(registrations, new SceneManagerSceneLoader(),
            new DefaultSceneModuleScopeFactory(logger), logger);
        return navigator.NavigateAsync<ShopRequest, ShopResult>(ShopSceneId.Value, request);
    }

    private static IEnumerator WaitForRows(int count)
    {
        for (var frame = 0; frame < TimeoutFrames; frame++)
        {
            var scene = SceneManager.GetSceneByPath(ShopPath);
            if (scene.IsValid() && scene.isLoaded && Rows(scene).Length == count) yield break;
            yield return null;
        }
        Assert.Fail("Shop scene was not initialized through SceneNavigator within the timeout.");
    }

    private static IEnumerator WaitForRoot()
    {
        for (var frame = 0; frame < TimeoutFrames; frame++)
        {
            var scene = SceneManager.GetSceneByPath(ShopPath);
            if (scene.IsValid() && scene.isLoaded)
            {
                var feedback = scene.GetRootGameObjects()
                    .SelectMany(root => root.GetComponentsInChildren<Text>(true))
                    .SingleOrDefault(text => text.gameObject.name == "FeedbackText");
                if (feedback != null &&
                    feedback.text == "Select a finished inkstone, then confirm the sale request.")
                    yield break;
            }
            yield return null;
        }
        Assert.Fail("Shop scene was not initialized through SceneNavigator within the timeout.");
    }

    private static IEnumerator WaitForTask(Task task)
    {
        for (var frame = 0; frame < TimeoutFrames && !task.IsCompleted; frame++) yield return null;
        Assert.That(task.IsCompleted, Is.True, "Navigation did not complete within the timeout.");
    }

    private static void AssertSceneUnloaded()
    {
        var scene = SceneManager.GetSceneByPath(ShopPath);
        Assert.That(!scene.IsValid() || !scene.isLoaded, Is.True);
    }

    private static ShopFinishedInkstoneRowView[] Rows(Scene scene) => scene.GetRootGameObjects()
        .SelectMany(root => root.GetComponentsInChildren<ShopFinishedInkstoneRowView>(false)).ToArray();

    private static T Find<T>(Scene scene, string name) where T : Component => scene.GetRootGameObjects()
        .SelectMany(root => root.GetComponentsInChildren<T>(true)).Single(component => component.name == name);
}
}