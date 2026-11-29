using System;
using InkStone.SceneModules.Order.Contracts;
using UnityEngine;
using UnityEngine.UI;

namespace InkStone.SceneModules.Order
{
/// <summary>场景内可独立编辑的订单卡。</summary>
public sealed class OrderCardView : MonoBehaviour, IDisposable
{
    [SerializeField] private Image cardBackground;
    [SerializeField] private Sprite normalCardSprite;
    [SerializeField] private Sprite availableCardSprite;
    [SerializeField] private Sprite unavailableCardSprite;
    [SerializeField] private Text titleText;
    [SerializeField] private Text descriptionText;
    [SerializeField] private Text requirementText;
    [SerializeField] private Text rewardText;
    [SerializeField] private Text availabilityText;
    [SerializeField] private Button submitButton;

    private Action submitAction;

    public Button SubmitButton => submitButton;

    public void Bind(
        OrderOfferSnapshot order,
        string requirement,
        int matchingCount,
        Action onSubmit,
        InkStone.SceneModules.Contracts.Common.FinishedInkstoneSnapshot candidate = null)
    {
        if (order == null) throw new ArgumentNullException(nameof(order));
        RequireReferences();
        Dispose();
        InkStone.Shared.LocalizedText.Set(titleText, order.DisplayName);
        // The standard offer's description repeats its minimum-score requirement.
        var redundantDescription = order.Requirement.MinimumTotalScore.HasValue &&
            order.Description == $"需要一方得分至少 {order.Requirement.MinimumTotalScore.Value} 的端砚。";
        InkStone.Shared.LocalizedText.Set(descriptionText, redundantDescription ? string.Empty : order.Description);
        if (order.Requirement.MinimumTotalScore.HasValue && !order.Requirement.MaximumTotalScore.HasValue &&
            order.Requirement.ShapeDisplayName == null && order.Requirement.MaterialDisplayName == null &&
            order.Requirement.DesignDisplayName == null && order.Requirement.GradeDisplayName == null)
            InkStone.Shared.LocalizedText.Set(requirementText, "要求：总分至少 {0}", order.Requirement.MinimumTotalScore.Value);
        else InkStone.Shared.LocalizedText.Set(requirementText, requirement);
        InkStone.Shared.LocalizedText.Set(rewardText, "奖励 {0} 银两", order.RewardCoins);
        if (candidate != null)
            InkStone.Shared.LocalizedText.Set(availabilityText, "仓库可交付 {0} 件\n匹配：{1} · {2}分",
                matchingCount, candidate.DesignDisplayName, candidate.TotalScore);
        else InkStone.Shared.LocalizedText.Set(availabilityText, "暂无符合要求的成品");
        availabilityText.color = matchingCount > 0
            ? new Color(.18f, .38f, .20f, 1f)
            : new Color(.55f, .18f, .12f, 1f);
        if (cardBackground != null)
        {
            var stateSprite = matchingCount > 0 ? availableCardSprite : unavailableCardSprite;
            cardBackground.sprite = stateSprite != null ? stateSprite : normalCardSprite;
            cardBackground.type = Image.Type.Sliced;
            cardBackground.color = Color.white;
        }
        submitAction = onSubmit ?? throw new ArgumentNullException(nameof(onSubmit));
        submitButton.interactable = true;
        submitButton.onClick.AddListener(NotifySubmit);
    }

    public void Clear()
    {
        Dispose();
        if (titleText != null) InkStone.Shared.LocalizedText.Set(titleText, string.Empty);
        if (descriptionText != null) InkStone.Shared.LocalizedText.Set(descriptionText, string.Empty);
        if (requirementText != null) InkStone.Shared.LocalizedText.Set(requirementText, string.Empty);
        if (rewardText != null) InkStone.Shared.LocalizedText.Set(rewardText, string.Empty);
        if (availabilityText != null) InkStone.Shared.LocalizedText.Set(availabilityText, string.Empty);
        if (submitButton != null) submitButton.interactable = false;
        if (cardBackground != null)
        {
            cardBackground.sprite = normalCardSprite;
            cardBackground.color = Color.white;
        }
    }

    public void SetInteractable(bool interactable)
    {
        if (submitButton != null)
        {
            submitButton.interactable = interactable;
        }
    }

    public void SetFont(Font font)
    {
        foreach (var text in GetComponentsInChildren<Text>(true))
        {
            text.font = font;
        }
    }

    public void Dispose()
    {
        if (submitButton != null)
        {
            submitButton.onClick.RemoveListener(NotifySubmit);
        }

        submitAction = null;
    }

    private void NotifySubmit() => submitAction?.Invoke();

    private void RequireReferences()
    {
        if (cardBackground == null || titleText == null || descriptionText == null || requirementText == null ||
            rewardText == null || availabilityText == null || submitButton == null)
        {
            throw new InvalidOperationException("OrderCardView requires all authored UI references.");
        }
    }
}
}
