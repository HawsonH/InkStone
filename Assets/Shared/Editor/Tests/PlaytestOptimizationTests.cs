using System;
using System.IO;
using System.Linq;
using System.Reflection;
using InkStone.Shared.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace InkStone.Shared.Editor.Tests
{
    public sealed class PlaytestOptimizationTests
    {
        private static readonly string[] Pages = { "Home", "Settings", "Warehouse", "Order", "MaterialSelection", "Design", "Map", "Quarry", "Carving", "Polishing", "Waxing", "Settlement", "Shop" };
        private static string PathFor(string page) => "Assets/SceneModules/" + (page == "Polishing" || page == "Waxing" ? "PolishingWaxing" : page) + "/Scenes/" + page + ".unity";

        [TestCaseSource(nameof(Pages))]
        public void LocalMigration_IsIdempotentAndNeverSavesTheSource(string page)
        {
            const string folder = "Assets/__PlaytestOptimizationTests";
            Assert.That(AssetDatabase.IsValidFolder(folder), Is.False);
            var source = PathFor(page);
            var original = File.ReadAllBytes(source);
            AssetDatabase.CreateFolder("Assets", "__PlaytestOptimizationTests");
            try
            {
                var copy = folder + "/" + page + ".unity";
                Assert.That(AssetDatabase.CopyAsset(source, copy), Is.True);
                var scene = EditorSceneManager.OpenScene(copy);
                var migration = AppDomain.CurrentDomain.GetAssemblies()
                    .Select(a => a.GetType("InkStone.Editor.ExperienceOptimization")).First(t => t != null);
                var repair = migration.GetMethod("RepairScene", BindingFlags.Static | BindingFlags.Public);
                repair.Invoke(null, new object[] { scene, page });
                EditorSceneManager.SaveScene(scene);
                var first = File.ReadAllBytes(copy);
                repair.Invoke(null, new object[] { scene, page });
                EditorSceneManager.SaveScene(scene);
                if (!first.SequenceEqual(File.ReadAllBytes(copy)))
                {
                    Directory.CreateDirectory("TestResults/Optimization-20261101/Idempotence");
                    File.WriteAllBytes("TestResults/Optimization-20261101/Idempotence/" + page + "-first.txt", first);
                    File.Copy(copy, "TestResults/Optimization-20261101/Idempotence/" + page + "-second.txt", true);
                }
                CollectionAssert.AreEqual(first, File.ReadAllBytes(copy), "Repeated migration changed " + page);
            }
            finally
            {
                EditorSceneManager.OpenScene("Assets/Bootstrap/Scenes/Bootstrap.unity");
                AssetDatabase.DeleteAsset(folder);
                CollectionAssert.AreEqual(original, File.ReadAllBytes(source));
            }
        }

        [Test]
        public void Resize_PreservesAuthoredChildTransforms()
        {
            var owner = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas));
            try
            {
                var safe = new GameObject("Safe", typeof(RectTransform)).GetComponent<RectTransform>(); safe.SetParent(owner.transform);
                safe.sizeDelta = new Vector2(1080, 1920);
                var content = new GameObject("Content", typeof(RectTransform)).GetComponent<RectTransform>(); content.SetParent(safe);
                var child = new GameObject("ReturnButton", typeof(RectTransform)).GetComponent<RectTransform>(); child.SetParent(content);
                child.anchoredPosition = new Vector2(123, 456); child.sizeDelta = new Vector2(300, 200);
                var layout = owner.AddComponent<ResponsivePageLayout>(); layout.Configure(safe, content);
                safe.sizeDelta = new Vector2(1600, 2560); layout.RefreshIfNeeded();
                Assert.That(child.anchoredPosition, Is.EqualTo(new Vector2(123, 456)));
                Assert.That(child.sizeDelta, Is.EqualTo(new Vector2(300, 200)));
                Assert.That(content.rect.width, Is.EqualTo(1080));
            }
            finally { Object.DestroyImmediate(owner); }
        }

        [TestCase("Home", "SettingsButton")]
        [TestCase("Home", "OrderButton")]
        [TestCase("Design", "ConfirmButton")]
        [TestCase("MaterialSelection", "ConfirmButton")]
        [TestCase("Settings", "SaveButton")]
        public void IconButtons_ReserveIndependentTextArea(string page, string name)
        {
            var scene = EditorSceneManager.OpenScene(PathFor(page));
            var button = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Button>(true)).First(b => b.name == name);
            var label = button.transform.Find("Label").GetComponent<Text>();
            Canvas.ForceUpdateCanvases();
            if (button.transform.parent is RectTransform parent) LayoutRebuilder.ForceRebuildLayoutImmediate(parent);
            Assert.That(label.rectTransform.anchorMin.x, Is.GreaterThanOrEqualTo(.42f));
            Assert.That(label.rectTransform.anchorMax.x, Is.LessThanOrEqualTo(.92f));
            Assert.That(label.raycastTarget, Is.False);
            Assert.That(label.resizeTextForBestFit, Is.False);
            Assert.That(button.image.preserveAspect, Is.True);
            Assert.That(((RectTransform)button.transform).rect.height, Is.GreaterThanOrEqualTo(192));
        }
    }
}
