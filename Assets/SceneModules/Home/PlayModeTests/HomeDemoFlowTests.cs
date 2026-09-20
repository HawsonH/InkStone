using System.Collections;
using System.Linq;
using System.Threading.Tasks;
using InkStone.Global.Contracts.Navigation;
using InkStone.Global.Runtime.Navigation;
using InkStone.SceneModules.Home.Contracts;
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
    public IEnumerator EnterMap_NavigatesThroughRealSceneRootAndReturnsResult() =>
        RunAction("EnterMapButton", HomeAction.OpenMap);

    [UnityTest]
    public IEnumerator OpenWarehouse_NavigatesThroughRealSceneRootAndReturnsResult() =>
        RunAction("OpenWarehouseButton", HomeAction.OpenWarehouse);

    [UnityTest]
    public IEnumerator ExitGame_NavigatesThroughRealSceneRootAndReturnsResult() =>
        RunAction("ExitGameButton", HomeAction.QuitRequested);

    private static IEnumerator RunAction(
        string buttonName,
        HomeAction expectedAction)
    {
        var navigation = Navigate(new HomeRequest(12, 20, 88, 3));
        yield return WaitForSceneRoot();

        var scene = SceneManager.GetSceneByPath(HomePath);
        Assert.That(Find<Text>(scene, "TitleText").text, Is.EqualTo("InkStone"));
        Assert.That(Find<Text>(scene, "SubtitleText").text,
            Is.EqualTo("体力：12/20　铜钱：88　待办订单：3"));
        Find<Button>(scene, buttonName).onClick.Invoke();

        yield return WaitForTask(navigation);
        Assert.That(navigation.IsFaulted, Is.False, navigation.Exception?.ToString());
        Assert.That(navigation.Result.Action, Is.EqualTo(expectedAction));
        AssertSceneUnloaded();
    }

    [UnityTearDown]
    public IEnumerator TearDown()
    {
        var scene = SceneManager.GetSceneByPath(HomePath);
        if (scene.IsValid() && scene.isLoaded) yield return SceneManager.UnloadSceneAsync(scene);
    }

    private static Task<HomeResult> Navigate(HomeRequest request)
    {
        var registrations = new SceneRegistrationRegistry();
        registrations.Register(new SceneRegistration(HomeSceneId.Value, HomePath));
        var logger = new UnitySceneModuleLogger();
        var navigator = new SceneNavigator(registrations, new SceneManagerSceneLoader(),
            new DefaultSceneModuleScopeFactory(logger), logger);
        return navigator.NavigateAsync<HomeRequest, HomeResult>(HomeSceneId.Value, request);
    }

    private static IEnumerator WaitForSceneRoot()
    {
        for (var frame = 0; frame < TimeoutFrames; frame++)
        {
            var scene = SceneManager.GetSceneByPath(HomePath);
            if (scene.IsValid() && scene.isLoaded)
            {
                var title = scene.GetRootGameObjects()
                    .SelectMany(root => root.GetComponentsInChildren<Text>(true))
                    .SingleOrDefault(text => text.gameObject.name == "TitleText");
                if (title != null && title.text == "InkStone") yield break;
            }
            yield return null;
        }
        Assert.Fail("Home scene was not initialized through SceneNavigator within the timeout.");
    }

    private static IEnumerator WaitForTask(Task task)
    {
        for (var frame = 0; frame < TimeoutFrames && !task.IsCompleted; frame++) yield return null;
        Assert.That(task.IsCompleted, Is.True, "Navigation did not complete within the timeout.");
    }

    private static void AssertSceneUnloaded()
    {
        var scene = SceneManager.GetSceneByPath(HomePath);
        Assert.That(!scene.IsValid() || !scene.isLoaded, Is.True,
            "SceneNavigator must unload Home after receiving its result.");
    }

    private static T Find<T>(Scene scene, string name) where T : Component => scene.GetRootGameObjects()
        .SelectMany(root => root.GetComponentsInChildren<T>(true))
        .Single(component => component.gameObject.name == name);
}
}