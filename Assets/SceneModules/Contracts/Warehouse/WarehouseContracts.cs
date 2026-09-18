using System;
using System.Collections.Generic;
using InkStone.Global.Contracts.Navigation;
using InkStone.SceneModules.Contracts.Common;

namespace InkStone.SceneModules.Warehouse.Contracts
{
public static class WarehouseSceneId
{
    public static readonly SceneId Value = new SceneId("module.warehouse");
}

public enum WarehouseItemKind
{
    Stone,
    InProgressInkstone,
    FinishedInkstone
}

public sealed class WarehouseItemSnapshot
{
    public WarehouseItemSnapshot(
        string itemId,
        string displayName,
        WarehouseItemKind kind,
        ProductionStep? currentStep,
        int? totalScore)
    {
        ItemId = ContractGuards.RequireText(itemId, nameof(itemId));
        DisplayName = ContractGuards.RequireText(displayName, nameof(displayName));
        ContractGuards.EnsureDefined(kind, nameof(kind));

        if (kind == WarehouseItemKind.InProgressInkstone && !currentStep.HasValue)
        {
            throw new ArgumentException("在制端砚必须提供当前工序。", nameof(currentStep));
        }

        if (kind != WarehouseItemKind.InProgressInkstone && currentStep.HasValue)
        {
            throw new ArgumentException("只有在制端砚可以提供当前工序。", nameof(currentStep));
        }

        if (currentStep.HasValue)
        {
            ContractGuards.EnsureDefined(currentStep.Value, nameof(currentStep));
        }

        if (kind == WarehouseItemKind.FinishedInkstone && !totalScore.HasValue)
        {
            throw new ArgumentException("成品端砚必须提供总分。", nameof(totalScore));
        }

        if (kind != WarehouseItemKind.FinishedInkstone && totalScore.HasValue)
        {
            throw new ArgumentException("只有成品端砚可以提供总分。", nameof(totalScore));
        }

        if (totalScore.HasValue)
        {
            ContractGuards.EnsureNonNegative(totalScore.Value, nameof(totalScore));
        }

        Kind = kind;
        CurrentStep = currentStep;
        TotalScore = totalScore;
    }

    public string ItemId { get; }
    public string DisplayName { get; }
    public WarehouseItemKind Kind { get; }
    public ProductionStep? CurrentStep { get; }
    public int? TotalScore { get; }
}

public sealed class WarehouseRequest : SceneRequest
{
    private readonly IReadOnlyList<WarehouseItemSnapshot> _items;

    public WarehouseRequest(IEnumerable<WarehouseItemSnapshot> items)
    {
        _items = ContractGuards.CopyNotNull(items, nameof(items));
    }

    public IReadOnlyList<WarehouseItemSnapshot> Items => _items;
}

public enum WarehouseOutcome
{
    ItemSelected,
    Cancelled
}

public sealed class WarehouseResult : SceneResult
{
    private WarehouseResult(WarehouseOutcome outcome, string itemId, WarehouseItemKind? kind)
    {
        Outcome = outcome;
        ItemId = itemId;
        Kind = kind;
    }

    public WarehouseOutcome Outcome { get; }
    public string ItemId { get; }
    public WarehouseItemKind? Kind { get; }

    public static WarehouseResult ItemSelected(string itemId, WarehouseItemKind kind)
    {
        ContractGuards.EnsureDefined(kind, nameof(kind));
        return new WarehouseResult(
            WarehouseOutcome.ItemSelected,
            ContractGuards.RequireText(itemId, nameof(itemId)),
            kind);
    }

    public static WarehouseResult Cancelled() =>
        new WarehouseResult(WarehouseOutcome.Cancelled, null, null);
}
}