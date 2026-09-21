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
        public IEnumerator Order_NavigatesThroughRealSceneRootAndReturnsResult() =>
            RunAction("OrderButton", HomeAction.OpenOrders);

        [UnityTest]
        public IEnumerator Map_NavigatesThroughRealSceneRootAndReturnsResult() =>
            RunAction("MapButton", HomeAction.OpenMap);

        [UnityTest]
        public IEnumerator Market_NavigatesThroughRealSceneRootAndReturnsResult() =>
            RunAction("MarketButton", HomeAction.OpenShop);

        [UnityTest]
        public IEnumerator Warehouse_NavigatesThroughRealSceneRootAndReturnsResult() =>
            RunAction("WarehouseButton", HomeAction.OpenWarehouse);

        private static IEnumerator RunAction(string buttonName, HomeAction expectedAction)
        {
            var navigation = Navigate(new HomeRequest(12, 20, 88, 3));
            yield return WaitForSceneRoot();

            var scene = SceneManager.GetSceneByPath(HomePath);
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
            if (scene.IsValid() && scene.isLoaded)
            {
                yield return SceneManager.UnloadSceneAsync(scene);
            }
        }

        private static Task<HomeResult> Navigate(HomeRequest request)
        {
            var registrations = new SceneRegistrationRegistry();
            registrations.Register(new SceneRegistration(HomeSceneId.Value, HomePath));
            var logger = new UnitySceneModuleLogger();
            var navigator = new SceneNavigator(
                registrations,
                new SceneManagerSceneLoader(),
                new DefaultSceneModuleScopeFactory(logger),
                logger);
            return navigator.NavigateAsync<HomeRequest, HomeResult>(HomeSceneId.Value, request);
        }

        private static IEnumerator WaitForSceneRoot()
        {
            for (var frame = 0; frame < TimeoutFrames; frame++)
            {
                var scene = SceneManager.GetSceneByPath(HomePath);
                if (scene.IsValid() &&
                    scene.isLoaded &&
                    scene.GetRootGameObjects()
                        .SelectMany(root => root.GetComponentsInChildren<HomeSceneRoot>(true))
                        .Any())
                {
                    yield break;
                }

                yield return null;
            }

            Assert.Fail("Home scene was not initialized through SceneNavigator within the timeout.");
        }

        private static IEnumerator WaitForTask(Task task)
        {
            for (var frame = 0; frame < TimeoutFrames && !task.IsCompleted; frame++)
            {
                yield return null;
            }

            Assert.That(task.IsCompleted, Is.True, "Navigation did not complete within the timeout.");
        }

        private static void AssertSceneUnloaded()
        {
            var scene = SceneManager.GetSceneByPath(HomePath);
            Assert.That(
                !scene.IsValid() || !scene.isLoaded,
                Is.True,
                "SceneNavigator must unload Home after receiving its result.");
        }

        private static T Find<T>(Scene scene, string name) where T : Component => scene.GetRootGameObjects()
            .SelectMany(root => root.GetComponentsInChildren<T>(true))
            .Single(component => component.gameObject.name == name);
    }
}
