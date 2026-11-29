using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using InkStone.Global.Contracts.Navigation;
using InkStone.Global.Runtime.Navigation;
using InkStone.SceneModules.MaterialSelection;
using InkStone.SceneModules.MaterialSelection.Contracts;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace InkStone.SceneModules.MaterialSelection.PlayModeTests
{
    public sealed class MaterialSelectionNavigationTests
    {
        private const string ScenePath = "Assets/SceneModules/MaterialSelection/Scenes/MaterialSelection.unity";
        private const int TimeoutFrames = 600;

        [UnityTest]
        public IEnumerator EmptyInventory_ReturnsHomeAndKeepsOtherActionsAvailable()
        {
            var navigation = Navigate(new MaterialSelectionRequest(Array.Empty<MaterialSelectionItemSnapshot>()));
            yield return WaitForRoot(navigation);
            var scene = SceneManager.GetSceneByPath(ScenePath);
            var buttons = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<Button>(true)).Where(button => button.gameObject.activeInHierarchy).ToArray();
            Assert.That(buttons.Single(button => button.name == "ConfirmButton").interactable, Is.False);
            Assert.That(buttons.Single(button => button.name == "BackButton").interactable, Is.True);
            Assert.That(buttons.Single(button => button.name == "ContinueButton").interactable, Is.True);
            buttons.Single(button => button.name == "BackButton").onClick.Invoke();
            yield return WaitForTask(navigation);
            Assert.That(navigation.Result.Outcome, Is.EqualTo(MaterialSelectionOutcome.Cancelled));
        }

        [UnityTest]
        public IEnumerator FocusedStone_IsCenteredAndConfirmsTheSameInstance()
        {
            var items = new[]
            {
                Snapshot("stone-1", "raw-stone.material.duan.rectangle", "端石一", "良品", 36),
                Snapshot("stone-2", "raw-stone.material.duan.rectangle", "端石二", "优品", 52),
                Snapshot("stone-3", "raw-stone.material.duan.rectangle", "端石三", "珍品", 68)
            };
            var navigation = Navigate(new MaterialSelectionRequest(items, items[1].StoneId));
            yield return WaitForRoot(navigation);
            var scene = SceneManager.GetSceneByPath(ScenePath);
            var carousel = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<EllipticalStoneCarousel>(true)).Single();
            Assert.That(carousel.SelectedIndex, Is.EqualTo(1));
            Assert.That(carousel.ItemViews.Count(view => view.gameObject.activeInHierarchy), Is.EqualTo(3));
            Assert.That(carousel.ItemViews.Where(view => view.gameObject.activeInHierarchy).Select(view => view.ItemIndex).Distinct().Count(), Is.EqualTo(3));
            var confirm = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<Button>(true)).Single(button => button.name == "ConfirmButton");
            Assert.That(confirm.interactable, Is.True);
            confirm.onClick.Invoke();
            yield return WaitForTask(navigation);
            Assert.That(navigation.Result.Outcome, Is.EqualTo(MaterialSelectionOutcome.Selected));
            Assert.That(navigation.Result.StoneId, Is.EqualTo(items[1].StoneId));
        }

        [UnityTest]
        public IEnumerator EllipseClickSnapsToSideStoneAndLocksConfirmDuringMotion()
        {
            var items = Enumerable.Range(0, 5).Select(index => Snapshot($"stone-{index}", "raw-stone.material.duan.rectangle", $"端石{index}", "良品", 30 + index)).ToArray();
            var navigation = Navigate(new MaterialSelectionRequest(items));
            yield return WaitForRoot(navigation);
            var scene = SceneManager.GetSceneByPath(ScenePath);
            var carousel = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<EllipticalStoneCarousel>(true)).Single();
            var confirm = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<Button>(true)).Single(button => button.name == "ConfirmButton");
            carousel.SelectFromItem(3);
            Assert.That(confirm.interactable, Is.False);
            yield return new WaitForSecondsRealtime(.35f);
            Assert.That(carousel.SelectedIndex, Is.EqualTo(3));
            Assert.That(confirm.interactable, Is.True);
            confirm.onClick.Invoke();
            yield return WaitForTask(navigation);
            Assert.That(navigation.Result.StoneId, Is.EqualTo(items[3].StoneId));
        }

        [UnityTest]
        public IEnumerator StoneSelection_RenderTextureIsNonEmptyAndSavesReferenceImage()
        {
            var items = Enumerable.Range(0, 5)
                .Select(index => Snapshot($"stone-render-{index}", "raw-stone.material.duan.rectangle", $"端石{index + 1}", "良品", 36 + index))
                .ToArray();
            var navigation = Navigate(new MaterialSelectionRequest(items, items[2].StoneId));
            yield return WaitForRoot(navigation);
            var scene = SceneManager.GetSceneByPath(ScenePath);
            var canvas = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<Canvas>(true)).Single(candidate => candidate.name == "PortraitCanvas");
            var cameraOwner = new GameObject("MaterialSelectionCaptureCamera");
            var captureCamera = cameraOwner.AddComponent<Camera>();
            var target = new RenderTexture(540, 960, 24, RenderTextureFormat.ARGB32);
            var pixels = new Texture2D(target.width, target.height, TextureFormat.RGBA32, false);
            var previousMode = canvas.renderMode;
            var previousCamera = canvas.worldCamera;
            var previousTarget = captureCamera.targetTexture;
            var previousActive = RenderTexture.active;
            try
            {
                captureCamera.clearFlags = CameraClearFlags.SolidColor;
                captureCamera.backgroundColor = Color.black;
                captureCamera.orthographic = true;
                captureCamera.targetTexture = target;
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = captureCamera;
                canvas.planeDistance = 1f;
                Canvas.ForceUpdateCanvases();
                captureCamera.Render();
                RenderTexture.active = target;
                pixels.ReadPixels(new Rect(0f, 0f, target.width, target.height), 0, 0);
                pixels.Apply();
                Directory.CreateDirectory(Path.Combine(Directory.GetCurrentDirectory(), "TestResults"));
                File.WriteAllBytes(Path.Combine(Directory.GetCurrentDirectory(), "TestResults", "material-selection-stone-selection.png"), pixels.EncodeToPNG());
                Assert.That(pixels.GetPixel(2, 2).grayscale, Is.GreaterThan(.01f));
                Assert.That(pixels.GetPixel(target.width / 2, target.height / 2).grayscale, Is.GreaterThan(.01f));
            }
            finally
            {
                canvas.renderMode = previousMode;
                canvas.worldCamera = previousCamera;
                captureCamera.targetTexture = previousTarget;
                RenderTexture.active = previousActive;
                UnityEngine.Object.Destroy(target);
                UnityEngine.Object.Destroy(pixels);
                UnityEngine.Object.Destroy(cameraOwner);
            }

            scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<Button>(true)).Single(button => button.name == "BackButton").onClick.Invoke();
            yield return WaitForTask(navigation);
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            var scene = SceneManager.GetSceneByPath(ScenePath);
            if (scene.IsValid() && scene.isLoaded) yield return SceneManager.UnloadSceneAsync(scene);
        }

        private static MaterialSelectionItemSnapshot Snapshot(string id, string contentId, string name, string grade, int score) =>
            new(id, contentId, name, grade, score);

        private static Task<MaterialSelectionResult> Navigate(MaterialSelectionRequest request)
        {
            var registrations = new SceneRegistrationRegistry();
            registrations.Register(new SceneRegistration(MaterialSelectionSceneId.Value, ScenePath));
            var logger = new UnitySceneModuleLogger();
            var navigator = new SceneNavigator(registrations, new SceneManagerSceneLoader(), new DefaultSceneModuleScopeFactory(logger), logger);
            return navigator.NavigateAsync<MaterialSelectionRequest, MaterialSelectionResult>(MaterialSelectionSceneId.Value, request);
        }

        private static IEnumerator WaitForRoot(Task navigation)
        {
            for (var frame = 0; frame < TimeoutFrames; frame++)
            {
                if (navigation.IsFaulted) Assert.Fail(navigation.Exception?.ToString());
                var scene = SceneManager.GetSceneByPath(ScenePath);
                if (scene.IsValid() && scene.isLoaded && scene.GetRootGameObjects().SelectMany(owner => owner.GetComponents<MaterialSelectionSceneRoot>()).Count() == 1)
                {
                    yield return null;
                    yield break;
                }
                yield return new WaitForSecondsRealtime(.02f);
            }
            Assert.Fail("MaterialSelection scene root was not loaded through SceneNavigator within the timeout.");
        }

        private static IEnumerator WaitForTask(Task task)
        {
            for (var frame = 0; frame < TimeoutFrames && !task.IsCompleted; frame++) yield return null;
            Assert.That(task.IsCompleted, Is.True, "Navigation did not complete within the timeout.");
        }
    }
}
