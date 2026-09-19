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
using UnityEngine.UI;

namespace InkStone.SceneModules.Map.PlayModeTests
{

public sealed class MapDemoFlowTests
{
    private const string MapPath = "Assets/SceneModules/Map/Scenes/Map.unity";
    private const int TimeoutFrames = 600;

    [UnityTest]
    public IEnumerator FirstLocation_ReturnsStableIdAndUnloads() => SelectLocation(0);

    [UnityTest]
    public IEnumerator SecondLocation_ReturnsStableIdAndUnloads() => SelectLocation(1);

    [UnityTest]
    public IEnumerator ThirdLocation_ReturnsStableIdAndUnloads() => SelectLocation(2);

    private static IEnumerator SelectLocation(int index)
    {
        var locations = CreateLocations();
        var navigation = Navigate(new MapRequest(locations, 20));
        yield return WaitForRows(3);

        Rows(SceneManager.GetSceneByPath(MapPath))[index].SelectButton.onClick.Invoke();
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
        yield return WaitForRows(3);
        Find<Button>(SceneManager.GetSceneByPath(MapPath), "ReturnButton").onClick.Invoke();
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
        new MapLocationSnapshot("duanxi-quarry", "端溪采石场", "端石矿区", "material.duan", "端石", 1, true),
        new MapLocationSnapshot("songhua-river", "松花江矿区", "松花石矿区", "material.songhua", "松花石", 1, true),
        new MapLocationSnapshot("shezhou-mountain", "歙州山场", "歙石矿区", "material.she", "歙石", 1, true)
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

    private static IEnumerator WaitForRows(int count)
    {
        for (var frame = 0; frame < TimeoutFrames; frame++)
        {
            var scene = SceneManager.GetSceneByPath(MapPath);
            if (scene.IsValid() && scene.isLoaded && Rows(scene).Length == count) yield break;
            yield return null;
        }
        Assert.Fail("Map scene was not initialized through SceneNavigator within the timeout.");
    }

    private static IEnumerator WaitForTask(Task task)
    {
        for (var frame = 0; frame < TimeoutFrames && !task.IsCompleted; frame++) yield return null;
        Assert.That(task.IsCompleted, Is.True, "Navigation did not complete within the timeout.");
    }

    private static void AssertSceneUnloaded()
    {
        var scene = SceneManager.GetSceneByPath(MapPath);
        Assert.That(!scene.IsValid() || !scene.isLoaded, Is.True);
    }

    private static MapLocationRowView[] Rows(Scene scene) => scene.GetRootGameObjects()
        .SelectMany(root => root.GetComponentsInChildren<MapLocationRowView>(false)).ToArray();

    private static T Find<T>(Scene scene, string name) where T : Component => scene.GetRootGameObjects()
        .SelectMany(root => root.GetComponentsInChildren<T>(true)).Single(component => component.name == name);
}
}