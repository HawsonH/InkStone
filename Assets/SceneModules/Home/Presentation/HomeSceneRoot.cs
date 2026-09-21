using System;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using InkStone.Global.Contracts.Navigation;
using InkStone.SceneModules.Home.Contracts;
using UnityEngine;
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
        [SerializeField] private Button marketButton;
        [SerializeField] private Text moneyValueText;
        [SerializeField] private Text staminaValueText;

        private readonly TaskCompletionSource<HomeResult> completion =
            new(TaskCreationOptions.RunContinuationsAsynchronously);
        private SceneModuleContext context;
        private HomeRequest request;
        private CancellationTokenRegistration cancellationRegistration;
        private bool initialized;
        private bool started;
        private bool disposed;

        public SceneId Id => HomeSceneId.Value;

        public Task<HomeResult> Completion => completion.Task;

        private void Awake()
        {
            warehouseButton.onClick.AddListener(OpenWarehouse);
            orderButton.onClick.AddListener(OpenOrders);
            mapButton.onClick.AddListener(OpenMap);
            marketButton.onClick.AddListener(OpenMarket);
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
            moneyValueText.text = request.Coins.ToString("N0", CultureInfo.InvariantCulture);
            staminaValueText.text = $"{request.CurrentStamina} / {request.MaximumStamina}";
            initialized = true;
        }

        void ISceneModule.Start()
        {
            ThrowIfDisposed();
            if (!initialized || context == null || request == null)
            {
                throw new InvalidOperationException("The home scene must be fully initialized before Start().");
            }

            if (started)
            {
                throw new InvalidOperationException("The home scene can only be started once.");
            }

            started = true;
            cancellationRegistration = context.CancellationToken.Register(Dispose);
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

        private void OpenMarket() => Complete(HomeResult.OpenShop());

        private void Complete(HomeResult result)
        {
            if (!started || disposed || !completion.TrySetResult(result))
            {
                return;
            }

            settingsButton.interactable = false;
            warehouseButton.interactable = false;
            orderButton.interactable = false;
            mapButton.interactable = false;
            marketButton.interactable = false;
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
            if (marketButton != null) marketButton.onClick.RemoveListener(OpenMarket);
        }
    }
}
