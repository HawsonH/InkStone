using System.Collections;
using System.Linq;
using System.Threading.Tasks;
using InkStone.Global.Contracts.Navigation;
using InkStone.Global.Runtime.Navigation;
using InkStone.SceneModules.Home.Contracts;
using InkStone.Shared;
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
        public IEnumerator Workshop_NavigatesThroughRealSceneRootAndReturnsResult() =>
            RunAction("WorkshopButton", HomeAction.OpenWorkshop);

        [UnityTest]
        public IEnumerator Warehouse_NavigatesThroughRealSceneRootAndReturnsResult() =>
            RunAction("WarehouseButton", HomeAction.OpenWarehouse);

        [UnityTest]
        public IEnumerator V04Layout_StaysClearOnPortraitAndLongScreen()
        {
            yield return VerifyLayoutAtResolution(1080, 1920);
            yield return VerifyLayoutAtResolution(1080, 2400);
        }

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

        [UnityTest]
        public IEnumerator HomeLayout_RemainsStableAcrossIdleFramesAndCoverRefresh()
        {
            var navigation = Navigate(new HomeRequest(12, 20, 88, 3));
            yield return WaitForSceneRoot();
            for (var frame = 0; frame < 8; frame++) yield return null;
            var scene = SceneManager.GetSceneByPath(HomePath);
            var rects = scene.GetRootGameObjects().SelectMany(go => go.GetComponentsInChildren<RectTransform>(false)).ToArray();
            var positions = rects.Select(rect => rect.position).ToArray();
            var sizes = rects.Select(rect => rect.rect.size).ToArray();
            var cover = Find<Image>(scene, "Background").GetComponent<FullscreenCoverImage>();
            for (var frame = 0; frame < 120; frame++)
            {
                cover.Refresh();
                yield return null;
                for (var index = 0; index < rects.Length; index++)
                {
                    Assert.That(Vector3.Distance(rects[index].position, positions[index]), Is.LessThan(.01f), rects[index].name);
                    Assert.That(Vector2.Distance(rects[index].rect.size, sizes[index]), Is.LessThan(.01f), rects[index].name);
                }
            }
            Find<Button>(scene, "WarehouseButton").onClick.Invoke();
            yield return WaitForTask(navigation);
        }

        private static IEnumerator VerifyLayoutAtResolution(int width, int height)
        {
            Screen.SetResolution(width, height, false);
            var navigation = Navigate(new HomeRequest(12, 20, 88, 3));
            yield return WaitForSceneRoot();
            yield return null;

            var scene = SceneManager.GetSceneByPath(HomePath);
            var canvas = scene.GetRootGameObjects()
                .SelectMany(owner => owner.GetComponentsInChildren<Canvas>(true))
                .Single(value => value.name == "HomeCanvas");
            var safeArea = canvas.GetComponent<InkStone.Shared.UI.ResponsivePageLayout>().Content;
            Assert.That(safeArea.Find("TopStatusRow").gameObject.activeInHierarchy, Is.True);
            Assert.That(safeArea.Find("TopActionColumn").gameObject.activeInHierarchy, Is.True);
            Assert.That(safeArea.Find("BottomNavigationRow").gameObject.activeInHierarchy, Is.True);
            Assert.That(canvas.transform.Find("Background").GetComponent<Image>().sprite, Is.Not.Null);
            Assert.That(
                canvas.transform.Find("Background").GetComponent<FullscreenCoverImage>(),
                Is.Not.Null);
            Assert.That(
                safeArea.Find("TopStatusRow").GetComponent<RectTransform>().anchoredPosition.y,
                Is.LessThan(0f));
            Assert.That(
                safeArea.Find("BottomNavigationRow").GetComponent<RectTransform>().anchoredPosition.y,
                Is.GreaterThan(0f));

            Find<Button>(scene, "WarehouseButton").onClick.Invoke();
            yield return WaitForTask(navigation);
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
                    yield return null;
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
