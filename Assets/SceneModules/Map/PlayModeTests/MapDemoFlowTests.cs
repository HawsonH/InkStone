using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using InkStone.Bootstrap;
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
    public IEnumerator Duanxi_LoadsThroughNavigatorSelectsAndUnloads()
    {
        yield return SelectDemoLocation(
            "duanxi-quarry",
            "Map selected location '端溪采石场'. Material: DuanStone (端石).");
    }

    [UnityTest]
    public IEnumerator Songhua_LoadsThroughNavigatorSelectsAndUnloads()
    {
        yield return SelectDemoLocation(
            "songhua-river",
            "Map selected location '松花江矿区'. Material: SonghuaStone (松花石).");
    }

    [UnityTest]
    public IEnumerator Shezhou_LoadsThroughNavigatorSelectsAndUnloads()
    {
        yield return SelectDemoLocation(
            "shezhou-mountain",
            "Map selected location '歙州山场'. Material: SheStone (歙石).");
    }

    [UnityTest]
    public IEnumerator Return_ProducesCancelledLogAndUnloads()
    {
        yield return LoadBootstrapAndWaitForMap();
        var scene = SceneManager.GetSceneByPath(MapPath);
        AssertDemoLocations(scene);
        yield return ClickAndWaitForLogAndUnload(Find<Button>(scene, "ReturnButton"),
            "Map completed with outcome 'Cancelled'. No location was selected.");
    }

    [UnityTearDown]
    public IEnumerator TearDown()
    {
        foreach (var bootstrapper in Object.FindObjectsByType<Bootstrapper>(FindObjectsSortMode.None))
        {
            Object.Destroy(bootstrapper.gameObject);
        }

        yield return null;
    }

    private static IEnumerator LoadBootstrapAndWaitForMap()
    {
        StartIsolatedDemo<MapDemoInstaller>();
        for (var frame = 0; frame < TimeoutFrames; frame++)
        {
            var scene = SceneManager.GetSceneByPath(MapPath);
            if (scene.IsValid() && scene.isLoaded && Rows(scene).Length == 3)
            {
                yield break;
            }

            yield return null;
        }

        Assert.Fail("Map scene was not additively loaded by Navigator within the timeout.");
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

    private static IEnumerator SelectDemoLocation(string id, string expectedLog)
    {
        yield return LoadBootstrapAndWaitForMap();
        var scene = SceneManager.GetSceneByPath(MapPath);
        AssertDemoLocations(scene);
        var row = Rows(scene).Single(candidate => candidate.name == "LocationRow-" + id);
        yield return ClickAndWaitForLogAndUnload(row.SelectButton, expectedLog);
    }

    private static void AssertDemoLocations(Scene scene)
    {
        var rows = Rows(scene);
        Assert.That(rows.Select(row => Child<Text>(row.gameObject, "LocationNameText").text), Is.EqualTo(new[]
        {
            "端溪采石场", "松花江矿区", "歙州山场"
        }));
        Assert.That(rows.Select(row => Child<Text>(row.gameObject, "MaterialText").text), Is.EqualTo(new[]
        {
            "Material: 端石", "Material: 松花石", "Material: 歙石"
        }));
    }

    private static IEnumerator ClickAndWaitForLogAndUnload(Button button, string expected)
    {
        var received = false;
        void Capture(string condition, string stackTrace, LogType type)
        {
            if (type == LogType.Log && condition == expected)
            {
                received = true;
            }
        }

        Application.logMessageReceived += Capture;
        try
        {
            button.onClick.Invoke();
            for (var frame = 0; frame < TimeoutFrames && !received; frame++)
            {
                yield return null;
            }
        }
        finally
        {
            Application.logMessageReceived -= Capture;
        }

        Assert.That(received, Is.True, expected);
        for (var frame = 0; frame < TimeoutFrames; frame++)
        {
            var scene = SceneManager.GetSceneByPath(MapPath);
            if (!scene.IsValid() || !scene.isLoaded)
            {
                yield break;
            }

            yield return null;
        }

        Assert.Fail("Map scene was not unloaded by Navigator within the timeout.");
    }

    private static MapLocationRowView[] Rows(Scene scene) => scene.GetRootGameObjects()
        .SelectMany(root => root.GetComponentsInChildren<MapLocationRowView>(false)).ToArray();

    private static T Find<T>(Scene scene, string name) where T : Component => scene.GetRootGameObjects()
        .SelectMany(root => root.GetComponentsInChildren<T>(true)).Single(component => component.name == name);

    private static T Child<T>(GameObject parent, string name) where T : Component => parent
        .GetComponentsInChildren<T>(true).Single(component => component.name == name);
}
}