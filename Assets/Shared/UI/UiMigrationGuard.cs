#if UNITY_EDITOR
using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

namespace InkStone.Shared.UI
{
    /// <summary>Daily builders must not recreate an explicitly migrated page.</summary>
    public static class UiMigrationGuard
    {
        public static bool ValidateIfMigrated(string scenePath)
        {
            var scene = SceneManager.GetSceneByPath(scenePath);
            var preview = !scene.IsValid() || !scene.isLoaded;
            if (preview) scene = EditorSceneManager.OpenPreviewScene(scenePath);
            try { return ValidateLoaded(scenePath, scene); }
            finally { if (preview) EditorSceneManager.ClosePreviewScene(scene); }
        }

        private static bool ValidateLoaded(string scenePath, Scene scene)
        {
            var layouts = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<ResponsivePageLayout>(true)).ToArray();
            if (layouts.Length == 0) return false;
            foreach (var layout in layouts)
            {
                if (layout.Content == null) throw new InvalidOperationException(scenePath + ": missing page content.");
                var scaler = layout.GetComponent<CanvasScaler>();
                if (scaler == null || scaler.referenceResolution != new Vector2(1080, 1920) ||
                    scaler.screenMatchMode != CanvasScaler.ScreenMatchMode.Expand)
                    throw new InvalidOperationException(scenePath + ": invalid responsive Canvas configuration.");
            }
            foreach (var text in scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Text>(true)))
                if (text.font != UiTheme.SharedFont) throw new InvalidOperationException(scenePath + ": unbound font: " + text.name);
            foreach (var root in scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<MonoBehaviour>(true)))
            {
                if (root == null) continue;
                var fields = root.GetType().Name switch
                {
                    "OrderPageSceneRoot" => new[] { "recordsScrollRect", "recordsEmptyText" },
                    _ => Array.Empty<string>()
                };
                if (fields.Length == 0) continue;
                var data = new SerializedObject(root);
                foreach (var field in fields)
                    if (data.FindProperty(field).objectReferenceValue == null)
                        throw new InvalidOperationException(scenePath + ": missing authored reference: " + field);
            }
            Debug.Log("Validated authored responsive UI without modifying layout: " + scenePath);
            return true;
        }
    }
}
#endif
