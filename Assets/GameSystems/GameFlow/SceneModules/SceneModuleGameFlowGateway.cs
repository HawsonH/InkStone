using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using InkStone.GameSystems.Currency.Contracts;
using InkStone.GameSystems.GameFlow.Application;
using InkStone.GameSystems.GameFlow.Runtime;
using InkStone.GameSystems.Order.Contracts;
using InkStone.GameSystems.Stamina.Contracts;
using InkStone.GameSystems.Warehouse.Contracts;
using InkStone.Global.Contracts.Navigation;
using InkStone.SceneModules.Carving.Contracts;
using InkStone.SceneModules.Contracts.Common;
using InkStone.SceneModules.Design.Contracts;
using InkStone.SceneModules.Home.Contracts;
using InkStone.SceneModules.Map.Contracts;
using InkStone.SceneModules.Order.Contracts;
using InkStone.SceneModules.PolishingWaxing.Contracts;
using InkStone.SceneModules.Quarry.Contracts;
using InkStone.SceneModules.Settlement.Contracts;
using InkStone.SceneModules.Shop.Contracts;
using InkStone.SceneModules.Warehouse.Contracts;

namespace InkStone.GameSystems.GameFlow.SceneModules
{

/// <summary>将稳定 GameFlow 边界适配到当前 SceneModules Request/Result。</summary>
public sealed class SceneModuleGameFlowGateway : IGameFlowSceneGateway
{
    private readonly ISceneNavigator _navigator;
    private readonly ICurrencySystem _currency;
    private readonly IStaminaSystem _stamina;
    private readonly IWarehouseSystem _warehouse;
    private readonly IOrderSystem _orders;
    private readonly IGameFlowContentCatalog _content;
    private readonly IInkstoneScoreCalculator _scores;

    public SceneModuleGameFlowGateway(
        ISceneNavigator navigator,
        ICurrencySystem currency,
        IStaminaSystem stamina,
        IWarehouseSystem warehouse,
        IOrderSystem orders,
        IGameFlowContentCatalog content,
        IInkstoneScoreCalculator scores = null)
    {
        _navigator = navigator ?? throw new ArgumentNullException(nameof(navigator));
        _currency = currency ?? throw new ArgumentNullException(nameof(currency));
        _stamina = stamina ?? throw new ArgumentNullException(nameof(stamina));
        _warehouse = warehouse ?? throw new ArgumentNullException(nameof(warehouse));
        _orders = orders ?? throw new ArgumentNullException(nameof(orders));
        _content = content ?? throw new ArgumentNullException(nameof(content));
        _scores = scores ?? new AdditiveInkstoneScoreCalculator();
    }

    public async Task<HomeIntent> ShowHomeAsync(CancellationToken cancellationToken)
    {
        var stamina = _stamina.CaptureSnapshot();
        var result = await _navigator.NavigateAsync<HomeRequest, HomeResult>(
            HomeSceneId.Value,
            new HomeRequest(
                stamina.Current,
                stamina.Maximum,
                _currency.Coins,
                _orders.CaptureSnapshot().Orders.Count),
            cancellationToken);
        return result.Action switch
        {
            HomeAction.OpenMap => HomeIntent.OpenMap(),
            HomeAction.OpenWarehouse => HomeIntent.OpenWarehouse(),
            HomeAction.OpenOrders => HomeIntent.OpenOrders(),
            HomeAction.OpenShop => HomeIntent.OpenShop(),
            HomeAction.QuitRequested => HomeIntent.ExitRequested(),
            _ => throw UnknownValue(result.Action)
        };
    }

    public async Task<MapIntent> ShowMapAsync(CancellationToken cancellationToken)
    {
        var locations = new List<MapLocationSnapshot>();
        foreach (var location in _content.Locations)
        {
            locations.Add(new MapLocationSnapshot(
                location.LocationId,
                location.DisplayName,
                location.Description,
                location.MaterialId,
                location.MaterialDisplayName,
                location.StaminaCost,
                location.IsUnlocked,
                location.LockReason));
        }

        var result = await _navigator.NavigateAsync<MapRequest, MapResult>(
            MapSceneId.Value,
            new MapRequest(locations, _stamina.Current),
            cancellationToken);
        return result.Outcome switch
        {
            MapOutcome.TravelRequested => MapIntent.TravelRequested(result.LocationId),
            MapOutcome.Cancelled => MapIntent.Cancelled(),
            _ => throw UnknownValue(result.Outcome)
        };
    }

