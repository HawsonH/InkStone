using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using InkStone.GameContent.Art;
using InkStone.Global.Contracts.Navigation;
using InkStone.SceneModules.Contracts.Common;
using InkStone.SceneModules.Order.Contracts;
using UnityEngine;
using UnityEngine.UI;

namespace InkStone.SceneModules.Order
{
/// <summary>订单页面只选择并返回交付意图；库存、订单和货币由 GameFlow 原子提交。</summary>
public sealed class OrderPageSceneRoot : MonoBehaviour, ISceneModule<OrderRequest, OrderResult>
{
    [Header("Artwork")]
    [SerializeField] private Sprite backgroundSprite;
    [SerializeField] private Sprite panelSprite;
    [SerializeField] private Sprite orderCardSprite;
    [SerializeField] private ArtSpriteCatalog artCatalog;

    private readonly TaskCompletionSource<OrderResult> completion =
        new TaskCompletionSource<OrderResult>(TaskCreationOptions.RunContinuationsAsynchronously);
    private SceneModuleContext context;
    private OrderRequest request;
    private CancellationTokenRegistration cancellationRegistration;
    private Font chineseFont;
    private OrderOfferSnapshot selectedOrder;
    private FinishedInkstoneSnapshot selectedInkstone;
    private CanvasGroup matchingLayer;
    private CanvasGroup confirmationLayer;
    private CanvasGroup recordsLayer;
    private Text selectedSummaryText;
    private Button deliverButton;
    private bool completed;

    public SceneId Id => OrderSceneId.Value;
    public Task<OrderResult> Completion => completion.Task;

    public void Initialize(SceneModuleContext sceneContext)
    {
        context = sceneContext ?? throw new ArgumentNullException(nameof(sceneContext));
        if (context.SceneId != Id) throw new ArgumentException("Order scene id does not match its navigation context.", nameof(sceneContext));
    }

    public void Initialize(SceneModuleContext sceneContext, OrderRequest sceneRequest)
    {
        if (!ReferenceEquals(context, sceneContext)) throw new InvalidOperationException("Initialize(context) must run before request initialization.");
        request = sceneRequest ?? throw new ArgumentNullException(nameof(sceneRequest));
    }

    void ISceneModule.Start()
    {
        if (context == null || request == null) throw new InvalidOperationException("Order must receive a request before it starts.");
        BuildPage();
        cancellationRegistration = context.CancellationToken.Register(Cancel);
    }

    private void Update()
    {
        if (!Input.GetKeyDown(KeyCode.Escape) || completed) return;
        if (IsVisible(confirmationLayer)) { SetVisible(confirmationLayer, false); return; }
        if (IsVisible(matchingLayer)) { SetVisible(matchingLayer, false); return; }
        if (IsVisible(recordsLayer)) { SetVisible(recordsLayer, false); return; }
        Cancel();
    }

