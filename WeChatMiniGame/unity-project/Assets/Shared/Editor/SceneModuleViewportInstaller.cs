#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace InkStone.Shared.Editor
{
    /// <summary>
    /// Applies the common display camera and cover background rules without rebuilding scene UI.
    /// </summary>
    public static class SceneModuleViewportInstaller
    {
        public const string CameraName = "SceneModuleCamera";

        private static readonly IReadOnlyDictionary<string, string[]> BackgroundNames =
            new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
            {
                ["Assets/SceneModules/Home/Scenes/Home.unity"] = new[] { "Background" },
                ["Assets/SceneModules/Map/Scenes/Map.unity"] = new[] { "MapPaper" },
                ["Assets/SceneModules/MaterialSelection/Scenes/MaterialSelection.unity"] = new[] { "Background" },
                ["Assets/SceneModules/Warehouse/Scenes/Warehouse.unity"] = new[] { "WarehouseBackground" },
                ["Assets/SceneModules/Order/Scenes/Order.unity"] = new[] { "Background" },
                ["Assets/SceneModules/PolishingWaxing/Scenes/Polishing.unity"] = new[] { "Background" },
                ["Assets/SceneModules/PolishingWaxing/Scenes/Waxing.unity"] = new[] { "Background" },
                ["Assets/SceneModules/Settlement/Scenes/Settlement.unity"] = new[] { "Background" },
                ["Assets/SceneModules/Shop/Scenes/Shop.unity"] = Array.Empty<string>()
            };

        [MenuItem("InkStone/Install SceneModule Viewports")]
        public static void InstallAll()
        {
            var setup = EditorSceneManager.GetSceneManagerSetup();
            try
            {
                foreach (var pair in BackgroundNames)
                {
                    var scene = EditorSceneManager.OpenScene(pair.Key, OpenSceneMode.Single);
                    EnsureScene(scene, pair.Value);
                    EditorSceneManager.SaveScene(scene);
                }
            }
            finally
            {
                // A headless executeMethod invocation can start with no loaded or active scene.
                // Unity rejects that empty setup, although every scene above was already saved.
                if (setup != null && setup.Length > 0)
                    EditorSceneManager.RestoreSceneManagerSetup(setup);
            }
        }

        public static void EnsureScene(Scene scene, string backgroundName) =>
            EnsureScene(scene, string.IsNullOrWhiteSpace(backgroundName)
                ? Array.Empty<string>()
                : new[] { backgroundName });

        private static void EnsureScene(Scene scene, IReadOnlyList<string> backgroundNames)
        {
            if (!scene.IsValid() || !scene.isLoaded)
            {
                throw new ArgumentException("A loaded scene is required.", nameof(scene));
            }

            var camera = FindOrCreateCamera(scene);
            DisableOtherCameras(scene, camera);
            ConfigureCamera(camera);

            if (backgroundNames == null || backgroundNames.Count == 0)
            {
                return;
            }

            var background = FindImage(scene, backgroundNames);
            if (background == null)
            {
                throw new InvalidOperationException($"Scene '{scene.path}' does not contain any configured background.");
            }

            var cover = background.GetComponent<FullscreenCoverImage>() ??
                        background.gameObject.AddComponent<FullscreenCoverImage>();
            background.raycastTarget = false;
            background.transform.SetAsFirstSibling();
            cover.Refresh();
        }

        private static Camera FindOrCreateCamera(Scene scene)
        {
            Camera fallback = null;
            foreach (var root in scene.GetRootGameObjects())
            {
                foreach (var candidate in root.GetComponentsInChildren<Camera>(true))
                {
                    if (candidate.name == CameraName)
                    {
                        return candidate;
                    }

                    fallback ??= candidate;
                }
            }

            if (fallback != null)
            {
                fallback.name = CameraName;
                return fallback;
            }

            var owner = new GameObject(CameraName, typeof(Camera));
            SceneManager.MoveGameObjectToScene(owner, scene);
            return owner.GetComponent<Camera>();
        }

        private static void DisableOtherCameras(Scene scene, Camera selectedCamera)
        {
            foreach (var root in scene.GetRootGameObjects())
            {
                foreach (var candidate in root.GetComponentsInChildren<Camera>(true))
                {
                    if (candidate != selectedCamera)
                    {
                        candidate.enabled = false;
                    }
                }
            }
        }

        private static void ConfigureCamera(Camera camera)
        {
            camera.enabled = true;
            camera.gameObject.tag = "MainCamera";
            camera.orthographic = true;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(.04f, .04f, .04f, 1f);
            camera.cullingMask = 0;
            camera.depth = -100f;
            camera.targetDisplay = 0;
            camera.allowHDR = false;
            camera.allowMSAA = false;
            camera.transform.SetPositionAndRotation(new Vector3(0f, 0f, -10f), Quaternion.identity);
        }

        private static Image FindImage(Scene scene, IReadOnlyList<string> objectNames)
        {
            foreach (var root in scene.GetRootGameObjects())
            {
                foreach (var image in root.GetComponentsInChildren<Image>(true))
                {
                    foreach (var objectName in objectNames)
                    {
                        if (image.name == objectName)
                        {
                            return image;
                        }
                    }
                }
            }

            return null;
        }
    }
}
#endif
