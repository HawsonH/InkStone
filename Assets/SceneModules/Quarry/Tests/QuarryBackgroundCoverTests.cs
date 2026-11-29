using System.IO;
using System.Linq;
using InkStone.SceneModules.CraftPresentation;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace InkStone.SceneModules.Quarry.Tests
{
    public sealed class QuarryBackgroundCoverTests
    {
        const string QuarryScenePath = "Assets/SceneModules/Quarry/Scenes/Quarry.unity";

        [Test]
        public void ScaleToCoverCamera_CoversViewportForAnOffCenterSprite()
        {
            var cameraOwner = new GameObject("CoverCamera");
            var backgroundOwner = new GameObject("CoverBackground");
            var texture = new Texture2D(64, 32);
            var sprite = Sprite.Create(
                texture,
                new Rect(0f, 0f, texture.width, texture.height),
                Vector2.zero,
                32f);

            try
            {
                var camera = cameraOwner.AddComponent<Camera>();
                camera.orthographic = true;
                camera.orthographicSize = 9f;
                camera.aspect = 9f / 16f;
                camera.transform.position = new Vector3(0f, 0f, -10f);

                var renderer = backgroundOwner.AddComponent<SpriteRenderer>();
                renderer.sprite = sprite;
                backgroundOwner.transform.position = new Vector3(3f, -2f, 0f);

                HandmakeSpriteUtil.ScaleToCoverCamera(renderer, camera, 1.03f);

                var minimum = camera.ViewportToWorldPoint(new Vector3(0f, 0f, 10f));
                var maximum = camera.ViewportToWorldPoint(new Vector3(1f, 1f, 10f));
                var bounds = renderer.bounds;

                Assert.That(bounds.min.x, Is.LessThanOrEqualTo(minimum.x));
                Assert.That(bounds.min.y, Is.LessThanOrEqualTo(minimum.y));
                Assert.That(bounds.max.x, Is.GreaterThanOrEqualTo(maximum.x));
                Assert.That(bounds.max.y, Is.GreaterThanOrEqualTo(maximum.y));
            }
            finally
            {
                Object.DestroyImmediate(sprite);
                Object.DestroyImmediate(texture);
                Object.DestroyImmediate(backgroundOwner);
                Object.DestroyImmediate(cameraOwner);
            }
        }

        [Test]
        public void FullscreenComposition_CoversViewportAndKeepsStoneAuthoredRelationAcrossAspects()
        {
            var cameraOwner = new GameObject("CompositionCamera");
            var compositionOwner = new GameObject("QuarryComposition");
            var backgroundOwner = new GameObject("Background");
            var stoneOwner = new GameObject("Stone");
            var backgroundTexture = new Texture2D(96, 160);
            var initialStoneTexture = new Texture2D(64, 64);
            var replacementStoneTexture = new Texture2D(128, 64);
            var backgroundSprite = Sprite.Create(
                backgroundTexture,
                new Rect(0f, 0f, backgroundTexture.width, backgroundTexture.height),
                new Vector2(.2f, .75f),
                32f);
            var initialStoneSprite = Sprite.Create(
                initialStoneTexture,
                new Rect(0f, 0f, initialStoneTexture.width, initialStoneTexture.height),
                new Vector2(.5f, .5f),
                32f);
            var replacementStoneSprite = Sprite.Create(
                replacementStoneTexture,
                new Rect(0f, 0f, replacementStoneTexture.width, replacementStoneTexture.height),
                new Vector2(.5f, .5f),
                32f);

            try
            {
                var camera = cameraOwner.AddComponent<Camera>();
                camera.orthographic = true;
                camera.orthographicSize = 9f;
                camera.aspect = 1080f / 1920f;
                camera.transform.position = new Vector3(0f, 0f, -10f);

                backgroundOwner.transform.SetParent(compositionOwner.transform, false);
                stoneOwner.transform.SetParent(compositionOwner.transform, false);
                backgroundOwner.transform.localScale = new Vector3(1.15f, 1.15f, 1f);
                stoneOwner.transform.localPosition = new Vector3(.8f, -2.2f, 0f);
                stoneOwner.transform.localScale = new Vector3(.55f, .55f, 1f);

                var background = backgroundOwner.AddComponent<SpriteRenderer>();
                background.sprite = backgroundSprite;
                var stone = stoneOwner.AddComponent<SpriteRenderer>();
                stone.sprite = initialStoneSprite;

                var composition = compositionOwner.AddComponent<QuarryFullscreenComposition>();
                composition.Configure(camera, background, stoneOwner.transform);
                composition.NormalizeStoneSprite(replacementStoneSprite);
                stone.sprite = replacementStoneSprite;
                composition.Refresh(force: true);

                AssertCover(background, camera);
                var authoredStonePosition = stoneOwner.transform.localPosition;
                var authoredStoneScale = stoneOwner.transform.localScale;

                camera.aspect = 1080f / 2400f;
                composition.Refresh(force: true);

                AssertCover(background, camera);
                Assert.That(stoneOwner.transform.localPosition, Is.EqualTo(authoredStonePosition));
                Assert.That(stoneOwner.transform.localScale, Is.EqualTo(authoredStoneScale));
                Assert.That(compositionOwner.transform.localScale.x, Is.EqualTo(compositionOwner.transform.localScale.y));
            }
            finally
            {
                Object.DestroyImmediate(replacementStoneSprite);
                Object.DestroyImmediate(initialStoneSprite);
                Object.DestroyImmediate(backgroundSprite);
                Object.DestroyImmediate(replacementStoneTexture);
                Object.DestroyImmediate(initialStoneTexture);
                Object.DestroyImmediate(backgroundTexture);
                Object.DestroyImmediate(stoneOwner);
                Object.DestroyImmediate(backgroundOwner);
                Object.DestroyImmediate(compositionOwner);
                Object.DestroyImmediate(cameraOwner);
            }
        }

        [Test]
        public void FullscreenComposition_RefreshesWhenCameraAspectChangesWithoutScreenResize()
        {
            var cameraOwner = new GameObject("CompositionCamera");
            var compositionOwner = new GameObject("QuarryComposition");
            var backgroundOwner = new GameObject("Background");
            var stoneOwner = new GameObject("Stone");
            var backgroundTexture = new Texture2D(160, 96);
            var stoneTexture = new Texture2D(64, 64);
            var backgroundSprite = Sprite.Create(
                backgroundTexture,
                new Rect(0f, 0f, backgroundTexture.width, backgroundTexture.height),
                new Vector2(.5f, .5f),
                32f);
            var stoneSprite = Sprite.Create(
                stoneTexture,
                new Rect(0f, 0f, stoneTexture.width, stoneTexture.height),
                new Vector2(.5f, .5f),
                32f);

            try
            {
                var camera = cameraOwner.AddComponent<Camera>();
                camera.orthographic = true;
                camera.orthographicSize = 9f;
                camera.aspect = .45f;
                camera.transform.position = new Vector3(0f, 0f, -10f);

                backgroundOwner.transform.SetParent(compositionOwner.transform, false);
                stoneOwner.transform.SetParent(compositionOwner.transform, false);
                var background = backgroundOwner.AddComponent<SpriteRenderer>();
                background.sprite = backgroundSprite;
                var stone = stoneOwner.AddComponent<SpriteRenderer>();
                stone.sprite = stoneSprite;

                var composition = compositionOwner.AddComponent<QuarryFullscreenComposition>();
                composition.Configure(camera, background, stoneOwner.transform);
                composition.Refresh(force: true);
                var narrowScale = compositionOwner.transform.localScale.x;

                camera.aspect = 2f;
                composition.Refresh();

                Assert.That(compositionOwner.transform.localScale.x, Is.GreaterThan(narrowScale));
                AssertCover(background, camera);
            }
            finally
            {
                Object.DestroyImmediate(stoneSprite);
                Object.DestroyImmediate(backgroundSprite);
                Object.DestroyImmediate(stoneTexture);
                Object.DestroyImmediate(backgroundTexture);
                Object.DestroyImmediate(stoneOwner);
                Object.DestroyImmediate(backgroundOwner);
                Object.DestroyImmediate(compositionOwner);
                Object.DestroyImmediate(cameraOwner);
            }
        }

        [Test]
        public void QuarryScene_UsesFullscreenCompositionWithoutFixedAspectDisplay()
        {
            var scene = EditorSceneManager.OpenScene(QuarryScenePath, OpenSceneMode.Additive);
            try
            {
                var roots = scene.GetRootGameObjects();
                var camera = roots.SelectMany(root => root.GetComponentsInChildren<Camera>(true)).Single();
                var composition = roots.SelectMany(root => root.GetComponentsInChildren<QuarryFullscreenComposition>(true)).Single();
                var background = roots.SelectMany(root => root.GetComponentsInChildren<SpriteRenderer>(true))
                    .Single(renderer => renderer.name == "Background");
                var stone = roots.SelectMany(root => root.GetComponentsInChildren<SpriteRenderer>(true))
                    .Single(renderer => renderer.name == "Stone");

                Assert.That(camera.GetComponent<PortraitFixedDisplay>(), Is.Null);
                Assert.That(camera.GetComponent<QuarryFullscreenPortraitDisplay>(), Is.Not.Null);
                Assert.That(camera.rect, Is.EqualTo(new Rect(0f, 0f, 1f, 1f)));
                Assert.That(composition.IsConfigured, Is.True);
                Assert.That(background.transform.parent, Is.EqualTo(composition.transform));
                Assert.That(stone.transform.parent, Is.EqualTo(composition.transform));
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        [Test]
        public void QuarryScene_RenderTextureShowsFullscreenComposition()
        {
            var scene = EditorSceneManager.OpenScene(QuarryScenePath, OpenSceneMode.Additive);
            RenderTexture target = null;
            Texture2D capture = null;
            Camera camera = null;
            var previousTarget = default(RenderTexture);
            var previousActive = default(RenderTexture);
            try
            {
                var roots = scene.GetRootGameObjects();
                camera = roots.SelectMany(root => root.GetComponentsInChildren<Camera>(true)).Single();
                var composition = roots.SelectMany(root => root.GetComponentsInChildren<QuarryFullscreenComposition>(true)).Single();
                composition.Refresh(force: true);

                target = new RenderTexture(540, 1200, 24, RenderTextureFormat.ARGB32);
                previousTarget = camera.targetTexture;
                previousActive = RenderTexture.active;
                camera.targetTexture = target;
                camera.Render();

                RenderTexture.active = target;
                capture = new Texture2D(target.width, target.height, TextureFormat.RGBA32, false);
                capture.ReadPixels(new Rect(0f, 0f, target.width, target.height), 0, 0);
                capture.Apply();
                var resultsDirectory = Path.Combine(Directory.GetCurrentDirectory(), "TestResults");
                Directory.CreateDirectory(resultsDirectory);
                File.WriteAllBytes(
                    Path.Combine(resultsDirectory, "quarry-fullscreen-composition.png"),
                    capture.EncodeToPNG());

                AssertVisible(capture, 0, 0);
                AssertVisible(capture, capture.width - 1, 0);
                AssertVisible(capture, 0, capture.height - 1);
                AssertVisible(capture, capture.width - 1, capture.height - 1);
                AssertVisible(capture, capture.width / 2, capture.height / 2);
            }
            finally
            {
                if (camera != null)
                    camera.targetTexture = previousTarget;
                RenderTexture.active = previousActive;
                if (capture != null)
                    Object.DestroyImmediate(capture);
                if (target != null)
                    Object.DestroyImmediate(target);
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        static void AssertCover(SpriteRenderer background, Camera camera)
        {
            var minimum = camera.ViewportToWorldPoint(new Vector3(0f, 0f, 10f));
            var maximum = camera.ViewportToWorldPoint(new Vector3(1f, 1f, 10f));
            var bounds = background.bounds;

            Assert.That(bounds.min.x, Is.LessThanOrEqualTo(minimum.x));
            Assert.That(bounds.min.y, Is.LessThanOrEqualTo(minimum.y));
            Assert.That(bounds.max.x, Is.GreaterThanOrEqualTo(maximum.x));
            Assert.That(bounds.max.y, Is.GreaterThanOrEqualTo(maximum.y));
        }

        static void AssertVisible(Texture2D capture, int x, int y)
        {
            var pixel = capture.GetPixel(x, y);
            Assert.That(pixel.r + pixel.g + pixel.b, Is.GreaterThan(.03f),
                $"Expected rendered Quarry composition at ({x}, {y}) to be non-black.");
        }
    }
}