    private void BuildPage()
    {
        chineseFont = Font.CreateDynamicFontFromOSFont(
            new[] { "Microsoft YaHei", "Noto Sans CJK SC", "Droid Sans Fallback", "PingFang SC" }, 28)
            ?? Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        var canvasObject = new GameObject("OrderPageCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 30;
        var scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080, 1920);
        scaler.matchWidthOrHeight = 0.65f;

        var background = CreateImage(canvasObject.transform, "WorkshopBackground", backgroundSprite, new Color(0.18f, 0.12f, 0.08f, 1f));
        Stretch(background.rectTransform);
        background.preserveAspect = false;
        var dimmer = CreateImage(canvasObject.transform, "BackgroundDimmer", null, new Color(0.08f, 0.06f, 0.04f, 0.42f));
        Stretch(dimmer.rectTransform);

        var status = CreatePanel(canvasObject.transform, "StatusBar", new Vector2(0, 834), new Vector2(960, 120), new Color(0.16f, 0.12f, 0.09f, .9f));
        CreateText(status.transform, "PageTitle", "订单", new Vector2(-330, 0), new Vector2(220, 80), 42, FontStyle.Bold, TextAnchor.MiddleLeft);
        CreateText(status.transform, "Stamina", $"体力 {request.CurrentStamina}/{request.MaximumStamina}", new Vector2(0, 0), new Vector2(255, 72), 27, FontStyle.Bold);
        CreateText(status.transform, "Coins", $"铜钱 {request.CurrentCoins}", new Vector2(315, 0), new Vector2(255, 72), 27, FontStyle.Bold);

        var main = CreatePanel(canvasObject.transform, "OrderPanel", new Vector2(0, -28), new Vector2(940, 1550), Color.white, panelSprite);
        CreateText(main.transform, "AcceptedHeading", "本次交付", new Vector2(0, 654), new Vector2(760, 64), 36, FontStyle.Bold);
        selectedSummaryText = CreateText(main.transform, "SelectedSummary", "选择下方订单，再挑选符合条件的端砚。", new Vector2(0, 565), new Vector2(790, 110), 25, FontStyle.Normal);
        deliverButton = CreateButton(main.transform, "DeliverButton", "提交交付", new Vector2(210, 480), new Vector2(330, 94), new Color(.49f, .30f, .22f, 1f));
        deliverButton.onClick.AddListener(OpenConfirmation);
        var clearButton = CreateButton(main.transform, "ClearButton", "取消选择", new Vector2(-210, 480), new Vector2(330, 94), new Color(.44f, .40f, .34f, 1f));
        clearButton.onClick.AddListener(ClearSelection);

        CreateText(main.transform, "OffersHeading", "订单区", new Vector2(0, 360), new Vector2(760, 62), 34, FontStyle.Bold);
        var cards = request.Orders;
        for (var index = 0; index < cards.Count && index < 2; index++)
        {
            CreateOfferCard(main.transform, cards[index], index == 0 ? 170 : -105);
        }
        if (cards.Count == 0)
        {
            CreateText(main.transform, "EmptyOrders", "当前没有可交付的订单。", new Vector2(0, 110), new Vector2(720, 88), 28);
        }

        var recordsButton = CreateButton(main.transform, "RecordsButton", "交付记录", new Vector2(-210, -630), new Vector2(330, 96), new Color(.43f, .39f, .33f, 1f));
        recordsButton.onClick.AddListener(OpenRecords);
        var returnButton = CreateButton(main.transform, "ReturnButton", "返回", new Vector2(210, -630), new Vector2(330, 96), new Color(.48f, .40f, .30f, 1f));
        returnButton.onClick.AddListener(Cancel);
        if (!string.IsNullOrWhiteSpace(request.FeedbackMessage))
        {
            CreateText(main.transform, "Feedback", request.FeedbackMessage, new Vector2(0, -510), new Vector2(760, 65), 23, FontStyle.Bold, TextAnchor.MiddleCenter, new Color(.48f, .21f, .12f));
        }

        matchingLayer = CreateLayer(canvasObject.transform, "MatchingInkstonesLayer");
        confirmationLayer = CreateLayer(canvasObject.transform, "ConfirmDeliveryLayer");
        recordsLayer = CreateLayer(canvasObject.transform, "CompletionRecordsLayer");
        SetVisible(matchingLayer, false);
        SetVisible(confirmationLayer, false);
        SetVisible(recordsLayer, false);
        RefreshSelection();
    }

    private void CreateOfferCard(Transform parent, OrderOfferSnapshot offer, float y)
    {
        var card = CreatePanel(parent, "Offer_" + offer.OrderId, new Vector2(0, y), new Vector2(820, 230), Color.white, orderCardSprite);
        CreateText(card.transform, "Name", offer.DisplayName, new Vector2(-250, 64), new Vector2(420, 48), 30, FontStyle.Bold, TextAnchor.MiddleLeft);
        CreateText(card.transform, "Description", offer.Description, new Vector2(-250, 10), new Vector2(440, 62), 21, FontStyle.Normal, TextAnchor.MiddleLeft);
        CreateText(card.transform, "Requirement", FormatRequirement(offer.Requirement), new Vector2(-250, -54), new Vector2(455, 38), 21, FontStyle.Bold, TextAnchor.MiddleLeft, new Color(.31f, .23f, .16f));
        CreateText(card.transform, "Reward", $"奖励 {offer.RewardCoins} 铜钱", new Vector2(-250, -91), new Vector2(455, 32), 20, FontStyle.Normal, TextAnchor.MiddleLeft);
        var choose = CreateButton(card.transform, "Submit", "选择", new Vector2(290, 0), new Vector2(175, 86), new Color(.51f, .31f, .23f, 1));
        choose.onClick.AddListener(() => OpenMatches(offer));
    }

