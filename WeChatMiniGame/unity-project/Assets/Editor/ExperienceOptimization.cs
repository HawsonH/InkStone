#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace InkStone.Editor
{
    public static partial class ExperienceOptimization
    {
        internal static readonly string[] Pages = { "Home", "Settings", "Warehouse", "Order", "MaterialSelection", "Design", "Map", "Quarry", "Carving", "Polishing", "Waxing", "Settlement", "Shop" };
        internal static string PathFor(string page) => "Assets/SceneModules/" + (page == "Polishing" || page == "Waxing" ? "PolishingWaxing" : page) + "/Scenes/" + page + ".unity";

        public static void Inspect()
        {
            Directory.CreateDirectory("TestResults/Optimization-20261101");
            var lines = new System.Collections.Generic.List<string>();
            foreach (var page in Pages)
            {
                var scene = EditorSceneManager.OpenScene(PathFor(page));
                foreach (var t in All<Transform>(scene))
                {
                    var path = t.name;
                    for (var p = t.parent; p != null; p = p.parent) path = p.name + "/" + path;
                    var r = t as RectTransform;
                    var label = t.GetComponent<Text>();
                    var image = t.GetComponent<Image>();
                    lines.Add(page + "/" + path + " | " +
                        (r == null ? t.localPosition.ToString() : $"anchor={r.anchorMin}/{r.anchorMax} pos={r.anchoredPosition} size={r.sizeDelta}") +
                        (label == null ? "" : $" text={label.text} font={label.fontSize}") +
                        (image == null ? "" : $" sprite={AssetDatabase.GetAssetPath(image.sprite)}") +
                        " | " + string.Join(",", t.GetComponents<Component>().Where(c => c != null).Select(c => c.GetType().Name)));
                }
            }
            File.WriteAllLines("TestResults/Optimization-20261101/hierarchy-before.txt", lines);
            EditorSceneManager.OpenScene("Assets/Bootstrap/Scenes/Bootstrap.unity");
        }

        internal static T[] All<T>(Scene scene) where T : Component => scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<T>(true)).ToArray();
    }
}
#endif
