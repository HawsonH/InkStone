using System.IO;
using System.Linq;
using InkStone.GameContent.Art;
using InkStone.SceneModules.CraftPresentation;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace InkStone.SceneModules.Carving.Tests
{
    public sealed class CarvingAuthoredAssetsTests
    {
        private const string CatalogPath = "Assets/GameContent/Config/ArtSpriteCatalog.asset";

        private static readonly Package[] Packages =
        {
            new("raw-stone.material.duan.rectangle", "design.plain-rectangle"),
            new("raw-stone.material.duan.rectangle", "design.cloud-rectangle"),
            new("raw-stone.material.duan.rectangle", "design.crane-rectangle"),
            new("raw-stone.material.duan.rectangle", "design.landscape-rectangle"),
            new("raw-stone.material.duan.rectangle", "design.bamboo-rectangle"),
            new("raw-stone.material.duan.bar", "design.ancient-jade-bar"),
            new("raw-stone.material.duan.bar", "design.mist-valley-bar"),
            new("raw-stone.material.duan.bar", "design.mystic-qilin-bar"),
            new("raw-stone.material.duan.bar", "design.plum-bar"),
            new("raw-stone.material.duan.bar", "design.plain-heart-bar")
        };

        [Test]
        public void EveryAuthoredDesign_HasExactCarvingFramesAndOneValidatedPathPerTransition()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<ArtSpriteCatalog>(CatalogPath);
            var paths = CarvingPathLibrary.Load();
            Assert.That(catalog, Is.Not.Null);
            Assert.That(paths, Is.Not.Null);

            foreach (var package in Packages)
            {
                Assert.That(catalog.TryGetProcessFramesExact(
                    package.RawStoneContentId,
                    package.DesignId,
                    ProcessVisualStage.Carving,
                    out var frames,
                    out var error), Is.True, error);
                Assert.That(frames, Has.Count.GreaterThanOrEqualTo(2));

                for (var transition = 1; transition < frames.Count; transition++)
                {
                    Assert.That(paths.TryGetExact(
                        package.RawStoneContentId,
                        package.DesignId,
                        transition,
                        out var path,
                        out error), Is.True, error);
                    Assert.That(path.TryValidate(
                        package.RawStoneContentId,
                        package.DesignId,
                        transition,
                        true,
                        out error), Is.True, error);
                }
            }
        }

        [Test]
        public void EveryInkstoneSource_HasATransparentExternalCanvas()
        {
            var absoluteRoot = Path.Combine(Application.dataPath, "GameContent", "Art", "Stones");
            var images = Directory.GetFiles(absoluteRoot, "*.png", SearchOption.AllDirectories);
            Assert.That(images, Is.Not.Empty);

            foreach (var path in images)
            {
                var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false, true);
                try
                {
                    Assert.That(ImageConversion.LoadImage(texture, File.ReadAllBytes(path), false), Is.True, path);
                    var pixels = texture.GetPixels32();
                    var hasTransparentPixel = pixels.Any(pixel => pixel.a == 0);
                    Assert.That(hasTransparentPixel, Is.True,
                        $"{path} must retain an external transparent canvas around the inkstone.");

                    var blackEdgePixels = 0;
                    var edgePixels = 0;
                    for (var x = 0; x < texture.width; x++)
                    {
                        CountEdgePixel(texture, x, 0, ref blackEdgePixels, ref edgePixels);
                        CountEdgePixel(texture, x, texture.height - 1, ref blackEdgePixels, ref edgePixels);
                    }
                    for (var y = 1; y < texture.height - 1; y++)
                    {
                        CountEdgePixel(texture, 0, y, ref blackEdgePixels, ref edgePixels);
                        CountEdgePixel(texture, texture.width - 1, y, ref blackEdgePixels, ref edgePixels);
                    }

                    Assert.That(blackEdgePixels, Is.LessThan(edgePixels * .98f),
                        $"{path} still contains an opaque black matte instead of a transparent external canvas.");
                }
                finally
                {
                    Object.DestroyImmediate(texture);
                }
            }
        }

        private static void CountEdgePixel(
            Texture2D texture,
            int x,
            int y,
            ref int blackEdgePixels,
            ref int edgePixels)
        {
            var pixel = texture.GetPixel(x, y);
            edgePixels++;
            if (pixel.a >= .98f && pixel.r <= .06f && pixel.g <= .06f && pixel.b <= .06f)
                blackEdgePixels++;
        }

        private readonly struct Package
        {
            public Package(string rawStoneContentId, string designId)
            {
                RawStoneContentId = rawStoneContentId;
                DesignId = designId;
            }

            public string RawStoneContentId { get; }
            public string DesignId { get; }
        }
    }
}