    private void OpenMatches(OrderOfferSnapshot offer)
    {
        selectedOrder = offer;
        selectedInkstone = null;
        ClearChildren(matchingLayer.transform);
        var panel = CreatePanel(matchingLayer.transform, "MatchingPanel", Vector2.zero, new Vector2(910, 1220), new Color(.92f, .87f, .77f, 1), panelSprite);
        CreateText(panel.transform, "Title", offer.DisplayName + " · 选择端砚", new Vector2(0, 500), new Vector2(760, 70), 34, FontStyle.Bold);
        CreateText(panel.transform, "Requirement", FormatRequirement(offer.Requirement), new Vector2(0, 438), new Vector2(760, 48), 24, FontStyle.Normal);
        var matches = new List<FinishedInkstoneSnapshot>();
        foreach (var inkstone in request.FinishedInkstones) if (Matches(offer.Requirement, inkstone)) matches.Add(inkstone);
        if (matches.Count == 0)
        {
            CreateText(panel.transform, "Empty", "仓库中没有符合此订单条件的成品。", new Vector2(0, 70), new Vector2(720, 100), 28, FontStyle.Bold);
        }
        else
        {
            for (var index = 0; index < matches.Count && index < 5; index++) CreateMatchCard(panel.transform, matches[index], 300 - index * 165);
        }
        var close = CreateButton(panel.transform, "Close", "返回", new Vector2(0, -500), new Vector2(340, 92), new Color(.45f, .40f, .34f, 1));
        close.onClick.AddListener(() => SetVisible(matchingLayer, false));
        SetVisible(matchingLayer, true);
    }

    private void CreateMatchCard(Transform parent, FinishedInkstoneSnapshot inkstone, float y)
    {
        var card = CreatePanel(parent, "Inkstone_" + inkstone.InkstoneId, new Vector2(0, y), new Vector2(780, 140), new Color(.96f, .93f, .86f, 1));
        var visual = CreateImage(card.transform, "Thumbnail", ResolveThumbnail(inkstone), new Color(.25f, .25f, .25f, 1));
        Place(visual.rectTransform, new Vector2(-325, 0), new Vector2(112, 112)); visual.preserveAspect = true;
        CreateText(card.transform, "Name", inkstone.DesignDisplayName, new Vector2(-190, 30), new Vector2(330, 38), 25, FontStyle.Bold, TextAnchor.MiddleLeft);
        CreateText(card.transform, "Detail", $"{inkstone.QualityDisplayName} · {inkstone.TotalScore}/100 · {inkstone.Value} 铜钱", new Vector2(-190, -20), new Vector2(380, 34), 20, FontStyle.Normal, TextAnchor.MiddleLeft);
        var select = CreateButton(card.transform, "Choose", "选用", new Vector2(285, 0), new Vector2(150, 76), new Color(.48f, .30f, .22f, 1));
        select.onClick.AddListener(() => { selectedInkstone = inkstone; SetVisible(matchingLayer, false); RefreshSelection(); });
    }

