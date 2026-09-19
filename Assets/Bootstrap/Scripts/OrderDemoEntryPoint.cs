using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using InkStone.Global.Contracts.Composition;
using InkStone.Global.Contracts.Navigation;
using InkStone.SceneModules.Order.Contracts;
using UnityEngine;

namespace InkStone.Bootstrap
{

internal sealed class OrderDemoEntryPoint : IGameEntryPoint
{
    private readonly ISceneNavigator _navigator;

    public OrderDemoEntryPoint(ISceneNavigator navigator)
    {
        _navigator = navigator ?? throw new System.ArgumentNullException(nameof(navigator));
    }

    public async Task RunAsync(CancellationToken cancellationToken)
    {
        var orders = new List<OrderOfferSnapshot>
        {
            new(
                "order-classic-001",
                "经典端砚委托",
                "交付一方总分不低于 200 的经典端砚。",
                new OrderRequirement("classic-inkstone", "经典端砚", 200),
                100,
                "金币"),
            new(
                "order-landscape-001",
                "山水端砚委托",
                "交付一方总分不低于 170 的山水端砚。",
                new OrderRequirement("landscape-inkstone", "山水端砚", 170),
                80,
                "金币")
        };
        var inkstones = new List<OrderFinishedInkstoneSnapshot>
        {
            new("finished-classic-001", "经典端砚成品", "classic-inkstone", "经典端砚", 210),
            new("finished-landscape-001", "山水端砚成品", "landscape-inkstone", "山水端砚", 180)
        };

        var result = await _navigator.NavigateAsync<OrderRequest, OrderResult>(
            OrderSceneId.Value,
            new OrderRequest(orders, inkstones),
            cancellationToken);

        Debug.Log(Describe(result));
    }

    private static string Describe(OrderResult result)
    {
        if (result.Outcome == OrderOutcome.Cancelled || result.SelectedOrder == null ||
            result.DeliveredInkstone == null || !result.RewardCurrency.HasValue)
        {
            return "Order completed with outcome 'Cancelled'. No order was fulfilled and no inventory or currency was changed.";
        }

        return $"Order delivery succeeded. Order: '{result.SelectedOrder.DisplayName}'. " +
               $"Delivered: '{result.DeliveredInkstone.DisplayName}'. Reward pending: {result.RewardCurrency.Value} " +
               $"{result.SelectedOrder.RewardCurrencyDisplayName}. A future OrderSystem, InventorySystem and CurrencySystem " +
               "will apply the actual changes.";
    }
}
}