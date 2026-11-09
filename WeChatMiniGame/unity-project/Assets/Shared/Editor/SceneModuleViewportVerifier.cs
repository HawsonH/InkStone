#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using InkStone.SceneModules.Carving;
using InkStone.SceneModules.CraftPresentation;
using InkStone.SceneModules.Design;
using InkStone.SceneModules.Quarry;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace InkStone.Shared.Editor
{
    /// <summary>
    /// Batch-friendly audit for scene background presentation. It covers the formal scenes
    /// without relying on a currently open editor scene.
    /// </summary>
    public static class SceneModuleViewportVerifier
    {
        private static readonly IReadOnlyDictionary<string, string> UiBackgrounds =
            new Dictionary<string, string>(StringComparer.Ordinal)
            {
                ["Assets/SceneModules/Home/Scenes/Home.unity"] = "Background",
                ["Assets/SceneModules/Map/Scenes/Map.unity"] = "MapPaper",
                ["Assets/SceneModules/MaterialSelection/Scenes/MaterialSelection.unity"] = "Background",
                ["Assets/SceneModules/Warehouse/Scenes/Warehouse.unity"] = "WarehouseBackground",
                ["Assets/SceneModules/Order/Scenes/Order.unity"] = "Background",
                ["Assets/SceneModules/PolishingWaxing/Scenes/Polishing.unity"] = "Background",
                ["Assets/SceneModules/PolishingWaxing/Scenes/Waxing.unity"] = "Background",
                ["Assets/SceneModules/Settlement/Scenes/Settlement.unity"] = "Background"
            };

        [MenuItem("InkStone/Verify Scene Background Viewports")]
        public static void VerifyAll()
        {
            var setup = EditorSceneManager.GetSceneManagerSetup();
            try
            {
                VerifySharedUiCoverMath();
                foreach (var pair in UiBackgrounds)
                {
                    var scene = EditorSceneManager.OpenScene(pair.Key, OpenSceneMode.Single);
                    VerifyUiBackground(scene, pair.Value);
                }

                VerifyDesign();
                VerifyCarving();
                VerifyQuarry();
                VerifyRuntimeShop();
                VerifySceneWithoutPageArtwork("Assets/Bootstrap/Scenes/Bootstrap.unity");
                VerifySceneWithoutPageArtwork("Assets/SceneModules/Settings/Scenes/Settings.unity");
                Debug.Log($"Verified {UiBackgrounds.Count} UI, 3 world-space, and 1 runtime-created scene backgrounds. Bootstrap and Settings intentionally have no page artwork.");
            }
            finally
            {
                if (setup != null && setup.Length > 0)
                    EditorSceneManager.RestoreSceneManagerSetup(setup);
            }
        }

        private static void VerifySharedUiCoverMath()
        {
            var parent = new GameObject("Viewport", typeof(RectTransform));
            var background = new GameObject("Background", typeof(RectTransform), typeof(Image));
            var texture = new Texture2D(96, 160);
            var sprite = Sprite.Create(
                texture,
                new Rect(0f, 0f, texture.width, texture.height),
                new Vector2(.5f, .5f));

            try
            {
                background.transform.SetParent(parent.transform, false);
                var image = background.GetComponent<Image>();
                image.sprite = sprite;
                var cover = background.AddComponent<FullscreenCoverImage>();
                foreach (var size in new[] { new Vector2(1080f, 1920f), new Vector2(1080f, 2400f) })
                {
                    ((RectTransform)parent.transform).sizeDelta = size;
                    cover.Refresh();
                    var rect = ((RectTransform)background.transform).rect;
                    if (rect.width < size.x || rect.height < size.y)
                        throw new InvalidOperationException($"FullscreenCoverImage failed to cover {size}.");
                }
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(parent);
                UnityEngine.Object.DestroyImmediate(sprite);
                UnityEngine.Object.DestroyImmediate(texture);
            }
        }

        private static void VerifyUiBackground(Scene scene, string backgroundName)
        {
            var background = FindInScene<Image>(scene, backgroundName);
            if (background == null)
                throw new InvalidOperationException($"{scene.path} is missing Image '{backgroundName}'.");

            if (background.GetComponent<FullscreenCoverImage>() == null)
                throw new InvalidOperationException($"{scene.path} must use FullscreenCoverImage on '{backgroundName}'.");

            if (background.raycastTarget)
                throw new InvalidOperationException($"{scene.path} background '{backgroundName}' must not block input.");

            if (background.transform.GetSiblingIndex() != 0)
                throw new InvalidOperationException($"{scene.path} background '{backgroundName}' must be the first sibling.");
        }

        private static void VerifyDesign()
        {
            var scene = EditorSceneManager.OpenScene(
                "Assets/SceneModules/Design/Scenes/Design.unity", OpenSceneMode.Single);
            var root = FindFirstInScene<DesignSceneRoot>(scene);
            var background = FindInScene<SpriteRenderer>(scene, "Background");
            var camera = FindSceneCamera(scene);

            if (root == null || background == null || background.sprite == null || camera == null)
                throw new InvalidOperationException("Design requires a world background, root, and presentation camera.");
            if ((camera.cullingMask & (1 << background.gameObject.layer)) == 0)
                throw new InvalidOperationException("Design camera does not render its world-space background layer.");

            InvokeCover(root, "RefreshBackgroundCover", camera, background);
        }

        private static void VerifyCarving()
        {
            var scene = EditorSceneManager.OpenScene(
                "Assets/SceneModules/Carving/Scenes/Carving.unity", OpenSceneMode.Single);
            var root = FindFirstInScene<CarvingSceneRoot>(scene);
            var background = FindInScene<SpriteRenderer>(scene, "Background");
            var camera = FindSceneCamera(scene);

            if (root == null || background == null || background.sprite == null || camera == null)
                throw new InvalidOperationException("Carving requires a world background, root, and presentation camera.");
            if ((camera.cullingMask & (1 << background.gameObject.layer)) == 0)
                throw new InvalidOperationException("Carving camera does not render its world-space background layer.");

            var workbench = FindFirstInScene<HandmakeWorkbench>(scene);
            if (workbench == null)
                throw new InvalidOperationException("Carving requires an authored HandmakeWorkbench.");
            InvokeCover(workbench, "ScaleBackground", camera, background);
        }

        private static void VerifyQuarry()
        {
            var scene = EditorSceneManager.OpenScene(
                "Assets/SceneModules/Quarry/Scenes/Quarry.unity", OpenSceneMode.Single);
            var camera = FindSceneCamera(scene);
            var composition = scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<QuarryFullscreenComposition>(true))
                .SingleOrDefault();

            var background = FindInScene<SpriteRenderer>(scene, "Background");
            if (camera == null || composition == null || background == null || !composition.IsConfigured)
                throw new InvalidOperationException("Quarry requires a configured fullscreen composition and camera.");
            if (camera.GetComponent<PortraitFixedDisplay>() != null ||
                camera.rect != new Rect(0f, 0f, 1f, 1f))
                throw new InvalidOperationException("Quarry must use the real device viewport instead of fixed 9:16 framing.");

            var originalAspect = camera.aspect;
            try
            {
                foreach (var aspect in ViewportAspects)
                {
                    camera.aspect = aspect;
                    composition.Refresh(true);
                    AssertCover(background, camera, "Quarry");
                }
            }
            finally
            {
                camera.aspect = originalAspect;
                composition.Refresh(true);
            }
        }

        private static readonly float[] ViewportAspects =
        {
            1080f / 1920f,
            1080f / 2400f
        };

        private static void InvokeCover(
            MonoBehaviour owner,
            string methodName,
            Camera camera,
            SpriteRenderer background)
        {
            var method = owner.GetType().GetMethod(
                methodName,
                BindingFlags.Instance | BindingFlags.NonPublic);
            if (method == null)
                throw new InvalidOperationException($"{owner.GetType().Name} is missing {methodName}.");

            var originalAspect = camera.aspect;
            try
            {
                foreach (var aspect in ViewportAspects)
                {
                    camera.aspect = aspect;
                    method.Invoke(owner, method.GetParameters().Length == 0 ? null : new object[] { true });
                    AssertCover(background, camera, owner.GetType().Name);
                }
            }
            finally
            {
                camera.aspect = originalAspect;
                method.Invoke(owner, method.GetParameters().Length == 0 ? null : new object[] { true });
            }
        }

        private static void AssertCover(SpriteRenderer background, Camera camera, string sceneName)
        {
            var distance = Mathf.Max(camera.nearClipPlane, Mathf.Abs(background.bounds.center.z - camera.transform.position.z));
            var minimum = camera.ViewportToWorldPoint(new Vector3(0f, 0f, distance));
            var maximum = camera.ViewportToWorldPoint(new Vector3(1f, 1f, distance));
            var bounds = background.bounds;
            if (bounds.min.x > minimum.x || bounds.min.y > minimum.y ||
                bounds.max.x < maximum.x || bounds.max.y < maximum.y)
            {
                throw new InvalidOperationException(
                    $"{sceneName} background does not cover aspect {camera.aspect:F3}. Bounds {bounds} viewport {minimum} to {maximum}.");
            }
        }

        private static void VerifyRuntimeShop()
        {
            var sourcePath = Path.Combine(Application.dataPath, "SceneModules", "Shop", "Presentation", "ShopPageSceneRoot.cs");
            var source = File.ReadAllText(sourcePath);
            if (!source.Contains("SceneModuleViewport.EnsureCover(bg)"))
                throw new InvalidOperationException("Shop must create its runtime background through SceneModuleViewport.EnsureCover.");
        }

        private static void VerifySceneWithoutPageArtwork(string scenePath)
        {
            var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            if (scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<FullscreenCoverImage>(true))
                .Any())
            {
                throw new InvalidOperationException($"{scenePath} has no page artwork and must not add a redundant cover background.");
            }
        }

        private static Camera FindSceneCamera(Scene scene) => scene.GetRootGameObjects()
            .SelectMany(root => root.GetComponentsInChildren<Camera>(true))
            .FirstOrDefault(camera => camera.enabled) ??
            scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<Camera>(true))
                .FirstOrDefault();

        private static T FindInScene<T>(Scene scene, string objectName) where T : Component => scene
            .GetRootGameObjects()
            .SelectMany(root => root.GetComponentsInChildren<T>(true))
            .FirstOrDefault(component => component.name == objectName);

        private static T FindFirstInScene<T>(Scene scene) where T : Component => scene
            .GetRootGameObjects()
            .SelectMany(root => root.GetComponentsInChildren<T>(true))
            .FirstOrDefault();
    }
}
#endif
