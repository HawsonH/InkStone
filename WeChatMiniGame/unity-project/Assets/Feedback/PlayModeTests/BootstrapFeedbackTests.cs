#if UNITY_EDITOR
using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace InkStone.Feedback.PlayModeTests
{
    public sealed class BootstrapFeedbackTests : InputTestFixture
    {
        private GameObject owner;
        private Mouse mouse;

        [UnitySetUp]
        public IEnumerator Isolate()
        {
            Time.timeScale = 1;
            var scenes = Enumerable.Range(0, SceneManager.sceneCount).Select(SceneManager.GetSceneAt).ToArray();
            var host = SceneManager.GetSceneByName("Bootstrap");
            if (!host.IsValid()) host = SceneManager.CreateScene("Bootstrap");
            SceneManager.SetActiveScene(host);
            foreach (var root in host.GetRootGameObjects()) Object.Destroy(root);
            foreach (var controller in Object.FindObjectsByType<GameFeedbackController>(FindObjectsSortMode.None)) Object.Destroy(controller.gameObject);
            yield return null;
            foreach (var scene in scenes) if (scene.isLoaded && scene != host) yield return SceneManager.UnloadSceneAsync(scene);
        }

        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            if (owner != null) Object.Destroy(owner);
            mouse = null;
            yield return null;
        }

        private GameObject CloneFormalBootstrap()
        {
            var scene = EditorSceneManager.OpenPreviewScene("Assets/Bootstrap/Scenes/Bootstrap.unity");
            try
            {
                var source = scene.GetRootGameObjects().Single(r => r.GetComponents<MonoBehaviour>().Any(c => c != null && c.GetType().Name == "Bootstrapper"));
                source.SetActive(false);
                var clone = Object.Instantiate(source);
                SceneManager.MoveGameObjectToScene(clone, SceneManager.GetActiveScene());
                // Use the real composition and assets, but never the player's save directory.
                var installer = clone.GetComponents<MonoBehaviour>().Single(c => c.GetType().Name == "GameFlowInstaller");
                installer.GetType().GetField("_saveDirectoryName", BindingFlags.Instance | BindingFlags.NonPublic)
                    .SetValue(installer, "TestResults-Bootstrap-" + Guid.NewGuid().ToString("N"));
                clone.SetActive(true);
                return clone;
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }

        [UnityTest]
        public IEnumerator FormalComposition_InitializesFeedbackAndExactlyOneListener()
        {
            owner = CloneFormalBootstrap();
            var deadline = Time.realtimeSinceStartup + 20f;
            var controller = owner.GetComponent<GameFeedbackController>();
            var ready = typeof(GameFeedbackController).GetField("_ready", BindingFlags.Instance | BindingFlags.NonPublic);
            while (!(bool)ready.GetValue(controller) && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.That((bool)ready.GetValue(controller), Is.True);
            Assert.That(Object.FindObjectsByType<AudioListener>(FindObjectsSortMode.None), Has.Length.EqualTo(1));
            Assert.That(owner.GetComponentsInChildren<AudioSource>().Single(a => a.name == "Music").clip, Is.Not.Null);
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator DestroyWhileStarting_TreatsCancellationAsNormal()
        {
            owner = CloneFormalBootstrap();
            yield return null;
            Object.Destroy(owner);
            owner = null;
            yield return null;
            yield return new WaitForSecondsRealtime(.25f);
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator RepeatedSettingsCancellation_RestoresTheRealHomeInput()
        {
            owner = CloneFormalBootstrap();
            yield return Until(() => SceneManager.GetSceneByName("Home").isLoaded);
            yield return null;
            yield return null;
            Canvas.ForceUpdateCanvases();
            mouse = InputSystem.AddDevice<Mouse>();
            for (var round = 0; round < 3; round++)
            {
                var home = SceneManager.GetSceneByName("Home");
                var launcher = home.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Button>()).Single(b => b.name == "SettingsButton");
                yield return Click(launcher);
                yield return Until(() => SceneManager.GetSceneByName("Settings").isLoaded);
                Assert.That(Time.timeScale, Is.Zero);
                Assert.That(home.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<UnityEngine.EventSystems.EventSystem>()).All(e => !e.enabled), Is.True);
                var settings = SceneManager.GetSceneByName("Settings");
                var back = settings.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Button>()).Single(b => b.name == "BackButton");
                yield return Click(back);
                yield return Until(() => !SceneManager.GetSceneByName("Settings").isLoaded && Time.timeScale > 0);
                Assert.That(launcher.interactable, Is.True);
                Assert.That(home.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<UnityEngine.EventSystems.EventSystem>()).All(e => e.enabled), Is.True);
            }
            LogAssert.NoUnexpectedReceived();
        }

        private IEnumerator Click(Button button)
        {
            var canvas = button.GetComponentInParent<Canvas>();
            var position = RectTransformUtility.WorldToScreenPoint(canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera, button.transform.position);
            InputSystem.QueueStateEvent(mouse, new MouseState { position = position });
            InputSystem.Update();
            yield return null;
            InputSystem.QueueStateEvent(mouse, new MouseState { position = position, buttons = 1 });
            InputSystem.Update();
            yield return null;
            InputSystem.QueueStateEvent(mouse, new MouseState { position = position });
            InputSystem.Update();
            yield return null;
        }

        private static IEnumerator Until(Func<bool> condition)
        {
            var deadline = Time.realtimeSinceStartup + 20;
            while (!condition() && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.That(condition(), Is.True, "Real navigation did not complete before the deadline.");
        }
    }
}
#endif
