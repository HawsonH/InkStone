using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using InkStone.Global.Contracts.Localization;
using InkStone.Global.Contracts.Navigation;
using InkStone.Global.Runtime.Navigation;
using InkStone.SceneModules.Contracts.Common;
using InkStone.SceneModules.Home.Contracts;
using InkStone.Shared;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace InkStone.SceneModules.Home.PlayModeTests
{
    public sealed class HomeStaminaPurchaseInputTests : InputTestFixture
    {
        private const string HomePath = "Assets/SceneModules/Home/Scenes/Home.unity";
        private Task<HomeResult> navigation;
        private CancellationTokenSource lifetime;
        private InputActionAsset actions;
        private Scene Scene => SceneManager.GetSceneByPath(HomePath);
        private StaminaPurchaseConfirmationView Dialog => Find<StaminaPurchaseConfirmationView>();
        private Button Confirm => Dialog.GetComponentsInChildren<Button>(true).Single(button => button.name == "ConfirmButton");
        private Button Cancel => Dialog.GetComponentsInChildren<Button>(true).Single(button => button.name == "CancelButton");

        public override void Setup()
        {
            base.Setup();
            // Earlier non-fixture tests may have resolved the shared UI actions against real devices.
            // Those cached controls have no state memory in the isolated test runtime, so re-resolve.
            ReResolveSharedUiActions();
        }

        public override void TearDown()
        {
            base.TearDown();
            // Hand the shared UI actions back resolved against the restored runtime's devices.
            ReResolveSharedUiActions();
        }

        private static void ReResolveSharedUiActions()
        {
            foreach (var asset in Resources.FindObjectsOfTypeAll<InputActionAsset>())
            {
                var mask = asset.bindingMask;
                // Changing the mask forces a binding re-resolution against the current devices.
                asset.bindingMask = new InputBinding { groups = "__reresolve__" };
                asset.bindingMask = mask;
            }
        }

        [UnityTest]
        public IEnumerator MousePurchase_ConfirmsOnceAndRefreshesBothResources()
        {
            var purchase = new Purchase();
            yield return Open(12, 100, purchase);
            var mouse = InputSystem.AddDevice<Mouse>();
            yield return Click(mouse, Find<Button>("StaminaStatus"));
            Assert.That(Dialog.IsVisible, Is.True);
            Assert.That(Message(), Is.EqualTo("花费100银两，恢复1点体力？"));
            Assert.That(purchase.Calls, Is.Zero);
            LanguageState.Set(GameLanguage.English);
            Assert.That(Message(), Is.EqualTo("Spend 100 silver to restore 1 stamina?"));
            Assert.That(Confirm.GetComponentInChildren<Text>().text, Is.EqualTo("Confirm"));
            Assert.That(Cancel.GetComponentInChildren<Text>().text, Is.EqualTo("Cancel"));
            LanguageState.Set(GameLanguage.ChineseSimplified);
            Assert.That(Confirm.GetComponentInChildren<Text>().text, Is.EqualTo("确认"));
            Assert.That(Cancel.GetComponentInChildren<Text>().text, Is.EqualTo("取消"));
            yield return Click(mouse, Confirm);
            Assert.That(purchase.Calls, Is.EqualTo(1));
            Assert.That(Dialog.IsVisible, Is.False);
            Assert.That(Find<Text>("StaminaValue").text, Is.EqualTo("13 / 20"));
            Assert.That(Find<Text>("MoneyValue").text, Is.EqualTo("0"));
            Assert.That(navigation.IsCompleted, Is.False);
            Assert.That(Find<Button>("WarehouseButton").interactable, Is.True);
        }

        [UnityTest]
        public IEnumerator TouchPurchase_ReceivesRealSingleFingerClicks()
        {
            var purchase = new Purchase();
            yield return Open(12, 100, purchase);
            var touchscreen = InputSystem.AddDevice<Touchscreen>();
            yield return Tap(touchscreen, Find<Button>("StaminaStatus"));
            Assert.That(Dialog.IsVisible, Is.True);
            yield return Tap(touchscreen, Confirm);
            Assert.That(purchase.Calls, Is.EqualTo(1));
            Assert.That(Find<Text>("StaminaValue").text, Is.EqualTo("13 / 20"));
        }

        [UnityTest]
        public IEnumerator CancelAndRepeatedOpening_DoNotSpendOrBlockNavigation()
        {
            var purchase = new Purchase();
            yield return Open(12, 100, purchase);
            var mouse = InputSystem.AddDevice<Mouse>();
            for (var iteration = 0; iteration < 3; iteration++)
            {
                yield return Click(mouse, Find<Button>("StaminaStatus"));
                Assert.That(Find<Button>("SettingsButton").interactable, Is.False);
                yield return Click(mouse, Cancel);
                Assert.That(Dialog.IsVisible, Is.False);
            }
            Assert.That(purchase.Calls, Is.Zero);
            Assert.That(Find<Text>("MoneyValue").text, Is.EqualTo("100"));
            yield return Click(mouse, Find<Button>("WarehouseButton"));
            yield return Until(() => navigation.IsCompleted);
            Assert.That(navigation.Result.Action, Is.EqualTo(HomeAction.OpenWarehouse));
        }

        [UnityTest]
        public IEnumerator FullStaminaAndInsufficientSilver_ShowReasonsWithoutPurchase()
        {
            var purchase = new Purchase();
            yield return Open(20, 100, purchase);
            var mouse = InputSystem.AddDevice<Mouse>();
            yield return Click(mouse, Find<Button>("StaminaStatus"));
            Assert.That(Message(), Is.EqualTo("体力已满。"));
            Assert.That(Confirm.interactable, Is.False);
            yield return Click(mouse, Cancel);
            yield return Click(mouse, Find<Button>("WarehouseButton"));
            yield return Until(() => navigation.IsCompleted);

            yield return Open(12, 99, purchase);
            yield return Click(mouse, Find<Button>("StaminaStatus"));
            Assert.That(Message(), Is.EqualTo("银两不足，无法购买体力。"));
            Assert.That(Confirm.interactable, Is.False);
            Assert.That(purchase.Calls, Is.Zero);
        }

        [UnityTest]
        public IEnumerator PendingSave_BlocksDuplicatesCancelAndNavigationUntilCompletion()
        {
            var pending = new TaskCompletionSource<StaminaPurchaseReceipt>();
            var purchase = new Purchase { Submit = () => pending.Task };
            yield return Open(19, 100, purchase);
            var mouse = InputSystem.AddDevice<Mouse>();
            yield return Click(mouse, Find<Button>("StaminaStatus"));
            yield return Click(mouse, Confirm);
            for (var iteration = 0; iteration < 3; iteration++)
            {
                yield return Click(mouse, Confirm);
                yield return Click(mouse, Cancel);
                Find<Button>("WarehouseButton").onClick.Invoke();
            }
            Assert.That(purchase.Calls, Is.EqualTo(1));
            Assert.That(Dialog.IsVisible, Is.True);
            Assert.That(navigation.IsCompleted, Is.False);
            Assert.That(Find<Button>("SettingsButton").interactable, Is.False);
            Assert.That(Find<Text>("MoneyValue").text, Is.EqualTo("100"));
            pending.SetResult(new StaminaPurchaseReceipt(true, 20, 20, 0));
            yield return Until(() => !Dialog.IsVisible);
            Assert.That(Find<Text>("StaminaValue").text, Is.EqualTo("20 / 20"));
            Assert.That(Find<Button>("StaminaStatus").interactable, Is.True);
        }

        [UnityTest]
        public IEnumerator FailuresAndExceptions_RestoreControlsAndAllowRetry()
        {
            var purchase = new Purchase();
            yield return Open(12, 100, purchase);
            var mouse = InputSystem.AddDevice<Mouse>();
            var failures = new Func<Task<StaminaPurchaseReceipt>>[]
            {
                () => throw new InvalidOperationException("Synchronous failure"),
                () => Task.FromException<StaminaPurchaseReceipt>(new InvalidOperationException("Async failure")),
                () => Task.FromCanceled<StaminaPurchaseReceipt>(new CancellationToken(true)),
                () => Task.FromResult(new StaminaPurchaseReceipt(false, 12, 20, 100,
                    "体力购买未保存，已恢复原状态。请重试。"))
            };
            foreach (var failure in failures)
            {
                purchase.Submit = failure;
                yield return Click(mouse, Find<Button>("StaminaStatus"));
                yield return Click(mouse, Confirm);
                Assert.That(Dialog.IsVisible, Is.True);
                Assert.That(Confirm.interactable, Is.False);
                Assert.That(Cancel.interactable, Is.True);
                yield return Click(mouse, Cancel);
                Assert.That(Find<Button>("StaminaStatus").interactable, Is.True);
                Assert.That(Find<Button>("WarehouseButton").interactable, Is.True);
                Assert.That(Find<Text>("MoneyValue").text, Is.EqualTo("100"));
            }
            purchase.Submit = () => Task.FromResult(new StaminaPurchaseReceipt(true, 13, 20, 0));
            yield return Click(mouse, Find<Button>("StaminaStatus"));
            yield return Click(mouse, Confirm);
            Assert.That(Dialog.IsVisible, Is.False);
            Assert.That(purchase.Calls, Is.EqualTo(5));
        }

        [UnityTest]
        public IEnumerator PurchaseDialog_CapturesPortraitAndLongScreenInBothLanguages()
        {
            yield return Open(12, 100, new Purchase());
            var mouse = InputSystem.AddDevice<Mouse>();
            yield return Click(mouse, Find<Button>("StaminaStatus"));
            foreach (var language in new[] { GameLanguage.ChineseSimplified, GameLanguage.English })
            {
                LanguageState.Set(language);
                foreach (var size in new[] { new Vector2Int(1080, 1920), new Vector2Int(1080, 2400) })
                    yield return Capture(size, language);
            }
        }

        private IEnumerator Open(int stamina, int coins, Purchase purchase)
        {
            LanguageState.Set(GameLanguage.ChineseSimplified);
            Screen.SetResolution(1080, 1920, false);
            lifetime?.Dispose();
            lifetime = new CancellationTokenSource();
            var registry = new SceneRegistrationRegistry();
            registry.Register(new SceneRegistration(HomeSceneId.Value, HomePath));
            var logger = new UnitySceneModuleLogger();
            var navigator = new SceneNavigator(registry, new SceneManagerSceneLoader(),
                new DefaultSceneModuleScopeFactory(logger), logger);
            navigation = navigator.NavigateAsync<HomeRequest, HomeResult>(HomeSceneId.Value,
                new HomeRequest(stamina, 20, coins, 0, purchase), lifetime.Token);
            yield return Until(() => Scene.IsValid() && Scene.isLoaded && Scene.GetRootGameObjects()
                .Any(owner => owner.GetComponent<HomeSceneRoot>() != null));
            var module = Find<InputSystemUIInputModule>();
            if (actions != null) Object.Destroy(actions);
            actions = Object.Instantiate(module.actionsAsset);
            module.actionsAsset = actions;
            yield return null;
            yield return null;
            Assert.That(navigation.IsFaulted, Is.False, navigation.Exception?.ToString());
        }

        private IEnumerator Click(Mouse mouse, Button button)
        {
            yield return null;
            var position = PointerPosition(button);
            Set(mouse.position, position);
            ProcessInput();
            yield return null;
            Press(mouse.leftButton);
            ProcessInput();
            yield return null;
            Release(mouse.leftButton);
            ProcessInput();
            yield return null;
        }

        private IEnumerator Tap(Touchscreen screen, Button button)
        {
            var position = PointerPosition(button);
            BeginTouch(1, position, screen: screen);
            ProcessInput();
            yield return null;
            EndTouch(1, position, screen: screen);
            ProcessInput();
            yield return null;
        }

        private static Vector2 PointerPosition(Button button)
        {
            Canvas.ForceUpdateCanvases();
            var position = RectTransformUtility.WorldToScreenPoint(null, button.transform.position);
            var hits = new List<RaycastResult>();
            EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = position }, hits);
            Assert.That(hits, Is.Not.Empty, $"{button.name}: position={position}, screen={Screen.width}x{Screen.height}, " +
                $"active={button.gameObject.activeInHierarchy}, depth={button.image.depth}, raycast={button.image.raycastTarget}, " +
                $"canvas={button.image.canvas.renderMode}");
            Assert.That(ExecuteEvents.GetEventHandler<IPointerClickHandler>(hits[0].gameObject),
                Is.SameAs(button.gameObject), "Top raycast must target " + button.name);
            return position;
        }

        private static void ProcessInput()
        {
            EventSystem.current.UpdateModules();
            EventSystem.current.currentInputModule.Process();
        }

        private T Find<T>(string name = null) where T : Component => Scene.GetRootGameObjects()
            .SelectMany(owner => owner.GetComponentsInChildren<T>(true))
            .Single(component => name == null || component.name == name);

        private string Message() => Dialog.GetComponentsInChildren<Text>(true).Single(text => text.name == "Message").text;

        private static IEnumerator Until(Func<bool> condition)
        {
            for (var frame = 0; frame < 600 && !condition(); frame++) yield return null;
            Assert.That(condition(), Is.True, "Timed out waiting for Home purchase flow.");
        }

        [UnityTearDown]
        public IEnumerator Unload()
        {
            lifetime?.Cancel();
            if (navigation != null) yield return Until(() => navigation.IsCompleted);
            if (Scene.IsValid() && Scene.isLoaded) yield return SceneManager.UnloadSceneAsync(Scene);
            lifetime?.Dispose();
            lifetime = null;
            if (actions != null) Object.Destroy(actions);
            LanguageState.Set(GameLanguage.ChineseSimplified);
        }

        private IEnumerator Capture(Vector2Int size, GameLanguage language)
        {
            var camera = Find<Camera>();
            var canvas = Find<Canvas>("HomeCanvas");
            var mode = canvas.renderMode;
            var worldCamera = canvas.worldCamera;
            var originalTarget = camera.targetTexture;
            var originalMask = camera.cullingMask;
            var originalAspect = camera.aspect;
            var originalDistance = canvas.planeDistance;
            var target = new RenderTexture(size.x, size.y, 24);
            var previous = RenderTexture.active;
            var pixels = new Texture2D(size.x, size.y, TextureFormat.RGBA32, false);
            try
            {
                camera.targetTexture = target;
                target.Create();
                camera.cullingMask = ~0;
                camera.aspect = size.x / (float)size.y;
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = camera;
                canvas.planeDistance = 1f;
                Canvas.ForceUpdateCanvases();
                yield return null;
                yield return null;
                camera.Render();
                RenderTexture.active = target;
                pixels.ReadPixels(new Rect(0, 0, size.x, size.y), 0, 0);
                pixels.Apply();
                Assert.That(pixels.GetPixels32().Where((pixel, index) => index % 10000 == 0)
                    .Select(pixel => pixel.r + pixel.g + pixel.b).Distinct().Count(), Is.GreaterThan(5), "Capture must contain a rendered UI.");
                var folder = Path.Combine(Application.dataPath, "../TestResults/HomeStaminaPurchase");
                Directory.CreateDirectory(folder);
                File.WriteAllBytes(Path.Combine(folder, language + "-" + size.x + "x" + size.y + ".png"), pixels.EncodeToPNG());
            }
            finally
            {
                canvas.renderMode = mode;
                canvas.worldCamera = worldCamera;
                camera.targetTexture = originalTarget;
                camera.cullingMask = originalMask;
                camera.aspect = originalAspect;
                canvas.planeDistance = originalDistance;
                RenderTexture.active = previous;
                target.Release();
                Object.Destroy(target);
                Object.Destroy(pixels);
            }
        }

        private sealed class Purchase : IStaminaPurchaseSubmission
        {
            public int Calls;
            public Func<Task<StaminaPurchaseReceipt>> Submit = () => Task.FromResult(new StaminaPurchaseReceipt(true, 13, 20, 0));
            public Task<StaminaPurchaseReceipt> PurchaseAsync(CancellationToken cancellationToken)
            {
                Calls++;
                return Submit();
            }
        }
    }
}
