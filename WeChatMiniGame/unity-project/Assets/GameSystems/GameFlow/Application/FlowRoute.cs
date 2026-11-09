using System;

namespace InkStone.GameSystems.GameFlow.Application
{

/// <summary>
/// GameFlow 可以进入的流程节点。
/// </summary>
public enum FlowRouteKind
{
    Home,
    Map,
    Quarry,
    MaterialSelection,
    Warehouse,
    Design,
    Carving,
    PolishingWaxing,
    Settlement,
    Order,
    Shop,
    Exit
}

public enum WarehouseEntryMode
{
    Browse,
    Workshop
}

/// <summary>
/// 表示 GameFlow 的下一个流程节点，只携带进入该节点所需的最少信息。
/// </summary>
public sealed class FlowRoute
{
    private FlowRoute(
        FlowRouteKind kind,
        string targetId,
        WarehouseEntryMode warehouseMode = WarehouseEntryMode.Browse,
        bool isFinishedSettlement = false)
    {
        Kind = kind;
        TargetId = targetId;
        WarehouseMode = warehouseMode;
        IsFinishedSettlement = isFinishedSettlement;
    }

    /// <summary>
    /// 下一步进入的流程节点。
    /// </summary>
    public FlowRouteKind Kind { get; }

    /// <summary>
    /// 进入目标节点所需的对象 ID。
    /// Quarry 使用地点 ID，Design 使用原石 ID，后续生产节点使用在制品 ID。
    /// 不需要目标对象的路由中为 null。
    /// </summary>
    public string TargetId { get; }

    public WarehouseEntryMode WarehouseMode { get; }

    /// <summary>
    /// True only for the read-only result page opened after a finished inkstone
    /// has already been created and persisted by the waxing operation.
    /// </summary>
    public bool IsFinishedSettlement { get; }

    public static FlowRoute Home() => new FlowRoute(FlowRouteKind.Home, null);

    public static FlowRoute Map() => new FlowRoute(FlowRouteKind.Map, null);

    public static FlowRoute Quarry(string locationId) =>
        new FlowRoute(FlowRouteKind.Quarry, RequireId(locationId, nameof(locationId)));

    public static FlowRoute Warehouse() => new FlowRoute(FlowRouteKind.Warehouse, null);

    public static FlowRoute Warehouse(string initialItemId) =>
        new FlowRoute(FlowRouteKind.Warehouse, RequireId(initialItemId, nameof(initialItemId)));

    public static FlowRoute Workshop() =>
        new FlowRoute(FlowRouteKind.Warehouse, null, WarehouseEntryMode.Workshop);

    public static FlowRoute MaterialSelection(string focusStoneId = null) =>
        new FlowRoute(FlowRouteKind.MaterialSelection, focusStoneId);

    public static FlowRoute Design(string stoneId) =>
        new FlowRoute(FlowRouteKind.Design, RequireId(stoneId, nameof(stoneId)));

    public static FlowRoute Carving(string productionId) =>
        new FlowRoute(FlowRouteKind.Carving, RequireId(productionId, nameof(productionId)));

    public static FlowRoute PolishingWaxing(string productionId) =>
        new FlowRoute(
            FlowRouteKind.PolishingWaxing,
            RequireId(productionId, nameof(productionId)));

    public static FlowRoute Settlement(string productionId) =>
        new FlowRoute(FlowRouteKind.Settlement, RequireId(productionId, nameof(productionId)));

    public static FlowRoute FinishedSettlement(string finishedInkstoneId) =>
        new FlowRoute(
            FlowRouteKind.Settlement,
            RequireId(finishedInkstoneId, nameof(finishedInkstoneId)),
            WarehouseEntryMode.Browse,
            true);

    public static FlowRoute Order() => new FlowRoute(FlowRouteKind.Order, null);

    public static FlowRoute Shop() => new FlowRoute(FlowRouteKind.Shop, null);

    public static FlowRoute Exit() => new FlowRoute(FlowRouteKind.Exit, null);

    public override string ToString() =>
        TargetId == null
            ? Kind.ToString()
            : $"{Kind}({TargetId})";

    private static string RequireId(string value, string parameterName)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new ArgumentException("流程目标 ID 不能为空。", parameterName);
        }

        return value.Trim();
    }
}
}