    private void OpenConfirmation()
    {
        if (selectedOrder == null || selectedInkstone == null || completed) return;
        ClearChildren(confirmationLayer.transform);
        var panel = CreatePanel(confirmationLayer.transform, "ConfirmPanel", Vector2.zero, new Vector2(820, 520), new Color(.95f, .89f, .79f, 1), panelSprite);
        CreateText(panel.transform, "Title", "确认交付", new Vector2(0, 155), new Vector2(650, 60), 36, FontStyle.Bold);
        CreateText(panel.transform, "Body", $"向“{selectedOrder.DisplayName}”交付\n{selectedInkstone.DesignDisplayName}（{selectedInkstone.TotalScore}/100）。", new Vector2(0, 35), new Vector2(650, 130), 26, FontStyle.Normal);
        var yes = CreateButton(panel.transform, "Confirm", "确认提交", new Vector2(180, -150), new Vector2(270, 92), new Color(.48f, .29f, .22f, 1));
        yes.onClick.AddListener(() => Complete(OrderResult.DeliveryRequested(selectedOrder.OrderId, selectedInkstone.InkstoneId)));
        var no = CreateButton(panel.transform, "Cancel", "再想想", new Vector2(-180, -150), new Vector2(270, 92), new Color(.43f, .40f, .34f, 1));
        no.onClick.AddListener(() => SetVisible(confirmationLayer, false));
        SetVisible(confirmationLayer, true);
    }

    private void OpenRecords()
    {
        ClearChildren(recordsLayer.transform);
        var panel = CreatePanel(recordsLayer.transform, "RecordsPanel", Vector2.zero, new Vector2(900, 1240), new Color(.94f, .89f, .79f, 1), panelSprite);
        CreateText(panel.transform, "Title", "交付记录", new Vector2(0, 510), new Vector2(680, 64), 36, FontStyle.Bold);
        if (request.CompletedRecords.Count == 0) CreateText(panel.transform, "Empty", "尚无已完成的订单。", new Vector2(0, 50), new Vector2(680, 80), 28);
        for (var index = 0; index < request.CompletedRecords.Count && index < 5; index++)
        {
            var record = request.CompletedRecords[index];
            CreateText(panel.transform, "Record_" + index,
                $"{record.OrderDisplayName}\n{record.InkstoneDisplayName} · {record.QualityDisplayName} · {record.TotalScore}/100\n+{record.RewardCoins} 铜钱 · {record.CompletedAtUtc.ToLocalTime():yyyy-MM-dd HH:mm}",
                new Vector2(0, 330 - index * 180), new Vector2(720, 145), 21, FontStyle.Normal);
        }
        var close = CreateButton(panel.transform, "Close", "关闭", new Vector2(0, -500), new Vector2(320, 92), new Color(.43f, .40f, .34f, 1));
        close.onClick.AddListener(() => SetVisible(recordsLayer, false));
        SetVisible(recordsLayer, true);
    }

    private void ClearSelection()
    {
        selectedOrder = null;
        selectedInkstone = null;
        RefreshSelection();
    }

    private void RefreshSelection()
    {
        if (selectedSummaryText == null) return;
        selectedSummaryText.text = selectedOrder == null ? "选择下方订单，再挑选符合条件的端砚。" :
            selectedInkstone == null ? $"已选择：{selectedOrder.DisplayName}\n请点击订单卡，挑选端砚。" :
            $"已选择：{selectedOrder.DisplayName}\n{selectedInkstone.DesignDisplayName} · {selectedInkstone.QualityDisplayName} · {selectedInkstone.TotalScore}/100";
        if (deliverButton != null) deliverButton.interactable = selectedOrder != null && selectedInkstone != null;
    }

    private Sprite ResolveThumbnail(FinishedInkstoneSnapshot inkstone)
    {
        if (artCatalog == null) return null;
        var key = ArtAssetKey.Finished(inkstone.SourceStone.RawStoneContentId, inkstone.DesignId, FinishedSpriteRole.Thumbnail);
        return artCatalog.TryResolve(key, out var sprite) ? sprite : null;
    }

    private static bool Matches(OrderRequirementSnapshot requirement, FinishedInkstoneSnapshot inkstone)
    {
        var stone = inkstone.SourceStone;
        return (requirement.ShapeId == null || requirement.ShapeId == stone.ShapeId) &&
            (requirement.MaterialId == null || requirement.MaterialId == stone.MaterialId) &&
            (requirement.GradeId == null || requirement.GradeId == stone.GradeId) &&
            (requirement.DesignId == null || requirement.DesignId == inkstone.DesignId) &&
            (!requirement.MinimumTotalScore.HasValue || inkstone.TotalScore >= requirement.MinimumTotalScore.Value) &&
            (!requirement.MaximumTotalScore.HasValue || inkstone.TotalScore <= requirement.MaximumTotalScore.Value);
    }

