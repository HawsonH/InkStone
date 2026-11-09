using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace InkStone.SceneModules.Settlement.Tests
{
    public sealed class SettlementGeneratedPanelTests
    {
        [Test]
        public void SettlementScene_UsesAuthoredResultsPanel()
        {
            const string scenePath = "Assets/SceneModules/Settlement/Scenes/Settlement.unity";
            const string panelPath = "Assets/SceneModules/Settlement/Art/UIv04/results_main_panel.png";
            var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Additive);
            try
            {
                var panel = scene.GetRootGameObjects()
                    .SelectMany(root => root.GetComponentsInChildren<Image>(true))
                    .Single(image => image.name == "SettlementPanel");
                var importer = AssetImporter.GetAtPath(panelPath) as TextureImporter;

                Assert.That(AssetDatabase.GetAssetPath(panel.sprite), Is.EqualTo(panelPath));
                Assert.That(panel.type, Is.EqualTo(Image.Type.Sliced));
                Assert.That(importer, Is.Not.Null);
                Assert.That(importer.mipmapEnabled, Is.False);
                Assert.That(importer.alphaIsTransparency, Is.True);
                Assert.That(importer.wrapMode, Is.EqualTo(TextureWrapMode.Clamp));
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }
    }
}
