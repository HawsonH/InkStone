using System;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using InkStone.Global.Contracts.Navigation;
using InkStone.Shared;
using InkStone.SceneModules.Home.Contracts;
using InkStone.SceneModules.Contracts.Common;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

namespace InkStone.SceneModules.Home
{
    /// <summary>
    /// Home 场景的轻量导航根节点，仅管理导航动作与动态资源展示。
    /// </summary>
    public sealed class HomeSceneRoot : MonoBehaviour, ISceneModule<HomeRequest, HomeResult>
    {
        [SerializeField] private Button settingsButton;
        [SerializeField] private Button warehouseButton;
        [SerializeField] private Button orderButton;
        [SerializeField] private Button mapButton;
        [FormerlySerializedAs("marketButton")]
        [SerializeField] private Button workshopButton;
        [SerializeField] private Text moneyValueText;
        [SerializeField] private Text staminaValueText;
        [SerializeField] private StaminaStatusView staminaStatusView;
        [SerializeField] private Button staminaButton;
        [SerializeField] private StaminaPurchaseConfirmationView staminaPurchaseDialog;

        private readonly TaskCompletionSource<HomeResult> completion =
            new(TaskCreationOptions.RunContinuationsAsynchronously);
        private SceneModuleContext context;
        private HomeRequest request;
        private CancellationTokenRegistration cancellationRegistration;
        private bool initialized;
        private bool started;
        private bool disposed;
        private bool purchaseInProgress;
        private int currentStamina;
        private int maximumStamina;
        private int coins;

        public SceneId Id => HomeSceneId.Value;

        public Task<HomeResult> Completion => completion.Task;

        private void Awake()
        {
            warehouseButton.onClick.RemoveListener(OpenWarehouse);
            orderButton.onClick.RemoveListener(OpenOrders);
            mapButton.onClick.RemoveListener(OpenMap);
            workshopButton.onClick.RemoveListener(OpenWorkshop);
            warehouseButton.onClick.AddListener(OpenWarehouse);
            orderButton.onClick.AddListener(OpenOrders);
            mapButton.onClick.AddListener(OpenMap);
            workshopButton.onClick.AddListener(OpenWorkshop);
            BindStaminaPurchase();
        }

        public void Initialize(SceneModuleContext sceneContext)
        {
            ThrowIfDisposed();
            context = sceneContext ?? throw new ArgumentNullException(nameof(sceneContext));
            if (context.SceneId != Id)
            {
                throw new ArgumentException(
                    $"Expected scene id '{Id}', but received '{context.SceneId}'.",
                    nameof(sceneContext));
            }
        }

        public void Initialize(SceneModuleContext sceneContext, HomeRequest homeRequest)
        {
            ThrowIfDisposed();
            if (!ReferenceEquals(context, sceneContext))
            {
                throw new InvalidOperationException("Initialize(context) must run before request initialization.");
            }

            request = homeRequest ?? throw new ArgumentNullException(nameof(homeRequest));
            currentStamina = request.CurrentStamina;
            maximumStamina = request.MaximumStamina;
            coins = request.Coins;
            RefreshStatus();
            initialized = true;
        }

        void ISceneModule.Start()
        {
            ThrowIfDisposed();
            if (!initialized)
            {
                throw new InvalidOperationException("The home scene must be initialized before it starts.");
            }

            if (started)
            {
                throw new InvalidOperationException("The home scene can only be started once.");
            }

            started = true;
            SceneModuleViewport.EnsureCamera(gameObject.scene);
            SceneModuleViewport.EnsureCover(gameObject.scene, "Background");
            cancellationRegistration = context.CancellationToken.Register(Dispose);
            RefreshStatus();
        }

        private void BindStaminaPurchase()
        {
            if (staminaStatusView == null)
                staminaStatusView = GetComponentInChildren<StaminaStatusView>(true);
            if (staminaButton == null && staminaStatusView != null)
                staminaButton = staminaStatusView.GetComponent<Button>() ?? staminaStatusView.gameObject.AddComponent<Button>();
            if (staminaButton != null)
            {
                var image = staminaButton.GetComponent<Image>();
                if (image != null)
                {
                    staminaButton.targetGraphic = image;
                    image.raycastTarget = true;
                }
                staminaButton.onClick.RemoveListener(OpenStaminaPurchase);
                staminaButton.onClick.AddListener(OpenStaminaPurchase);
            }
            if (staminaPurchaseDialog == null)
                staminaPurchaseDialog = StaminaPurchaseConfirmationView.GetOrCreate(this);
        }

