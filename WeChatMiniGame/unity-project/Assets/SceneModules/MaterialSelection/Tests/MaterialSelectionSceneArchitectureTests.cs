using System.Linq;
using InkStone.Global.Contracts.Navigation;
using InkStone.SceneModules.Contracts.Common;
using InkStone.SceneModules.MaterialSelection.Contracts;
using InkStone.Shared;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace InkStone.SceneModules.MaterialSelection.Tests
{
    public sealed class MaterialSelectionSceneArchitectureTests
    {
        private const string ScenePath = "Assets/SceneModules/MaterialSelection/Scenes/MaterialSelection.unity";

        [Test]
        public void Scene_HasOneDirectModuleRootAndIsRegisteredForBuild()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var roots = scene.GetRootGameObjects().SelectMany(root => root.GetComponents<MaterialSelectionSceneRoot>()).ToArray();
            Assert.That(roots, Has.Length.EqualTo(1));
            Assert.That(roots[0].transform.parent, Is.Null);
            Assert.That(typeof(ISceneModule<MaterialSelectionRequest, MaterialSelectionResult>).IsAssignableFrom(roots[0].GetType()), Is.True);
            Assert.That(roots[0].Id, Is.EqualTo(MaterialSelectionSceneId.Value));
            Assert.That(EditorBuildSettings.scenes.Any(entry => entry.enabled && entry.path == ScenePath), Is.True);
        }

        [Test]
        public void Scene_UsesAuthoredStoneSelectionPageWithoutLegacyTurntable()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var canvas = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<Canvas>(true)).Single(candidate => candidate.name == "PortraitCanvas");
            var page = canvas.transform.Find("SafeArea/PageContent");
            Assert.That(page, Is.Not.Null);
            Assert.That(page.Find("StoneOrbit"), Is.Not.Null);
            Assert.That(page.Find("StoneIntroductionPanel"), Is.Not.Null);
            Assert.That(page.GetComponentsInChildren<EllipticalStoneCarousel>(true), Has.Length.EqualTo(1));
            Assert.That(page.GetComponentsInChildren<EllipticalStoneCarouselItemView>(true), Has.Length.EqualTo(5));
            Assert.That(page.GetComponentsInChildren<Button>(true).Select(button => button.name), Does.Contain("BackButton"));
            Assert.That(page.GetComponentsInChildren<Button>(true).Select(button => button.name), Does.Contain("ConfirmButton"));
            Assert.That(page.GetComponentsInChildren<Button>(true).Select(button => button.name), Does.Contain("ContinueButton"));
            var descriptionScroll = page.GetComponentsInChildren<ScrollRect>(true).Single();
            Assert.That(descriptionScroll.name, Is.EqualTo("SelectedDescriptionViewport"));
            Assert.That(descriptionScroll.vertical && !descriptionScroll.horizontal, Is.True);
            Assert.That(page.GetComponentsInChildren<FullscreenCoverImage>(true), Is.Empty);
            Assert.That(canvas.transform.Find("SafeArea/MaterialSelectionUI"), Is.Null);
            Assert.That(canvas.transform.Find("SafeArea/TurntableUI"), Is.Null);
            var background = canvas.transform.Find("Background");
            Assert.That(background, Is.Not.Null);
            Assert.That(background.GetComponent<FullscreenCoverImage>(), Is.Not.Null);
            Assert.That(AssetDatabase.LoadAssetAtPath<Sprite>("Assets/SceneModules/MaterialSelection/Art/StoneSelection/workshop_background.png"), Is.Not.Null);
            Assert.That(AssetDatabase.LoadAssetAtPath<Sprite>("Assets/SceneModules/MaterialSelection/Art/StoneSelection/main_stone_selection_panel.png"), Is.Not.Null);
            foreach (var path in new[]
                     {
                         "Assets/SceneModules/MaterialSelection/Art/StoneSelection/workshop_background.png",
                         "Assets/SceneModules/MaterialSelection/Art/StoneSelection/main_stone_selection_panel.png",
                         "Assets/SceneModules/MaterialSelection/Art/StoneSelection/button_return.png",
                         "Assets/SceneModules/MaterialSelection/Art/StoneSelection/button_enter_design.png",
                         "Assets/SceneModules/MaterialSelection/Art/StoneSelection/button_continue.png"
                     })
            {
                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                Assert.That(importer, Is.Not.Null);
                Assert.That(importer.mipmapEnabled, Is.False);
                Assert.That(importer.GetPlatformTextureSettings("Android").textureCompression, Is.EqualTo(TextureImporterCompression.Uncompressed));
            }
        }

        [Test]
        public void Scene_RootReferencesCarouselAndAllNavigationControls()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var root = scene.GetRootGameObjects().Single(owner => owner.GetComponent<MaterialSelectionSceneRoot>() != null).GetComponent<MaterialSelectionSceneRoot>();
            var serialized = new SerializedObject(root);
            Assert.That(serialized.FindProperty("stoneCarousel").objectReferenceValue, Is.Not.Null);
            Assert.That(serialized.FindProperty("selectedName").objectReferenceValue, Is.Not.Null);
            Assert.That(serialized.FindProperty("selectedQuality").objectReferenceValue, Is.Not.Null);
            Assert.That(serialized.FindProperty("selectedScore").objectReferenceValue, Is.Not.Null);
            Assert.That(serialized.FindProperty("selectedDescription").objectReferenceValue, Is.Not.Null);
            Assert.That(serialized.FindProperty("confirmButton").objectReferenceValue, Is.Not.Null);
            Assert.That(serialized.FindProperty("backButton").objectReferenceValue, Is.Not.Null);
            Assert.That(serialized.FindProperty("continueButton").objectReferenceValue, Is.Not.Null);
            Assert.That(serialized.FindProperty("descriptionCatalog").objectReferenceValue, Is.Not.Null);
        }
    }
}
