using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using InkStone.GameContent.Art;
using InkStone.Global.Contracts.Navigation;
using InkStone.Shared;
using InkStone.SceneModules.Shop.Contracts;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace InkStone.SceneModules.Shop
{
    /// <summary>Static presentation of sale intents. GameFlow remains the transaction owner.</summary>
    public sealed class ShopPageSceneRoot : MonoBehaviour, ISceneModule<ShopRequest, ShopResult>
    {
        [SerializeField] private Sprite backgroundSprite;
        [SerializeField] private Sprite panelSprite;
        [SerializeField] private Sprite cardSprite;
        [SerializeField] private Sprite merchantSprite;
        [SerializeField] private ArtSpriteCatalog artCatalog;
        [SerializeField] private RectTransform products;
        [SerializeField] private ShopProductView productPrefab;
        [SerializeField] private List<ShopProductView> slots = new();
        [SerializeField] private Text emptyText;
        [SerializeField] private Text statusText;
        [SerializeField] private Button sellButton;
        [SerializeField] private Button backButton;
        [SerializeField] private Button inkstoneTab;
        [SerializeField] private GameObject confirmationLayer;
        [SerializeField] private Text confirmationText;
        [SerializeField] private Button confirmButton;
        [SerializeField] private Button cancelButton;
        private readonly TaskCompletionSource<ShopResult> completion = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private SceneModuleContext context;
        private ShopRequest request;
        private CancellationTokenRegistration cancellationRegistration;
        private ShopItemSnapshot selected;
        private bool finished;
        public SceneId Id => ShopSceneId.Value;
        public Task<ShopResult> Completion => completion.Task;
        public void Initialize(SceneModuleContext sceneContext)
        {
            context = sceneContext ?? throw new ArgumentNullException(nameof(sceneContext));
            if (context.SceneId != Id) throw new ArgumentException("Shop scene id does not match its navigation context.");
        }
        public void Initialize(SceneModuleContext sceneContext, ShopRequest sceneRequest)
        {
            if (!ReferenceEquals(context, sceneContext)) throw new InvalidOperationException("Initialize(context) must run first.");
            request = sceneRequest ?? throw new ArgumentNullException(nameof(sceneRequest));
        }
        void ISceneModule.Start()
        {
            if (context == null || request == null) throw new InvalidOperationException("Shop requires a request.");
            if (products == null || productPrefab == null || sellButton == null || backButton == null || confirmationLayer == null)
                throw new InvalidOperationException("Shop requires its authored UI references. Run the explicit UI migration.");
            SceneModuleViewport.EnsureCamera(gameObject.scene);
            sellButton.onClick.AddListener(OpenConfirmation);
            backButton.onClick.AddListener(Cancel);
            inkstoneTab.onClick.AddListener(ShowInkstones);
            HideUnimplementedTabs();
            confirmButton.onClick.AddListener(Confirm);
            cancelButton.onClick.AddListener(CloseConfirmation);
            confirmationLayer.SetActive(false);
            LocalizedText.Set(statusText, "体力 {0}/{1} · 银两 {2}", request.CurrentStamina, request.MaximumStamina, request.CurrentCoins);
            ShowInkstones();
            cancellationRegistration = context.CancellationToken.Register(Cancel);
        }
        private void Update()
        {
            if (Keyboard.current?.escapeKey.wasPressedThisFrame != true || finished) return;
            if (confirmationLayer != null && confirmationLayer.activeSelf) CloseConfirmation();
            else Cancel();
        }
        private void ShowInkstones()
        {
            if (finished) return;
            while (slots.Count < request.SellableInkstones.Count) slots.Add(Instantiate(productPrefab, products));
            for (var i = 0; i < slots.Count; i++)
            {
                var visible = i < request.SellableInkstones.Count;
                slots[i].gameObject.SetActive(visible);
                if (!visible) continue;
                var item = request.SellableInkstones[i];
                Sprite sprite = null;
                if (artCatalog != null) artCatalog.TryResolve(ArtAssetKey.Finished(item.Inkstone.SourceStone.RawStoneContentId,
                    item.Inkstone.DesignId, FinishedSpriteRole.Thumbnail), out sprite);
                slots[i].Bind(item, sprite, selected == item, () => { selected = item; ShowInkstones(); });
            }
            emptyText.gameObject.SetActive(request.SellableInkstones.Count == 0);
            LocalizedText.Set(emptyText, "仓库暂无可出售的端砚。");
            sellButton.interactable = selected != null;
        }
        private void HideUnimplementedTabs()
        {
            foreach (var root in gameObject.scene.GetRootGameObjects())
            foreach (var button in root.GetComponentsInChildren<Button>(true))
                if (button.name == "RawStoneTab" || button.name == "ToolsTab") button.gameObject.SetActive(false);
        }
        private void OpenConfirmation()
        {
            if (selected == null || finished) return;
            LocalizedText.Set(confirmationText, "出售 {0}\n{1} · 获得 {2} 银两", selected.Inkstone.DesignDisplayName,
                selected.Inkstone.QualityDisplayName, selected.SalePrice);
            confirmationLayer.SetActive(true);
        }
        private void CloseConfirmation() { if (!finished) confirmationLayer.SetActive(false); }
        private void Confirm() { if (selected != null) Complete(ShopResult.SaleRequested(selected.Inkstone.InkstoneId)); }
        private void Cancel() => Complete(ShopResult.Cancelled());
        private void Complete(ShopResult result)
        {
            if (finished) return;
            finished = true;
            if (products != null)
                foreach (var button in products.GetComponentInParent<Canvas>().GetComponentsInChildren<Button>(true)) button.interactable = false;
            cancellationRegistration.Dispose();
            completion.TrySetResult(result);
        }
        public void Dispose() => Cancel();
        private void OnDestroy()
        {
            cancellationRegistration.Dispose();
            if (!finished) completion.TrySetResult(ShopResult.Cancelled());
        }
    }
}
