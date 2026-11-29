using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace InkStone.Shared
{
    /// <summary>
    /// Provides the display camera and cover-background setup shared by UI-only scene modules.
    /// </summary>
    public static class SceneModuleViewport
    {
        public const string CameraName = "SceneModuleCamera";

        public static Camera EnsureCamera(Scene scene)
        {
            if (!scene.IsValid() || !scene.isLoaded)
            {
                throw new ArgumentException("A loaded scene is required.", nameof(scene));
            }

            Camera selected = null;
            foreach (var root in scene.GetRootGameObjects())
            {
                foreach (var candidate in root.GetComponentsInChildren<Camera>(true))
                {
                    if (selected == null || candidate.name == CameraName)
                    {
                        selected = candidate;
                    }
                }
            }

            if (selected == null)
            {
                var owner = new GameObject(CameraName, typeof(Camera));
                SceneManager.MoveGameObjectToScene(owner, scene);
                selected = owner.GetComponent<Camera>();
            }

            foreach (var root in scene.GetRootGameObjects())
            {
                foreach (var candidate in root.GetComponentsInChildren<Camera>(true))
                {
                    if (candidate != selected)
                    {
                        candidate.enabled = false;
                    }
                }
            }

            selected.name = CameraName;
            selected.enabled = true;
            selected.gameObject.tag = "MainCamera";
            selected.orthographic = true;
            selected.clearFlags = CameraClearFlags.SolidColor;
            selected.backgroundColor = new Color(.04f, .04f, .04f, 1f);
            selected.cullingMask = 0;
            selected.depth = -100f;
            selected.targetDisplay = 0;
            selected.allowHDR = false;
            selected.allowMSAA = false;
            selected.transform.SetPositionAndRotation(new Vector3(0f, 0f, -10f), Quaternion.identity);
            return selected;
        }

        public static FullscreenCoverImage EnsureCover(Scene scene, params string[] backgroundNames)
        {
            if (backgroundNames == null || backgroundNames.Length == 0)
            {
                throw new ArgumentException("At least one background object name is required.", nameof(backgroundNames));
            }

            foreach (var root in scene.GetRootGameObjects())
            {
                foreach (var image in root.GetComponentsInChildren<Image>(true))
                {
                    foreach (var backgroundName in backgroundNames)
                    {
                        if (!string.Equals(image.name, backgroundName, StringComparison.Ordinal))
                        {
                            continue;
                        }

                        return EnsureCover(image);
                    }
                }
            }

            return null;
        }

        public static FullscreenCoverImage EnsureCover(Image image)
        {
            if (image == null)
            {
                throw new ArgumentNullException(nameof(image));
            }

            image.raycastTarget = false;
            image.transform.SetAsFirstSibling();
            var cover = image.GetComponent<FullscreenCoverImage>() ??
                        image.gameObject.AddComponent<FullscreenCoverImage>();
            cover.Refresh();
            return cover;
        }
    }
}
