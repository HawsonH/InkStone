using System.Linq;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace InkStone.SceneModules.Design.Tests
{
    public sealed class DesignWorldSpriteCameraTests
    {
        private const string ScenePath = "Assets/SceneModules/Design/Scenes/Design.unity";

        [Test]
        public void AuthoredScene_CameraRendersWorldSpaceBackgroundAndCards()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var camera = scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<Camera>(true))
                .Single(candidate => candidate.enabled);

            Assert.That(camera.cullingMask, Is.Not.Zero,
                "Design renders its authored background and orbit items as SpriteRenderers.");
            Assert.That(camera.GetComponents<MonoBehaviour>()
                .Any(component => component != null && component.GetType().Name == "PortraitFixedDisplay"), Is.False,
                "Design must cover the full device viewport instead of using fixed 9:16 letterboxing.");
            Assert.That(camera.rect, Is.EqualTo(new Rect(0f, 0f, 1f, 1f)));
            Assert.That(scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<SpriteRenderer>(true))
                .Any(renderer => renderer.name == "Background" && renderer.enabled && renderer.sprite != null), Is.True);
        }

        [Test]
        public void AuthoredScene_UsesUiButtonsAndAStaticInstructionPanel()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var controls = scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<Button>(true))
                .Where(button => button.name == "ReturnButton" || button.name == "ConfirmButton")
                .ToArray();
            var instructionPanel = scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<Image>(true))
                .Single(image => image.name == "InstructionPanel");

            Assert.That(controls, Has.Length.EqualTo(2));
            Assert.That(controls.All(button => button.targetGraphic != null && button.targetGraphic.raycastTarget), Is.True);
            Assert.That(controls.SelectMany(button => button.GetComponentsInChildren<Text>(true)).Any(text => text.text == "开始雕刻"), Is.True);
            Assert.That(instructionPanel.sprite, Is.Not.Null);
            Assert.That(instructionPanel.raycastTarget, Is.False);
            var orbit = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<RectTransform>(true))
                .Single(rect => rect.name == "OrbitWorkArea");
            Assert.That(instructionPanel.rectTransform.anchorMax.y, Is.LessThan(orbit.anchorMin.y));
            Assert.That(instructionPanel.GetComponentInChildren<ScrollRect>(true), Is.Not.Null,
                "Long localized descriptions must scroll without displacing the action.");
            Assert.That(scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<Transform>(true))
                .Single(item => item.name == "ConfirmButton").GetComponent<Button>(), Is.Not.Null);
        }

        [Test]
        public void AuthoredScene_ContainsFiveInkstoneOnlyOrbitViews()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var stack = scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<DesignCardStack>(true))
                .Single();
            var sheets = stack.GetComponentsInChildren<DesignDrawingSheet>(true);

            Assert.That(sheets.Length, Is.GreaterThanOrEqualTo(5));
            Assert.That(sheets.All(sheet => sheet.PaperRenderer == null || !sheet.PaperRenderer.enabled), Is.True,
                "Orbit views must not present the deprecated scroll/paper layer.");
        }
    }
}
