using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using InkStone.Global.Contracts.Navigation;
using InkStone.Shared;
using InkStone.SceneModules.Contracts.Common;
using InkStone.SceneModules.Order.Contracts;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;


namespace InkStone.SceneModules.Order
{
/// <summary>订单页绑定场景内控件；玩家点击订单卡即可提交订单 ID。</summary>
public sealed class OrderPageSceneRoot : MonoBehaviour, ISceneModule<OrderRequest, OrderResult>
{
    private const int MinimumAuthoredCards = 3;

    [Header("Scene-authored UI")]
    [SerializeField] private Canvas orderCanvas;
    [SerializeField] private ScrollRect ordersScrollRect;
    [SerializeField] private RectTransform ordersContent;
    [SerializeField] private OrderCardView orderCardPrefab;
    [SerializeField] private List<OrderCardView> orderCards = new();
    [SerializeField] private Text feedbackText;
    [SerializeField] private Text emptyText;
    [SerializeField] private Button recordsButton;
    [SerializeField] private Button returnButton;
    [SerializeField] private CanvasGroup recordsLayer;
    [SerializeField] private Button recordsCloseButton;
    [SerializeField] private Text[] recordRows;
    [SerializeField] private ScrollRect recordsScrollRect;
    [SerializeField] private Text recordsEmptyText;

    private readonly TaskCompletionSource<OrderResult> authoredCompletion =
        new(TaskCreationOptions.RunContinuationsAsynchronously);
    private SceneModuleContext authoredContext;
    private OrderRequest authoredRequest;
    private CancellationTokenRegistration authoredCancellationRegistration;
    private Font authoredChineseFont;
    private bool authoredCompleted;

    public SceneId Id => OrderSceneId.Value;
    public Task<OrderResult> Completion => authoredCompletion.Task;

    public void Initialize(SceneModuleContext sceneContext)
    {
        authoredContext = sceneContext ?? throw new ArgumentNullException(nameof(sceneContext));
        if (authoredContext.SceneId != Id)
        {
            throw new ArgumentException("Order scene id does not match its navigation context.", nameof(sceneContext));
        }
    }

    public void Initialize(SceneModuleContext sceneContext, OrderRequest sceneRequest)
    {
        if (!ReferenceEquals(authoredContext, sceneContext))
        {
            throw new InvalidOperationException("Initialize(context) must run before request initialization.");
        }

        authoredRequest = sceneRequest ?? throw new ArgumentNullException(nameof(sceneRequest));
    }

    void ISceneModule.Start()
    {
        if (authoredContext == null || authoredRequest == null)
        {
            throw new InvalidOperationException("Order must receive a request before it starts.");
        }

        RequireAuthoredReferences();
        SceneModuleViewport.EnsureCamera(gameObject.scene);
        SceneModuleViewport.EnsureCover(gameObject.scene, "Background");
        ApplyAuthoredChineseFont();
        RegisterAuthoredControls();
        BindAuthoredOrders();
        BindAuthoredRecords();
        SetRecordsVisible(false);
        authoredCancellationRegistration = authoredContext.CancellationToken.Register(CancelFromFlow);
    }

    private void Update()
    {
        if (Keyboard.current?.escapeKey.wasPressedThisFrame != true || authoredCompleted)
        {
            return;
        }

        if (recordsLayer.gameObject.activeSelf)
        {
            SetRecordsVisible(false);
            return;
        }

        ReturnHome();
    }

    private void RegisterAuthoredControls()
    {
        recordsButton.onClick.RemoveAllListeners();
        recordsButton.onClick.AddListener(() => SetRecordsVisible(true));
        recordsCloseButton.onClick.RemoveAllListeners();
        recordsCloseButton.onClick.AddListener(() => SetRecordsVisible(false));
        returnButton.onClick.RemoveAllListeners();
        returnButton.onClick.AddListener(ReturnHome);
    }

