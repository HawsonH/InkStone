using System;

namespace InkStone.SceneModules.Order.Contracts
{

public static class OrderMatchingRules
{
    public static bool IsMatch(OrderOfferSnapshot order, InkStone.SceneModules.Contracts.Common.FinishedInkstoneSnapshot inkstone)
    {
        if (order == null)
        {
            throw new ArgumentNullException(nameof(order));
        }

        if (inkstone == null)
        {
            throw new ArgumentNullException(nameof(inkstone));
        }

        var requirement = order.Requirement;
        return (!requirement.MinimumTotalScore.HasValue || inkstone.TotalScore >= requirement.MinimumTotalScore.Value) &&
               (!requirement.MaximumTotalScore.HasValue || inkstone.TotalScore <= requirement.MaximumTotalScore.Value) &&
               (requirement.DesignId == null || string.Equals(requirement.DesignId, inkstone.DesignId, StringComparison.Ordinal));
    }
}
}