    private static string FormatRequirement(OrderRequirementSnapshot requirement)
    {
        var score = requirement.MinimumTotalScore.HasValue ? $"得分 {requirement.MinimumTotalScore}–{requirement.MaximumTotalScore}" : "任意得分";
        return score + (string.IsNullOrWhiteSpace(requirement.DesignDisplayName) ? string.Empty : $" · {requirement.DesignDisplayName}");
    }

    private CanvasGroup CreateLayer(Transform parent, string name)
    {
        var layer = new GameObject(name, typeof(RectTransform), typeof(CanvasGroup), typeof(Image));
        layer.transform.SetParent(parent, false);
        Stretch(layer.GetComponent<RectTransform>());
        layer.GetComponent<Image>().color = new Color(0, 0, 0, .58f);
        return layer.GetComponent<CanvasGroup>();
    }

    private Image CreateImage(Transform parent, string name, Sprite sprite, Color color)
    {
        var item = new GameObject(name, typeof(RectTransform), typeof(Image));
        item.transform.SetParent(parent, false);
        var image = item.GetComponent<Image>(); image.sprite = sprite; image.color = color;
        if (sprite != null) image.type = Image.Type.Sliced;
        return image;
    }

    private GameObject CreatePanel(Transform parent, string name, Vector2 position, Vector2 size, Color color, Sprite sprite = null)
    {
        var image = CreateImage(parent, name, sprite, color); Place(image.rectTransform, position, size); return image.gameObject;
    }

    private Text CreateText(Transform parent, string name, string value, Vector2 position, Vector2 size, int fontSize, FontStyle style = FontStyle.Normal, TextAnchor anchor = TextAnchor.MiddleCenter, Color? color = null)
    {
        var item = new GameObject(name, typeof(RectTransform), typeof(Text)); item.transform.SetParent(parent, false);
        var text = item.GetComponent<Text>(); text.font = chineseFont; text.text = value; text.fontSize = fontSize; text.fontStyle = style; text.alignment = anchor;
        text.color = color ?? new Color(.17f, .13f, .10f, 1); text.horizontalOverflow = HorizontalWrapMode.Wrap; text.verticalOverflow = VerticalWrapMode.Truncate;
        Place(text.rectTransform, position, size); return text;
    }

    private Button CreateButton(Transform parent, string name, string label, Vector2 position, Vector2 size, Color color)
    {
        var image = CreateImage(parent, name, null, color); Place(image.rectTransform, position, size);
        var button = image.gameObject.AddComponent<Button>(); button.targetGraphic = image;
        var text = CreateText(image.transform, "Label", label, Vector2.zero, size, 27, FontStyle.Bold);
        Stretch(text.rectTransform); return button;
    }

    private static void Place(RectTransform rect, Vector2 position, Vector2 size)
    {
        rect.anchorMin = rect.anchorMax = new Vector2(.5f, .5f); rect.pivot = new Vector2(.5f, .5f); rect.sizeDelta = size; rect.anchoredPosition = position;
    }

    private static void Stretch(RectTransform rect) { rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one; rect.offsetMin = rect.offsetMax = Vector2.zero; }
    private static bool IsVisible(CanvasGroup group) => group != null && group.gameObject.activeSelf;
    private static void SetVisible(CanvasGroup group, bool visible) { group.gameObject.SetActive(visible); group.alpha = visible ? 1f : 0f; group.blocksRaycasts = visible; group.interactable = visible; }
    private static void ClearChildren(Transform transform) { for (var i = transform.childCount - 1; i >= 0; i--) Destroy(transform.GetChild(i).gameObject); }
    private void Cancel() => Complete(OrderResult.Cancelled());
    private void Complete(OrderResult result) { if (completed) return; completed = true; cancellationRegistration.Dispose(); completion.TrySetResult(result); }
    public void Dispose() => Cancel();
    private void OnDestroy() { cancellationRegistration.Dispose(); if (!completed) completion.TrySetResult(OrderResult.Cancelled()); if (chineseFont != null) Destroy(chineseFont); }
}
}
