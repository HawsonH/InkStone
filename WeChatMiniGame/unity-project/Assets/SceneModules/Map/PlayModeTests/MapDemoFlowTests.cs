using System.Collections;
using System.Linq;
using System.Threading.Tasks;
using InkStone.Global.Contracts.Navigation;
using InkStone.Global.Runtime.Navigation;
using InkStone.SceneModules.Map.Contracts;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace InkStone.SceneModules.Map.PlayModeTests
{

public sealed class MapDemoFlowTests
{
    private const string MapPath = "Assets/SceneModules/Map/Scenes/Map.unity";
    private const int TimeoutFrames = 600;

    [UnityTest]
    public IEnumerator RegisteredLocation_ReturnsStableIdAndUnloads() => SelectLocation(0);

    private static IEnumerator SelectLocation(int index)
    {
        var locations = CreateLocations();
        var navigation = Navigate(new MapRequest(locations, 20));
        yield return WaitForRoot(navigation);

        var root = Root(SceneManager.GetSceneByPath(MapPath));
        root.SelectRegion(index);
        Assert.That(root.SelectedRegionIndex, Is.EqualTo(index));
        Assert.That(root.CanEnterQuarry, Is.True);
        root.EnterQuarry();
        yield return WaitForTask(navigation);

        Assert.That(navigation.IsFaulted, Is.False, navigation.Exception?.ToString());
        Assert.That(navigation.Result.Outcome, Is.EqualTo(MapOutcome.TravelRequested));
        Assert.That(navigation.Result.LocationId, Is.EqualTo(locations[index].LocationId));
        AssertSceneUnloaded();
    }

    [UnityTest]
    public IEnumerator Return_ReturnsCancelledAndUnloads()
    {
        var navigation = Navigate(new MapRequest(CreateLocations(), 20));
        yield return WaitForRoot(navigation);
        Root(SceneManager.GetSceneByPath(MapPath)).ReturnToEntrance();
        yield return WaitForTask(navigation);

        Assert.That(navigation.IsFaulted, Is.False, navigation.Exception?.ToString());
        Assert.That(navigation.Result.Outcome, Is.EqualTo(MapOutcome.Cancelled));
        Assert.That(navigation.Result.LocationId, Is.Null);
        AssertSceneUnloaded();
    }

    [UnityTearDown]
    public IEnumerator TearDown()
    {
        var scene = SceneManager.GetSceneByPath(MapPath);
        if (scene.IsValid() && scene.isLoaded) yield return SceneManager.UnloadSceneAsync(scene);
    }

    private static MapLocationSnapshot[] CreateLocations() => new[]
    {
        new MapLocationSnapshot(
            "location.duan-quarry",
            "端溪采石场",
            "端石矿区",
            "material.duan",
            "端石",
            1,
            true)
    };

    private static Task<MapResult> Navigate(MapRequest request)
    {
        var registrations = new SceneRegistrationRegistry();
        registrations.Register(new SceneRegistration(MapSceneId.Value, MapPath));
        var logger = new UnitySceneModuleLogger();
        var navigator = new SceneNavigator(registrations, new SceneManagerSceneLoader(),
            new DefaultSceneModuleScopeFactory(logger), logger);
        return navigator.NavigateAsync<MapRequest, MapResult>(MapSceneId.Value, request);
    }

    private static IEnumerator WaitForRoot(Task navigation)
    {
        for (var frame = 0; frame < TimeoutFrames; frame++)
        {
            var scene = SceneManager.GetSceneByPath(MapPath);
            if (navigation.IsFaulted)
            {
                Assert.Fail(navigation.Exception?.ToString());
            }

            if (scene.IsValid() && scene.isLoaded)
            {
                var roots = scene.GetRootGameObjects()
                    .SelectMany(owner => owner.GetComponentsInChildren<MapSceneRoot>(true))
                    .ToArray();
                if (roots.Length == 1)
                {
                    // SceneNavigator initializes the module immediately after the additive
                    // load continuation. One frame lets that continuation finish before input.
                    yield return null;
                    yield break;
                }
            }

            yield return new WaitForSecondsRealtime(.02f);
        }

        Assert.Fail("Map scene root was not loaded through SceneNavigator within the timeout.");
    }

    private static IEnumerator WaitForTask(Task task)
    {
        for (var frame = 0; frame < TimeoutFrames && !task.IsCompleted; frame++)
        {
            yield return new WaitForSecondsRealtime(.02f);
        }
        Assert.That(task.IsCompleted, Is.True, "Navigation did not complete within the timeout.");
    }

    private static void AssertSceneUnloaded()
    {
        var scene = SceneManager.GetSceneByPath(MapPath);
        Assert.That(!scene.IsValid() || !scene.isLoaded, Is.True);
    }

    private static MapSceneRoot Root(Scene scene) => scene.GetRootGameObjects()
        .SelectMany(owner => owner.GetComponentsInChildren<MapSceneRoot>(true)).Single();
}
}
