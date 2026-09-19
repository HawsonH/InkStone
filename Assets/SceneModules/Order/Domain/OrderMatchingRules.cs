using System;

namespace InkStone.SceneModules.Order.Contracts
{

public static class OrderMatchingRules
{
    public static bool IsMatch(OrderOfferSnapshot order, OrderFinishedInkstoneSnapshot inkstone)
    {
        if (order == null)
        {
            throw new ArgumentNullException(nameof(order));
        }

        if (inkstone == null)
        {
            throw new ArgumentNullException(nameof(inkstone));
        }

        return string.Equals(
                   order.Requirement.RequiredRouteId,
                   inkstone.RouteId,
                   StringComparison.Ordinal) &&
               inkstone.TotalScore >= order.Requirement.MinimumScore;
    }
}
}