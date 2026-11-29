using System.Collections;
using System.Collections.Generic;
using System.Threading;
using InkStone.Global.Contracts.Navigation;
using InkStone.SceneModules.Contracts.Common;
using InkStone.SceneModules.Design.Contracts;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace InkStone.SceneModules.Design.PlayModeTests
{
    public sealed class DesignPhysicalInputTests : InputTestFixture
    {
        private const string ScenePath = "Assets/SceneModules/Design/Scenes/Design.unity";

        [UnityTest]
        public IEnumerator StartCarvingButton_ReceivesInputSystemClickAndCompletesSelection()
        {
            yield return LoadAndStart();
            var root = Object.FindAnyObjectByType<DesignSceneRoot>();
            var confirm = GameObject.Find("ConfirmButton").GetComponent<Button>();
            var mouse = InputSystem.AddDevice<Mouse>();
            var clicked = false;
            confirm.onClick.AddListener(() => clicked = true);

            // InputSystemUIInputModule enables its actions during its update pass.
            // Match a real scene transition before issuing the first pointer event.
            yield return null;

            AssertWorldBackgroundCoversViewport();
            Screen.SetResolution(1080, 2400, false);
            yield return null;
            AssertWorldBackgroundCoversViewport();

            Assert.That(confirm.interactable, Is.True,
                $"Start-carving is disabled: {GameObject.Find("InstructionText").GetComponent<Text>().text}");
            var instruction = GameObject.Find("InstructionText").GetComponent<Text>().text;
            Assert.That(instruction, Does.Contain("莲华"));
            Assert.That(instruction, Does.Contain("莲华端砚"));
            Assert.That(instruction, Does.Contain("端石 · 长方形 · 普通石"));

            yield return Click(mouse, confirm.GetComponent<RectTransform>());

            Assert.That(clicked, Is.True, "The start-carving button did not invoke its click event.");
            Assert.That(root.Completion.IsCompleted, Is.True);
            var result = root.Completion.GetAwaiter().GetResult();
            Assert.That(result.Outcome, Is.EqualTo(DesignOutcome.Confirmed));
            Assert.That(result.DesignId, Is.EqualTo("design.plain-rectangle"));
        }

        private static IEnumerator LoadAndStart()
        {
            Screen.SetResolution(1080, 1920, false);
            yield return SceneManager.LoadSceneAsync(ScenePath, LoadSceneMode.Single);
            var root = Object.FindAnyObjectByType<DesignSceneRoot>();
            Assert.That(root, Is.Not.Null);
            var context = new SceneModuleContext(DesignSceneId.Value, CancellationToken.None, new SilentLogger());
            root.Initialize(context);
            root.Initialize(context, new DesignRequest(Stone(), Designs()));
            ((ISceneModule)root).Start();
            Canvas.ForceUpdateCanvases();
            yield return null;
        }

        private IEnumerator Click(Mouse mouse, RectTransform target)
        {
            var position = RectTransformUtility.WorldToScreenPoint(null, target.position);
            AssertUiRaycastHits(target.gameObject, position);
            Set(mouse.position, position);
            ProcessUiInput();
            yield return null;
            Press(mouse.leftButton);
            ProcessUiInput();
            yield return null;
            Release(mouse.leftButton);
            ProcessUiInput();
            yield return null;
        }

        private static void AssertUiRaycastHits(GameObject expected, Vector2 position)
        {
            var raycaster = Object.FindAnyObjectByType<GraphicRaycaster>();
            Assert.That(raycaster, Is.Not.Null);
            var results = new List<RaycastResult>();
            raycaster.Raycast(new PointerEventData(EventSystem.current) { position = position }, results);
            Assert.That(results.Exists(result => result.gameObject == expected), Is.True,
                $"The start-carving button must receive pointer input. Hits: {string.Join(", ", results.ConvertAll(result => result.gameObject.name))}");
        }

        private static void ProcessUiInput()
        {
            Assert.That(EventSystem.current, Is.Not.Null);
            EventSystem.current.UpdateModules();
            EventSystem.current.currentInputModule.Process();
        }

        private static void AssertWorldBackgroundCoversViewport()
        {
            var camera = Camera.main;
            var background = GameObject.Find("Background").GetComponent<SpriteRenderer>();
            var minimum = camera.ViewportToWorldPoint(new Vector3(0f, 0f, 10f));
            var maximum = camera.ViewportToWorldPoint(new Vector3(1f, 1f, 10f));
            var bounds = background.bounds;

            Assert.That(bounds.min.x, Is.LessThanOrEqualTo(minimum.x));
            Assert.That(bounds.min.y, Is.LessThanOrEqualTo(minimum.y));
            Assert.That(bounds.max.x, Is.GreaterThanOrEqualTo(maximum.x));
            Assert.That(bounds.max.y, Is.GreaterThanOrEqualTo(maximum.y));
        }

        private static StoneSnapshot Stone() => new(
            "stone-1",
            "raw-stone.material.duan.rectangle",
            "端溪原石",
            "shape.rectangle",
            "长方形",
            "material.duan",
            "端石",
            "grade.common",
            "普通石",
            12);

        private static IReadOnlyList<DesignOptionSnapshot> Designs() => new[]
        {
            new DesignOptionSnapshot("design.plain-rectangle", "莲华", "莲华端砚"),
            new DesignOptionSnapshot("design.cloud-rectangle", "云纹", "云纹端砚"),
            new DesignOptionSnapshot("design.crane-rectangle", "松鹤", "松鹤端砚"),
            new DesignOptionSnapshot("design.landscape-rectangle", "山水", "山水端砚"),
            new DesignOptionSnapshot("design.bamboo-rectangle", "竹纹", "竹纹端砚")
        };

        private sealed class SilentLogger : ISceneModuleLogger
        {
            public void Info(SceneId sceneId, string message) { }
            public void Error(SceneId sceneId, string message, System.Exception exception) { }
        }
    }
}
