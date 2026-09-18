using System;
using System.Collections.Generic;
using InkStone.Global.Contracts.Navigation;
using InkStone.SceneModules.Contracts.Common;

namespace InkStone.SceneModules.Order.Contracts
{
public static class OrderSceneId
{
    public static readonly SceneId Value = new SceneId("module.order");
}

public sealed class OrderRequirementSnapshot
{
    public OrderRequirementSnapshot(
        string shapeId = null,
        string shapeDisplayName = null,
        string materialId = null,
        string materialDisplayName = null,
        string gradeId = null,
        string gradeDisplayName = null,
        string designId = null,
        string designDisplayName = null,
        int? minimumTotalScore = null,
        int? maximumTotalScore = null)
    {
        ShapeId = NormalizePair(shapeId, shapeDisplayName, nameof(shapeId), out var normalizedShapeName);
        ShapeDisplayName = normalizedShapeName;
        MaterialId = NormalizePair(materialId, materialDisplayName, nameof(materialId), out var normalizedMaterialName);
        MaterialDisplayName = normalizedMaterialName;
        GradeId = NormalizePair(gradeId, gradeDisplayName, nameof(gradeId), out var normalizedGradeName);
        GradeDisplayName = normalizedGradeName;
        DesignId = NormalizePair(designId, designDisplayName, nameof(designId), out var normalizedDesignName);
        DesignDisplayName = normalizedDesignName;

        if (minimumTotalScore < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(minimumTotalScore));
        }

        if (maximumTotalScore < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(maximumTotalScore));
        }

        if (minimumTotalScore.HasValue && maximumTotalScore.HasValue &&
            minimumTotalScore.Value > maximumTotalScore.Value)
        {
            throw new ArgumentException("最低总分不能大于最高总分。");
        }

        MinimumTotalScore = minimumTotalScore;
        MaximumTotalScore = maximumTotalScore;
    }

    public string ShapeId { get; }
    public string ShapeDisplayName { get; }
    public string MaterialId { get; }
    public string MaterialDisplayName { get; }
    public string GradeId { get; }
    public string GradeDisplayName { get; }
    public string DesignId { get; }
    public string DesignDisplayName { get; }
    public int? MinimumTotalScore { get; }
    public int? MaximumTotalScore { get; }

    private static string NormalizePair(
        string id,
        string displayName,
        string parameterName,
        out string normalizedDisplayName)
    {
        var normalizedId = ContractGuards.OptionalText(id);
        normalizedDisplayName = ContractGuards.OptionalText(displayName);
        if ((normalizedId == null) != (normalizedDisplayName == null))
        {
            throw new ArgumentException("条件 ID 与显示名必须同时提供。", parameterName);
        }

        return normalizedId;
    }
}

public sealed class OrderOfferSnapshot
{
    public OrderOfferSnapshot(
        string orderId,
        string displayName,
        string description,
        OrderRequirementSnapshot requirement,
        int rewardCoins)
    {
        OrderId = ContractGuards.RequireText(orderId, nameof(orderId));
        DisplayName = ContractGuards.RequireText(displayName, nameof(displayName));
        Description = ContractGuards.RequireText(description, nameof(description));
        Requirement = requirement ?? throw new ArgumentNullException(nameof(requirement));
        if (rewardCoins <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(rewardCoins));
        }

        RewardCoins = rewardCoins;
    }

    public string OrderId { get; }
    public string DisplayName { get; }
    public string Description { get; }
    public OrderRequirementSnapshot Requirement { get; }
    public int RewardCoins { get; }
}

public sealed class OrderRequest : SceneRequest
{
    private readonly IReadOnlyList<OrderOfferSnapshot> _orders;
    private readonly IReadOnlyList<FinishedInkstoneSnapshot> _finishedInkstones;

    public OrderRequest(
        IEnumerable<OrderOfferSnapshot> orders,
        IEnumerable<FinishedInkstoneSnapshot> finishedInkstones)
    {
        _orders = ContractGuards.CopyNotNull(orders, nameof(orders));
        _finishedInkstones = ContractGuards.CopyNotNull(finishedInkstones, nameof(finishedInkstones));
    }

    public IReadOnlyList<OrderOfferSnapshot> Orders => _orders;
    public IReadOnlyList<FinishedInkstoneSnapshot> FinishedInkstones => _finishedInkstones;
}

public enum OrderOutcome
{
    DeliveryRequested,
    Cancelled
}

public sealed class OrderResult : SceneResult
{
    private OrderResult(OrderOutcome outcome, string orderId, string inkstoneId)
    {
        Outcome = outcome;
        OrderId = orderId;
        InkstoneId = inkstoneId;
    }

    public OrderOutcome Outcome { get; }
    public string OrderId { get; }
    public string InkstoneId { get; }

    public static OrderResult DeliveryRequested(string orderId, string inkstoneId) =>
        new OrderResult(
            OrderOutcome.DeliveryRequested,
            ContractGuards.RequireText(orderId, nameof(orderId)),
            ContractGuards.RequireText(inkstoneId, nameof(inkstoneId)));

    public static OrderResult Cancelled() => new OrderResult(OrderOutcome.Cancelled, null, null);
}
}