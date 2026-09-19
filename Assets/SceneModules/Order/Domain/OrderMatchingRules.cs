using System;

using InkStone.SceneModules.Contracts.Common;
using InkStone.SceneModules.Order.Contracts;

namespace InkStone.SceneModules.Order
{

public static class OrderMatchingRules
{
    public static bool IsMatch(OrderOfferSnapshot order, FinishedInkstoneSnapshot inkstone)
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
        return Matches(requirement.ShapeId, inkstone.SourceStone.ShapeId) &&
               Matches(requirement.MaterialId, inkstone.SourceStone.MaterialId) &&
               Matches(requirement.GradeId, inkstone.SourceStone.GradeId) &&
               Matches(requirement.DesignId, inkstone.DesignId) &&
               (!requirement.MinimumTotalScore.HasValue ||
                inkstone.TotalScore >= requirement.MinimumTotalScore.Value) &&
               (!requirement.MaximumTotalScore.HasValue ||
                inkstone.TotalScore <= requirement.MaximumTotalScore.Value);
    }

    private static bool Matches(string expected, string actual) =>
        expected == null || string.Equals(expected, actual, StringComparison.Ordinal);
}
}