using System;
using System.Threading;
using System.Threading.Tasks;
using InkStone.Global.Contracts.Composition;

namespace InkStone.GameSystems.GameFlow.Application
{

/// <summary>
/// 游戏唯一的顶层路由状态机。每轮只进入一个场景、处理一个意图并计算下一路由。
/// </summary>
public sealed class GameFlowController : IGameEntryPoint
{
    private readonly IGameFlowSceneGateway _scenes;
    private readonly IGameFlowOperations _operations;
    private readonly IGameFlowSessionLifecycle _session;
    private readonly FlowRoute _initialRoute;
    private int _isRunning;

    public GameFlowController(
        IGameFlowSceneGateway scenes,
        IGameFlowOperations operations,
        IGameFlowSessionLifecycle session = null,
        FlowRoute initialRoute = null)
    {
        _scenes = scenes ?? throw new ArgumentNullException(nameof(scenes));
        _operations = operations ?? throw new ArgumentNullException(nameof(operations));
        _session = session ?? new NoOpGameFlowSessionLifecycle();
        _initialRoute = initialRoute ?? FlowRoute.Home();
    }

    public async Task RunAsync(CancellationToken cancellationToken)
    {
        if (Interlocked.CompareExchange(ref _isRunning, 1, 0) != 0)
        {
            throw new InvalidOperationException("GameFlowController 不能并行运行多个流程循环。");
        }

        try
        {
            var migration = _operations.FinalizeLegacySettlements();
            if (migration.Succeeded && migration.Changed)
            {
                await PersistAfterMutationAsync(cancellationToken);
            }

            var route = _initialRoute;
            while (route.Kind != FlowRouteKind.Exit)
            {
                cancellationToken.ThrowIfCancellationRequested();
                route = await ExecuteRouteAsync(route, cancellationToken);
            }

            _session.Quit();
        }
        finally
        {
            Volatile.Write(ref _isRunning, 0);
        }
    }

    private Task<FlowRoute> ExecuteRouteAsync(FlowRoute route, CancellationToken cancellationToken) =>
        route.Kind switch
        {
            FlowRouteKind.Home => ExecuteHomeAsync(cancellationToken),
            FlowRouteKind.Map => ExecuteMapAsync(cancellationToken),
            FlowRouteKind.Quarry => ExecuteQuarryAsync(route.TargetId, cancellationToken),
            FlowRouteKind.MaterialSelection => ExecuteMaterialSelectionAsync(route.TargetId, cancellationToken),
            FlowRouteKind.Warehouse => ExecuteWarehouseAsync(
                route.TargetId,
                route.WarehouseMode,
                cancellationToken),
            FlowRouteKind.Design => ExecuteDesignAsync(route.TargetId, cancellationToken),
            FlowRouteKind.Carving => ExecuteCarvingAsync(route.TargetId, cancellationToken),
            FlowRouteKind.PolishingWaxing => ExecutePolishingWaxingAsync(route.TargetId, cancellationToken),
            FlowRouteKind.Settlement => ExecuteSettlementAsync(
                route.TargetId,
                route.IsFinishedSettlement,
                cancellationToken),
            FlowRouteKind.Order => ExecuteOrderAsync(cancellationToken),
            FlowRouteKind.Shop => ExecuteShopAsync(cancellationToken),
            FlowRouteKind.Exit => Task.FromResult(FlowRoute.Exit()),
            _ => throw new ArgumentOutOfRangeException(nameof(route), route.Kind, "未知流程节点。")
        };

    private async Task<FlowRoute> ExecuteHomeAsync(CancellationToken cancellationToken)
    {
        var intent = RequireIntent(await _scenes.ShowHomeAsync(cancellationToken), "Home");
        return intent.Kind switch
        {
            HomeIntentKind.OpenMap => FlowRoute.Map(),
            HomeIntentKind.OpenWarehouse => FlowRoute.Warehouse(),
            HomeIntentKind.OpenOrders => FlowRoute.Order(),
            HomeIntentKind.OpenWorkshop => FlowRoute.MaterialSelection(),
            HomeIntentKind.OpenShop => FlowRoute.Shop(),
            HomeIntentKind.ExitRequested => FlowRoute.Exit(),
            _ => throw UnknownIntent(intent.Kind)
        };
    }

    private async Task<FlowRoute> ExecuteMapAsync(CancellationToken cancellationToken)
    {
        var intent = RequireIntent(await _scenes.ShowMapAsync(cancellationToken), "Map");
        return intent.Kind switch
        {
            MapIntentKind.TravelRequested => FlowRoute.Quarry(intent.LocationId),
            MapIntentKind.Cancelled => FlowRoute.Home(),
            _ => throw UnknownIntent(intent.Kind)
        };
    }

