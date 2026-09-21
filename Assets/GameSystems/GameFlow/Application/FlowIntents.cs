using System;

namespace InkStone.GameSystems.GameFlow.Application
{

public enum HomeIntentKind
{
    OpenMap,
    OpenWarehouse,
    OpenOrders,
    OpenShop,
    ExitRequested
}

/// <summary>
/// 玩家在主页选择的功能。
/// </summary>
public sealed class HomeIntent
{
    private HomeIntent(HomeIntentKind kind)
    {
        Kind = kind;
    }

    public HomeIntentKind Kind { get; }


    public static HomeIntent OpenMap() => new HomeIntent(HomeIntentKind.OpenMap);

    public static HomeIntent OpenWarehouse() => new HomeIntent(HomeIntentKind.OpenWarehouse);

    public static HomeIntent OpenOrders() => new HomeIntent(HomeIntentKind.OpenOrders);

    public static HomeIntent OpenShop() => new HomeIntent(HomeIntentKind.OpenShop);

    public static HomeIntent ExitRequested() => new HomeIntent(HomeIntentKind.ExitRequested);
}

public enum MapIntentKind
{
    TravelRequested,
    Cancelled
}

/// <summary>
/// 玩家在地图中选择地点或取消。
/// </summary>
public sealed class MapIntent
{
    private MapIntent(MapIntentKind kind, string locationId)
    {
        Kind = kind;
        LocationId = locationId;
    }

    public MapIntentKind Kind { get; }

    public string LocationId { get; }

    public static MapIntent TravelRequested(string locationId) =>
        new MapIntent(
            MapIntentKind.TravelRequested,
            FlowIntentGuards.RequireId(locationId, nameof(locationId)));

    public static MapIntent Cancelled() => new MapIntent(MapIntentKind.Cancelled, null);
}

public enum QuarryIntentKind
{
    Completed,
    Cancelled
}

/// <summary>
/// 玩家在采石场完成采石或取消。
/// </summary>
public sealed class QuarryIntent
{
    private QuarryIntent(
        QuarryIntentKind kind,
        string rawStoneContentId,
        string shapeId,
        string materialId,
        string gradeId,
        int baseScore)
    {
        Kind = kind;
        RawStoneContentId = rawStoneContentId;
        ShapeId = shapeId;
        MaterialId = materialId;
        GradeId = gradeId;
        BaseScore = baseScore;
    }

    public QuarryIntentKind Kind { get; }

    public string RawStoneContentId { get; }

    public string ShapeId { get; }

    public string MaterialId { get; }

    public string GradeId { get; }

    public int BaseScore { get; }

    public static QuarryIntent Completed(
        string rawStoneContentId,
        string shapeId,
        string materialId,
        string gradeId,
        int baseScore) =>
        new QuarryIntent(
            QuarryIntentKind.Completed,
            FlowIntentGuards.RequireId(rawStoneContentId, nameof(rawStoneContentId)),
            FlowIntentGuards.RequireId(shapeId, nameof(shapeId)),
            FlowIntentGuards.RequireId(materialId, nameof(materialId)),
            FlowIntentGuards.RequireId(gradeId, nameof(gradeId)),
            FlowIntentGuards.RequireScore(baseScore, nameof(baseScore)));

    public static QuarryIntent Cancelled() =>
        new QuarryIntent(QuarryIntentKind.Cancelled, null, null, null, null, 0);
}

public enum WarehouseIntentKind
{
    ItemSelected,
    Cancelled
}

/// <summary>
/// 仓库项目对应的后续流程类型，不直接依赖场景模块的物品类型。
/// </summary>
public enum WarehouseSelectionKind
{
    Stone,
    Carving,
    PolishingWaxing,
    Settlement,
    FinishedInkstone
}

/// <summary>
/// 玩家在仓库中选择物品或取消。
/// </summary>
public sealed class WarehouseIntent
{
    private WarehouseIntent(
        WarehouseIntentKind kind,
        string itemId,
        WarehouseSelectionKind? selectionKind)
    {
        Kind = kind;
        ItemId = itemId;
        SelectionKind = selectionKind;
    }

    public WarehouseIntentKind Kind { get; }

    public string ItemId { get; }

    public WarehouseSelectionKind? SelectionKind { get; }

    public static WarehouseIntent ItemSelected(
        string itemId,
        WarehouseSelectionKind selectionKind)
    {
        if (!Enum.IsDefined(typeof(WarehouseSelectionKind), selectionKind))
        {
            throw new ArgumentOutOfRangeException(nameof(selectionKind));
        }

        return new WarehouseIntent(
            WarehouseIntentKind.ItemSelected,
            FlowIntentGuards.RequireId(itemId, nameof(itemId)),
            selectionKind);
    }

    public static WarehouseIntent Cancelled() =>
        new WarehouseIntent(WarehouseIntentKind.Cancelled, null, null);
}

public enum DesignIntentKind
{
    Confirmed,
    Cancelled
}

/// <summary>
/// 玩家确认设计或取消。
/// </summary>
public sealed class DesignIntent
{
    private DesignIntent(DesignIntentKind kind, string designId, int score)
    {
        Kind = kind;
        DesignId = designId;
        Score = score;
    }

    public DesignIntentKind Kind { get; }

    public string DesignId { get; }

    public int Score { get; }

