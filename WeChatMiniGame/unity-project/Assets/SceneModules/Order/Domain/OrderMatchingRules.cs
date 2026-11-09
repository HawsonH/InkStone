using System;
using InkStone.SceneModules.Contracts.Common;

namespace InkStone.SceneModules.Order.Contracts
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
        return MatchesOptionalId(requirement.ShapeId, inkstone.SourceStone.ShapeId) &&
               MatchesOptionalId(requirement.MaterialId, inkstone.SourceStone.MaterialId) &&
               MatchesOptionalId(requirement.GradeId, inkstone.SourceStone.GradeId) &&
               MatchesOptionalId(requirement.DesignId, inkstone.DesignId) &&
               (!requirement.MinimumTotalScore.HasValue || inkstone.TotalScore >= requirement.MinimumTotalScore.Value) &&
               (!requirement.MaximumTotalScore.HasValue || inkstone.TotalScore <= requirement.MaximumTotalScore.Value);
    }

    private static bool MatchesOptionalId(string requiredId, string actualId)
    {
        return requiredId == null || string.Equals(requiredId, actualId, StringComparison.Ordinal);
    }
}
}