    private void BindAuthoredOrders()
    {
        EnsureCardCount(Math.Max(MinimumAuthoredCards, authoredRequest.Orders.Count));
        for (var index = 0; index < orderCards.Count; index++)
        {
            var card = orderCards[index];
            var visible = index < authoredRequest.Orders.Count;
            card.gameObject.SetActive(visible);
            if (!visible)
            {
                card.Clear();
                continue;
            }

            var order = authoredRequest.Orders[index];
            card.Bind(
                order,
                FormatRequirement(order.Requirement),
                CountMatches(order),
                () => Submit(order.OrderId),
                FindCandidate(order));
        }

        emptyText.gameObject.SetActive(authoredRequest.Orders.Count == 0);
        feedbackText.gameObject.SetActive(!string.IsNullOrWhiteSpace(authoredRequest.FeedbackMessage));
        InkStone.Shared.LocalizedText.Set(feedbackText, authoredRequest.FeedbackMessage ?? string.Empty);
        feedbackText.color = IsSuccessFeedback(authoredRequest.FeedbackMessage)
            ? new Color(.18f, .38f, .20f, 1f)
            : new Color(.55f, .18f, .12f, 1f);
        Canvas.ForceUpdateCanvases();
        LayoutRebuilder.ForceRebuildLayoutImmediate(ordersContent);
        ordersScrollRect.verticalNormalizedPosition = 1f;
    }

    private void EnsureCardCount(int requiredCount)
    {
        while (orderCards.Count < requiredCount)
        {
            var card = Instantiate(orderCardPrefab, ordersContent);
            card.name = $"OrderCard_{orderCards.Count + 1:00}";
            card.SetFont(authoredChineseFont);
            orderCards.Add(card);
        }
    }

    private void BindAuthoredRecords()
    {
        var rows = new List<Text>(recordRows);
        while (rows.Count < authoredRequest.CompletedRecords.Count)
        {
            var row = Instantiate(recordRows[0], recordRows[0].transform.parent);
            row.name = $"Record_{rows.Count + 1:00}";
            rows.Add(row);
        }
        recordRows = rows.ToArray();
        for (var index = 0; index < recordRows.Length; index++)
        {
            var visible = index < authoredRequest.CompletedRecords.Count;
            recordRows[index].gameObject.SetActive(visible);
            if (!visible)
            {
                InkStone.Shared.LocalizedText.Set(recordRows[index], string.Empty);
                continue;
            }

            var record = authoredRequest.CompletedRecords[index];
            InkStone.Shared.LocalizedText.Set(recordRows[index], "{0}\n{1} · {2} · {3}/100\n+{4} 银两 · {5}",
                record.OrderDisplayName, record.InkstoneDisplayName, record.QualityDisplayName, record.TotalScore,
                record.RewardCoins, record.CompletedAtUtc.ToLocalTime().ToString("yyyy-MM-dd HH:mm"));
        }
        if (recordsEmptyText != null)
        {
            InkStone.Shared.LocalizedText.Set(recordsEmptyText, "暂无记录");
            recordsEmptyText.gameObject.SetActive(authoredRequest.CompletedRecords.Count == 0);
        }
        if (recordsScrollRect != null)
        {
            Canvas.ForceUpdateCanvases();
            LayoutRebuilder.ForceRebuildLayoutImmediate(recordsScrollRect.content);
            recordsScrollRect.StopMovement();
            recordsScrollRect.verticalNormalizedPosition = 1f;
        }
    }

    private int CountMatches(OrderOfferSnapshot order)
    {
        var count = 0;
        foreach (var inkstone in authoredRequest.FinishedInkstones)
        {
            if (OrderMatchingRules.IsMatch(order, inkstone))
            {
                count++;
            }
        }

        return count;
    }

    private FinishedInkstoneSnapshot FindCandidate(OrderOfferSnapshot order)
    {
        FinishedInkstoneSnapshot selected = null;
        foreach (var item in authoredRequest.FinishedInkstones)
        {
            if (!OrderMatchingRules.IsMatch(order, item)) continue;
            if (InkStone.Global.Contracts.Content.DeliveryCandidateOrder.IsPreferred(
                item.TotalScore, item.InkstoneId, selected?.TotalScore, selected?.InkstoneId))
                selected = item;
        }
        return selected;
    }

