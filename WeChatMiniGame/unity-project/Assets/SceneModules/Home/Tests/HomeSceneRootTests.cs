using System;
using System.Threading;
using InkStone.Global.Contracts.Navigation;
using InkStone.SceneModules.Home.Contracts;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace InkStone.SceneModules.Home.Tests
{
    public sealed class HomeSceneRootTests
    {
        private GameObject owner = null!;
        private HomeSceneRoot root = null!;
        private Button settingsButton = null!;
        private Button warehouseButton = null!;
        private Button orderButton = null!;
        private Button mapButton = null!;
        private Button workshopButton = null!;
        private Text moneyValueText = null!;
        private Text staminaValueText = null!;

        [SetUp]
        public void SetUp()
        {
            owner = new GameObject("HomeSceneRoot", typeof(RectTransform), typeof(Canvas));
            owner.SetActive(false);
            root = owner.AddComponent<HomeSceneRoot>();
            settingsButton = CreateButton("SettingsButton");
            warehouseButton = CreateButton("WarehouseButton");
            orderButton = CreateButton("OrderButton");
            mapButton = CreateButton("MapButton");
            workshopButton = CreateButton("WorkshopButton");
            moneyValueText = CreateText("MoneyValue");
            staminaValueText = CreateText("StaminaValue");

            var serialized = new SerializedObject(root);
            serialized.FindProperty("settingsButton").objectReferenceValue = settingsButton;
            serialized.FindProperty("warehouseButton").objectReferenceValue = warehouseButton;
            serialized.FindProperty("orderButton").objectReferenceValue = orderButton;
            serialized.FindProperty("mapButton").objectReferenceValue = mapButton;
            serialized.FindProperty("workshopButton").objectReferenceValue = workshopButton;
            serialized.FindProperty("moneyValueText").objectReferenceValue = moneyValueText;
            serialized.FindProperty("staminaValueText").objectReferenceValue = staminaValueText;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            owner.SetActive(true);
            // EditMode does not dispatch the runtime Awake lifecycle.
            typeof(HomeSceneRoot).GetMethod("Awake",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!.Invoke(root, null);
        }

        [TearDown]
        public void TearDown() => UnityEngine.Object.DestroyImmediate(owner);
        [TestCase("WarehouseButton", HomeAction.OpenWarehouse)]
        [TestCase("OrderButton", HomeAction.OpenOrders)]
        [TestCase("MapButton", HomeAction.OpenMap)]
        [TestCase("WorkshopButton", HomeAction.OpenWorkshop)]
        public void NavigationButton_ReturnsExpectedResultAndDisablesEveryNavigationButton(
            string buttonName,
            HomeAction expectedAction)
        {
            StartModule(new HomeRequest(12, 20, 88, 3));

            Button(buttonName).onClick.Invoke();
            Assert.That(root.Completion.IsCompleted, Is.True, "Navigation click must complete synchronously.");
            var result = root.Completion.GetAwaiter().GetResult();

            Assert.That(result.Action, Is.EqualTo(expectedAction));
            AssertPrimaryNavigationButtonsDisabled();
        }

        [Test]
        public void Initialize_DisplaysTheCurrentResourceSnapshot()
        {
            StartModule(new HomeRequest(12, 20, 1234, 3));

            Assert.That(moneyValueText.text, Is.EqualTo("1,234"));
            Assert.That(staminaValueText.text, Is.EqualTo("12 / 20"));
        }

        [Test]
        public void Dispose_RemovesEveryListenerAndIsIdempotent()
        {
            using var cancellation = new CancellationTokenSource();
            StartModule(new HomeRequest(20, 20, 0, 0), cancellation.Token);

            Assert.DoesNotThrow(() =>
            {
                root.Dispose();
                root.Dispose();
                cancellation.Cancel();
            });
            settingsButton.onClick.Invoke();
            warehouseButton.onClick.Invoke();
            orderButton.onClick.Invoke();
            mapButton.onClick.Invoke();
            workshopButton.onClick.Invoke();

            Assert.That(root.Completion.IsCompleted, Is.False);
        }

        private void StartModule(HomeRequest request, CancellationToken cancellationToken = default)
        {
            var context = new SceneModuleContext(HomeSceneId.Value, cancellationToken, new SilentLogger());
            root.Initialize(context);
            root.Initialize(context, request);
            ((ISceneModule)root).Start();
        }

        private Button CreateButton(string name)
        {
            var buttonOwner = new GameObject(name, typeof(RectTransform), typeof(Button));
            buttonOwner.transform.SetParent(owner.transform);
            return buttonOwner.GetComponent<Button>();
        }

        private Text CreateText(string name)
        {
            var textOwner = new GameObject(name, typeof(RectTransform), typeof(Text));
            textOwner.transform.SetParent(owner.transform);
            return textOwner.GetComponent<Text>();
        }

        private Button Button(string name) => name switch
        {
            "SettingsButton" => settingsButton,
            "WarehouseButton" => warehouseButton,
            "OrderButton" => orderButton,
            "MapButton" => mapButton,
            "WorkshopButton" => workshopButton,
            _ => throw new ArgumentOutOfRangeException(nameof(name), name, null)
        };

        private void AssertPrimaryNavigationButtonsDisabled()
        {
            Assert.That(warehouseButton.interactable, Is.False);
            Assert.That(orderButton.interactable, Is.False);
            Assert.That(mapButton.interactable, Is.False);
            Assert.That(workshopButton.interactable, Is.False);
        }

        private sealed class SilentLogger : ISceneModuleLogger
        {
            public void Info(SceneId sceneId, string message) { }
            public void Error(SceneId sceneId, string message, Exception exception) { }
        }
    }
}
