using System;
using System.IO;
using System.Linq;
using InkStone.Shared.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace InkStone.Shared.Editor.Tests
{
    public sealed class AuthoredUiControlArtTests
    {
        [TestCase("Settings", 7)]
        [TestCase("Map", 2)]
        [TestCase("Polishing", 4)]
        [TestCase("Waxing", 4)]
        [TestCase("Warehouse", 1)]
        public void ControlArtSurvivesSaveReloadWithoutChangingGeometryOrInputState(string page, int expected)
        {
            var setup = EditorSceneManager.GetSceneManagerSetup();
            var folder = "Assets/__UiControlArtTest_" + Guid.NewGuid().ToString("N");
            Directory.CreateDirectory(folder);
            try
            {
                var module = page == "Polishing" || page == "Waxing" ? "PolishingWaxing" : page;
                var scene = EditorSceneManager.OpenScene("Assets/SceneModules/" + module + "/Scenes/" + page + ".unity", OpenSceneMode.Additive);
                var components = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Component>(true))
                    .Where(c => c != null && !(c is Image)).ToArray();
                var before = components.Select(c => EditorJsonUtility.ToJson(c)).ToArray();
                AuthoredUiControlArt.Apply(scene);
                CollectionAssert.AreEqual(before, components.Select(c => EditorJsonUtility.ToJson(c)).ToArray(), "Only Image art properties may change.");
                var art = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Image>(true))
                    .Where(i => AssetDatabase.GetAssetPath(i.sprite).StartsWith(AuthoredUiControlArt.Controls, StringComparison.Ordinal)
                        || (page == "Map" && (i.name == "Surface" || i.name == "Dialog"))).ToArray();
                Assert.That(art, Has.Length.EqualTo(expected));
                foreach (var item in art) Assert.That(item.sprite, Is.Not.Null, item.name);
                var snapshots = art.Select(Snapshot).OrderBy(s => s).ToArray();
                var path = folder + "/Reload.unity";
                Assert.That(EditorSceneManager.SaveScene(scene, path), Is.True);
                EditorSceneManager.CloseScene(scene, true);
                scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
                var reloaded = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Image>(true))
                    .Where(i => snapshots.Any(s => s.StartsWith(Hierarchy(i.transform) + "|", StringComparison.Ordinal)))
                    .Select(Snapshot).OrderBy(s => s).ToArray();
                CollectionAssert.AreEqual(snapshots, reloaded);
                EditorSceneManager.CloseScene(scene, true);
            }
            finally
            {
                EditorSceneManager.RestoreSceneManagerSetup(setup);
                AssetDatabase.Refresh();
                AssetDatabase.DeleteAsset(folder);
            }
        }

        [TestCase("Slider")]
        [TestCase("Toggle")]
        [TestCase("ProgressBar")]
        public void SharedControlsKeepAuthoredArtThroughStyleAndValueChanges(string name)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Shared/UI/Prefabs/" + name + ".prefab");
            var owner = Object.Instantiate(prefab);
            try
            {
                owner.name = name;
                var images = owner.GetComponentsInChildren<Image>(true);
                var before = images.Select(Snapshot).ToArray();
                AuthoredUiControlArt.ApplySharedPrefab(owner);
                CollectionAssert.AreEqual(before, images.Select(Snapshot).ToArray(), "The serialized prefab must already contain its final control art.");
                foreach (var style in owner.GetComponentsInChildren<UiSurfaceStyle>(true)) style.Apply();
                CollectionAssert.AreEqual(before, images.Select(Snapshot).ToArray());
                var slider = owner.GetComponent<Slider>();
                if (slider != null)
                {
                    foreach (var value in new[] { 0f, .5f, 1f })
                    {
                        slider.normalizedValue = value;
                        Assert.That(slider.normalizedValue, Is.EqualTo(value).Within(.001));
                        Assert.That(slider.fillRect.GetComponent<Image>().sprite, Is.Not.Null);
                        Assert.That(slider.handleRect.GetComponent<Image>().sprite, Is.Not.Null);
                    }
                }
                var toggle = owner.GetComponent<Toggle>();
                if (toggle != null)
                {
                    toggle.isOn = false;
                    toggle.isOn = true;
                    Assert.That(toggle.isOn, Is.True);
                    Assert.That(((Image)toggle.graphic).sprite, Is.Not.Null);
                }
                if (name == "ProgressBar")
                {
                    var fill = owner.transform.Find("Fill").GetComponent<Image>();
                    var method = fill.fillMethod;
                    var origin = fill.fillOrigin;
                    foreach (var value in new[] { 0f, .5f, 1f })
                    {
                        fill.fillAmount = value;
                        AuthoredUiControlArt.ApplySharedPrefab(owner);
                        Assert.That(fill.sprite, Is.Not.Null);
                        Assert.That(fill.type, Is.EqualTo(Image.Type.Filled));
                        Assert.That(fill.fillAmount, Is.EqualTo(value));
                        Assert.That(fill.fillMethod, Is.EqualTo(method));
                        Assert.That(fill.fillOrigin, Is.EqualTo(origin));
                    }
                }
            }
            finally { Object.DestroyImmediate(owner); }
        }

        [TestCase("ink_checkmark.png")]
        [TestCase("stone_thumb.png")]
        [TestCase("ink_layer_marker.png")]
        [TestCase("brush_fill.png")]
        public void ControlTexturesImportAsTransparentSprites(string name)
        {
            var path = AuthoredUiControlArt.Controls + name;
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            Assert.That(sprite, Is.Not.Null);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            Assert.That(importer.textureType, Is.EqualTo(TextureImporterType.Sprite));
            Assert.That(importer.alphaIsTransparency, Is.True);
            Assert.That(importer.mipmapEnabled, Is.False);
            Assert.That(sprite.border.x + sprite.border.z, Is.LessThan(sprite.rect.width));
            Assert.That(sprite.border.y + sprite.border.w, Is.LessThan(sprite.rect.height));
        }

        [TestCase("Polishing")]
        [TestCase("Waxing")]
        public void NewUnsavedCraftScenesReceiveArtBeforeTheirFirstSave(string page)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            try
            {
                var owner = new GameObject("ProgressFill", typeof(RectTransform), typeof(Image));
                UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(owner, scene);
                var fill = owner.GetComponent<Image>();
                fill.fillMethod = Image.FillMethod.Vertical;
                fill.fillOrigin = 1;
                fill.fillAmount = .5f;
                AuthoredUiControlArt.Apply(scene, page);
                Assert.That(fill.sprite, Is.Not.Null);
                Assert.That(fill.type, Is.EqualTo(Image.Type.Filled));
                Assert.That(fill.fillMethod, Is.EqualTo(Image.FillMethod.Vertical));
                Assert.That(fill.fillOrigin, Is.EqualTo(1));
                Assert.That(fill.fillAmount, Is.EqualTo(.5f));
            }
            finally { EditorSceneManager.CloseScene(scene, true); }
        }

        private static string Snapshot(Image image) => Hierarchy(image.transform) + "|" + AssetDatabase.GetAssetPath(image.sprite)
            + "|" + image.type + "|" + image.preserveAspect + "|" + image.fillMethod + "|" + image.fillOrigin + "|" + image.fillAmount;

        private static string Hierarchy(Transform item) => item.parent == null ? item.name : Hierarchy(item.parent) + "/" + item.name;
    }
}
