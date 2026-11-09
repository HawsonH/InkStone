using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using InkStone.GameContent.Art;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace InkStone.SceneModules.PolishingWaxing.Tests
{
    public sealed class SequentialScratchAuthoredSceneTests
    {
        private const string PolishingPath = "Assets/SceneModules/PolishingWaxing/Scenes/Polishing.unity";
        private const string WaxingPath = "Assets/SceneModules/PolishingWaxing/Scenes/Waxing.unity";
        private const string CatalogPath = "Assets/GameContent/Config/ArtSpriteCatalog.asset";
        private const string SharedToolArtRoot = "Assets/SceneModules/CraftPresentation/Art/Tools/";
        private static readonly ProcessPackage[] ProcessPackages =
        {
            new("raw-stone.material.duan.rectangle", "design.plain-rectangle", 3),
            new("raw-stone.material.duan.rectangle", "design.cloud-rectangle", 3),
            new("raw-stone.material.duan.rectangle", "design.crane-rectangle", 3),
            new("raw-stone.material.duan.rectangle", "design.landscape-rectangle", 3),
            new("raw-stone.material.duan.rectangle", "design.bamboo-rectangle", 3),
            new("raw-stone.material.duan.bar", "design.ancient-jade-bar", 3),
            new("raw-stone.material.duan.bar", "design.mist-valley-bar", 3),
            new("raw-stone.material.duan.bar", "design.mystic-qilin-bar", 3),
            new("raw-stone.material.duan.bar", "design.plum-bar", 3),
            new("raw-stone.material.duan.bar", "design.plain-heart-bar", 2)
        };

        [TestCase(PolishingPath, SequentialScratchSceneRoot.CraftMode.Polishing)]
        [TestCase(WaxingPath, SequentialScratchSceneRoot.CraftMode.Waxing)]
        public void Scene_ContainsAuthoredScratchGameplay(string scenePath, SequentialScratchSceneRoot.CraftMode expectedMode)
        {
            var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            var root = scene.GetRootGameObjects()
                .SelectMany(gameObject => gameObject.GetComponentsInChildren<SequentialScratchSceneRoot>(true))
                .Single();
            var serializedRoot = new SerializedObject(root);

            Assert.That(root.Mode, Is.EqualTo(expectedMode));
            Assert.That(root.LayerCount, Is.EqualTo(3));
            Assert.That(serializedRoot.FindProperty("completionRatio").floatValue, Is.EqualTo(.95f).Within(.0001f));
            Assert.That(serializedRoot.FindProperty("transitionDelay").floatValue, Is.EqualTo(.35f).Within(.0001f));
            AssertAssigned(serializedRoot, "scratchSurface");
            AssertAssigned(serializedRoot, "stoneImage");
            AssertAssigned(serializedRoot, "artCatalog");
            AssertAssigned(serializedRoot, "toolImage");
            var followingTool = serializedRoot.FindProperty("toolImage").objectReferenceValue as Image;
            Assert.That(followingTool, Is.Not.Null);
            var expectedTool = expectedMode == SequentialScratchSceneRoot.CraftMode.Polishing
                ? "polishing_stone.png"
                : "wax_cloth.png";
            Assert.That(AssetDatabase.GetAssetPath(followingTool.sprite), Is.EqualTo(SharedToolArtRoot + expectedTool),
                "The active scratch tool must use the generated shared presentation art.");
            AssertAssigned(serializedRoot, "progressFill");
            var progressFill = serializedRoot.FindProperty("progressFill").objectReferenceValue as Image;
            Assert.That(progressFill.sprite, Is.Not.Null);
            Assert.That(progressFill.type, Is.EqualTo(Image.Type.Filled));
            var indicators = serializedRoot.FindProperty("layerIndicators");
            Assert.That(indicators, Is.Not.Null);
            Assert.That(indicators.arraySize, Is.GreaterThanOrEqualTo(2));
            for (var index = 0; index < indicators.arraySize; index++)
                Assert.That(indicators.GetArrayElementAtIndex(index).objectReferenceValue, Is.Not.Null);
            AssertAssigned(serializedRoot, "stageLabel");
            AssertAssigned(serializedRoot, "progressLabel");
            AssertAssigned(serializedRoot, "instructionLabel");
            AssertAssigned(serializedRoot, "returnButton");
            AssertAssigned(serializedRoot, "scratchParticles");
            AssertAssigned(serializedRoot, "layerCompleteParticles");
            Assert.That(root.GetComponents<AudioSource>(), Is.Empty, "Audio is owned by Bootstrap feedback.");

            var canvas = scene.GetRootGameObjects()
                .SelectMany(gameObject => gameObject.GetComponentsInChildren<Canvas>(true))
                .Single();
            Assert.That(canvas.renderMode, Is.EqualTo(RenderMode.ScreenSpaceCamera));
            var scaler = canvas.GetComponent<CanvasScaler>();
            Assert.That(scaler.referenceResolution, Is.EqualTo(new Vector2(1080f, 1920f)));

            var scratchSurface = serializedRoot.FindProperty("scratchSurface").objectReferenceValue as RectTransform;
            Assert.That(scratchSurface, Is.Not.Null);
            var expectedWorkSurfaceAnchor = expectedMode == SequentialScratchSceneRoot.CraftMode.Polishing
                ? new Vector2(.5f, .5f)
                : new Vector2(.45f, .5f);
            Assert.That(scratchSurface.anchorMin, Is.EqualTo(expectedWorkSurfaceAnchor));
            Assert.That(scratchSurface.anchorMax, Is.EqualTo(expectedWorkSurfaceAnchor));

            var stoneImage = serializedRoot.FindProperty("stoneImage").objectReferenceValue as Image;
            Assert.That(stoneImage, Is.Not.Null);
            Assert.That(stoneImage.sprite, Is.Not.Null);
            Assert.That(stoneImage.raycastTarget, Is.False);
            Assert.That(scene.GetRootGameObjects()
                .SelectMany(gameObject => gameObject.GetComponentsInChildren<Transform>(true))
                .Count(transform => transform.name.StartsWith("ScratchLayer")), Is.Zero);
            Assert.That(scene.GetRootGameObjects()
                .SelectMany(gameObject => gameObject.GetComponentsInChildren<Transform>(true))
                .Count(transform => transform.name == "CompletedStone"), Is.Zero);

            var componentNames = scene.GetRootGameObjects()
                .SelectMany(gameObject => gameObject.GetComponentsInChildren<MonoBehaviour>(true))
                .Where(component => component != null)
                .Select(component => component.GetType().FullName)
                .ToArray();
            Assert.That(componentNames, Has.None.EqualTo("InkStone.SceneModules.PolishingWaxing.PolishingController"));
            Assert.That(componentNames, Has.None.EqualTo("InkStone.SceneModules.PolishingWaxing.WaxingController"));

            var objectNames = scene.GetRootGameObjects()
                .SelectMany(gameObject => gameObject.GetComponentsInChildren<Transform>(true))
                .Select(transform => transform.name)
                .ToArray();
            Assert.That(objectNames, Has.None.Contains("Score"));
            Assert.That(objectNames, Has.None.Contains("Timing"));
            Assert.That(objectNames, Has.None.Contains("Confirm"));
            Assert.That(objectNames, Has.None.EqualTo("ScratchFrame"));

            var progressTrack = scene.GetRootGameObjects()
                .SelectMany(gameObject => gameObject.GetComponentsInChildren<Image>(true))
                .Single(image => image.name == "ProgressTrack");
            var frame = expectedMode == SequentialScratchSceneRoot.CraftMode.Waxing
                ? progressTrack.transform.Find("ProgressOuterFrame")?.GetComponent<Image>()
                : progressTrack;
            Assert.That(frame, Is.Not.Null);
            Assert.That(frame.sprite, Is.Not.Null);
            // The v0.4 arrow and brush rails are authored illustrations rather than scalable panels.
            // Keep their proportions intact; only the child fill is a Filled image.
            Assert.That(progressTrack.type, Is.EqualTo(Image.Type.Simple));
        }

        [Test]
        public void ProcessStages_UseNumberedAuthoredAssetsWithLosslessMobileImportSettings()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<ArtSpriteCatalog>(CatalogPath);
            Assert.That(catalog, Is.Not.Null);
            foreach (var package in ProcessPackages)
            {
                AssertStage(catalog, package.RawStoneContentId, package.DesignId, ProcessVisualStage.Carving, 3);
                AssertStage(catalog, package.RawStoneContentId, package.DesignId, ProcessVisualStage.Polishing, 3);
                AssertStage(catalog, package.RawStoneContentId, package.DesignId, ProcessVisualStage.Waxing, package.WaxingFrameCount);
            }
        }

        [Test]
        public void ProcessStages_UseOnlyCurrentStonesContentPaths()
        {
            foreach (var package in ProcessPackages)
            {
                foreach (var stage in new[]
                {
                    ProcessVisualStage.Carving,
                    ProcessVisualStage.Polishing,
                    ProcessVisualStage.Waxing
                })
                {
                    var catalog = AssetDatabase.LoadAssetAtPath<ArtSpriteCatalog>(CatalogPath);
                    Assert.That(catalog.TryGetProcessFramesExact(
                        package.RawStoneContentId, package.DesignId, stage, out var frames, out var error), Is.True, error);
                    foreach (var frame in frames)
                    {
                        var path = AssetDatabase.GetAssetPath(frame).Replace('\\', '/');
                        Assert.That(path, Does.StartWith("Assets/GameContent/Art/Stones/Shapes/"));
                        Assert.That(path, Does.Contain("/" + package.RawStoneContentId + "/Inkstones/" + package.DesignId + "/"));
                        Assert.That(path, Does.Not.Contain("LegacyCraft"));
                    }
                }
            }
        }

        [Test]
        public void RuntimeController_DoesNotContainSyntheticStateBuilder()
        {
            Assert.That(typeof(SequentialScratchSceneRoot).GetMethod(
                "BuildState", BindingFlags.Instance | BindingFlags.NonPublic), Is.Null);
        }

        private static void AssertAssigned(SerializedObject serializedRoot, string propertyName)
        {
            var property = serializedRoot.FindProperty(propertyName);
            Assert.That(property, Is.Not.Null, propertyName);
            Assert.That(property.objectReferenceValue, Is.Not.Null, propertyName);
        }

        private static void AssertStage(
            ArtSpriteCatalog catalog,
            string rawStoneContentId,
            string designId,
            ProcessVisualStage stage,
            int expectedCount)
        {
            var paths = new HashSet<string>();
            Assert.That(catalog.TryGetProcessFramesExact(
                rawStoneContentId, designId, stage, out var frames, out var error), Is.True, error);
            Assert.That(frames, Has.Count.EqualTo(expectedCount), $"{designId} {stage}");
            Vector2Int? expectedSize = null;
            for (var index = 0; index < frames.Count; index++)
            {
                var sprite = frames[index];
                var path = AssetDatabase.GetAssetPath(sprite);
                Assert.That(paths.Add(path), Is.True, "Each stage frame must be a distinct authored asset.");
                var size = new Vector2Int(Mathf.RoundToInt(sprite.rect.width), Mathf.RoundToInt(sprite.rect.height));
                expectedSize ??= size;
                Assert.That(size, Is.EqualTo(expectedSize.Value), $"{designId} {stage} {index + 1:D3}");

                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                Assert.That(importer, Is.Not.Null, path);
                Assert.That(importer.mipmapEnabled, Is.False, path);
                Assert.That(importer.isReadable, Is.True, path);
                Assert.That(importer.textureCompression, Is.EqualTo(TextureImporterCompression.Uncompressed), path);
                Assert.That(importer.wrapMode, Is.EqualTo(TextureWrapMode.Clamp), path);
                Assert.That(importer.maxTextureSize, Is.GreaterThanOrEqualTo(Mathf.Max(size.x, size.y)), path);
                var android = importer.GetPlatformTextureSettings("Android");
                Assert.That(android.overridden, Is.True, path);
                Assert.That(android.format, Is.EqualTo(TextureImporterFormat.RGBA32), path);
            }
        }

        private static PixelData Decode(Sprite sprite)
        {
            var path = AssetDatabase.GetAssetPath(sprite);
            var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false, false);
            Assert.That(texture.LoadImage(File.ReadAllBytes(path), false), Is.True, path);
            var pixels = texture.GetPixels32();
            var data = new PixelData(texture.width, texture.height, pixels);
            Object.DestroyImmediate(texture);
            return data;
        }

        private static int AlphaMaskMismatchCount(PixelData first, PixelData second)
        {
            var mismatches = 0;
            for (var index = 0; index < first.Pixels.Length; index++)
                if ((first.Pixels[index].a > 8) != (second.Pixels[index].a > 8)) mismatches++;
            return mismatches;
        }

        private static int PixelMismatchCount(PixelData first, PixelData second)
        {
            var mismatches = 0;
            for (var index = 0; index < first.Pixels.Length; index++)
                if (!first.Pixels[index].Equals(second.Pixels[index])) mismatches++;
            return mismatches;
        }

        private static float MeanRgbDifference(PixelData first, PixelData second)
        {
            long difference = 0;
            var samples = 0;
            for (var index = 0; index < first.Pixels.Length; index++)
            {
                if (second.Pixels[index].a <= 8) continue;
                difference += Mathf.Abs(first.Pixels[index].r - second.Pixels[index].r);
                difference += Mathf.Abs(first.Pixels[index].g - second.Pixels[index].g);
                difference += Mathf.Abs(first.Pixels[index].b - second.Pixels[index].b);
                samples += 3;
            }
            return samples == 0 ? 0f : difference / (float)samples;
        }

        private readonly struct ProcessPackage
        {
            public ProcessPackage(string rawStoneContentId, string designId, int waxingFrameCount)
            {
                RawStoneContentId = rawStoneContentId;
                DesignId = designId;
                WaxingFrameCount = waxingFrameCount;
            }

            public string RawStoneContentId { get; }
            public string DesignId { get; }
            public int WaxingFrameCount { get; }
        }

        private static int CountDistinctVisibleColors(PixelData data)
        {
            var colors = new HashSet<int>();
            foreach (var pixel in data.Pixels)
            {
                if (pixel.a <= 8) continue;
                colors.Add((pixel.r << 16) | (pixel.g << 8) | pixel.b);
                if (colors.Count > 64) break;
            }
            return colors.Count;
        }

        private readonly struct PixelData
        {
            public PixelData(int width, int height, Color32[] pixels)
            {
                Size = new Vector2Int(width, height);
                Pixels = pixels;
                VisiblePixelCount = pixels.Count(pixel => pixel.a > 8);
            }

            public Vector2Int Size { get; }
            public Color32[] Pixels { get; }
            public int VisiblePixelCount { get; }
        }
    }
}