    private void Submit(string orderId)
    {
        if (authoredCompleted)
        {
            return;
        }

        LockControls();
        CompleteAuthored(OrderResult.SubmitRequested(orderId));
    }

    private void ReturnHome()
    {
        if (authoredCompleted)
        {
            return;
        }

        LockControls();
        CompleteAuthored(OrderResult.Cancelled());
    }

    private void LockControls()
    {
        returnButton.interactable = false;
        recordsButton.interactable = false;
        recordsCloseButton.interactable = false;
        foreach (var card in orderCards)
        {
            card.SetInteractable(false);
        }
    }

    private void SetRecordsVisible(bool visible)
    {
        recordsLayer.gameObject.SetActive(visible);
        recordsLayer.alpha = visible ? 1f : 0f;
        recordsLayer.blocksRaycasts = visible;
        recordsLayer.interactable = visible;
    }

    private void ApplyAuthoredChineseFont()
    {
        authoredChineseFont = InkStone.Shared.UI.UiTheme.SharedFont;
        foreach (var text in orderCanvas.GetComponentsInChildren<Text>(true))
        {
            text.font = authoredChineseFont;
        }

        foreach (var card in orderCards)
        {
            card.SetFont(authoredChineseFont);
        }
    }

    private void RequireAuthoredReferences()
    {
        if (orderCanvas == null || ordersScrollRect == null || ordersContent == null ||
            orderCardPrefab == null || feedbackText == null || emptyText == null ||
            recordsButton == null || returnButton == null || recordsLayer == null ||
            recordsCloseButton == null)
        {
            throw new InvalidOperationException("Order scene requires all authored UI references.");
        }

        if (orderCards == null || orderCards.Count < MinimumAuthoredCards || orderCards.Exists(card => card == null))
        {
            throw new InvalidOperationException("Order scene requires at least three authored order cards.");
        }

        if (recordRows == null || recordRows.Length == 0 || Array.Exists(recordRows, row => row == null))
        {
            throw new InvalidOperationException("Order scene requires authored completion record rows.");
        }
    }

    private static string FormatRequirement(OrderRequirementSnapshot requirement)
    {
        var parts = new List<string>();
        AddRequirement(parts, "形制", requirement.ShapeDisplayName);
        AddRequirement(parts, "材质", requirement.MaterialDisplayName);
        AddRequirement(parts, "品级", requirement.GradeDisplayName);
        AddRequirement(parts, "纹样", requirement.DesignDisplayName);
        if (requirement.MinimumTotalScore.HasValue || requirement.MaximumTotalScore.HasValue)
        {
            var minimum = requirement.MinimumTotalScore?.ToString() ?? "0";
            var maximum = requirement.MaximumTotalScore?.ToString() ?? "100";
            parts.Add($"评分 {minimum}-{maximum}");
        }

        return parts.Count == 0 ? "要求：任意成品端砚" : "要求：" + string.Join(" · ", parts);
    }

    private static void AddRequirement(List<string> parts, string label, string value)
    {
        if (!string.IsNullOrWhiteSpace(value))
        {
            parts.Add($"{label} {value}");
        }
    }

    private static bool IsSuccessFeedback(string feedback) =>
        !string.IsNullOrWhiteSpace(feedback) &&
        (feedback.Contains("已完成") || feedback.Contains("成功"));

    private void CancelFromFlow() => CompleteAuthored(OrderResult.Cancelled());

    private void CompleteAuthored(OrderResult result)
    {
        if (authoredCompleted)
        {
            return;
        }

        authoredCompleted = true;
        authoredCancellationRegistration.Dispose();
        authoredCompletion.TrySetResult(result);
    }

    public void Dispose() => CancelFromFlow();

    private void OnDestroy()
    {
        authoredCancellationRegistration.Dispose();
        if (!authoredCompleted)
        {
            authoredCompletion.TrySetResult(OrderResult.Cancelled());
        }

        foreach (var card in orderCards)
        {
            if (card != null)
            {
                card.Dispose();
            }
        }

    }
}
}
