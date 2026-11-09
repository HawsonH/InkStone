using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace InkStone.Shared.Editor.Tests
{
    public sealed class SceneModuleViewportTests
    {
        private static readonly (string ScenePath, string BackgroundName)[] UiBackgrounds =
        {
            ("Assets/SceneModules/Home/Scenes/Home.unity", "Background"),
            ("Assets/SceneModules/Map/Scenes/Map.unity", "MapPaper"),
            ("Assets/SceneModules/MaterialSelection/Scenes/MaterialSelection.unity", "Background"),
            ("Assets/SceneModules/Warehouse/Scenes/Warehouse.unity", "WarehouseBackground"),
            ("Assets/SceneModules/Order/Scenes/Order.unity", "Background"),
            ("Assets/SceneModules/PolishingWaxing/Scenes/Polishing.unity", "Background"),
            ("Assets/SceneModules/PolishingWaxing/Scenes/Waxing.unity", "Background"),
            ("Assets/SceneModules/Settlement/Scenes/Settlement.unity", "Background")
        };

        [TestCase(1080f, 1920f, 887f, 1774f)]
        [TestCase(1920f, 1080f, 887f, 1774f)]
        [TestCase(1280f, 720f, 941f, 1672f)]
        public void CoverImage_FillsTheViewportWithoutChangingSpriteAspect(
            float viewportWidth,
            float viewportHeight,
            float spriteWidth,
            float spriteHeight)
        {
            var parent = new GameObject("Viewport", typeof(RectTransform));
            var background = new GameObject("Background", typeof(RectTransform), typeof(Image));
            background.transform.SetParent(parent.transform, false);
            var texture = new Texture2D((int)spriteWidth, (int)spriteHeight);
            var sprite = Sprite.Create(texture, new Rect(0f, 0f, spriteWidth, spriteHeight), new Vector2(.5f, .5f));

            try
            {
                var parentRect = (RectTransform)parent.transform;
                parentRect.sizeDelta = new Vector2(viewportWidth, viewportHeight);
                var image = background.GetComponent<Image>();
                image.sprite = sprite;
                var cover = background.AddComponent<FullscreenCoverImage>();
                cover.Refresh();

                var rect = (RectTransform)background.transform;
                Assert.That(rect.rect.width, Is.GreaterThanOrEqualTo(viewportWidth));
                Assert.That(rect.rect.height, Is.GreaterThanOrEqualTo(viewportHeight));
                Assert.That(rect.rect.width / rect.rect.height, Is.EqualTo(spriteWidth / spriteHeight).Within(.001f));
                Assert.That(image.raycastTarget, Is.False);
            }
            finally
            {
                Object.DestroyImmediate(parent);
                Object.DestroyImmediate(sprite);
                Object.DestroyImmediate(texture);
            }
        }

        [Test]
        public void CoverImage_UsesNineBySixteenFallbackBeforeArtworkLoads()
        {
            var parent = new GameObject("Viewport", typeof(RectTransform));
            var background = new GameObject("Background", typeof(RectTransform), typeof(Image));
            background.transform.SetParent(parent.transform, false);

            try
            {
                ((RectTransform)parent.transform).sizeDelta = new Vector2(1920f, 1080f);
                var cover = background.AddComponent<FullscreenCoverImage>();
                cover.Refresh();

                var rect = (RectTransform)background.transform;
                Assert.That(rect.rect.width, Is.EqualTo(1920f).Within(.01f));
                Assert.That(rect.rect.height, Is.EqualTo(1920f / (9f / 16f)).Within(.01f));
            }
            finally
            {
                Object.DestroyImmediate(parent);
            }
        }

        [Test]
        public void CoverImage_RepeatedRefreshDoesNotRewriteStableTransform()
        {
            var parent = new GameObject("Viewport", typeof(RectTransform));
            var background = new GameObject("Background", typeof(RectTransform), typeof(Image));
            background.transform.SetParent(parent.transform, false);
            try
            {
                ((RectTransform)parent.transform).sizeDelta = new Vector2(1080, 2400);
                var cover = background.AddComponent<FullscreenCoverImage>();
                cover.Refresh();
                background.transform.hasChanged = false;
                for (var index = 0; index < 100; index++) cover.Refresh();
                Assert.That(background.transform.hasChanged, Is.False);
            }
            finally { Object.DestroyImmediate(parent); }
        }

        [Test]
        public void AuthoredUiSceneBackgrounds_UseSharedFullscreenCover()
        {
            var setup = EditorSceneManager.GetSceneManagerSetup();
            try
            {
                foreach (var (scenePath, backgroundName) in UiBackgrounds)
                {
                    var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
                    Image background = null;
                    foreach (var root in scene.GetRootGameObjects())
                    {
                        foreach (var candidate in root.GetComponentsInChildren<Image>(true))
                        {
                            if (candidate.name != backgroundName)
                                continue;

                            background = candidate;
                            break;
                        }

                        if (background != null)
                            break;
                    }

                    Assert.That(background, Is.Not.Null, $"{scenePath} is missing {backgroundName}.");
                    Assert.That(background.GetComponent<FullscreenCoverImage>(), Is.Not.Null,
                        $"{scenePath} must use the shared FullscreenCoverImage.");
                    Assert.That(background.raycastTarget, Is.False,
                        $"{scenePath} background must not block scene input.");
                    Assert.That(background.transform.GetSiblingIndex(), Is.EqualTo(0),
                        $"{scenePath} background must stay behind authored UI.");
                }
            }
            finally
            {
                EditorSceneManager.RestoreSceneManagerSetup(setup);
            }
        }

        [Test]
        public void CoverImage_RestoresBackgroundOrderWhenOtherContentWasAddedFirst()
        {
            var parent = new GameObject("Viewport", typeof(RectTransform));
            var content = new GameObject("Content", typeof(RectTransform));
            var background = new GameObject("Background", typeof(RectTransform), typeof(Image));
            content.transform.SetParent(parent.transform, false);
            background.transform.SetParent(parent.transform, false);

            try
            {
                ((RectTransform)parent.transform).sizeDelta = new Vector2(1080f, 1920f);
                background.AddComponent<FullscreenCoverImage>().Refresh();

                Assert.That(background.transform.GetSiblingIndex(), Is.EqualTo(0));
                Assert.That(content.transform.GetSiblingIndex(), Is.EqualTo(1));
            }
            finally
            {
                Object.DestroyImmediate(parent);
            }
        }

        [Test]
        public void Installer_ReusesOneCameraAndDisablesDuplicates()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var first = new GameObject("LegacyCamera", typeof(Camera)).GetComponent<Camera>();
            var second = new GameObject(SceneModuleViewportInstaller.CameraName, typeof(Camera)).GetComponent<Camera>();

            SceneModuleViewportInstaller.EnsureScene(scene, null);

            var cameras = scene.GetRootGameObjects();
            var activeCameras = 0;
            Camera configuredCamera = null;
            foreach (var root in cameras)
            {
                foreach (var candidate in root.GetComponentsInChildren<Camera>(true))
                {
                    if (candidate.enabled)
                    {
                        activeCameras++;
                        configuredCamera = candidate;
                    }
                }
            }

            Assert.That(activeCameras, Is.EqualTo(1));
            Assert.That(configuredCamera, Is.Not.Null);
            Assert.That(configuredCamera.name, Is.EqualTo(SceneModuleViewportInstaller.CameraName));
            Assert.That(configuredCamera.tag, Is.EqualTo("MainCamera"));
            Assert.That(configuredCamera.orthographic, Is.True);
            Assert.That(configuredCamera.clearFlags, Is.EqualTo(CameraClearFlags.SolidColor));
            Assert.That(configuredCamera.cullingMask, Is.EqualTo(0));
            Assert.That(configuredCamera.depth, Is.EqualTo(-100f));
            Assert.That(configuredCamera.targetDisplay, Is.EqualTo(0));
            Assert.That(first.enabled, Is.False);
            Assert.That(second.enabled, Is.True);
        }
    }
}
