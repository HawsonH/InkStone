using System;
using System.Collections.Generic;
using InkStone.GameSystems.Currency.Contracts;
using InkStone.GameSystems.GameFlow.Application;
using InkStone.GameSystems.Order.Contracts;
using InkStone.GameSystems.Stamina.Contracts;
using InkStone.GameSystems.Warehouse.Contracts;

namespace InkStone.GameSystems.GameFlow.Runtime
{

/// <summary>跨体力、仓库、订单和货币系统执行带补偿的流程业务提交。</summary>
public sealed class GameFlowOperations : IGameFlowOperations
{
    private const int StaminaPurchaseCoinCost = InkStone.Global.Contracts.Content.StaminaPurchaseRules.CoinCost;
    private const int StaminaPurchaseGain = InkStone.Global.Contracts.Content.StaminaPurchaseRules.StaminaGain;
    private readonly ICurrencySystem _currency;
    private readonly IStaminaSystem _stamina;
    private readonly IWarehouseSystem _warehouse;
    private readonly IOrderSystem _orders;
    private readonly IGameFlowContentCatalog _content;
    private readonly IFlowEntityIdGenerator _ids;
    private readonly IInkstoneSettlementCalculator _settlementCalculator;
    private readonly Dictionary<string, FlowQuarryRoundOperationResult> _quarryRounds =
        new Dictionary<string, FlowQuarryRoundOperationResult>(StringComparer.Ordinal);
    private readonly QuarryDropGenerator _quarryDropGenerator;
    private readonly IQuarryDropRandom _quarryDropRandom;

    public GameFlowOperations(
        ICurrencySystem currency,
        IStaminaSystem stamina,
        IWarehouseSystem warehouse,
        IOrderSystem orders,
        IGameFlowContentCatalog content,
        IFlowEntityIdGenerator ids = null,
        IInkstoneSettlementCalculator settlementCalculator = null,
        QuarryDropGenerator quarryDropGenerator = null,
        IQuarryDropRandom quarryDropRandom = null)
    {
        _currency = currency ?? throw new ArgumentNullException(nameof(currency));
        _stamina = stamina ?? throw new ArgumentNullException(nameof(stamina));
        _warehouse = warehouse ?? throw new ArgumentNullException(nameof(warehouse));
        _orders = orders ?? throw new ArgumentNullException(nameof(orders));
        _content = content ?? throw new ArgumentNullException(nameof(content));
        _ids = ids ?? new GuidFlowEntityIdGenerator();
        _settlementCalculator = settlementCalculator ?? new InkstoneSettlementCalculator();
        _quarryDropGenerator = quarryDropGenerator ?? new QuarryDropGenerator();
        _quarryDropRandom = quarryDropRandom ?? new SystemQuarryDropRandom();
    }

    public FlowMigrationOperationResult FinalizeLegacySettlements()
    {
        var before = _warehouse.CaptureSnapshot();
        var legacyItems = new List<InProgressInkstoneData>();
        foreach (var inkstone in before.InProgressInkstones)
        {
            if (inkstone.CurrentStage == ProductionStage.Settlement)
            {
                legacyItems.Add(inkstone);
            }
        }

        if (legacyItems.Count == 0)
        {
            return FlowMigrationOperationResult.Success(0);
        }

        try
        {
            foreach (var inkstone in legacyItems)
            {
                var result = FinalizeInkstone(inkstone, inkstone.ProcessScores);
                if (result.Succeeded)
                {
                    continue;
                }

                _warehouse.Restore(before);
                return FlowMigrationOperationResult.Failed(result.Failure, result.Message);
            }

            return FlowMigrationOperationResult.Success(legacyItems.Count);
        }
        catch
        {
            _warehouse.Restore(before);
            throw;
        }
    }