    private async Task<FlowRoute> ExecuteQuarryAsync(string locationId, CancellationToken cancellationToken)
    {
        var intent = RequireIntent(await _scenes.ShowQuarryAsync(locationId, cancellationToken), "Quarry");
        if (intent.Kind == QuarryIntentKind.Cancelled) return FlowRoute.Map();
        if (intent.Kind == QuarryIntentKind.Completed)
        {
            var result = _operations.CompleteQuarry(locationId, intent);
            if (!result.Succeeded) return FlowRoute.Map();
            await PersistAfterMutationAsync(cancellationToken);
            return intent.NextDestination switch
            {
                QuarryNextDestination.OpenDesign => FlowRoute.Design(result.EntityId),
                QuarryNextDestination.OpenWarehouse => FlowRoute.Warehouse(),
                _ => throw UnknownIntent(intent.NextDestination)
            };
        }
        if (intent.Kind != QuarryIntentKind.Navigate) throw UnknownIntent(intent.Kind);
        return intent.NextDestination switch
        {
            QuarryNextDestination.OpenDesign => FlowRoute.MaterialSelection(intent.FocusStoneId),
            QuarryNextDestination.OpenWarehouse => FlowRoute.Warehouse(),
            _ => throw UnknownIntent(intent.NextDestination)
        };
    }

    private async Task<FlowRoute> ExecuteWarehouseAsync(
        string initialItemId,
        WarehouseEntryMode entryMode,
        CancellationToken cancellationToken)
    {
        string feedback = null;
        var focusItemId = initialItemId;
        while (true)
        {
            var intent = RequireIntent(
                await _scenes.ShowWarehouseAsync(feedback, focusItemId, entryMode, cancellationToken),
                "Warehouse");
            focusItemId = null;
            if (intent.Kind == WarehouseIntentKind.Cancelled)
            {
                return FlowRoute.Home();
            }
            if (intent.Kind == WarehouseIntentKind.SaleRequested)
            {
                var sale = _operations.SellInkstone(intent.ItemId);
                if (!sale.Succeeded)
                {
                    feedback = CreateFailureMessage("出售失败", sale);
                    continue;
                }

                feedback = await PersistAfterMutationAsync(cancellationToken)
                    ? "出售成功，铜钱已到账。"
                    : "出售成功，铜钱已到账；存档暂未写入，将在稍后重试。";
                continue;
            }
            if (intent.Kind != WarehouseIntentKind.ItemSelected || !intent.SelectionKind.HasValue)
            {
                throw UnknownIntent(intent.Kind);
            }

            var result = _operations.ResolveWarehouseSelection(intent.ItemId, intent.SelectionKind.Value);
            if (result.Succeeded) return result.Route;
            feedback = CreateFailureMessage("打开失败", result);
        }
    }

    private async Task<FlowRoute> ExecuteMaterialSelectionAsync(string focusStoneId, CancellationToken cancellationToken)
    {
        var intent = RequireIntent(await _scenes.ShowMaterialSelectionAsync(focusStoneId, cancellationToken), "MaterialSelection");
        if (intent.Kind == MaterialSelectionIntentKind.Cancelled) return FlowRoute.Home();
        if (intent.Kind == MaterialSelectionIntentKind.OpenInProgressWarehouse) return FlowRoute.Workshop();
        if (intent.Kind != MaterialSelectionIntentKind.Selected) throw UnknownIntent(intent.Kind);
        var route = _operations.ResolveWarehouseSelection(intent.StoneId, WarehouseSelectionKind.Stone);
        return route.Succeeded ? route.Route : FlowRoute.MaterialSelection(intent.StoneId);
    }

    private async Task<FlowRoute> ExecuteDesignAsync(string stoneId, CancellationToken cancellationToken)
    {
        var intent = RequireIntent(await _scenes.ShowDesignAsync(stoneId, cancellationToken), "Design");
        if (intent.Kind == DesignIntentKind.Cancelled) return FlowRoute.Warehouse();
        if (intent.Kind != DesignIntentKind.Confirmed) throw UnknownIntent(intent.Kind);

        var result = _operations.ConfirmDesign(stoneId, intent);
        if (!result.Succeeded) return FlowRoute.Warehouse();
        await PersistAfterMutationAsync(cancellationToken);
        return FlowRoute.Carving(result.EntityId);
    }

    private async Task<FlowRoute> ExecuteCarvingAsync(string productionId, CancellationToken cancellationToken)
    {
        var intent = RequireIntent(await _scenes.ShowCarvingAsync(productionId, cancellationToken), "Carving");
        if (intent.Kind == CarvingIntentKind.Cancelled) return FlowRoute.Warehouse();
        if (intent.Kind != CarvingIntentKind.Completed) throw UnknownIntent(intent.Kind);

        var result = _operations.CompleteCarving(productionId, intent);
        if (!result.Succeeded) return FlowRoute.Warehouse();
        await PersistAfterMutationAsync(cancellationToken);
        return FlowRoute.PolishingWaxing(productionId);
    }

