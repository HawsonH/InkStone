using System;
using System.Collections.Generic;
using System.Linq;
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
using InkStone.SceneModules.MaterialSelection.Contracts;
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
    private readonly IOrderPoolService _orderPool;
    private readonly IInkstoneSettlementCalculator _settlementCalculator;
    private readonly IGameFlowOperations _operations;
    private readonly IGameFlowSessionLifecycle _session;
    private readonly SemaphoreSlim _mutationGate = new SemaphoreSlim(1, 1);
    private bool _quarrySavePending;

    public SceneModuleGameFlowGateway(
        ISceneNavigator navigator,
        ICurrencySystem currency,
        IStaminaSystem stamina,
        IWarehouseSystem warehouse,
        IOrderSystem orders,
        IGameFlowContentCatalog content,
        IOrderPoolService orderPool = null,
        IInkstoneSettlementCalculator settlementCalculator = null,
        IGameFlowOperations operations = null,
        IGameFlowSessionLifecycle session = null)
    {
        _navigator = navigator ?? throw new ArgumentNullException(nameof(navigator));
        _currency = currency ?? throw new ArgumentNullException(nameof(currency));
        _stamina = stamina ?? throw new ArgumentNullException(nameof(stamina));
        _warehouse = warehouse ?? throw new ArgumentNullException(nameof(warehouse));
        _orders = orders ?? throw new ArgumentNullException(nameof(orders));
        _orderPool = orderPool;
        _content = content ?? throw new ArgumentNullException(nameof(content));
        _settlementCalculator = settlementCalculator ?? new InkstoneSettlementCalculator();
        _operations = operations;
        _session = session;
    }

    public async Task<HomeIntent> ShowHomeAsync(CancellationToken cancellationToken)
    {
        _orderPool?.EnsureActiveOrders();
        var stamina = _stamina.CaptureSnapshot();
        var result = await _navigator.NavigateAsync<HomeRequest, HomeResult>(
            HomeSceneId.Value,
            new HomeRequest(
                stamina.Current,
                stamina.Maximum,
                _currency.Coins,
                _orders.CaptureSnapshot().Orders.Count,
                CreateStaminaPurchaseSubmission()),
            cancellationToken);
        return result.Action switch
        {
            HomeAction.OpenMap => HomeIntent.OpenMap(),
            HomeAction.OpenWarehouse => HomeIntent.OpenWarehouse(),
            HomeAction.OpenOrders => HomeIntent.OpenOrders(),
            HomeAction.OpenWorkshop => HomeIntent.OpenWorkshop(),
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
                _stamina.Maximum,
                location.StaminaCost,
                _currency.Coins,
                _operations == null
                    ? UnavailableQuarryRoundSubmission.Instance
                    : new QuarryRoundSubmission(_operations, _session, _stamina, _content, location.LocationId, _mutationGate,
                        FlushPendingQuarrySaveAsync, pending => _quarrySavePending = pending),
                CreateStaminaPurchaseSubmission()),
            cancellationToken);
        return result.Outcome switch
        {
            QuarryOutcome.Succeeded => QuarryIntent.Navigate(
                ToQuarryNextDestination(result.CompletionAction),
                result.FocusStoneId),
            QuarryOutcome.Cancelled => QuarryIntent.Cancelled(),
            _ => throw UnknownValue(result.Outcome)
        };
    }

    public async Task<MaterialSelectionIntent> ShowMaterialSelectionAsync(
        string focusStoneId,
        CancellationToken cancellationToken)
    {
        var items = new List<MaterialSelectionItemSnapshot>();
        foreach (var stone in _warehouse.CaptureSnapshot().Stones.OrderBy(item => item.StoneId, StringComparer.Ordinal))
        {
            items.Add(new MaterialSelectionItemSnapshot(
                stone.StoneId,
                stone.RawStoneContentId,
                _content.GetStoneDisplayName(stone),
                _content.GetGradeDisplayName(stone.GradeId),
                stone.BaseScore));
        }

        var result = await _navigator.NavigateAsync<MaterialSelectionRequest, MaterialSelectionResult>(
            MaterialSelectionSceneId.Value,
            new MaterialSelectionRequest(items, focusStoneId),
            cancellationToken);
        return result.Outcome switch
        {
            MaterialSelectionOutcome.Selected => MaterialSelectionIntent.Selected(result.StoneId),
            MaterialSelectionOutcome.Cancelled => MaterialSelectionIntent.Cancelled(),
            MaterialSelectionOutcome.OpenInProgressWarehouse => MaterialSelectionIntent.OpenInProgressWarehouse(),
            _ => throw UnknownValue(result.Outcome)
        };
    }

    public async Task<WarehouseIntent> ShowWarehouseAsync(
        string feedbackMessage,
        string initialItemId,
        WarehouseEntryMode entryMode,
        CancellationToken cancellationToken)
    {
        var requestItems = new List<WarehouseItemSnapshot>();
        var snapshot = _warehouse.CaptureSnapshot();
        foreach (var stone in snapshot.Stones)
        {
            requestItems.Add(new WarehouseItemSnapshot(
                stone.StoneId, _content.GetStoneDisplayName(stone), WarehouseItemKind.Stone,
                null, null, ToStoneSnapshot(stone), null, null, null, null));
        }

        foreach (var inkstone in snapshot.InProgressInkstones)
        {
            requestItems.Add(new WarehouseItemSnapshot(
                inkstone.ProductionId, _content.GetDesignDisplayName(inkstone.DesignId),
                WarehouseItemKind.InProgressInkstone, ToProductionStep(inkstone.CurrentStage), null,
                ToStoneSnapshot(inkstone.SourceStone), inkstone.DesignId,
                _content.GetDesignDisplayName(inkstone.DesignId), null, null,
                ToScoreSnapshots(inkstone.ProcessScores)));
        }

        foreach (var inkstone in snapshot.FinishedInkstones)
        {
            requestItems.Add(new WarehouseItemSnapshot(
                inkstone.InkstoneId, _content.GetDesignDisplayName(inkstone.DesignId),
                WarehouseItemKind.FinishedInkstone, null, inkstone.TotalScore,
                ToStoneSnapshot(inkstone.SourceStone), inkstone.DesignId,
                _content.GetDesignDisplayName(inkstone.DesignId), ToQualityDisplayName(inkstone.Quality), inkstone.Value,
                ToScoreSnapshots(inkstone.ProcessScores)));
        }

        var initialCategory = ResolveInitialWarehouseCategory(entryMode, requestItems);
        var guidanceMessage = ResolveWarehouseGuidance(entryMode, feedbackMessage, requestItems);
        var result = await _navigator.NavigateAsync<WarehouseRequest, WarehouseResult>(
            WarehouseSceneId.Value,
            new WarehouseRequest(requestItems, guidanceMessage, initialItemId, initialCategory),
            cancellationToken);
        if (result.Outcome == WarehouseOutcome.Cancelled) return WarehouseIntent.Cancelled();
        if (result.Outcome == WarehouseOutcome.SaleRequested)
            return WarehouseIntent.SaleRequested(result.ItemId);
        if (result.Outcome != WarehouseOutcome.ItemSelected || !result.Kind.HasValue)
        {
            throw new InvalidOperationException("仓库场景没有返回有效的物品类别。");
        }

        return WarehouseIntent.ItemSelected(result.ItemId, ToSelectionKind(result.Kind.Value));
    }

    private static WarehouseItemKind? ResolveInitialWarehouseCategory(
        WarehouseEntryMode entryMode,
        IReadOnlyCollection<WarehouseItemSnapshot> items)
    {
        if (entryMode != WarehouseEntryMode.Workshop)
        {
            return null;
        }

        return items.Any(item => item.Kind == WarehouseItemKind.InProgressInkstone)
            ? WarehouseItemKind.InProgressInkstone
            : WarehouseItemKind.Stone;
    }

    private static string ResolveWarehouseGuidance(
        WarehouseEntryMode entryMode,
        string feedbackMessage,
        IReadOnlyCollection<WarehouseItemSnapshot> items)
    {
        if (!string.IsNullOrWhiteSpace(feedbackMessage) || entryMode != WarehouseEntryMode.Workshop)
        {
            return feedbackMessage;
        }

        if (items.Any(item => item.Kind == WarehouseItemKind.InProgressInkstone))
        {
            return "请选择一件在制端砚继续加工。";
        }

        return items.Any(item => item.Kind == WarehouseItemKind.Stone)
            ? "请选择一块原石开始设计。"
            : "暂无可加工原石，请先前往地图采石。";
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
            inkstone.CurrentStage == ProductionStage.Polishing
                ? PolishingSceneId.Value
                : WaxingSceneId.Value,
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

        if (result.PolishingScore.HasValue && !result.WaxingScore.HasValue)
        {
            return PolishingWaxingIntent.CompletedPolishing(result.PolishingScore.Value);
        }

        if (!result.PolishingScore.HasValue && result.WaxingScore.HasValue)
        {
            return PolishingWaxingIntent.CompletedWaxing(result.WaxingScore.Value);
        }

        throw new InvalidOperationException("打磨上蜡场景返回了不完整的成功分数。");
    }

    public async Task<SettlementIntent> ShowSettlementAsync(
        string productionId,
        string feedbackMessage,
        CancellationToken cancellationToken)
    {
        var inkstone = GetInProgress(productionId, ProductionStage.Settlement);
        var quote = _settlementCalculator.Calculate(inkstone.SourceStone, inkstone.ProcessScores);
        var result = await _navigator.NavigateAsync<SettlementRequest, SettlementResult>(
            SettlementSceneId.Value,
            new SettlementRequest(
                inkstone.ProductionId,
                ToStoneSnapshot(inkstone.SourceStone),
                inkstone.DesignId,
                _content.GetDesignDisplayName(inkstone.DesignId),
                ToScoreSnapshots(inkstone.ProcessScores),
                quote.TotalScore,
                ToQualityDisplayName(quote.Quality),
                quote.Value,
                feedbackMessage),
            cancellationToken);
        return result.Outcome switch
        {
            SettlementOutcome.Confirmed => SettlementIntent.Confirmed(),
            SettlementOutcome.Cancelled => SettlementIntent.Cancelled(),
            _ => throw UnknownValue(result.Outcome)
        };
    }

    public async Task<SettlementIntent> ShowFinishedSettlementAsync(
        string finishedInkstoneId,
        CancellationToken cancellationToken)
    {
        if (!_warehouse.TryGetFinishedInkstone(finishedInkstoneId, out var inkstone))
        {
            throw new InvalidOperationException($"成品端砚不存在：{finishedInkstoneId}");
        }

        var result = await _navigator.NavigateAsync<SettlementRequest, SettlementResult>(
            SettlementSceneId.Value,
            new SettlementRequest(
                // SettlementRequest keeps this field for legacy module compatibility.
                // In the presentation route it is the already-saved finished item ID.
                inkstone.InkstoneId,
                ToStoneSnapshot(inkstone.SourceStone),
                inkstone.DesignId,
                _content.GetDesignDisplayName(inkstone.DesignId),
                ToScoreSnapshots(inkstone.ProcessScores),
                inkstone.TotalScore,
                ToQualityDisplayName(inkstone.Quality),
                inkstone.Value),
            cancellationToken);
        return result.Outcome switch
        {
            SettlementOutcome.Confirmed => SettlementIntent.Confirmed(),
            SettlementOutcome.Cancelled => SettlementIntent.Cancelled(),
            _ => throw UnknownValue(result.Outcome)
        };
    }

    public async Task<OrderIntent> ShowOrderAsync(
        string feedbackMessage,
        CancellationToken cancellationToken)
    {
        _orderPool?.EnsureActiveOrders();
        var offers = new List<OrderOfferSnapshot>();
        foreach (var order in _orders.CaptureSnapshot().Orders)
        {
            var filter = order.Filter;
            var orderDisplayName = _content.GetOrderDisplayName(order.DefinitionId);
            var orderDescription = _content.GetOrderDescription(order.DefinitionId);
            if (_orderPool != null && _orderPool.TryGetDefinition(order.DefinitionId, out var definition))
            {
                orderDisplayName = definition.DisplayName;
                orderDescription = definition.Description;
            }
            offers.Add(new OrderOfferSnapshot(
                order.OrderId,
                orderDisplayName,
                orderDescription,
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


        var completedRecords = new List<OrderCompletionRecordSnapshot>();
        foreach (var record in _orders.CaptureSnapshot().CompletedRecords)
        {
            var displayName = _content.GetOrderDisplayName(record.DefinitionId);
            if (_orderPool != null && _orderPool.TryGetDefinition(record.DefinitionId, out var definition))
            {
                displayName = definition.DisplayName;
            }
            completedRecords.Add(new OrderCompletionRecordSnapshot(
                displayName, _content.GetDesignDisplayName(record.DesignId),
                ToQualityDisplayName(record.Quality), record.TotalScore,
                record.RewardCoins, record.CompletedAtUtc));
        }

        var result = await _navigator.NavigateAsync<OrderRequest, OrderResult>(
            OrderSceneId.Value,
            new OrderRequest(offers, finished, _stamina.Current, _stamina.Maximum,
                _currency.Coins, completedRecords, feedbackMessage),
            cancellationToken);
        return result.Outcome switch
        {
            OrderOutcome.DeliveryRequested =>
                string.IsNullOrWhiteSpace(result.InkstoneId)
                    ? OrderIntent.DeliveryRequested(result.OrderId)
                    : OrderIntent.DeliveryRequested(result.OrderId, result.InkstoneId),
            OrderOutcome.Cancelled => OrderIntent.Cancelled(),
            _ => throw UnknownValue(result.Outcome)
        };
    }

    public async Task<ShopIntent> ShowShopAsync(
        string feedbackMessage,
        CancellationToken cancellationToken)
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
            new ShopRequest(items, _currency.Coins, _stamina.Current, _stamina.Maximum, feedbackMessage),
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
             $"{_content.GetDesignDisplayName(inkstone.DesignId)} · {ToQualityDisplayName(inkstone.Quality)} · {inkstone.Value} 铜钱",
            ToStoneSnapshot(inkstone.SourceStone),
            inkstone.DesignId,
            _content.GetDesignDisplayName(inkstone.DesignId),
            ToScoreSnapshots(inkstone.ProcessScores),
            inkstone.TotalScore,
            ToQualityDisplayName(inkstone.Quality),
            inkstone.Value);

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

    private static string ToQualityDisplayName(InkstoneQuality quality) => quality switch
    {
        InkstoneQuality.Defective => "残品",
        InkstoneQuality.Ordinary => "凡品",
        InkstoneQuality.Good => "良品",
        InkstoneQuality.Superior => "上品",
        InkstoneQuality.Treasure => "珍品",
        InkstoneQuality.Masterpiece => "绝品",
        _ => throw UnknownValue(quality)
    };
    private static QuarryNextDestination ToQuarryNextDestination(QuarryCompletionAction? action) => action switch
    {
        QuarryCompletionAction.OpenDesign => QuarryNextDestination.OpenDesign,
        QuarryCompletionAction.OpenWarehouse => QuarryNextDestination.OpenWarehouse,
        _ => throw new InvalidOperationException("采石场没有返回完成后的导航选择。")
    };

    private static WarehouseSelectionKind ToSelectionKind(WarehouseItemKind kind) => kind switch
    {
        WarehouseItemKind.Stone => WarehouseSelectionKind.Stone,
        WarehouseItemKind.InProgressInkstone => WarehouseSelectionKind.InProgressInkstone,
        WarehouseItemKind.FinishedInkstone => WarehouseSelectionKind.FinishedInkstone,
        _ => throw UnknownValue(kind)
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

    private IStaminaPurchaseSubmission CreateStaminaPurchaseSubmission() =>
        _operations == null
            ? UnavailableStaminaPurchaseSubmission.Instance
            : new StaminaPurchaseSubmission(_operations, _session, _stamina, _currency, _mutationGate, FlushPendingQuarrySaveAsync);

    /// <summary>
    /// 采石奖励已入库但存档失败后，玩家可能已离开采石场景，场景内的重试入口随之消失。
    /// 下一次修改业务状态前先自动重试一次保存，成功即解除锁定；必须在 _mutationGate 内调用。
    /// </summary>
    private async Task<bool> FlushPendingQuarrySaveAsync()
    {
        if (!_quarrySavePending) return true;
        bool saved;
        try { saved = _session == null || await _session.SaveAfterMutationAsync(CancellationToken.None); }
        catch (Exception) { saved = false; }
        if (saved) _quarrySavePending = false;
        return saved;
    }

    private sealed class StaminaPurchaseSubmission : IStaminaPurchaseSubmission
    {
        private readonly IGameFlowOperations _operations;
        private readonly IGameFlowSessionLifecycle _session;
        private readonly IStaminaSystem _stamina;
        private readonly ICurrencySystem _currency;
        private readonly SemaphoreSlim _gate;
        private readonly Func<Task<bool>> _flushPendingSave;

        public StaminaPurchaseSubmission(
            IGameFlowOperations operations,
            IGameFlowSessionLifecycle session,
            IStaminaSystem stamina,
            ICurrencySystem currency,
            SemaphoreSlim gate,
            Func<Task<bool>> flushPendingSave)
        {
            _operations = operations ?? throw new ArgumentNullException(nameof(operations));
            _session = session;
            _stamina = stamina ?? throw new ArgumentNullException(nameof(stamina));
            _currency = currency ?? throw new ArgumentNullException(nameof(currency));
            _gate = gate;
            _flushPendingSave = flushPendingSave ?? throw new ArgumentNullException(nameof(flushPendingSave));
        }

        public async Task<StaminaPurchaseReceipt> PurchaseAsync(CancellationToken cancellationToken)
        {
            await _gate.WaitAsync(cancellationToken);
            try
            {
                var staminaBefore = _stamina.CaptureSnapshot();
                var currencyBefore = _currency.CaptureSnapshot();
                if (!await _flushPendingSave())
                    return new StaminaPurchaseReceipt(false, staminaBefore.Current, staminaBefore.Maximum,
                        currencyBefore.Coins, "请先保存采石奖励。");
                var operation = _operations.PurchaseStamina();
                if (!operation.Succeeded)
                {
                    var stamina = _stamina.CaptureSnapshot();
                    return new StaminaPurchaseReceipt(
                        false, stamina.Current, stamina.Maximum, _currency.Coins,
                        operation.Message ?? "体力购买失败。");
                }

                bool saved;
                try
                {
                    // Cancellation is honored before mutation; never abandon an in-flight purchase.
                    saved = _session == null || await _session.SaveAfterMutationAsync(CancellationToken.None);
                }
                catch (Exception)
                {
                    saved = false;
                }
                if (!saved)
                {
                    _currency.Restore(currencyBefore);
                    _stamina.Restore(staminaBefore);
                    return new StaminaPurchaseReceipt(
                        false, staminaBefore.Current, staminaBefore.Maximum, currencyBefore.Coins,
                        "体力购买未保存，已恢复原状态。请重试。");
                }

                return new StaminaPurchaseReceipt(
                    true,
                    operation.CurrentStamina,
                    operation.MaximumStamina,
                    operation.Coins,
                    "体力已恢复。");
            }
            finally
            {
                _gate.Release();
            }
        }
    }

    private sealed class QuarryRoundSubmission : IQuarryRoundSubmission
    {
        private readonly IGameFlowOperations _operations;
        private readonly IGameFlowSessionLifecycle _session;
        private readonly IStaminaSystem _stamina;
        private readonly IGameFlowContentCatalog _content;
        private readonly string _locationId;
        private readonly SemaphoreSlim _gate;
        private readonly Func<Task<bool>> _flushPendingSave;
        private readonly Action<bool> _setSavePending;
        private readonly Dictionary<string, QuarryRoundReceipt> _receipts =
            new Dictionary<string, QuarryRoundReceipt>(StringComparer.Ordinal);

        public QuarryRoundSubmission(
            IGameFlowOperations operations,
            IGameFlowSessionLifecycle session,
            IStaminaSystem stamina,
            IGameFlowContentCatalog content,
            string locationId,
            SemaphoreSlim gate,
            Func<Task<bool>> flushPendingSave,
            Action<bool> setSavePending)
        {
            _operations = operations ?? throw new ArgumentNullException(nameof(operations));
            _session = session;
            _stamina = stamina ?? throw new ArgumentNullException(nameof(stamina));
            _content = content ?? throw new ArgumentNullException(nameof(content));
            _locationId = locationId ?? throw new ArgumentNullException(nameof(locationId));
            _gate = gate;
            _flushPendingSave = flushPendingSave ?? throw new ArgumentNullException(nameof(flushPendingSave));
            _setSavePending = setSavePending;
        }

        public async Task<QuarryRoundReceipt> SubmitAsync(string roundId, CancellationToken cancellationToken)
        {
            await _gate.WaitAsync(cancellationToken);
            try { return await SubmitLockedAsync(roundId); }
            finally { _gate.Release(); }
        }

        private async Task<QuarryRoundReceipt> SubmitLockedAsync(string roundId)
        {
            if (string.IsNullOrWhiteSpace(roundId)) throw new ArgumentException("轮次 ID 不能为空。", nameof(roundId));
            var normalized = roundId.Trim();
            if (_receipts.TryGetValue(normalized, out var cached)) return cached;
            if (!await _flushPendingSave())
            {
                var current = _stamina.CaptureSnapshot();
                return new QuarryRoundReceipt(normalized, Array.Empty<QuarriedStoneRewardSnapshot>(),
                    current.Current, current.Maximum, false, "请先保存采石奖励。");
            }

            var operation = _operations.CompleteQuarryRound(_locationId, normalized);
            if (!operation.Succeeded)
            {
                var snapshot = _stamina.CaptureSnapshot();
                var failed = new QuarryRoundReceipt(
                    normalized,
                    Array.Empty<QuarriedStoneRewardSnapshot>(),
                    snapshot.Current,
                    snapshot.Maximum,
                    false,
                    operation.Message ?? "本轮采石未完成。");
                _receipts[normalized] = failed;
                return failed;
            }

            var rewards = new List<QuarriedStoneRewardSnapshot>(operation.Stones.Count);
            foreach (var stone in operation.Stones)
            {
                rewards.Add(new QuarriedStoneRewardSnapshot(stone.StoneId,
                    new QuarriedStoneSnapshot(
                        stone.RawStoneContentId,
                        stone.ShapeId,
                        _content.GetShapeDisplayName(stone.ShapeId),
                        stone.MaterialId,
                        _content.GetMaterialDisplayName(stone.MaterialId),
                        stone.GradeId,
                        _content.GetGradeDisplayName(stone.GradeId),
                        stone.BaseScore)));
            }

            var after = _stamina.CaptureSnapshot();
            var saved = await TrySaveAsync();
            _setSavePending(!saved);
            var receipt = new QuarryRoundReceipt(
                normalized,
                rewards.AsReadOnly(),
                after.Current,
                after.Maximum,
                saved,
                saved ? null : "奖励已入库，但存档写入失败。请重试保存。");
            _receipts[normalized] = receipt;
            return receipt;
        }

        public async Task<QuarryRoundReceipt> RetrySaveAsync(string roundId, CancellationToken cancellationToken)
        {
            await _gate.WaitAsync(cancellationToken);
            try { return await RetrySaveLockedAsync(roundId); }
            finally { _gate.Release(); }
        }

        private async Task<QuarryRoundReceipt> RetrySaveLockedAsync(string roundId)
        {
            if (string.IsNullOrWhiteSpace(roundId) ||
                !_receipts.TryGetValue(roundId.Trim(), out var receipt))
            {
                throw new InvalidOperationException("没有可重试保存的采石轮次。");
            }

            if (receipt.Saved || receipt.Rewards.Count == 0) return receipt;
            var saved = await TrySaveAsync();
            _setSavePending(!saved);
            var refreshed = new QuarryRoundReceipt(
                receipt.RoundId,
                receipt.Rewards,
                receipt.CurrentStamina,
                receipt.MaximumStamina,
                saved,
                saved ? null : "存档仍未写入，请重试。");
            _receipts[receipt.RoundId] = refreshed;
            return refreshed;
        }

        private async Task<bool> TrySaveAsync()
        {
            try { return _session == null || await _session.SaveAfterMutationAsync(CancellationToken.None); }
            catch (Exception) { return false; }
        }
    }

    private static ArgumentOutOfRangeException UnknownValue<T>(T value) =>
        new ArgumentOutOfRangeException(nameof(value), value, "契约返回了未知枚举值。");
}
}