    public FlowEntityOperationResult CompleteQuarry(string locationId, QuarryIntent intent)
    {
        if (intent == null) throw new ArgumentNullException(nameof(intent));
        if (intent.Kind != QuarryIntentKind.Completed)
        {
            return FlowEntityOperationResult.Failed(FlowOperationFailure.InvalidState);
        }

        if (!_content.TryGetLocation(locationId, out var location) || !location.IsUnlocked)
        {
            return FlowEntityOperationResult.Failed(FlowOperationFailure.NotFound);
        }

        if (!string.Equals(location.MaterialId, intent.MaterialId, StringComparison.Ordinal))
        {
            return FlowEntityOperationResult.Failed(
                FlowOperationFailure.RequirementNotMet,
                "采石结果材质与地点配置不匹配。");
        }

        var staminaBefore = _stamina.CaptureSnapshot();
        var warehouseBefore = _warehouse.CaptureSnapshot();
        if (!_stamina.TryConsume(location.StaminaCost))
        {
            return FlowEntityOperationResult.Failed(FlowOperationFailure.InsufficientStamina);
        }

        try
        {
            var stoneId = RequireNewId(_ids.NewStoneId(), "原石");
            _warehouse.AddStone(new StoneData(
                stoneId,
                intent.RawStoneContentId,
                intent.ShapeId,
                intent.MaterialId,
                intent.GradeId,
                intent.BaseScore));
            return FlowEntityOperationResult.Success(stoneId);
        }
        catch
        {
            _warehouse.Restore(warehouseBefore);
            _stamina.Restore(staminaBefore);
            throw;
        }
    }

    public FlowQuarryRoundOperationResult CompleteQuarryRound(string locationId, string roundId)
    {
        if (string.IsNullOrWhiteSpace(roundId))
        {
            return FlowQuarryRoundOperationResult.Failed(FlowOperationFailure.InvalidState, "采石轮次 ID 不能为空。");
        }

        var normalizedRoundId = roundId.Trim();
        if (_quarryRounds.TryGetValue(normalizedRoundId, out var cached)) return cached;
        if (!_content.TryGetLocation(locationId, out var location) || !location.IsUnlocked)
        {
            return CacheRound(normalizedRoundId,
                FlowQuarryRoundOperationResult.Failed(FlowOperationFailure.NotFound, "采石地点不存在或未解锁。"));
        }

        var staminaBefore = _stamina.CaptureSnapshot();
        var warehouseBefore = _warehouse.CaptureSnapshot();
        if (!_stamina.TryConsume(location.StaminaCost))
        {
            return CacheRound(normalizedRoundId,
                FlowQuarryRoundOperationResult.Failed(FlowOperationFailure.InsufficientStamina, "体力不足。"));
        }

        try
        {
            var generated = _quarryDropGenerator.Generate(
                location.QuarryDrops,
                () => RequireNewId(_ids.NewStoneId(), "原石"),
                _quarryDropRandom);
            var stones = new List<StoneData>(generated.Length);
            foreach (var generatedStone in generated)
            {
                var stone = new StoneData(
                    generatedStone.StoneId,
                    generatedStone.RawStoneContentId,
                    generatedStone.ShapeId,
                    generatedStone.MaterialId,
                    generatedStone.GradeId,
                    generatedStone.BaseScore);
                stones.Add(stone);
            }

            var merged = new List<StoneData>(warehouseBefore.Stones.Count + stones.Count);
            merged.AddRange(warehouseBefore.Stones);
            merged.AddRange(stones);
            _warehouse.Restore(new WarehouseSnapshot(
                merged,
                warehouseBefore.InProgressInkstones,
                warehouseBefore.FinishedInkstones));
            var rewards = new List<FlowQuarryReward>(stones.Count);
            foreach (var stone in stones)
            {
                rewards.Add(new FlowQuarryReward(
                    stone.StoneId,
                    stone.RawStoneContentId,
                    stone.ShapeId,
                    stone.MaterialId,
                    stone.GradeId,
                    stone.BaseScore));
            }
            return CacheRound(normalizedRoundId, FlowQuarryRoundOperationResult.Success(rewards.AsReadOnly()));
        }
        catch
        {
            _warehouse.Restore(warehouseBefore);
            _stamina.Restore(staminaBefore);
            throw;
        }
    }