    public static DesignIntent Confirmed(string designId, int score) =>
        new DesignIntent(
            DesignIntentKind.Confirmed,
            FlowIntentGuards.RequireId(designId, nameof(designId)),
            FlowIntentGuards.RequireScore(score, nameof(score)));

    public static DesignIntent Cancelled() =>
        new DesignIntent(DesignIntentKind.Cancelled, null, 0);
}

public enum CarvingIntentKind
{
    Completed,
    Cancelled
}

/// <summary>
/// 玩家完成雕刻或取消。
/// </summary>
public sealed class CarvingIntent
{
    private CarvingIntent(CarvingIntentKind kind, int score)
    {
        Kind = kind;
        Score = score;
    }

    public CarvingIntentKind Kind { get; }

    public int Score { get; }

    public static CarvingIntent Completed(int score) =>
        new CarvingIntent(
            CarvingIntentKind.Completed,
            FlowIntentGuards.RequireScore(score, nameof(score)));

    public static CarvingIntent Cancelled() =>
        new CarvingIntent(CarvingIntentKind.Cancelled, 0);
}

/// <summary>
/// 组合打磨上蜡场景的完成方式。
/// </summary>
public enum PolishingWaxingIntentKind
{
    CompletedBoth,
    CompletedWaxing,
    Cancelled
}

/// <summary>
/// 玩家完成打磨和上蜡、仅完成上蜡，或取消。
/// </summary>
public sealed class PolishingWaxingIntent
{
    private PolishingWaxingIntent(
        PolishingWaxingIntentKind kind,
        int? polishingScore,
        int? waxingScore)
    {
        Kind = kind;
        PolishingScore = polishingScore;
        WaxingScore = waxingScore;
    }

    public PolishingWaxingIntentKind Kind { get; }

    public int? PolishingScore { get; }

    public int? WaxingScore { get; }

    public static PolishingWaxingIntent CompletedBoth(
        int polishingScore,
        int waxingScore) =>
        new PolishingWaxingIntent(
            PolishingWaxingIntentKind.CompletedBoth,
            FlowIntentGuards.RequireScore(polishingScore, nameof(polishingScore)),
            FlowIntentGuards.RequireScore(waxingScore, nameof(waxingScore)));

    public static PolishingWaxingIntent CompletedWaxing(int waxingScore) =>
        new PolishingWaxingIntent(
            PolishingWaxingIntentKind.CompletedWaxing,
            null,
            FlowIntentGuards.RequireScore(waxingScore, nameof(waxingScore)));

    public static PolishingWaxingIntent Cancelled() =>
        new PolishingWaxingIntent(PolishingWaxingIntentKind.Cancelled, null, null);
}

public enum SettlementIntentKind
{
    Confirmed,
    Cancelled
}

/// <summary>
/// 玩家确认结算或取消。
/// </summary>
public sealed class SettlementIntent
{
    private SettlementIntent(SettlementIntentKind kind)
    {
        Kind = kind;
    }

    public SettlementIntentKind Kind { get; }

    public static SettlementIntent Confirmed() =>
        new SettlementIntent(SettlementIntentKind.Confirmed);

    public static SettlementIntent Cancelled() =>
        new SettlementIntent(SettlementIntentKind.Cancelled);
}

public enum OrderIntentKind
{
    DeliveryRequested,
    Cancelled
}

/// <summary>
/// 玩家请求用成品交付订单，或取消。
/// </summary>
public sealed class OrderIntent
{
    private OrderIntent(OrderIntentKind kind, string orderId, string inkstoneId)
    {
        Kind = kind;
        OrderId = orderId;
        InkstoneId = inkstoneId;
    }

    public OrderIntentKind Kind { get; }

    public string OrderId { get; }

    public string InkstoneId { get; }

    public static OrderIntent DeliveryRequested(string orderId, string inkstoneId) =>
        new OrderIntent(
            OrderIntentKind.DeliveryRequested,
            FlowIntentGuards.RequireId(orderId, nameof(orderId)),
            FlowIntentGuards.RequireId(inkstoneId, nameof(inkstoneId)));

    public static OrderIntent Cancelled() =>
        new OrderIntent(OrderIntentKind.Cancelled, null, null);
}

public enum ShopIntentKind
{
    SaleRequested,
    Cancelled
}

/// <summary>
/// 玩家请求出售成品，或取消。
/// </summary>
public sealed class ShopIntent
{
    private ShopIntent(ShopIntentKind kind, string inkstoneId)
    {
        Kind = kind;
        InkstoneId = inkstoneId;
    }

    public ShopIntentKind Kind { get; }

    public string InkstoneId { get; }

    public static ShopIntent SaleRequested(string inkstoneId) =>
        new ShopIntent(
            ShopIntentKind.SaleRequested,
            FlowIntentGuards.RequireId(inkstoneId, nameof(inkstoneId)));

    public static ShopIntent Cancelled() =>
        new ShopIntent(ShopIntentKind.Cancelled, null);
}

/// <summary>
/// GameFlow 意图使用的基础参数检查，不依赖 SceneModules 的契约检查工具。
/// </summary>
internal static class FlowIntentGuards
{
    public static string RequireId(string value, string parameterName)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new ArgumentException("业务 ID 不能为空。", parameterName);
        }

        return value.Trim();
    }

    public static int RequireScore(int value, string parameterName)
    {
        if (value < 0)
        {
            throw new ArgumentOutOfRangeException(parameterName, value, "得分不能为负数。");
        }

        return value;
    }
}
}