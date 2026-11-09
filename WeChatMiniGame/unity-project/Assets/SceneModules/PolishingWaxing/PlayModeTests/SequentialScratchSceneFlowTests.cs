using System.Collections;
using System.IO;
using System.Reflection;
using System.Threading;
using InkStone.Global.Contracts.Feedback;
using InkStone.Global.Contracts.Navigation;
using InkStone.GameContent.Art;
using InkStone.SceneModules.Contracts.Common;
using InkStone.SceneModules.PolishingWaxing.Contracts;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace InkStone.SceneModules.PolishingWaxing.PlayModeTests
{
    public sealed class SequentialScratchSceneFlowTests
    {
        private const string PolishingPath = "Assets/SceneModules/PolishingWaxing/Scenes/Polishing.unity";
        private const string WaxingPath = "Assets/SceneModules/PolishingWaxing/Scenes/Waxing.unity";
        private const string RectangleRawStoneId = "raw-stone.material.duan.rectangle";

        private static readonly ProcessPackage[] ProcessPackages =
        {
            new(RectangleRawStoneId, "design.plain-rectangle"),
            new(RectangleRawStoneId, "design.cloud-rectangle"),
            new(RectangleRawStoneId, "design.crane-rectangle"),
            new(RectangleRawStoneId, "design.landscape-rectangle"),
            new(RectangleRawStoneId, "design.bamboo-rectangle"),
            new("raw-stone.material.duan.bar", "design.ancient-jade-bar"),
            new("raw-stone.material.duan.bar", "design.mist-valley-bar"),
            new("raw-stone.material.duan.bar", "design.mystic-qilin-bar"),
            new("raw-stone.material.duan.bar", "design.plum-bar"),
            new("raw-stone.material.duan.bar", "design.plain-heart-bar")
        };

        [UnityTest]
        public IEnumerator FeedbackRequiresNewAreaAndUsesDifferentPolishWaxCues()
        {
            foreach (var path in new[] { PolishingPath, WaxingPath })
            {
                yield return LoadAndPrepare(path);
                var root = Object.FindAnyObjectByType<SequentialScratchSceneRoot>();
                var recorder = new RecordingFeedback();
                SetField(root, "context", new SceneModuleContext(
                    path == PolishingPath ? PolishingSceneId.Value : WaxingSceneId.Value,
                    CancellationToken.None, new SilentLogger(), recorder));
                SetField(root, "brushRadius", 1f);
                var valid = GetField<bool[]>(root, "validSamples");
                var index = System.Array.FindIndex(valid, sample => sample);
                Assert.That(index, Is.GreaterThanOrEqualTo(0));
                var width = GetField<int>(root, "runtimeWidth");
                var point = new Vector2(index % width, index / width);
                Invoke(root, "EraseSegment", point, point);
                Assert.That(recorder.Contacts, Is.EqualTo(1));
                Assert.That(recorder.LastCue, Is.EqualTo(path == PolishingPath ? FeedbackCue.PolishingContact : FeedbackCue.WaxingContact));
                Invoke(root, "EraseSegment", point, point);
                Assert.That(recorder.Contacts, Is.EqualTo(1), "Already processed pixels must be silent.");
                Invoke(root, "EraseSegment", new Vector2(-100, -100), new Vector2(-100, -100));
                Assert.That(recorder.Contacts, Is.EqualTo(1));
                Assert.That(recorder.Stops, Is.GreaterThan(0));
            }
        }

        private sealed class RecordingFeedback : ISceneFeedback
        {
            public int Contacts;
            public int Stops;
            public FeedbackCue LastCue;
            public void Play(FeedbackCue cue) { }
            public void ReportContact(FeedbackCue cue) { Contacts++; LastCue = cue; }
            public void StopContact() => Stops++;
            public void Dispose() { }
        }

        [UnityTest]
        public IEnumerator ScratchCanvas_UsesOneCoordinateSpaceAndKeepsAlphaCentered()
        {
            foreach (var path in new[] { PolishingPath, WaxingPath })
            {
                yield return LoadAndPrepare(path);
                var root = Object.FindAnyObjectByType<SequentialScratchSceneRoot>();
                var surface = GetField<RectTransform>(root, "scratchSurface");
                var area = GetField<RectTransform>(root, "stoneWorkArea");
                area.localScale = new Vector3(.83f, 1.12f, 1f);
                surface.pivot = new Vector2(.3f, .65f);
                Invoke(root, "FitScratchSurfaceToSource");
                var alpha = GetField<RectInt>(root, "referenceAlphaBounds");
                var width = GetField<int>(root, "runtimeWidth");
                var height = GetField<int>(root, "runtimeHeight");
                var visibleCenter = surface.TransformPoint(new Vector3(
                    (alpha.center.x / width - surface.pivot.x) * surface.rect.width,
                    (alpha.center.y / height - surface.pivot.y) * surface.rect.height, 0f));
                var expectedCenter = area.TransformPoint(area.rect.center);
                Assert.That(Vector2.Distance(visibleCenter, expectedCenter), Is.LessThan(.01f), path);
                var position = surface.position;
                var size = surface.rect.size;
                for (var frame = 0; frame < 8; frame++)
                {
                    Invoke(root, "FitScratchSurfaceToSource");
                    yield return null;
                    Assert.That(Vector3.Distance(surface.position, position), Is.LessThan(.01f), path);
                    Assert.That(Vector2.Distance(surface.rect.size, size), Is.LessThan(.01f), path);
                }
            }
        }

        private sealed class SilentLogger : ISceneModuleLogger
        {
            public void Info(SceneId sceneId, string message) { }
            public void Error(SceneId sceneId, string message, System.Exception exception) { }
        }

        [UnityTest]
        public IEnumerator Polishing_UnlocksLayersInOrderAndSubmitsFixedCompatibilityScoreOnce()
        {
            yield return LoadAndPrepare(PolishingPath);
            var root = Object.FindAnyObjectByType<SequentialScratchSceneRoot>();
            var stone = GetField<Image>(root, "stoneImage");

            yield return CompleteOneLayer(root, 1);
            Assert.That(stone.gameObject.activeSelf, Is.True);
            Assert.That(stone.color.a, Is.EqualTo(1f).Within(.001f));

            yield return CompleteOneLayer(root, 2);

            Assert.That(root.Completion.IsCompleted, Is.True);
            var result = root.Completion.Result;
            Assert.That(result.Outcome, Is.EqualTo(PolishingWaxingOutcome.Succeeded));
            Assert.That(result.PolishingScore, Is.EqualTo(100));
            Assert.That(result.WaxingScore, Is.Null);
            Assert.That(stone.gameObject.activeSelf, Is.True);
            Assert.That(stone.color.a, Is.EqualTo(1f).Within(.001f));
        }

        [UnityTest]
        public IEnumerator Waxing_CompletesAfterThirdLayerAndSubmitsFixedCompatibilityScoreOnce()
        {
            yield return LoadAndPrepare(WaxingPath);
            var root = Object.FindAnyObjectByType<SequentialScratchSceneRoot>();

            yield return CompleteOneLayer(root, 1);
            yield return CompleteOneLayer(root, 2);

            var result = root.Completion.Result;
            Assert.That(result.Outcome, Is.EqualTo(PolishingWaxingOutcome.Succeeded));
            Assert.That(result.PolishingScore, Is.Null);
            Assert.That(result.WaxingScore, Is.EqualTo(100));
        }

        [UnityTest]
        public IEnumerator ReturnCancelsAndReloadStartsFromFirstLayer()
        {
            yield return LoadAndPrepare(WaxingPath);
            var root = Object.FindAnyObjectByType<SequentialScratchSceneRoot>();
            yield return CompleteOneLayer(root, 1);
            GetField<Button>(root, "returnButton").onClick.Invoke();
            Assert.That(root.Completion.Result.Outcome, Is.EqualTo(PolishingWaxingOutcome.Cancelled));

            yield return LoadAndPrepare(WaxingPath);
            root = Object.FindAnyObjectByType<SequentialScratchSceneRoot>();
            Assert.That(root.ActiveLayerIndex, Is.Zero);
            Assert.That(root.ActiveLayerProgress, Is.Zero);
        }

        [UnityTest]
        public IEnumerator ScratchStamp_ReplacesOnlyTouchedPixelsWithTheNextAuthoredImage()
        {
            yield return LoadAndPrepare(PolishingPath);
            var root = Object.FindAnyObjectByType<SequentialScratchSceneRoot>();
            SetField(root, "brushRadius", 1f);
            var states = GetField<Color32[][]>(root, "statePixels");
            var working = GetField<Color32[]>(root, "workingPixels");
            var valid = GetField<bool[]>(root, "validSamples");
            var width = GetField<int>(root, "runtimeWidth");
            var targetIndex = -1;
            var untouchedIndex = -1;
            for (var index = 0; index < valid.Length; index++)
            {
                if (!valid[index]) continue;
                if (targetIndex < 0 && !states[0][index].Equals(states[1][index]))
                {
                    targetIndex = index;
                    continue;
                }
                if (targetIndex >= 0 && Mathf.Abs(index % width - targetIndex % width) > 20 &&
                    Mathf.Abs(index / width - targetIndex / width) > 20)
                {
                    untouchedIndex = index;
                    break;
                }
            }

            Assert.That(targetIndex, Is.GreaterThanOrEqualTo(0));
            Assert.That(untouchedIndex, Is.GreaterThanOrEqualTo(0));
            var untouchedBefore = working[untouchedIndex];
            Invoke(root, "StampBrush", new Vector2(targetIndex % width, targetIndex / width));

            Assert.That(working[targetIndex], Is.EqualTo(states[1][targetIndex]),
                "A scratched pixel must come from the next authored process image.");
            Assert.That(working[untouchedIndex], Is.EqualTo(untouchedBefore),
                "Pixels outside the tool must remain in the current authored image.");
        }

        [UnityTest]
        public IEnumerator EveryDesign_ResolvesMatchingAuthoredProcessFramesFromRequest()
        {
            yield return AssertResolvedFrames(PolishingPath, ProcessVisualStage.Polishing);
            yield return AssertResolvedFrames(WaxingPath, ProcessVisualStage.Waxing);
        }

        [UnityTest]
        public IEnumerator EveryRegisteredPackage_CompletesItsExactPolishingAndWaxingSequences()
        {
            foreach (var package in ProcessPackages)
            {
                yield return CompleteSequence(
                    PolishingPath,
                    ProductionStep.Polishing,
                    ProcessVisualStage.Polishing,
                    package);
                yield return CompleteSequence(
                    WaxingPath,
                    ProductionStep.Waxing,
                    ProcessVisualStage.Waxing,
                    package);
            }
        }

        [UnityTest]
        public IEnumerator VisualCapture_PolishingShowsLargeStoneAndVisibleOverallProgress()
        {
            // Batch mode still has a graphics device in the CI invocation for this project. Capture by
            // explicitly rendering to a RenderTexture; this deliberately does not rely on frame-end hooks.
            Screen.SetResolution(1080, 1920, false);
            yield return LoadAndPrepare(PolishingPath);
            var root = Object.FindAnyObjectByType<SequentialScratchSceneRoot>();
            var width = GetField<int>(root, "runtimeWidth");
            for (var y = 0f; y <= 112f; y += 32f)
                Invoke(root, "EraseSegment", new Vector2(0f, y), new Vector2(width - 1, y));
            yield return Capture("Polishing.png");
        }

        [UnityTest]
        public IEnumerator VisualCapture_WaxingShowsLargeStoneAndRightBrushProgress()
        {
            Screen.SetResolution(1080, 1920, false);
            yield return LoadAndPrepare(WaxingPath);
            yield return Capture("Waxing.png");
        }

        private static IEnumerator LoadAndPrepare(
            string scenePath,
            string rawStoneContentId = RectangleRawStoneId,
            string designId = "design.plain-rectangle")
        {
            yield return SceneManager.LoadSceneAsync(scenePath, LoadSceneMode.Single);
            var root = Object.FindAnyObjectByType<SequentialScratchSceneRoot>();
            Assert.That(root, Is.Not.Null);
            var step = scenePath == PolishingPath ? ProductionStep.Polishing : ProductionStep.Waxing;
            SetField(root, "request", ProcessRequest(rawStoneContentId, designId, step));
            SetField(root, "completionRatio", .95f);
            SetField(root, "transitionDelay", .01f);
            SetField(root, "brushRadius", 42f);
            Invoke(root, "BuildRuntimeLayers");
            Invoke(root, "ResetPresentation");
            SetField(root, "started", true);
        }

        private static IEnumerator CompleteOneLayer(SequentialScratchSceneRoot root, int expectedLayerIndex)
        {
            var width = GetField<int>(root, "runtimeWidth");
            var height = GetField<int>(root, "runtimeHeight");
            var step = Mathf.Max(8f, GetField<float>(root, "brushRadius") * width / 512f * 1.5f);
            for (var y = 0f; y <= height && root.ActiveLayerIndex < expectedLayerIndex; y += step)
            {
                Invoke(root, "EraseSegment", new Vector2(0f, y), new Vector2(width - 1, y));
                yield return null;
            }

            var frameBudget = 120;
            while (root.ActiveLayerIndex < expectedLayerIndex && frameBudget-- > 0) yield return null;
            Assert.That(root.ActiveLayerIndex, Is.EqualTo(expectedLayerIndex));
        }

        private static IEnumerator AssertResolvedFrames(string scenePath, ProcessVisualStage visualStage)
        {
            yield return SceneManager.LoadSceneAsync(scenePath, LoadSceneMode.Single);
            var root = Object.FindAnyObjectByType<SequentialScratchSceneRoot>();
            Assert.That(root, Is.Not.Null);
            var catalog = GetField<ArtSpriteCatalog>(root, "artCatalog");
            Assert.That(catalog, Is.Not.Null);
            foreach (var package in ProcessPackages)
            {
                Assert.That(catalog.TryGetProcessFramesExact(
                    package.RawStoneContentId,
                    package.DesignId,
                    visualStage,
                    out var frames,
                    out var error), Is.True, error);
                Assert.That(frames, Has.Count.GreaterThanOrEqualTo(2));
                for (var sequence = 1; sequence <= frames.Count; sequence++)
                {
                    Assert.That(catalog.TryGetExact(
                        ArtAssetKey.ProcessFrame(
                            package.RawStoneContentId,
                            package.DesignId,
                            visualStage,
                            sequence),
                        out var expected), Is.True, $"{package.DesignId} {visualStage} {sequence:D3}");
                    Assert.That(frames[sequence - 1], Is.SameAs(expected),
                        $"{package.DesignId} {visualStage} {sequence:D3}");
                }
            }
        }

        private static IEnumerator CompleteSequence(
            string scenePath,
            ProductionStep productionStep,
            ProcessVisualStage visualStage,
            ProcessPackage package)
        {
            yield return LoadAndPrepare(scenePath, package.RawStoneContentId, package.DesignId);
            var root = Object.FindAnyObjectByType<SequentialScratchSceneRoot>();
            var catalog = GetField<ArtSpriteCatalog>(root, "artCatalog");
            Assert.That(catalog.TryGetProcessFramesExact(
                package.RawStoneContentId,
                package.DesignId,
                visualStage,
                out var frames,
                out var error), Is.True, error);
            var surface = GetField<RectTransform>(root, "scratchSurface");
            var position = surface.position;
            var size = surface.rect.size;
            for (var transition = 1; transition < frames.Count; transition++)
            {
                yield return CompleteOneLayer(root, transition);
                Assert.That(Vector3.Distance(surface.position, position), Is.LessThan(.01f), package.DesignId);
                Assert.That(Vector2.Distance(surface.rect.size, size), Is.LessThan(.01f), package.DesignId);
            }

            Assert.That(root.Completion.IsCompleted, Is.True, package.DesignId);
            var result = root.Completion.Result;
            Assert.That(result.Outcome, Is.EqualTo(PolishingWaxingOutcome.Succeeded), package.DesignId);
            Assert.That(
                productionStep == ProductionStep.Polishing ? result.PolishingScore : result.WaxingScore,
                Is.EqualTo(100), package.DesignId);
        }

        private static PolishingWaxingRequest ProcessRequest(
            string rawStoneContentId,
            string designId,
            ProductionStep step) => new(
            "production-1",
            new StoneSnapshot(
                "stone-1",
                rawStoneContentId,
                rawStoneContentId.EndsWith(".bar") ? "端溪条砚原石" : "端溪方砚原石",
                rawStoneContentId.EndsWith(".bar") ? "shape.bar" : "shape.rectangle",
                rawStoneContentId.EndsWith(".bar") ? "条砚" : "长方形",
                "material.duan",
                "端石",
                "grade.common",
                "普通石",
                12),
            designId,
            designId,
            step,
            step == ProductionStep.Polishing
                ? new[] { new ProcessScoreSnapshot(ProductionStep.Design, "设计", 100) }
                : new[]
                {
                    new ProcessScoreSnapshot(ProductionStep.Design, "设计", 100),
                    new ProcessScoreSnapshot(ProductionStep.Carving, "雕刻", 100),
                    new ProcessScoreSnapshot(ProductionStep.Polishing, "打磨", 100)
                });

        private readonly struct ProcessPackage
        {
            public ProcessPackage(string rawStoneContentId, string designId)
            {
                RawStoneContentId = rawStoneContentId;
                DesignId = designId;
            }

            public string RawStoneContentId { get; }
            public string DesignId { get; }
        }

        private static void Invoke(object target, string methodName, params object[] arguments)
        {
            var method = target.GetType().GetMethod(methodName, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(method, Is.Not.Null, methodName);
            method.Invoke(target, arguments);
        }

        private static T GetField<T>(object target, string fieldName)
        {
            var field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(field, Is.Not.Null, fieldName);
            return (T)field.GetValue(target);
        }

        private static void SetField(object target, string fieldName, object value)
        {
            var field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(field, Is.Not.Null, fieldName);
            field.SetValue(target, value);
        }

        private static IEnumerator Capture(string fileName)
        {
            var directory = Path.GetFullPath(Path.Combine(Application.dataPath, "../Library/VisualChecks"));
            Directory.CreateDirectory(directory);
            var path = Path.Combine(directory, fileName);
            if (File.Exists(path)) File.Delete(path);
            yield return null;
            RenderActiveCanvas(path);
            Assert.That(File.Exists(path), Is.True, path);
        }

        private static void RenderActiveCanvas(string path)
        {
            var canvas = Object.FindAnyObjectByType<Canvas>();
            var cameraOwner = new GameObject("VisualCaptureCamera", typeof(Camera));
            var camera = cameraOwner.GetComponent<Camera>();
            cameraOwner.transform.position = new Vector3(0f, 0f, -10f);
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Color.black;
            camera.orthographic = true;
            camera.cullingMask = ~0;
            var renderTexture = new RenderTexture(1080, 1920, 24, RenderTextureFormat.ARGB32);
            camera.targetTexture = renderTexture;
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = camera;
            canvas.planeDistance = 1f;
            Canvas.ForceUpdateCanvases();
            camera.Render();
            var previous = RenderTexture.active;
            RenderTexture.active = renderTexture;
            var texture = new Texture2D(1080, 1920, TextureFormat.RGB24, false);
            texture.ReadPixels(new Rect(0f, 0f, 1080f, 1920f), 0, 0);
            texture.Apply();
            File.WriteAllBytes(path, texture.EncodeToPNG());
            RenderTexture.active = previous;
            camera.targetTexture = null;
            Object.DestroyImmediate(texture);
            Object.DestroyImmediate(renderTexture);
            Object.DestroyImmediate(cameraOwner);
        }
    }
}