    public FlowStaminaPurchaseOperationResult PurchaseStamina()
    {
        var staminaBefore = _stamina.CaptureSnapshot();
        var currencyBefore = _currency.CaptureSnapshot();
        if (staminaBefore.Current >= staminaBefore.Maximum)
        {
            return FlowStaminaPurchaseOperationResult.Failed(
                staminaBefore.Current, staminaBefore.Maximum, currencyBefore.Coins,
                FlowOperationFailure.InvalidState, "体力已满。");
        }

        if (!_currency.TrySpend(StaminaPurchaseCoinCost))
        {
            return FlowStaminaPurchaseOperationResult.Failed(
                staminaBefore.Current, staminaBefore.Maximum, currencyBefore.Coins,
                FlowOperationFailure.RequirementNotMet, "银两不足。" );
        }

        try
        {
            _stamina.Recover(StaminaPurchaseGain);
            var staminaAfter = _stamina.CaptureSnapshot();
            return FlowStaminaPurchaseOperationResult.Success(
                staminaAfter.Current, staminaAfter.Maximum, _currency.Coins);
        }
        catch
        {
            _currency.Restore(currencyBefore);
            _stamina.Restore(staminaBefore);
            throw;
        }
    }

    public FlowEntityOperationResult ConfirmDesign(string stoneId, DesignIntent intent)
    {
        if (intent == null) throw new ArgumentNullException(nameof(intent));
        if (intent.Kind != DesignIntentKind.Confirmed)
        {
            return FlowEntityOperationResult.Failed(FlowOperationFailure.InvalidState);
        }

        if (!_warehouse.TryGetStone(stoneId, out var stone))
        {
            return FlowEntityOperationResult.Failed(FlowOperationFailure.NotFound);
        }

        if (!_content.IsDesignAvailable(stone, intent.DesignId))
        {
            return FlowEntityOperationResult.Failed(FlowOperationFailure.RequirementNotMet);
        }

        var before = _warehouse.CaptureSnapshot();
        try
        {
            if (!_warehouse.TryTakeStone(stoneId, out stone))
            {
                return FlowEntityOperationResult.Failed(FlowOperationFailure.Conflict);
            }

            var productionId = RequireNewId(_ids.NewProductionId(), "在制品");
            _warehouse.AddInProgressInkstone(new InProgressInkstoneData(
                productionId,
                stone,
                intent.DesignId,
                ProductionStage.Carving,
                new[] { new ProcessScore(ProductionStage.Design, intent.Score) }));
            return FlowEntityOperationResult.Success(productionId);
        }
        catch
        {
            _warehouse.Restore(before);
            throw;
        }
    }

    public FlowOperationResult CompleteCarving(string productionId, CarvingIntent intent)
    {
        if (intent == null) throw new ArgumentNullException(nameof(intent));
        if (intent.Kind != CarvingIntentKind.Completed)
        {
            return FlowOperationResult.Failed(FlowOperationFailure.InvalidState);
        }

        if (!TryGetAtStage(productionId, ProductionStage.Carving, out var inkstone, out var failure))
        {
            return FlowOperationResult.Failed(failure);
        }

        return ReplaceInProgress(
            inkstone,
            ProductionStage.Polishing,
            AppendScores(inkstone.ProcessScores, new ProcessScore(ProductionStage.Carving, intent.Score)));
    }

