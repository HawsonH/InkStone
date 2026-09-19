using System.Collections;
using System.Linq;
using System.Threading.Tasks;
using InkStone.Global.Contracts.Navigation;
using InkStone.Global.Runtime.Navigation;
using InkStone.SceneModules.Contracts.Common;
using InkStone.SceneModules.Settlement.Contracts;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace InkStone.SceneModules.Settlement.PlayModeTests
{

public sealed class SettlementDemoFlowTests
{
    private const string SettlementPath = "Assets/SceneModules/Settlement/Scenes/Settlement.unity";
    private const int TimeoutFrames = 600;

    [UnityTest]
    public IEnumerator Confirm_ReturnsCalculatedInkstoneAndUnloads()
    {
        var navigation = Navigate(CreateRequest());
        yield return WaitForSceneRoot();

        var scene = SceneManager.GetSceneByPath(SettlementPath);
        Assert.That(Find<Text>(scene, "TotalScoreText").text, Is.EqualTo("Total Score: 210"));
        Find<Button>(scene, "ConfirmButton").onClick.Invoke();
        yield return WaitForTask(navigation);

        Assert.That(navigation.IsFaulted, Is.False, navigation.Exception?.ToString());
        Assert.That(navigation.Result.Outcome, Is.EqualTo(SettlementOutcome.Confirmed));
        AssertSceneUnloaded();
    }

    [UnityTest]
    public IEnumerator Cancel_ReturnsCancelledAndUnloads()
    {
        var navigation = Navigate(CreateRequest());
        yield return WaitForSceneRoot();
        Find<Button>(SceneManager.GetSceneByPath(SettlementPath), "CancelButton").onClick.Invoke();
        yield return WaitForTask(navigation);

        Assert.That(navigation.IsFaulted, Is.False, navigation.Exception?.ToString());
        Assert.That(navigation.Result.Outcome, Is.EqualTo(SettlementOutcome.Cancelled));
        AssertSceneUnloaded();
    }

    [UnityTearDown]
    public IEnumerator TearDown()
    {
        var scene = SceneManager.GetSceneByPath(SettlementPath);
        if (scene.IsValid() && scene.isLoaded) yield return SceneManager.UnloadSceneAsync(scene);
    }

    private static SettlementRequest CreateRequest() => new(
        "production-1",
        new StoneSnapshot(
            "stone-1", "端砚原石", "shape.rectangle", "长方形",
            "material.duan", "端石", "grade.common", "普通", 10),
        "design.classic",
        "经典端砚",
        new[]
        {
            new ProcessScoreSnapshot(ProductionStep.Carving, "雕刻", 100),
            new ProcessScoreSnapshot(ProductionStep.Polishing, "打磨", 50),
            new ProcessScoreSnapshot(ProductionStep.Waxing, "上蜡", 50)
        },
        210);

    private static Task<SettlementResult> Navigate(SettlementRequest request)
    {
        var registrations = new SceneRegistrationRegistry();
        registrations.Register(new SceneRegistration(SettlementSceneId.Value, SettlementPath));
        var logger = new UnitySceneModuleLogger();
        var navigator = new SceneNavigator(registrations, new SceneManagerSceneLoader(),
            new DefaultSceneModuleScopeFactory(logger), logger);
        return navigator.NavigateAsync<SettlementRequest, SettlementResult>(SettlementSceneId.Value, request);
    }

    private static IEnumerator WaitForSceneRoot()
    {
        for (var frame = 0; frame < TimeoutFrames; frame++)
        {
            var scene = SceneManager.GetSceneByPath(SettlementPath);
            if (scene.IsValid() && scene.isLoaded)
            {
                var total = scene.GetRootGameObjects()
                    .SelectMany(root => root.GetComponentsInChildren<Text>(true))
                    .SingleOrDefault(text => text.gameObject.name == "TotalScoreText");
                if (total != null && total.text == "Total Score: 210") yield break;
            }
            yield return null;
        }
        Assert.Fail("Settlement scene was not initialized through SceneNavigator within the timeout.");
    }

    private static IEnumerator WaitForTask(Task task)
    {
        for (var frame = 0; frame < TimeoutFrames && !task.IsCompleted; frame++) yield return null;
        Assert.That(task.IsCompleted, Is.True, "Navigation did not complete within the timeout.");
    }

    private static void AssertSceneUnloaded()
    {
        var scene = SceneManager.GetSceneByPath(SettlementPath);
        Assert.That(!scene.IsValid() || !scene.isLoaded, Is.True);
    }

    private static T Find<T>(Scene scene, string name) where T : Component => scene.GetRootGameObjects()
        .SelectMany(root => root.GetComponentsInChildren<T>(true))
        .Single(component => component.gameObject.name == name);
}
}