    private async Task<FlowRoute> ExecutePolishingWaxingAsync(string productionId, CancellationToken cancellationToken)
    {
        var intent = RequireIntent(
            await _scenes.ShowPolishingWaxingAsync(productionId, cancellationToken),
            "PolishingWaxing");
        if (intent.Kind == PolishingWaxingIntentKind.Cancelled) return FlowRoute.Warehouse();

        var result = _operations.CompletePolishingWaxing(productionId, intent);
        if (!result.Succeeded) return FlowRoute.Warehouse();
        await PersistAfterMutationAsync(cancellationToken);
        return intent.Kind == PolishingWaxingIntentKind.CompletedPolishing
            ? FlowRoute.PolishingWaxing(productionId)
            : FlowRoute.FinishedSettlement(result.FinishedInkstoneId);
    }

    private async Task<FlowRoute> ExecuteSettlementAsync(
        string targetId,
        bool isFinishedPresentation,
        CancellationToken cancellationToken)
    {
        if (isFinishedPresentation)
        {
            var intent = RequireIntent(
                await _scenes.ShowFinishedSettlementAsync(targetId, cancellationToken),
                "Settlement");
            return intent.Kind == SettlementIntentKind.Confirmed
                ? FlowRoute.Warehouse(targetId)
                : FlowRoute.Home();
        }

        // Compatibility path for old save data that still contains the retired
        // in-progress Settlement stage. It finalizes once and never opens the
        // new read-only result page before a finished item exists.
        var result = _operations.ConfirmSettlement(targetId);
        if (!result.Succeeded) return FlowRoute.Warehouse();
        await PersistAfterMutationAsync(cancellationToken);
        return FlowRoute.FinishedSettlement(result.EntityId);
    }

    private async Task<FlowRoute> ExecuteOrderAsync(CancellationToken cancellationToken)
    {
        string feedback = null;
        while (true)
        {
            var intent = RequireIntent(await _scenes.ShowOrderAsync(feedback, cancellationToken), "Order");
            if (intent.Kind == OrderIntentKind.Cancelled) return FlowRoute.Home();
            if (intent.Kind != OrderIntentKind.DeliveryRequested) throw UnknownIntent(intent.Kind);

            var result = _operations.DeliverOrder(intent.OrderId);
            if (!result.Succeeded)
            {
                feedback = CreateFailureMessage("交付失败", result);
                continue;
            }

            feedback = await PersistAfterMutationAsync(cancellationToken)
                ? "订单已完成，奖励已到账。"
                : "订单已完成，奖励已到账；存档暂未写入，将在稍后重试。";
        }
    }

    private async Task<FlowRoute> ExecuteShopAsync(CancellationToken cancellationToken)
    {
        string feedback = null;
        while (true)
        {
            var intent = RequireIntent(await _scenes.ShowShopAsync(feedback, cancellationToken), "Shop");
            if (intent.Kind == ShopIntentKind.Cancelled) return FlowRoute.Home();
            if (intent.Kind != ShopIntentKind.SaleRequested) throw UnknownIntent(intent.Kind);

            var result = _operations.SellInkstone(intent.InkstoneId);
            if (!result.Succeeded)
            {
                feedback = CreateFailureMessage("出售失败", result);
                continue;
            }

            feedback = await PersistAfterMutationAsync(cancellationToken)
                ? "出售成功，铜钱已到账。"
                : "出售成功，铜钱已到账；存档暂未写入，将在稍后重试。";
        }
    }

    private async Task<bool> PersistAfterMutationAsync(CancellationToken cancellationToken)
    {
        try
        {
            return await _session.SaveAfterMutationAsync(cancellationToken);
        }
        catch (Exception)
        {
            return false;
        }
    }

    private static string CreateFailureMessage(string prefix, FlowOperationResult result)
    {
        if (!string.IsNullOrWhiteSpace(result.Message)) return $"{prefix}：{result.Message}";
        var detail = result.Failure switch
        {
            FlowOperationFailure.NotFound => "物品或订单已不存在，请刷新后重试。",
            FlowOperationFailure.InsufficientStamina => "体力不足。",
            FlowOperationFailure.InvalidState => "当前物品状态无法执行此操作。",
            FlowOperationFailure.Conflict => "数据已变化，请刷新后重试。",
            FlowOperationFailure.RequirementNotMet => "不满足操作条件。",
            _ => "请稍后重试。"
        };
        return $"{prefix}：{detail}";
    }

    private static T RequireIntent<T>(T intent, string sceneName) where T : class =>
        intent ?? throw new InvalidOperationException($"{sceneName} 场景返回了空流程意图。");

    private static ArgumentOutOfRangeException UnknownIntent<T>(T kind) where T : struct =>
        new ArgumentOutOfRangeException(nameof(kind), kind, "场景返回了未知流程意图。 ");
}
}