    public FlowProductionOperationResult CompletePolishingWaxing(
        string productionId,
        PolishingWaxingIntent intent)
    {
        if (intent == null) throw new ArgumentNullException(nameof(intent));
        if (!_warehouse.TryGetInProgressInkstone(productionId, out var inkstone))
        {
            return FlowProductionOperationResult.Failed(FlowOperationFailure.NotFound);
        }

        IReadOnlyList<ProcessScore> nextScores;
        if (inkstone.CurrentStage == ProductionStage.Polishing &&
            intent.Kind == PolishingWaxingIntentKind.CompletedBoth &&
            intent.PolishingScore.HasValue && intent.WaxingScore.HasValue)
        {
            nextScores = AppendScores(
                inkstone.ProcessScores,
                new ProcessScore(ProductionStage.Polishing, intent.PolishingScore.Value),
                new ProcessScore(ProductionStage.Waxing, intent.WaxingScore.Value));
        }
        else if (inkstone.CurrentStage == ProductionStage.Polishing &&
                 intent.Kind == PolishingWaxingIntentKind.CompletedPolishing &&
                 intent.PolishingScore.HasValue)
        {
            var result = ReplaceInProgress(
                inkstone,
                ProductionStage.Waxing,
                AppendScores(inkstone.ProcessScores,
                    new ProcessScore(ProductionStage.Polishing, intent.PolishingScore.Value)));
            return result.Succeeded
                ? FlowProductionOperationResult.Advanced()
                : FlowProductionOperationResult.Failed(result.Failure, result.Message);
        }
        else if (inkstone.CurrentStage == ProductionStage.Waxing &&
                 intent.Kind == PolishingWaxingIntentKind.CompletedWaxing &&
                 intent.WaxingScore.HasValue)
        {
            nextScores = AppendScores(
                inkstone.ProcessScores,
                new ProcessScore(ProductionStage.Waxing, intent.WaxingScore.Value));
        }
        else
        {
            return FlowProductionOperationResult.Failed(FlowOperationFailure.InvalidState);
        }

        return FinalizeInkstone(inkstone, nextScores);
    }

    public FlowEntityOperationResult ConfirmSettlement(string productionId)
    {
        if (!TryGetAtStage(productionId, ProductionStage.Settlement, out var inkstone, out var failure))
        {
            return FlowEntityOperationResult.Failed(failure);
        }

        var result = FinalizeInkstone(inkstone, inkstone.ProcessScores);
        return result.Succeeded
            ? FlowEntityOperationResult.Success(result.FinishedInkstoneId)
            : FlowEntityOperationResult.Failed(result.Failure, result.Message);
    }

    public FlowOperationResult DeliverOrder(string orderId)
    {
        if (!_orders.TryGetOrder(orderId, out var order))
        {
            return FlowOperationResult.Failed(FlowOperationFailure.NotFound, "订单已不存在，请刷新后重试。");
        }

        FinishedInkstoneData selected = null;
        foreach (var inkstone in _warehouse.CaptureSnapshot().FinishedInkstones)
        {
            if (!order.Matches(inkstone) || !IsPreferredDeliveryCandidate(inkstone, selected))
            {
                continue;
            }

            selected = inkstone;
        }

        return selected == null
            ? FlowOperationResult.Failed(FlowOperationFailure.RequirementNotMet, "仓库中没有符合要求的成品端砚。")
            : DeliverOrder(orderId, selected.InkstoneId);
    }

    public FlowOperationResult DeliverOrder(string orderId, string inkstoneId)
    {
        if (!_orders.TryGetOrder(orderId, out var order) ||
            !_warehouse.TryGetFinishedInkstone(inkstoneId, out var inkstone))
        {
            return FlowOperationResult.Failed(FlowOperationFailure.NotFound);
        }

        if (!order.Matches(inkstone))
        {
            return FlowOperationResult.Failed(FlowOperationFailure.RequirementNotMet);
        }

        var warehouseBefore = _warehouse.CaptureSnapshot();
        var ordersBefore = _orders.CaptureSnapshot();
        var currencyBefore = _currency.CaptureSnapshot();
        try
        {
            var record = new OrderCompletionRecord(
                order.OrderId,
                order.DefinitionId,
                inkstone.InkstoneId,
                inkstone.SourceStone.RawStoneContentId,
                inkstone.DesignId,
                inkstone.Quality,
                inkstone.TotalScore,
                inkstone.Value,
                order.Price,
                DateTimeOffset.UtcNow);

            if (!_warehouse.TryTakeFinishedInkstone(inkstoneId, out _) ||
                !_orders.TryCompleteOrder(orderId, record, out _))
            {
                RestoreDelivery(warehouseBefore, ordersBefore, currencyBefore);
                return FlowOperationResult.Failed(FlowOperationFailure.Conflict);
            }

            _currency.Add(order.Price);
            return FlowOperationResult.Success();
        }
        catch
        {
            RestoreDelivery(warehouseBefore, ordersBefore, currencyBefore);
            throw;
        }
    }