        private void RefreshStatus()
        {
            if (moneyValueText != null)
                InkStone.Shared.LocalizedText.Set(moneyValueText, coins.ToString("N0", CultureInfo.InvariantCulture));
            if (staminaStatusView != null)
                staminaStatusView.SetValue(currentStamina, maximumStamina);
            else if (staminaValueText != null)
                InkStone.Shared.LocalizedText.Set(staminaValueText, $"{currentStamina} / {maximumStamina}");
            RefreshInteraction();
        }

        private void RefreshInteraction()
        {
            var available = started && !disposed && !completion.Task.IsCompleted && !purchaseInProgress &&
                (staminaPurchaseDialog == null || !staminaPurchaseDialog.IsVisible);
            settingsButton.interactable = available;
            warehouseButton.interactable = available;
            orderButton.interactable = available;
            mapButton.interactable = available;
            workshopButton.interactable = available;
            if (staminaButton != null) staminaButton.interactable = available;
        }

        private void OpenStaminaPurchase()
        {
            if (!started || disposed || completion.Task.IsCompleted || purchaseInProgress || request == null ||
                staminaPurchaseDialog == null || staminaPurchaseDialog.IsVisible)
                return;
            if (currentStamina >= maximumStamina)
            {
                ShowPurchaseDialog("体力已满。", false);
                return;
            }
            if (coins < StaminaPurchaseDefinition.CoinCost)
            {
                ShowPurchaseDialog("银两不足，无法购买体力。", false);
                return;
            }
            ShowPurchaseDialog("花费{0}银两，恢复{1}点体力？", true,
                StaminaPurchaseDefinition.CoinCost, StaminaPurchaseDefinition.StaminaGain);
        }

        private void ShowPurchaseDialog(string key, bool canConfirm, params object[] arguments)
        {
            staminaPurchaseDialog.Show(key, canConfirm, BeginStaminaPurchase, ClosePurchaseDialog, arguments);
            RefreshInteraction();
        }

        private void ClosePurchaseDialog()
        {
            if (purchaseInProgress) return;
            staminaPurchaseDialog.Hide();
            RefreshInteraction();
        }

        private async void BeginStaminaPurchase()
        {
            if (!started || disposed || completion.Task.IsCompleted || purchaseInProgress || request == null)
                return;
            purchaseInProgress = true;
            RefreshInteraction();
            staminaPurchaseDialog.SetBusy("正在恢复体力...");

            try
            {
                var receipt = await request.StaminaPurchase.PurchaseAsync(context.CancellationToken);
                if (disposed || this == null) return;
                currentStamina = receipt.CurrentStamina;
                maximumStamina = receipt.MaximumStamina;
                coins = receipt.Coins;
                if (receipt.Succeeded)
                    staminaPurchaseDialog.Hide();
                else
                    ShowPurchaseDialog(receipt.Message ?? "体力购买失败，请重试。", false);
            }
            catch (Exception)
            {
                if (!disposed && this != null)
                    ShowPurchaseDialog("体力购买失败，请重试。", false);
            }
            finally
            {
                purchaseInProgress = false;
                if (!disposed && this != null) RefreshStatus();
            }
        }
        public void Dispose()
        {
            if (disposed)
            {
                return;
            }

            disposed = true;
            cancellationRegistration.Dispose();
        }
        private void OpenWarehouse() => Complete(HomeResult.OpenWarehouse());

        private void OpenOrders() => Complete(HomeResult.OpenOrders());

        private void OpenMap() => Complete(HomeResult.OpenMap());

        private void OpenWorkshop() => Complete(HomeResult.OpenWorkshop());

        private void Complete(HomeResult result)
        {
            if (!started || disposed || purchaseInProgress ||
                (staminaPurchaseDialog != null && staminaPurchaseDialog.IsVisible) || !completion.TrySetResult(result))
            {
                return;
            }

            settingsButton.interactable = false;
            warehouseButton.interactable = false;
            orderButton.interactable = false;
            mapButton.interactable = false;
            workshopButton.interactable = false;
            if (staminaButton != null) staminaButton.interactable = false;
        }

        private void ThrowIfDisposed()
        {
            if (disposed)
            {
                throw new ObjectDisposedException(nameof(HomeSceneRoot));
            }
        }

        private void OnDestroy()
        {
            Dispose();
            if (warehouseButton != null) warehouseButton.onClick.RemoveListener(OpenWarehouse);
            if (orderButton != null) orderButton.onClick.RemoveListener(OpenOrders);
            if (mapButton != null) mapButton.onClick.RemoveListener(OpenMap);
            if (workshopButton != null) workshopButton.onClick.RemoveListener(OpenWorkshop);
            if (staminaButton != null) staminaButton.onClick.RemoveListener(OpenStaminaPurchase);
            if (staminaPurchaseDialog != null) staminaPurchaseDialog.Hide();
        }
    }
}
