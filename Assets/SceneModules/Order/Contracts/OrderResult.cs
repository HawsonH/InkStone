using System;
using InkStone.Global.Contracts.Navigation;

namespace InkStone.SceneModules.Order.Contracts
{

public sealed class OrderResult : SceneResult
{
    private OrderResult(
        OrderOutcome outcome,
        OrderOfferSnapshot? selectedOrder,
        OrderFinishedInkstoneSnapshot? deliveredInkstone,
        int? rewardCurrency)
    {
        Outcome = outcome;
        SelectedOrder = selectedOrder;
        DeliveredInkstone = deliveredInkstone;
        RewardCurrency = rewardCurrency;
    }

    public OrderOutcome Outcome { get; }
    public OrderOfferSnapshot? SelectedOrder { get; }
    public OrderFinishedInkstoneSnapshot? DeliveredInkstone { get; }
    public int? RewardCurrency { get; }

    public static OrderResult Succeeded(OrderOfferSnapshot order, OrderFinishedInkstoneSnapshot inkstone)
    {
        if (order == null)
        {
            throw new ArgumentNullException(nameof(order));
        }

        if (inkstone == null)
        {
            throw new ArgumentNullException(nameof(inkstone));
        }

        if (!OrderMatchingRules.IsMatch(order, inkstone))
        {
            throw new ArgumentException("The delivered inkstone does not meet the selected order requirement.", nameof(inkstone));
        }

        return new OrderResult(OrderOutcome.Succeeded, order, inkstone, order.RewardCurrency);
    }

    public static OrderResult Cancelled() => new(OrderOutcome.Cancelled, null, null, null);
}
}