    public async Task<QuarryIntent> ShowQuarryAsync(
        string locationId,
        CancellationToken cancellationToken)
    {
        if (!_content.TryGetLocation(locationId, out var location) || !location.IsUnlocked)
        {
            throw new InvalidOperationException($"采石地点不存在或尚未解锁：{locationId}");
        }

        var result = await _navigator.NavigateAsync<QuarryRequest, QuarryResult>(
            QuarrySceneId.Value,
            new QuarryRequest(
                location.LocationId,
                location.DisplayName,
                location.MaterialId,
                location.MaterialDisplayName,
                _stamina.Current,
                location.StaminaCost),
            cancellationToken);
        return result.Outcome switch
        {
            QuarryOutcome.Succeeded => QuarryIntent.Completed(
                result.Stone.RawStoneContentId,
                result.Stone.ShapeId,
                result.Stone.MaterialId,
                result.Stone.GradeId,
                result.Stone.BaseScore),
            QuarryOutcome.Cancelled => QuarryIntent.Cancelled(),
            _ => throw UnknownValue(result.Outcome)
        };
    }

    public async Task<WarehouseIntent> ShowWarehouseAsync(CancellationToken cancellationToken)
    {
        var requestItems = new List<WarehouseItemSnapshot>();
        var selectionKinds = new Dictionary<string, WarehouseSelectionKind>(StringComparer.Ordinal);
        var snapshot = _warehouse.CaptureSnapshot();
        foreach (var stone in snapshot.Stones)
        {
            requestItems.Add(new WarehouseItemSnapshot(
                stone.StoneId,
                _content.GetStoneDisplayName(stone),
                WarehouseItemKind.Stone,
                null,
                null));
            selectionKinds[stone.StoneId] = WarehouseSelectionKind.Stone;
        }

        foreach (var inkstone in snapshot.InProgressInkstones)
        {
            var kind = ToSelectionKind(inkstone.CurrentStage);
            requestItems.Add(new WarehouseItemSnapshot(
                inkstone.ProductionId,
                $"在制端砚 {inkstone.ProductionId}",
                WarehouseItemKind.InProgressInkstone,
                ToProductionStep(inkstone.CurrentStage),
                null));
            selectionKinds[inkstone.ProductionId] = kind;
        }

        foreach (var inkstone in snapshot.FinishedInkstones)
        {
            requestItems.Add(new WarehouseItemSnapshot(
                inkstone.InkstoneId,
                $"成品端砚 {inkstone.InkstoneId}",
                WarehouseItemKind.FinishedInkstone,
                null,
                inkstone.TotalScore));
            selectionKinds[inkstone.InkstoneId] = WarehouseSelectionKind.FinishedInkstone;
        }

        var result = await _navigator.NavigateAsync<WarehouseRequest, WarehouseResult>(
            WarehouseSceneId.Value,
            new WarehouseRequest(requestItems),
            cancellationToken);
        if (result.Outcome == WarehouseOutcome.Cancelled)
        {
            return WarehouseIntent.Cancelled();
        }

        if (result.Outcome != WarehouseOutcome.ItemSelected)
        {
            throw UnknownValue(result.Outcome);
        }

        if (!selectionKinds.TryGetValue(result.ItemId, out var selectionKind))
        {
            selectionKind = result.Kind switch
            {
                WarehouseItemKind.Stone => WarehouseSelectionKind.Stone,
                WarehouseItemKind.FinishedInkstone => WarehouseSelectionKind.FinishedInkstone,
                WarehouseItemKind.InProgressInkstone => WarehouseSelectionKind.Carving,
                _ => throw UnknownValue(result.Kind)
            };
        }

        return WarehouseIntent.ItemSelected(result.ItemId, selectionKind);
    }

    public async Task<DesignIntent> ShowDesignAsync(
        string stoneId,
        CancellationToken cancellationToken)
    {
        var stone = GetStone(stoneId);
        var designs = new List<DesignOptionSnapshot>();
        foreach (var design in _content.GetAvailableDesigns(stone))
        {
            designs.Add(new DesignOptionSnapshot(
                design.DesignId,
                design.DisplayName,
                design.Description));
        }

        var result = await _navigator.NavigateAsync<DesignRequest, DesignResult>(
            DesignSceneId.Value,
            new DesignRequest(ToStoneSnapshot(stone), designs),
            cancellationToken);
        return result.Outcome switch
        {
            DesignOutcome.Confirmed => DesignIntent.Confirmed(result.DesignId, result.Score),
            DesignOutcome.Cancelled => DesignIntent.Cancelled(),
            _ => throw UnknownValue(result.Outcome)
        };
    }

    public async Task<CarvingIntent> ShowCarvingAsync(
        string productionId,
        CancellationToken cancellationToken)
    {
        var inkstone = GetInProgress(productionId, ProductionStage.Carving);
        var result = await _navigator.NavigateAsync<CarvingRequest, CarvingResult>(
            CarvingSceneId.Value,
            new CarvingRequest(
                inkstone.ProductionId,
                ToStoneSnapshot(inkstone.SourceStone),
                inkstone.DesignId,
                _content.GetDesignDisplayName(inkstone.DesignId)),
            cancellationToken);
        return result.Outcome switch
        {
            CarvingOutcome.Succeeded => CarvingIntent.Completed(result.Score),
            CarvingOutcome.Cancelled => CarvingIntent.Cancelled(),
            _ => throw UnknownValue(result.Outcome)
        };
    }

