using System;
using System.Threading;
using System.Threading.Tasks;
using InkStone.GameContent.Art;
using InkStone.Global.Contracts.Navigation;
using InkStone.SceneModules.Contracts.Common;
using InkStone.SceneModules.Shop.Contracts;
using UnityEngine;
using UnityEngine.UI;

namespace InkStone.SceneModules.Shop
{
/// <summary>集市页面仅返回出售意图；成品移除和铜钱结算由 GameFlow 完成。</summary>
public sealed class ShopPageSceneRoot : MonoBehaviour, ISceneModule<ShopRequest, ShopResult>
{
    [SerializeField] private Sprite backgroundSprite;
    [SerializeField] private Sprite panelSprite;
    [SerializeField] private Sprite cardSprite;
    [SerializeField] private Sprite merchantSprite;
    [SerializeField] private ArtSpriteCatalog artCatalog;

    private readonly TaskCompletionSource<ShopResult> completion = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private SceneModuleContext context;
    private ShopRequest request;
    private CancellationTokenRegistration cancellationRegistration;
    private Font chineseFont;
    private CanvasGroup confirmationLayer;
    private GameObject products;
    private Text emptyText;
    private Button sellButton;
    private ShopItemSnapshot selected;
    private bool finished;

    public SceneId Id => ShopSceneId.Value;
    public Task<ShopResult> Completion => completion.Task;

    public void Initialize(SceneModuleContext sceneContext)
    {
        context = sceneContext ?? throw new ArgumentNullException(nameof(sceneContext));
        if (context.SceneId != Id) throw new ArgumentException("Shop scene id does not match its navigation context.", nameof(sceneContext));
    }

    public void Initialize(SceneModuleContext sceneContext, ShopRequest sceneRequest)
    {
        if (!ReferenceEquals(context, sceneContext)) throw new InvalidOperationException("Initialize(context) must run before request initialization.");
        request = sceneRequest ?? throw new ArgumentNullException(nameof(sceneRequest));
    }

    void ISceneModule.Start()
    {
        if (context == null || request == null) throw new InvalidOperationException("Shop must receive a request before it starts.");
        BuildPage();
        cancellationRegistration = context.CancellationToken.Register(Cancel);
    }

    private void Update()
    {
        if (!Input.GetKeyDown(KeyCode.Escape) || finished) return;
        if (confirmationLayer != null && confirmationLayer.gameObject.activeSelf) { SetVisible(confirmationLayer, false); return; }
        Cancel();
    }