    public FlowOperationResult SellInkstone(string inkstoneId)
    {
        if (!_warehouse.TryGetFinishedInkstone(inkstoneId, out var inkstone))
        {
            return FlowOperationResult.Failed(FlowOperationFailure.NotFound);
        }

        if (inkstone.Value <= 0)
        {
            return FlowOperationResult.Failed(FlowOperationFailure.RequirementNotMet);
        }

        var warehouseBefore = _warehouse.CaptureSnapshot();
        var currencyBefore = _currency.CaptureSnapshot();
        try
        {
            if (!_warehouse.TryTakeFinishedInkstone(inkstoneId, out _))
            {
                return FlowOperationResult.Failed(FlowOperationFailure.Conflict);
            }

            _currency.Add(inkstone.Value);
            return FlowOperationResult.Success();
        }
        catch
        {
            _warehouse.Restore(warehouseBefore);
            _currency.Restore(currencyBefore);
            throw;
        }
    }

    public FlowRouteOperationResult ResolveWarehouseSelection(
        string itemId,
        WarehouseSelectionKind expectedKind)
    {
        if (!Enum.IsDefined(typeof(WarehouseSelectionKind), expectedKind))
        {
            return FlowRouteOperationResult.Failed(FlowOperationFailure.InvalidState, "仓库项目类别无效。");
        }

        if (expectedKind == WarehouseSelectionKind.Stone && _warehouse.TryGetStone(itemId, out _))
        {
            return FlowRouteOperationResult.Success(FlowRoute.Design(itemId));
        }

        if (expectedKind == WarehouseSelectionKind.InProgressInkstone &&
            _warehouse.TryGetInProgressInkstone(itemId, out var inProgress))
        {
            var route = inProgress.CurrentStage switch
            {
                ProductionStage.Carving => FlowRoute.Carving(itemId),
                ProductionStage.Polishing => FlowRoute.PolishingWaxing(itemId),
                ProductionStage.Waxing => FlowRoute.PolishingWaxing(itemId),
                ProductionStage.Settlement => FlowRoute.Settlement(itemId),
                ProductionStage.Design => null,
                _ => null
            };
            return route == null
                ? FlowRouteOperationResult.Failed(FlowOperationFailure.InvalidState, "该在制砚需要重新进入设计。")
                : FlowRouteOperationResult.Success(route);
        }

        if (expectedKind == WarehouseSelectionKind.FinishedInkstone &&
            _warehouse.TryGetFinishedInkstone(itemId, out _))
        {
            return FlowRouteOperationResult.Success(FlowRoute.Shop());
        }

        if (_warehouse.TryGetStone(itemId, out _) ||
            _warehouse.TryGetInProgressInkstone(itemId, out _) ||
            _warehouse.TryGetFinishedInkstone(itemId, out _))
        {
            return FlowRouteOperationResult.Failed(FlowOperationFailure.Conflict, "仓库项目类别已变化，请刷新后重试。");
        }

        return FlowRouteOperationResult.Failed(FlowOperationFailure.NotFound, "仓库项目已不存在，请刷新后重试。");
    }

