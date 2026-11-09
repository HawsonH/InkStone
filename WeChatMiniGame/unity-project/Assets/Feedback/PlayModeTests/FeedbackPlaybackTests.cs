#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;
using InkStone.Global.Contracts.Feedback;
using InkStone.Global.Contracts.Localization;
using InkStone.Global.Contracts.Navigation;
using InkStone.SceneModules.Carving;
using InkStone.SceneModules.Settings;
using InkStone.SceneModules.Settings.Contracts;
using InkStone.Shared;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace InkStone.Feedback.PlayModeTests
{
    public sealed class FeedbackPlaybackTests
    {
        private GameObject _owner;
        private GameFeedbackController _controller;
        private AudioMixer _mixer;
        private FeedbackProfile _profile;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            Time.timeScale = 1f;
            var empty = SceneManager.GetSceneByName("FeedbackTestScene");
            if (!empty.IsValid()) empty = SceneManager.CreateScene("FeedbackTestScene");
            SceneManager.SetActiveScene(empty);
            var previous = Enumerable.Range(0, SceneManager.sceneCount).Select(SceneManager.GetSceneAt)
                .Where(scene => scene.path.StartsWith("Assets/SceneModules/", StringComparison.Ordinal)).ToArray();
            foreach (var scene in previous) yield return SceneManager.UnloadSceneAsync(scene);
            _profile = AssetDatabase.LoadAssetAtPath<FeedbackProfile>("Assets/Feedback/Config/GameFeedback.asset");
            _mixer = AssetDatabase.LoadAssetAtPath<AudioMixer>("Assets/Feedback/Config/GameFeedback.mixer");
            _owner = new GameObject("FeedbackTestOwner");
            _owner.SetActive(false);
            _owner.AddComponent<AudioListener>();
            _controller = _owner.AddComponent<GameFeedbackController>();
            Set(_controller, "profile", _profile);
            Set(_controller, "mixer", _mixer);
            Set(_controller, "musicOutput", _mixer.FindMatchingGroups("Music").Single());
            Set(_controller, "effectsOutput", _mixer.FindMatchingGroups("Effects").Single());
            _owner.SetActive(true);
            _controller.ApplySettings(.6f, .7f, true);
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Time.timeScale = 1f;
            LanguageState.Set(GameLanguage.ChineseSimplified);
            Object.Destroy(_owner);
            yield return null;
        }

        private AudioSource Source(string name) => _owner.GetComponentsInChildren<AudioSource>().Single(item => item.name == name);

        [UnityTest]
        public IEnumerator MusicSurvivesScopesAndVolumesAreIndependent()
        {
            var music = Source("Music");
            Assert.That(music.clip, Is.SameAs(_profile.Music));
            Assert.That(music.loop, Is.True);
            var first = _controller.CreateFeedback(CancellationToken.None);
            first.Play(FeedbackCue.MiningHit);
            yield return null;
            first.Dispose();
            var second = _controller.CreateFeedback(CancellationToken.None);
            yield return new WaitForSecondsRealtime(.1f);
            Assert.That(Source("Music"), Is.SameAs(music));
            Assert.That(music.isPlaying, Is.True);
            Assert.That(_owner.GetComponentsInChildren<AudioSource>().Length, Is.EqualTo(_profile.VoiceLimit + 2));
            _controller.ApplySettings(0f, .5f, false);
            yield return null;
            Assert.That(music.mute, Is.True);
            Assert.That(Source("ToolContact").mute, Is.False);
            Assert.That(_mixer.GetFloat("MusicVolume", out var muted), Is.True);
            Assert.That(muted, Is.EqualTo(-80f));
            _mixer.GetFloat("EffectsVolume", out var effects);
            Assert.That(effects, Is.EqualTo(GameFeedbackController.Decibels(.5f)).Within(.01f));
            _controller.ApplySettings(.5f, 0f, true);
            Assert.That(music.mute, Is.False);
            Assert.That(Source("ToolContact").mute, Is.True);
            second.Dispose();
        }

        [UnityTest]
        public IEnumerator EffectiveContactExpiresAndOverlayDropsPendingWork()
        {
            var feedback = _controller.CreateFeedback(CancellationToken.None);
            var source = Source("ToolContact");
            feedback.ReportContact(FeedbackCue.PolishingContact);
            yield return null;
            Assert.That(source.clip, Is.SameAs(_profile.Find(FeedbackCue.PolishingContact).Clip));
            Assert.That(source.isPlaying, Is.True);
            yield return new WaitForSecondsRealtime(_profile.ContactTimeout + _profile.ContactFadeSeconds + .15f);
            Assert.That(source.isPlaying, Is.False);
            feedback.ReportContact(FeedbackCue.WaxingContact);
            _controller.SetOverlayOpen(true);
            Assert.That(source.isPlaying, Is.False);
            feedback.ReportContact(FeedbackCue.CarvingContact);
            feedback.Play(FeedbackCue.StageComplete);
            yield return null;
            Assert.That(source.isPlaying, Is.False);
            Assert.That(_owner.GetComponentsInChildren<AudioSource>().Where(item => item.name.StartsWith("Effect")).All(item => !item.isPlaying), Is.True);
            _controller.SetOverlayOpen(false);
            yield return null;
            Assert.That(source.isPlaying, Is.False);
            feedback.ReportContact(FeedbackCue.WaxingContact);
            Assert.That(source.clip, Is.SameAs(_profile.Find(FeedbackCue.WaxingContact).Clip));
            feedback.Dispose();
            Assert.That(source.isPlaying, Is.False);
        }

        [UnityTest]
        public IEnumerator CancellationAndBackgroundStopContactUntilNewWork()
        {
            using var cancellation = new CancellationTokenSource();
            var feedback = _controller.CreateFeedback(cancellation.Token);
            feedback.ReportContact(FeedbackCue.CarvingContact);
            cancellation.Cancel();
            yield return new WaitForSecondsRealtime(.2f);
            Assert.That(Source("ToolContact").isPlaying, Is.False);
            feedback.ReportContact(FeedbackCue.CarvingContact);
            Assert.That(Source("ToolContact").isPlaying, Is.False);
            var next = _controller.CreateFeedback(CancellationToken.None);
            next.ReportContact(FeedbackCue.CarvingContact);
            _controller.SendMessage("OnApplicationPause", true);
            Assert.That(Source("ToolContact").isPlaying, Is.False);
            _controller.SendMessage("OnApplicationPause", false);
            yield return null;
            Assert.That(Source("ToolContact").isPlaying, Is.False);
            next.ReportContact(FeedbackCue.CarvingContact);
            Assert.That(Source("ToolContact").isPlaying, Is.True);
            next.Dispose();
        }

        [UnityTest]
        public IEnumerator ButtonFeedbackSurvivesBusinessListenerReplacement()
        {
            var buttonObject = new GameObject("TestButton", typeof(RectTransform), typeof(Image), typeof(Button), typeof(FeedbackButtonSound));
            buttonObject.transform.SetParent(_owner.transform);
            var button = buttonObject.GetComponent<Button>();
            var sound = buttonObject.GetComponent<FeedbackButtonSound>();
            var feedback = _controller.CreateFeedback(CancellationToken.None);
            sound.BindFeedback(feedback);
            button.onClick.RemoveAllListeners();
            var data = new PointerEventData(null) { button = PointerEventData.InputButton.Left };
            ExecuteEvents.Execute(buttonObject, data, ExecuteEvents.pointerDownHandler);
            ExecuteEvents.Execute(buttonObject, data, ExecuteEvents.pointerClickHandler);
            Assert.That(_owner.GetComponentsInChildren<AudioSource>().Any(source => source.isPlaying && source.clip == _profile.Find(FeedbackCue.Button).Clip), Is.True);
            feedback.Dispose();
            yield return null;
        }

        [UnityTest]
        public IEnumerator CarvingOnlyReportsNewSamplesAndStopsForRepeatedArea()
        {
            var owner = new GameObject("TraceTest");
            var trace = owner.AddComponent<CarvingTraceGameplay>();
            trace.enabled = false;
            trace.SetPath(new[] { Vector3.left, Vector3.right });
            var contacts = 0;
            var stops = 0;
            trace.EffectiveContact += () => contacts++;
            trace.ContactStopped += () => stops++;
            Invoke(trace, "BeginTrace", Vector3.left);
            Invoke(trace, "TraceSegment", new Vector3(-.8f, 0f));
            Assert.That(contacts, Is.GreaterThan(0));
            var before = contacts;
            Invoke(trace, "TraceSegment", new Vector3(-.8f, 0f));
            Assert.That(contacts, Is.EqualTo(before));
            Assert.That(stops, Is.GreaterThan(0));
            Invoke(trace, "TraceSegment", new Vector3(-.8f, 1f));
            Assert.That(contacts, Is.EqualTo(before));
            Object.Destroy(owner);
            yield return null;
        }

        [UnityTest]
        public IEnumerator SettingsHapticsLayoutIsVisibleInBothLanguages()
        {
            yield return SceneManager.LoadSceneAsync("Assets/SceneModules/Settings/Scenes/Settings.unity", LoadSceneMode.Additive);
            var scene = SceneManager.GetSceneByName("Settings");
            var root = scene.GetRootGameObjects().SelectMany(item => item.GetComponentsInChildren<SettingsSceneRoot>(true)).Single();
            var context = new SceneModuleContext(SettingsSceneId.Value, CancellationToken.None, new SilentLogger());
            root.Initialize(context);
            root.Initialize(context, new SettingsRequest(.5f, .7f));
            ((ISceneModule)root).Start();
            var cameraObject = new GameObject("SettingsCaptureCamera", typeof(Camera));
            var camera = cameraObject.GetComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(.35f, .35f, .35f);
            camera.transform.position = new Vector3(0, 0, -10);
            foreach (var canvas in scene.GetRootGameObjects().SelectMany(item => item.GetComponentsInChildren<Canvas>(true)))
            {
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = camera;
                canvas.planeDistance = 1f;
            }
            foreach (var language in new[] { GameLanguage.ChineseSimplified, GameLanguage.English })
            foreach (var height in new[] { 1920, 2400 })
            {
                LanguageState.Set(language);
                yield return null;
                Canvas.ForceUpdateCanvases();
                Capture(camera, language + "-1080x" + height, 1080, height);
            }
            Object.Destroy(cameraObject);
            root.Dispose();
            yield return SceneManager.UnloadSceneAsync(scene);
        }

        private static void Capture(Camera camera, string name, int width, int height)
        {
            var target = RenderTexture.GetTemporary(width, height, 24);
            var previous = RenderTexture.active;
            camera.targetTexture = target;
            camera.Render();
            RenderTexture.active = target;
            var image = new Texture2D(width, height, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            image.Apply();
            var pixels = image.GetPixels32();
            Assert.That(pixels.Count(pixel => pixel.r > 90 || pixel.g > 90 || pixel.b > 90), Is.GreaterThan(pixels.Length / 5));
            Directory.CreateDirectory("TestResults/Feedback");
            File.WriteAllBytes("TestResults/Feedback/Settings-" + name + ".png", image.EncodeToPNG());
            Object.Destroy(image);
            camera.targetTexture = null;
            RenderTexture.active = previous;
            RenderTexture.ReleaseTemporary(target);
        }

        private static void Set(object target, string name, object value) =>
            target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(target, value);
        private static void Invoke(object target, string name, params object[] arguments) =>
            target.GetType().GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic).Invoke(target, arguments);
        private sealed class SilentLogger : ISceneModuleLogger
        {
            public void Info(SceneId sceneId, string message) { }
            public void Error(SceneId sceneId, string message, Exception exception) { }
        }
    }
}
#endif