    private void BuildPage()
    {
        chineseFont = Font.CreateDynamicFontFromOSFont(new[] { "Microsoft YaHei", "Noto Sans CJK SC", "Droid Sans Fallback", "PingFang SC" }, 28)
            ?? Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        var canvasObject = new GameObject("ShopPageCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var canvas = canvasObject.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 30;
        var scaler = canvasObject.GetComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; scaler.referenceResolution = new Vector2(1080, 1920); scaler.matchWidthOrHeight = .65f;
        var bg = CreateImage(canvasObject.transform, "MarketBackground", backgroundSprite, new Color(.2f, .14f, .09f, 1)); Stretch(bg.rectTransform);
        var dim = CreateImage(canvasObject.transform, "BackgroundDimmer", null, new Color(.06f, .04f, .02f, .34f)); Stretch(dim.rectTransform);
        if (merchantSprite != null)
        {
            var merchant = CreateImage(canvasObject.transform, "MarketMerchant", merchantSprite, Color.white); Place(merchant.rectTransform, new Vector2(250, 315), new Vector2(560, 850)); merchant.preserveAspect = true; merchant.raycastTarget = false;
        }
        var status = CreatePanel(canvasObject.transform, "StatusBar", new Vector2(0, 834), new Vector2(960, 120), new Color(.16f, .12f, .09f, .9f));
        CreateText(status.transform, "Title", "集市", new Vector2(-350, 0), new Vector2(180, 75), 42, FontStyle.Bold, TextAnchor.MiddleLeft);
        CreateText(status.transform, "Stamina", $"体力 {request.CurrentStamina}/{request.MaximumStamina}", new Vector2(-35, 0), new Vector2(260, 70), 26, FontStyle.Bold);
        CreateText(status.transform, "Coins", $"铜钱 {request.CurrentCoins}", new Vector2(315, 0), new Vector2(260, 70), 26, FontStyle.Bold);

        var panel = CreatePanel(canvasObject.transform, "MarketPanel", new Vector2(0, -45), new Vector2(940, 1530), Color.white, panelSprite);
        var inkstoneTab = CreateButton(panel.transform, "InkstoneTab", "砚台", new Vector2(-260, 625), new Vector2(240, 88), new Color(.52f, .30f, .23f, 1));
        inkstoneTab.onClick.AddListener(ShowInkstones);
        var rawTab = CreateButton(panel.transform, "RawStoneTab", "原石", Vector2.up * 625, new Vector2(240, 88), new Color(.43f, .40f, .34f, 1));
        rawTab.onClick.AddListener(() => ShowUnavailable("原石交易尚未开放。"));
        var toolsTab = CreateButton(panel.transform, "ToolsTab", "工具", new Vector2(260, 625), new Vector2(240, 88), new Color(.43f, .40f, .34f, 1));
        toolsTab.onClick.AddListener(() => ShowUnavailable("工具交易尚未开放。"));
        products = new GameObject("Products", typeof(RectTransform)); products.transform.SetParent(panel.transform, false); Stretch(products.GetComponent<RectTransform>());
        emptyText = CreateText(panel.transform, "Empty", "", new Vector2(0, 90), new Vector2(720, 100), 29, FontStyle.Bold);
        sellButton = CreateButton(panel.transform, "Sell", "出售", new Vector2(-205, -630), new Vector2(350, 96), new Color(.56f, .34f, .29f, 1)); sellButton.onClick.AddListener(OpenConfirmation);
        var back = CreateButton(panel.transform, "Return", "返回", new Vector2(205, -630), new Vector2(350, 96), new Color(.45f, .40f, .33f, 1)); back.onClick.AddListener(Cancel);
        confirmationLayer = CreateLayer(canvasObject.transform, "ConfirmSaleLayer"); SetVisible(confirmationLayer, false);
        ShowInkstones();
    }

    private void ShowInkstones()
    {
        ClearChildren(products.transform); emptyText.gameObject.SetActive(request.SellableInkstones.Count == 0); emptyText.text = "仓库暂无可出售的端砚。";
        for (var i = 0; i < request.SellableInkstones.Count && i < 6; i++)
        {
            var x = i % 2 == 0 ? -215 : 215; var y = 365 - i / 2 * 270; CreateProductCard(request.SellableInkstones[i], new Vector2(x, y));
        }
        if (sellButton != null) sellButton.interactable = selected != null;
    }

    private void ShowUnavailable(string message)
    {
        ClearChildren(products.transform); selected = null; emptyText.gameObject.SetActive(true); emptyText.text = message; sellButton.interactable = false;
    }

    private void CreateProductCard(ShopItemSnapshot item, Vector2 position)
    {
        var card = CreatePanel(products.transform, "Product_" + item.Inkstone.InkstoneId, position, new Vector2(395, 235), new Color(.93f, .89f, .80f, 1), cardSprite);
        var thumbnail = CreateImage(card.transform, "Thumbnail", ResolveThumbnail(item.Inkstone), new Color(.23f, .23f, .23f, 1)); Place(thumbnail.rectTransform, new Vector2(-115, 18), new Vector2(145, 130)); thumbnail.preserveAspect = true;
        CreateText(card.transform, "Name", item.Inkstone.DesignDisplayName, new Vector2(82, 64), new Vector2(180, 44), 23, FontStyle.Bold, TextAnchor.MiddleLeft);
        CreateText(card.transform, "Quality", item.Inkstone.QualityDisplayName, new Vector2(82, 18), new Vector2(180, 35), 20, FontStyle.Normal, TextAnchor.MiddleLeft);
        CreateText(card.transform, "Value", $"{item.SalePrice} 铜钱", new Vector2(0, -48), new Vector2(330, 36), 22, FontStyle.Bold);
        var choose = CreateButton(card.transform, "Choose", selected == item ? "已选中" : "选择", new Vector2(0, -91), new Vector2(285, 56), new Color(.47f, .31f, .23f, 1));
        choose.onClick.AddListener(() => { selected = item; ShowInkstones(); });
    }

    private void OpenConfirmation()
    {
        if (selected == null || finished) return;
        ClearChildren(confirmationLayer.transform);
        var panel = CreatePanel(confirmationLayer.transform, "ConfirmPanel", Vector2.zero, new Vector2(820, 500), new Color(.95f, .89f, .79f, 1), panelSprite);
        CreateText(panel.transform, "Title", "确认出售", new Vector2(0, 145), new Vector2(630, 60), 36, FontStyle.Bold);
        CreateText(panel.transform, "Body", $"出售 {selected.Inkstone.DesignDisplayName}\n{selected.Inkstone.QualityDisplayName} · 获得 {selected.SalePrice} 铜钱", new Vector2(0, 25), new Vector2(650, 120), 27);
        var yes = CreateButton(panel.transform, "Confirm", "确认出售", new Vector2(180, -150), new Vector2(275, 92), new Color(.57f, .34f, .29f, 1)); yes.onClick.AddListener(() => Complete(ShopResult.SaleRequested(selected.Inkstone.InkstoneId)));
        var no = CreateButton(panel.transform, "Cancel", "取消", new Vector2(-180, -150), new Vector2(275, 92), new Color(.43f, .40f, .34f, 1)); no.onClick.AddListener(() => SetVisible(confirmationLayer, false));
        SetVisible(confirmationLayer, true);
    }

    private Sprite ResolveThumbnail(FinishedInkstoneSnapshot inkstone)
    {
        if (artCatalog == null) return null;
        return artCatalog.TryResolve(ArtAssetKey.Finished(inkstone.SourceStone.RawStoneContentId, inkstone.DesignId, FinishedSpriteRole.Thumbnail), out var sprite) ? sprite : null;
    }

    private CanvasGroup CreateLayer(Transform parent, string name) { var obj = new GameObject(name, typeof(RectTransform), typeof(CanvasGroup), typeof(Image)); obj.transform.SetParent(parent, false); Stretch(obj.GetComponent<RectTransform>()); obj.GetComponent<Image>().color = new Color(0, 0, 0, .58f); return obj.GetComponent<CanvasGroup>(); }
    private Image CreateImage(Transform parent, string name, Sprite sprite, Color color) { var obj = new GameObject(name, typeof(RectTransform), typeof(Image)); obj.transform.SetParent(parent, false); var image = obj.GetComponent<Image>(); image.sprite = sprite; image.color = color; if (sprite != null) image.type = Image.Type.Sliced; return image; }
    private GameObject CreatePanel(Transform parent, string name, Vector2 position, Vector2 size, Color color, Sprite sprite = null) { var image = CreateImage(parent, name, sprite, color); Place(image.rectTransform, position, size); return image.gameObject; }
    private Text CreateText(Transform parent, string name, string value, Vector2 position, Vector2 size, int fontSize, FontStyle style = FontStyle.Normal, TextAnchor anchor = TextAnchor.MiddleCenter) { var obj = new GameObject(name, typeof(RectTransform), typeof(Text)); obj.transform.SetParent(parent, false); var text = obj.GetComponent<Text>(); text.font = chineseFont; text.text = value; text.fontSize = fontSize; text.fontStyle = style; text.alignment = anchor; text.color = new Color(.17f, .13f, .10f, 1); text.horizontalOverflow = HorizontalWrapMode.Wrap; text.verticalOverflow = VerticalWrapMode.Truncate; Place(text.rectTransform, position, size); return text; }
    private Button CreateButton(Transform parent, string name, string label, Vector2 position, Vector2 size, Color color) { var image = CreateImage(parent, name, null, color); Place(image.rectTransform, position, size); var button = image.gameObject.AddComponent<Button>(); button.targetGraphic = image; var text = CreateText(image.transform, "Label", label, Vector2.zero, size, 26, FontStyle.Bold); Stretch(text.rectTransform); return button; }
    private static void Place(RectTransform rect, Vector2 position, Vector2 size) { rect.anchorMin = rect.anchorMax = new Vector2(.5f, .5f); rect.pivot = new Vector2(.5f, .5f); rect.sizeDelta = size; rect.anchoredPosition = position; }
    private static void Stretch(RectTransform rect) { rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one; rect.offsetMin = rect.offsetMax = Vector2.zero; }
    private static void SetVisible(CanvasGroup group, bool visible) { group.gameObject.SetActive(visible); group.alpha = visible ? 1f : 0f; group.blocksRaycasts = visible; group.interactable = visible; }
    private static void ClearChildren(Transform parent) { for (var i = parent.childCount - 1; i >= 0; i--) Destroy(parent.GetChild(i).gameObject); }
    private void Cancel() => Complete(ShopResult.Cancelled());
    private void Complete(ShopResult result) { if (finished) return; finished = true; cancellationRegistration.Dispose(); completion.TrySetResult(result); }
    public void Dispose() => Cancel();
    private void OnDestroy() { cancellationRegistration.Dispose(); if (!finished) completion.TrySetResult(ShopResult.Cancelled()); if (chineseFont != null) Destroy(chineseFont); }
}
}
