using System;
using System.Linq;
using System.Collections.Generic;
using System.Threading;
using System.IO;
using InkStone.Feedback.Editor;
using InkStone.Global.Contracts.Feedback;
using InkStone.Global.Contracts.Navigation;
using InkStone.Global.Runtime.Navigation;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace InkStone.Feedback.Tests
{
    public sealed class FeedbackTests
    {
        private static FeedbackCueSettings Settings(FeedbackCue cue, int priority = 1, float interval = .08f) =>
            new FeedbackCueSettings { Cue = cue, AndroidPreset = 4, MinimumInterval = interval, HapticPriority = priority };

        [TestCase(FeedbackCue.CarvingContact, .08f)]
        [TestCase(FeedbackCue.PolishingContact, .12f)]
        [TestCase(FeedbackCue.WaxingContact, .18f)]
        public void ContactCannotExceedConfiguredRate(FeedbackCue cue, float interval)
        {
            var arbiter = new HapticArbiter();
            var settings = Settings(cue, 1, interval);
            arbiter.Request(settings, 1f, () => true);
            Assert.That(arbiter.TryTake(1f, out _, out _), Is.True);
            arbiter.Request(settings, 1f + interval - .001f, () => true);
            Assert.That(arbiter.TryTake(1f + interval - .001f, out _, out _), Is.False);
            arbiter.Request(settings, 1f + interval + .001f, () => true);
            Assert.That(arbiter.TryTake(1f + interval + .001f, out _, out _), Is.True);
        }

        [Test]
        public void CompletionWinsOnePulseAndSuppressesContactAfterward()
        {
            var arbiter = new HapticArbiter();
            var impact = Settings(FeedbackCue.MiningHit, 2);
            var complete = Settings(FeedbackCue.MiningBreak, 5);
            arbiter.Request(impact, 1f, () => true);
            arbiter.Request(complete, 1f, () => true);
            Assert.That(arbiter.TryTake(1f, out var selected, out _), Is.True);
            Assert.That(selected.Cue, Is.EqualTo(FeedbackCue.MiningBreak));
            Assert.That(arbiter.TryTake(1f, out _, out _), Is.False);
            arbiter.Request(impact, 1.1f, () => true);
            Assert.That(arbiter.TryTake(1.1f, out _, out _), Is.False);
        }

        [Test]
        public void ExpiredScopeAndClearedQueueNeverReplay()
        {
            var arbiter = new HapticArbiter();
            var alive = true;
            arbiter.Request(Settings(FeedbackCue.MiningHit), 1f, () => alive);
            alive = false;
            Assert.That(arbiter.TryTake(1f, out _, out _), Is.False);
            arbiter.Request(Settings(FeedbackCue.MiningHit), 1f, () => true);
            arbiter.Clear();
            Assert.That(arbiter.TryTake(2f, out _, out _), Is.False);
        }

        [Test]
        public void DenseContactSamplesCannotCrowdOutCompletion()
        {
            var arbiter = new HapticArbiter();
            var contact = Settings(FeedbackCue.CarvingContact);
            for (var i = 0; i < 200; i++) arbiter.Request(contact, 1f, () => true);
            arbiter.Request(Settings(FeedbackCue.StageComplete, 5), 1f, () => true);
            Assert.That(arbiter.TryTake(1f, out var pulse, out _), Is.True);
            Assert.That(pulse.Cue, Is.EqualTo(FeedbackCue.StageComplete));
            Assert.That(arbiter.TryTake(1f, out _, out _), Is.False);
        }

        [Test]
        public void SceneScopeOwnsItsFeedbackAndLegacyContextHasNoOpFeedback()
        {
            var factory = new TestFeedbackFactory();
            var scope = new DefaultSceneModuleScopeFactory(new SilentLogger(), factory).CreateScope();
            var context = scope.CreateContext(new SceneId("module.test"), CancellationToken.None);
            Assert.That(context.Feedback, Is.SameAs(factory.Handle));
            scope.Dispose();
            Assert.That(factory.Handle.Disposed, Is.True);
            var legacy = new SceneModuleContext(new SceneId("module.test"), CancellationToken.None, new SilentLogger());
            Assert.DoesNotThrow(() => { legacy.Feedback.Play(FeedbackCue.MiningHit); legacy.Feedback.StopContact(); });
        }

        [Test]
        public void AudioAssetsAndSeparateContactClipsAreComplete()
        {
            FeedbackAssetInstaller.Validate();
            var profile = AssetDatabase.LoadAssetAtPath<FeedbackProfile>(FeedbackAssetInstaller.ProfilePath);
            Assert.That(profile.Find(FeedbackCue.CarvingContact).Clip, Is.Not.SameAs(profile.Find(FeedbackCue.PolishingContact).Clip));
            Assert.That(profile.Find(FeedbackCue.PolishingContact).Clip, Is.Not.SameAs(profile.Find(FeedbackCue.WaxingContact).Clip));
            Assert.That(profile.Find(FeedbackCue.Button).AndroidPreset, Is.EqualTo(-1));
            Assert.That(GameFeedbackController.Decibels(0f), Is.EqualTo(-80f));
            Assert.That(GameFeedbackController.Decibels(.5f), Is.EqualTo(-6.0206f).Within(.001f));
        }

        [Test]
        public void BootstrapValidation_RejectsUnboundProfileWithoutRepairingIt()
        {
            var scene = EditorSceneManager.OpenPreviewScene("Assets/Bootstrap/Scenes/Bootstrap.unity");
            try
            {
                var controller = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<GameFeedbackController>(true)).Single();
                var data = new SerializedObject(controller);
                data.FindProperty("profile").objectReferenceValue = null;
                data.ApplyModifiedPropertiesWithoutUndo();
                Assert.Throws<InvalidOperationException>(() => FeedbackAssetInstaller.ValidateBootstrap(scene,
                    AssetDatabase.LoadAssetAtPath<FeedbackProfile>(FeedbackAssetInstaller.ProfilePath),
                    AssetDatabase.LoadAssetAtPath<UnityEngine.Audio.AudioMixer>(FeedbackAssetInstaller.MixerPath)));
                data.Update();
                Assert.That(data.FindProperty("profile").objectReferenceValue, Is.Null);
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }

        [Test]
        public void StaticScenesHaveOneBootstrapListenerAndAuthoredHapticsToggle()
        {
            foreach (var entry in EditorBuildSettings.scenes.Where(item => item.enabled))
            {
                var scene = EditorSceneManager.OpenScene(entry.path, OpenSceneMode.Single);
                var roots = scene.GetRootGameObjects();
                var count = roots.SelectMany(root => root.GetComponentsInChildren<AudioListener>(true)).Count();
                Assert.That(count, Is.EqualTo(entry.path.Contains("Bootstrap") ? 1 : 0), entry.path);
                if (!entry.path.EndsWith("/Settings.unity")) continue;
                var toggle = roots.SelectMany(root => root.GetComponentsInChildren<Toggle>(true)).Single(item => item.name == "HapticsToggle");
                Assert.That(toggle.group, Is.Null);
                Assert.That(toggle.graphic, Is.Not.Null);
                var text = roots.SelectMany(root => root.GetComponentsInChildren<Text>(true)).Single(item => item.name == "HapticsLabel");
                Assert.That(text.GetComponent<InkStone.Shared.LocalizedText>().Key, Is.EqualTo("震动"));
            }
        }

        [Test]
        public void RepairRetainsAuthoredTransformsAndExistingProfile()
        {
            const string folder = "Assets/__FeedbackRepairTests";
            var sources = EditorBuildSettings.scenes.Where(item => item.enabled).Select(item => item.path).ToArray();
            var originals = sources.ToDictionary(path => path, File.ReadAllBytes);
            var profile = AssetDatabase.LoadAssetAtPath<FeedbackProfile>(FeedbackAssetInstaller.ProfilePath);
            var mixer = AssetDatabase.LoadAssetAtPath<UnityEngine.Audio.AudioMixer>(FeedbackAssetInstaller.MixerPath);
            var json = JsonUtility.ToJson(profile);
            Assert.That(AssetDatabase.IsValidFolder(folder), Is.False, "Do not overwrite an existing test folder.");
            AssetDatabase.CreateFolder("Assets", "__FeedbackRepairTests");
            try
            {
                foreach (var path in sources)
                {
                    var copy = folder + "/" + Path.GetFileName(path);
                    Assert.That(AssetDatabase.CopyAsset(path, copy), Is.True);
                    var scene = EditorSceneManager.OpenScene(copy);
                    var before = LayoutSnapshot(scene);
                    FeedbackAssetInstaller.RepairScene(scene, path.Contains("/Bootstrap/"), profile, mixer);
                    EditorSceneManager.SaveScene(scene);
                    Assert.That(LayoutSnapshot(scene), Is.EqualTo(before), path);
                    var first = File.ReadAllBytes(copy);
                    FeedbackAssetInstaller.RepairScene(scene, path.Contains("/Bootstrap/"), profile, mixer);
                    EditorSceneManager.SaveScene(scene);
                    CollectionAssert.AreEqual(first, File.ReadAllBytes(copy), "Repair must be idempotent: " + path);
                }
                Assert.That(JsonUtility.ToJson(profile), Is.EqualTo(json));
            }
            finally
            {
                EditorSceneManager.OpenScene("Assets/Bootstrap/Scenes/Bootstrap.unity");
                AssetDatabase.DeleteAsset(folder);
                foreach (var pair in originals) CollectionAssert.AreEqual(pair.Value, File.ReadAllBytes(pair.Key), pair.Key);
            }
        }

        private static string LayoutSnapshot(UnityEngine.SceneManagement.Scene scene)
        {
                var records = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<Transform>(true)).Select(item =>
                {
                    var path = item.name;
                    for (var parent = item.parent; parent != null; parent = parent.parent) path = parent.name + "/" + path;
                    var value = path + "|" + item.localPosition.ToString("R") + "|" + item.localRotation.ToString("R") + "|" + item.localScale.ToString("R");
                    if (item is RectTransform rect) value += "|" + rect.anchorMin.ToString("R") + "|" + rect.anchorMax.ToString("R") + "|" + rect.pivot.ToString("R") + "|" + rect.sizeDelta.ToString("R");
                    return value;
                }).OrderBy(value => value);
                return string.Join("\n", records);
        }

        private sealed class TestFeedbackFactory : ISceneFeedbackFactory
        {
            public readonly TestFeedback Handle = new TestFeedback();
            public ISceneFeedback CreateFeedback(CancellationToken cancellationToken) => Handle;
        }
        private sealed class TestFeedback : ISceneFeedback
        {
            public bool Disposed;
            public void Play(FeedbackCue cue) { }
            public void ReportContact(FeedbackCue cue) { }
            public void StopContact() { }
            public void Dispose() => Disposed = true;
        }
        private sealed class SilentLogger : ISceneModuleLogger
        {
            public void Info(SceneId sceneId, string message) { }
            public void Error(SceneId sceneId, string message, Exception exception) { }
        }
    }
}