    public async Task<PolishingWaxingIntent> ShowPolishingWaxingAsync(
        string productionId,
        CancellationToken cancellationToken)
    {
        if (!_warehouse.TryGetInProgressInkstone(productionId, out var inkstone) ||
            (inkstone.CurrentStage != ProductionStage.Polishing &&
             inkstone.CurrentStage != ProductionStage.Waxing))
        {
            throw new InvalidOperationException($"在制品不处于打磨或上蜡阶段：{productionId}");
        }

        var result = await _navigator.NavigateAsync<PolishingWaxingRequest, PolishingWaxingResult>(
            PolishingWaxingSceneId.Value,
            new PolishingWaxingRequest(
                inkstone.ProductionId,
                ToStoneSnapshot(inkstone.SourceStone),
                inkstone.DesignId,
                _content.GetDesignDisplayName(inkstone.DesignId),
                ToProductionStep(inkstone.CurrentStage),
                ToScoreSnapshots(inkstone.ProcessScores)),
            cancellationToken);
        if (result.Outcome == PolishingWaxingOutcome.Cancelled)
        {
            return PolishingWaxingIntent.Cancelled();
        }

        if (result.Outcome != PolishingWaxingOutcome.Succeeded)
        {
            throw UnknownValue(result.Outcome);
        }

        if (result.PolishingScore.HasValue && result.WaxingScore.HasValue)
        {
            return PolishingWaxingIntent.CompletedBoth(
                result.PolishingScore.Value,
                result.WaxingScore.Value);
        }

        if (!result.PolishingScore.HasValue && result.WaxingScore.HasValue)
        {
            return PolishingWaxingIntent.CompletedWaxing(result.WaxingScore.Value);
        }

        throw new InvalidOperationException("打磨上蜡场景返回了不完整的成功分数。");
    }

    public async Task<SettlementIntent> ShowSettlementAsync(
        string productionId,
        CancellationToken cancellationToken)
    {
        var inkstone = GetInProgress(productionId, ProductionStage.Settlement);
        var result = await _navigator.NavigateAsync<SettlementRequest, SettlementResult>(
            SettlementSceneId.Value,
            new SettlementRequest(
                inkstone.ProductionId,
                ToStoneSnapshot(inkstone.SourceStone),
                inkstone.DesignId,
                _content.GetDesignDisplayName(inkstone.DesignId),
                ToScoreSnapshots(inkstone.ProcessScores),
                _scores.CalculateTotal(inkstone.SourceStone, inkstone.ProcessScores)),
            cancellationToken);
        return result.Outcome switch
        {
            SettlementOutcome.Confirmed => SettlementIntent.Confirmed(),
            SettlementOutcome.Cancelled => SettlementIntent.Cancelled(),
            _ => throw UnknownValue(result.Outcome)
        };
    }

    public async Task<OrderIntent> ShowOrderAsync(CancellationToken cancellationToken)
    {
        var offers = new List<OrderOfferSnapshot>();
        foreach (var order in _orders.CaptureSnapshot().Orders)
        {
            var filter = order.Filter;
            offers.Add(new OrderOfferSnapshot(
                order.OrderId,
                _content.GetOrderDisplayName(order.OrderId),
                _content.GetOrderDescription(order.OrderId),
                new OrderRequirementSnapshot(
                    filter.ShapeId,
                    DisplayOrNull(filter.ShapeId, _content.GetShapeDisplayName),
                    filter.MaterialId,
                    DisplayOrNull(filter.MaterialId, _content.GetMaterialDisplayName),
                    filter.GradeId,
                    DisplayOrNull(filter.GradeId, _content.GetGradeDisplayName),
                    filter.DesignId,
                    DisplayOrNull(filter.DesignId, _content.GetDesignDisplayName),
                    filter.MinimumTotalScore,
                    filter.MaximumTotalScore),
                order.Price));
        }

        var finished = new List<FinishedInkstoneSnapshot>();
        foreach (var inkstone in _warehouse.CaptureSnapshot().FinishedInkstones)
        {
            finished.Add(ToFinishedSnapshot(inkstone));
        }

        var result = await _navigator.NavigateAsync<OrderRequest, OrderResult>(
            OrderSceneId.Value,
            new OrderRequest(offers, finished),
            cancellationToken);
        return result.Outcome switch
        {
            OrderOutcome.DeliveryRequested =>
                OrderIntent.DeliveryRequested(result.OrderId, result.InkstoneId),
            OrderOutcome.Cancelled => OrderIntent.Cancelled(),
            _ => throw UnknownValue(result.Outcome)
        };
    }

