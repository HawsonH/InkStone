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
    private readonly FlowRoute _initialRoute;
    private int _isRunning;

    public GameFlowController(
        IGameFlowSceneGateway scenes,
        IGameFlowOperations operations,
        FlowRoute initialRoute = null)
    {
        _scenes = scenes ?? throw new ArgumentNullException(nameof(scenes));
        _operations = operations ?? throw new ArgumentNullException(nameof(operations));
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
            var route = _initialRoute;
            while (route.Kind != FlowRouteKind.Exit)
            {
                cancellationToken.ThrowIfCancellationRequested();
                route = await ExecuteRouteAsync(route, cancellationToken);
            }
        }
        finally
        {
            Volatile.Write(ref _isRunning, 0);
        }
    }

    private Task<FlowRoute> ExecuteRouteAsync(FlowRoute route, CancellationToken cancellationToken)
    {
        return route.Kind switch
        {
            FlowRouteKind.Home => ExecuteHomeAsync(cancellationToken),
            FlowRouteKind.Map => ExecuteMapAsync(cancellationToken),
            FlowRouteKind.Quarry => ExecuteQuarryAsync(route.TargetId, cancellationToken),
            FlowRouteKind.Warehouse => ExecuteWarehouseAsync(cancellationToken),
            FlowRouteKind.Design => ExecuteDesignAsync(route.TargetId, cancellationToken),
            FlowRouteKind.Carving => ExecuteCarvingAsync(route.TargetId, cancellationToken),
            FlowRouteKind.PolishingWaxing => ExecutePolishingWaxingAsync(route.TargetId, cancellationToken),
            FlowRouteKind.Settlement => ExecuteSettlementAsync(route.TargetId, cancellationToken),
            FlowRouteKind.Order => ExecuteOrderAsync(cancellationToken),
            FlowRouteKind.Shop => ExecuteShopAsync(cancellationToken),
            FlowRouteKind.Exit => Task.FromResult(FlowRoute.Exit()),
            _ => throw new ArgumentOutOfRangeException(nameof(route), route.Kind, "未知流程节点。")
        };
    }

    private async Task<FlowRoute> ExecuteHomeAsync(CancellationToken cancellationToken)
    {
        var intent = RequireIntent(await _scenes.ShowHomeAsync(cancellationToken), "Home");
        return intent.Kind switch
        {
            HomeIntentKind.OpenMap => FlowRoute.Map(),
            HomeIntentKind.OpenWarehouse => FlowRoute.Warehouse(),
            HomeIntentKind.OpenOrders => FlowRoute.Order(),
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

    private async Task<FlowRoute> ExecuteQuarryAsync(
        string locationId,
        CancellationToken cancellationToken)
    {
        var intent = RequireIntent(
            await _scenes.ShowQuarryAsync(locationId, cancellationToken),
            "Quarry");
        if (intent.Kind == QuarryIntentKind.Cancelled)
        {
            return FlowRoute.Map();
        }

        if (intent.Kind != QuarryIntentKind.Completed)
        {
            throw UnknownIntent(intent.Kind);
        }

        var result = _operations.CompleteQuarry(locationId, intent);
        return result.Succeeded ? FlowRoute.Warehouse() : FlowRoute.Map();
    }

    private async Task<FlowRoute> ExecuteWarehouseAsync(CancellationToken cancellationToken)
    {
        var intent = RequireIntent(await _scenes.ShowWarehouseAsync(cancellationToken), "Warehouse");
        if (intent.Kind == WarehouseIntentKind.Cancelled)
        {
            return FlowRoute.Home();
        }

        if (intent.Kind != WarehouseIntentKind.ItemSelected || !intent.SelectionKind.HasValue)
        {
            throw UnknownIntent(intent.Kind);
        }

        var result = _operations.ResolveWarehouseSelection(intent.ItemId, intent.SelectionKind.Value);
        return result.Succeeded ? result.Route : FlowRoute.Warehouse();
    }

    private async Task<FlowRoute> ExecuteDesignAsync(
        string stoneId,
        CancellationToken cancellationToken)
    {
        var intent = RequireIntent(await _scenes.ShowDesignAsync(stoneId, cancellationToken), "Design");
        if (intent.Kind == DesignIntentKind.Cancelled)
        {
            return FlowRoute.Warehouse();
        }

        if (intent.Kind != DesignIntentKind.Confirmed)
        {
            throw UnknownIntent(intent.Kind);
        }

        var result = _operations.ConfirmDesign(stoneId, intent);
        return result.Succeeded ? FlowRoute.Carving(result.EntityId) : FlowRoute.Warehouse();
    }

    private async Task<FlowRoute> ExecuteCarvingAsync(
        string productionId,
        CancellationToken cancellationToken)
    {
        var intent = RequireIntent(
            await _scenes.ShowCarvingAsync(productionId, cancellationToken),
            "Carving");
        if (intent.Kind == CarvingIntentKind.Cancelled)
        {
            return FlowRoute.Warehouse();
        }

        if (intent.Kind != CarvingIntentKind.Completed)
        {
            throw UnknownIntent(intent.Kind);
        }

        var result = _operations.CompleteCarving(productionId, intent);
        return result.Succeeded
            ? FlowRoute.PolishingWaxing(productionId)
            : FlowRoute.Warehouse();
    }

    private async Task<FlowRoute> ExecutePolishingWaxingAsync(
        string productionId,
        CancellationToken cancellationToken)
    {
        var intent = RequireIntent(
            await _scenes.ShowPolishingWaxingAsync(productionId, cancellationToken),
            "PolishingWaxing");
        if (intent.Kind == PolishingWaxingIntentKind.Cancelled)
        {
            return FlowRoute.Warehouse();
        }

        var result = _operations.CompletePolishingWaxing(productionId, intent);
        return result.Succeeded ? FlowRoute.Settlement(productionId) : FlowRoute.Warehouse();
    }

    private async Task<FlowRoute> ExecuteSettlementAsync(
        string productionId,
        CancellationToken cancellationToken)
    {
        var intent = RequireIntent(
            await _scenes.ShowSettlementAsync(productionId, cancellationToken),
            "Settlement");
        if (intent.Kind == SettlementIntentKind.Cancelled)
        {
            return FlowRoute.Warehouse();
        }

        if (intent.Kind != SettlementIntentKind.Confirmed)
        {
            throw UnknownIntent(intent.Kind);
        }

        _operations.ConfirmSettlement(productionId);
        return FlowRoute.Warehouse();
    }

    private async Task<FlowRoute> ExecuteOrderAsync(CancellationToken cancellationToken)
    {
        var intent = RequireIntent(await _scenes.ShowOrderAsync(cancellationToken), "Order");
        if (intent.Kind == OrderIntentKind.Cancelled)
        {
            return FlowRoute.Home();
        }

        if (intent.Kind != OrderIntentKind.DeliveryRequested)
        {
            throw UnknownIntent(intent.Kind);
        }

        _operations.DeliverOrder(intent.OrderId, intent.InkstoneId);
        // 操作后重新进入订单页，使列表和余额读取最新权威状态。
        return FlowRoute.Order();
    }

    private async Task<FlowRoute> ExecuteShopAsync(CancellationToken cancellationToken)
    {
        var intent = RequireIntent(await _scenes.ShowShopAsync(cancellationToken), "Shop");
        if (intent.Kind == ShopIntentKind.Cancelled)
        {
            return FlowRoute.Home();
        }

        if (intent.Kind != ShopIntentKind.SaleRequested)
        {
            throw UnknownIntent(intent.Kind);
        }

        _operations.SellInkstone(intent.InkstoneId);
        // 操作后重新进入商店页，使列表和余额读取最新权威状态。
        return FlowRoute.Shop();
    }

    private static T RequireIntent<T>(T intent, string sceneName) where T : class
    {
        return intent ?? throw new InvalidOperationException($"{sceneName} 场景返回了空流程意图。");
    }

    private static ArgumentOutOfRangeException UnknownIntent<T>(T kind) where T : struct
    {
        return new ArgumentOutOfRangeException(nameof(kind), kind, "场景返回了未知流程意图。 ");
    }
}
}