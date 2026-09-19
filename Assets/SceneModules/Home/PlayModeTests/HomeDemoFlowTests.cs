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

namespace InkStone.SceneModules.Home.PlayModeTests
{

public sealed class HomeDemoFlowTests
{
    private const string HomePath = "Assets/SceneModules/Home/Scenes/Home.unity";
    private const int TimeoutFrames = 600;

    [UnityTest]
    public IEnumerator EnterMap_LoadsThroughNavigatorReturnsIntentAndUnloads()
    {
        yield return RunAction(
            "EnterMapButton",
            "Home selected action 'OpenMap'. A future GameSystem will map this action to a destination scene.");
    }

    [UnityTest]
    public IEnumerator OpenWarehouse_LoadsThroughNavigatorReturnsIntentAndUnloads()
    {
        yield return RunAction(
            "OpenWarehouseButton",
            "Home selected action 'OpenWarehouse'. A future GameSystem will map this action to a destination scene.");
    }

    [UnityTest]
    public IEnumerator ExitGame_LoadsThroughNavigatorReturnsIntentAndUnloads()
    {
        yield return RunAction(
            "ExitGameButton",
            "Home selected action 'QuitRequested'. A future GameSystem will decide whether to exit the application.");
    }

    [UnityTearDown]
    public IEnumerator TearDown()
    {
        foreach (var bootstrapper in Object.FindObjectsByType<Bootstrapper>())
        {
            Object.Destroy(bootstrapper.gameObject);
        }

        yield return null;
    }

    private static IEnumerator RunAction(string buttonName, string expectedLog)
    {
        yield return LoadBootstrapAndWaitForHome();
        var scene = SceneManager.GetSceneByPath(HomePath);
        Assert.That(Find<Text>(scene, "TitleText").text, Is.EqualTo("InkStone"));
        Assert.That(Find<Text>(scene, "SubtitleText").text,
            Is.EqualTo("从一块原石开始，完成属于你的端砚。"));
        Assert.That(Find<Text>(scene, "InstructionsText").text,
            Is.EqualTo("Choose what you want to do next."));
        yield return ClickAndWaitForLogAndUnload(Find<Button>(scene, buttonName), expectedLog);
    }

    private static IEnumerator LoadBootstrapAndWaitForHome()
    {
        StartIsolatedDemo<HomeDemoInstaller>();
        for (var frame = 0; frame < TimeoutFrames; frame++)
        {
            var scene = SceneManager.GetSceneByPath(HomePath);
            if (scene.IsValid() && scene.isLoaded)
            {
                var roots = scene.GetRootGameObjects()
                    .SelectMany(root => root.GetComponentsInChildren<HomeSceneRoot>(true)).ToArray();
                var title = scene.GetRootGameObjects()
                    .SelectMany(root => root.GetComponentsInChildren<Text>(true))
                    .SingleOrDefault(text => text.gameObject.name == "TitleText");
                if (roots.Length == 1 && title != null && title.text == "InkStone")
                {
                    yield break;
                }
            }

            yield return null;
        }

        Assert.Fail("Home scene was not additively loaded by Navigator within the timeout.");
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

    private static IEnumerator ClickAndWaitForLogAndUnload(Button button, string expectedLog)
    {
        var received = false;
        void Capture(string condition, string stackTrace, LogType type)
        {
            if (type == LogType.Log && condition == expectedLog)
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

        Assert.That(received, Is.True, expectedLog);
        for (var frame = 0; frame < TimeoutFrames; frame++)
        {
            var scene = SceneManager.GetSceneByPath(HomePath);
            if (!scene.IsValid() || !scene.isLoaded)
            {
                yield break;
            }

            yield return null;
        }

        Assert.Fail("Home scene was not unloaded by Navigator within the timeout.");
    }

    private static T Find<T>(Scene scene, string name) where T : Component => scene.GetRootGameObjects()
        .SelectMany(root => root.GetComponentsInChildren<T>(true))
        .Single(component => component.gameObject.name == name);
}
}