    public async Task<ShopIntent> ShowShopAsync(CancellationToken cancellationToken)
    {
        var items = new List<ShopItemSnapshot>();
        foreach (var inkstone in _warehouse.CaptureSnapshot().FinishedInkstones)
        {
            if (inkstone.TotalScore > 0)
            {
                items.Add(new ShopItemSnapshot(ToFinishedSnapshot(inkstone)));
            }
        }

        var result = await _navigator.NavigateAsync<ShopRequest, ShopResult>(
            ShopSceneId.Value,
            new ShopRequest(items, _currency.Coins),
            cancellationToken);
        return result.Outcome switch
        {
            ShopOutcome.SaleRequested => ShopIntent.SaleRequested(result.InkstoneId),
            ShopOutcome.Cancelled => ShopIntent.Cancelled(),
            _ => throw UnknownValue(result.Outcome)
        };
    }

    private StoneData GetStone(string stoneId)
    {
        if (!_warehouse.TryGetStone(stoneId, out var stone))
        {
            throw new InvalidOperationException($"仓库中不存在原石：{stoneId}");
        }

        return stone;
    }

    private InProgressInkstoneData GetInProgress(string productionId, ProductionStage expectedStage)
    {
        if (!_warehouse.TryGetInProgressInkstone(productionId, out var inkstone) ||
            inkstone.CurrentStage != expectedStage)
        {
            throw new InvalidOperationException($"在制品不存在或阶段不匹配：{productionId}");
        }

        return inkstone;
    }

    private StoneSnapshot ToStoneSnapshot(StoneData stone) => new StoneSnapshot(
        stone.StoneId,
        stone.RawStoneContentId,
        _content.GetStoneDisplayName(stone),
        stone.ShapeId,
        _content.GetShapeDisplayName(stone.ShapeId),
        stone.MaterialId,
        _content.GetMaterialDisplayName(stone.MaterialId),
        stone.GradeId,
        _content.GetGradeDisplayName(stone.GradeId),
        stone.BaseScore);

    private FinishedInkstoneSnapshot ToFinishedSnapshot(FinishedInkstoneData inkstone) =>
        new FinishedInkstoneSnapshot(
            inkstone.InkstoneId,
            $"成品端砚 {inkstone.InkstoneId}",
            ToStoneSnapshot(inkstone.SourceStone),
            inkstone.DesignId,
            _content.GetDesignDisplayName(inkstone.DesignId),
            ToScoreSnapshots(inkstone.ProcessScores),
            inkstone.TotalScore);

    private static IReadOnlyList<ProcessScoreSnapshot> ToScoreSnapshots(
        IReadOnlyList<ProcessScore> scores)
    {
        var result = new List<ProcessScoreSnapshot>(scores.Count);
        foreach (var score in scores)
        {
            result.Add(new ProcessScoreSnapshot(
                ToProductionStep(score.Stage),
                GetStageDisplayName(score.Stage),
                score.Score));
        }

        return result.AsReadOnly();
    }

    private static ProductionStep ToProductionStep(ProductionStage stage) => stage switch
    {
        ProductionStage.Design => ProductionStep.Design,
        ProductionStage.Carving => ProductionStep.Carving,
        ProductionStage.Polishing => ProductionStep.Polishing,
        ProductionStage.Waxing => ProductionStep.Waxing,
        ProductionStage.Settlement => ProductionStep.Settlement,
        _ => throw UnknownValue(stage)
    };

    private static WarehouseSelectionKind ToSelectionKind(ProductionStage stage) => stage switch
    {
        ProductionStage.Design => WarehouseSelectionKind.Stone,
        ProductionStage.Carving => WarehouseSelectionKind.Carving,
        ProductionStage.Polishing => WarehouseSelectionKind.PolishingWaxing,
        ProductionStage.Waxing => WarehouseSelectionKind.PolishingWaxing,
        ProductionStage.Settlement => WarehouseSelectionKind.Settlement,
        _ => throw UnknownValue(stage)
    };

    private static string GetStageDisplayName(ProductionStage stage) => stage switch
    {
        ProductionStage.Design => "设计",
        ProductionStage.Carving => "雕刻",
        ProductionStage.Polishing => "打磨",
        ProductionStage.Waxing => "上蜡",
        ProductionStage.Settlement => "结算",
        _ => throw UnknownValue(stage)
    };

    private static string DisplayOrNull(string id, Func<string, string> resolver) =>
        id == null ? null : resolver(id);

    private static ArgumentOutOfRangeException UnknownValue<T>(T value) =>
        new ArgumentOutOfRangeException(nameof(value), value, "契约返回了未知枚举值。");
}
}