    private FlowOperationResult ReplaceInProgress(
        InProgressInkstoneData current,
        ProductionStage nextStage,
        IReadOnlyList<ProcessScore> scores)
    {
        var before = _warehouse.CaptureSnapshot();
        try
        {
            if (!_warehouse.TryTakeInProgressInkstone(current.ProductionId, out _))
            {
                return FlowOperationResult.Failed(FlowOperationFailure.Conflict);
            }

            _warehouse.AddInProgressInkstone(new InProgressInkstoneData(
                current.ProductionId,
                current.SourceStone,
                current.DesignId,
                nextStage,
                scores));
            return FlowOperationResult.Success();
        }
        catch
        {
            _warehouse.Restore(before);
            throw;
        }
    }

    private FlowProductionOperationResult FinalizeInkstone(
        InProgressInkstoneData inkstone,
        IReadOnlyList<ProcessScore> scores)
    {
        if (!HasRequiredScores(scores))
        {
            return FlowProductionOperationResult.Failed(FlowOperationFailure.InvalidState);
        }

        var before = _warehouse.CaptureSnapshot();
        try
        {
            if (!_warehouse.TryTakeInProgressInkstone(inkstone.ProductionId, out _))
            {
                return FlowProductionOperationResult.Failed(FlowOperationFailure.Conflict);
            }

            var finishedId = RequireNewId(_ids.NewFinishedInkstoneId(), "成品");
            var settlement = _settlementCalculator.Calculate(inkstone.SourceStone, scores);
            _warehouse.AddFinishedInkstone(new FinishedInkstoneData(
                finishedId,
                inkstone.SourceStone,
                inkstone.DesignId,
                scores,
                settlement));
            return FlowProductionOperationResult.Finished(finishedId);
        }
        catch
        {
            _warehouse.Restore(before);
            throw;
        }
    }

    private bool TryGetAtStage(
        string productionId,
        ProductionStage expected,
        out InProgressInkstoneData inkstone,
        out FlowOperationFailure failure)
    {
        if (!_warehouse.TryGetInProgressInkstone(productionId, out inkstone))
        {
            failure = FlowOperationFailure.NotFound;
            return false;
        }

        if (inkstone.CurrentStage != expected)
        {
            failure = FlowOperationFailure.InvalidState;
            return false;
        }

        failure = FlowOperationFailure.None;
        return true;
    }

    private void RestoreDelivery(
        WarehouseSnapshot warehouse,
        OrderSnapshot orders,
        CurrencySnapshot currency)
    {
        _warehouse.Restore(warehouse);
        _orders.Restore(orders);
        _currency.Restore(currency);
    }

    private static IReadOnlyList<ProcessScore> AppendScores(
        IReadOnlyList<ProcessScore> current,
        params ProcessScore[] additions)
    {
        var result = new List<ProcessScore>(current.Count + additions.Length);
        result.AddRange(current);
        result.AddRange(additions);
        return result.AsReadOnly();
    }

    private static bool HasRequiredScores(IReadOnlyList<ProcessScore> scores)
    {
        var stages = new HashSet<ProductionStage>();
        foreach (var score in scores) stages.Add(score.Stage);
        return stages.Contains(ProductionStage.Design) &&
               stages.Contains(ProductionStage.Carving) &&
               stages.Contains(ProductionStage.Polishing) &&
               stages.Contains(ProductionStage.Waxing);
    }

    private static bool IsPreferredDeliveryCandidate(
        FinishedInkstoneData candidate,
        FinishedInkstoneData selected)
    {
        return InkStone.Global.Contracts.Content.DeliveryCandidateOrder.IsPreferred(
            candidate.TotalScore, candidate.InkstoneId, selected?.TotalScore, selected?.InkstoneId);
    }

    private static string RequireNewId(string id, string entityName)
    {
        if (string.IsNullOrWhiteSpace(id))
        {
            throw new InvalidOperationException($"ID 生成器为{entityName}返回了空 ID。");
        }

        return id.Trim();
    }

    private FlowQuarryRoundOperationResult CacheRound(string roundId, FlowQuarryRoundOperationResult result)
    {
        _quarryRounds[roundId] = result;
        return result;
    }
}
}
