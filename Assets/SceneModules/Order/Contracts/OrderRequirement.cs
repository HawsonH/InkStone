using System;

namespace InkStone.SceneModules.Order.Contracts
{

public sealed class OrderRequirement
{
    public OrderRequirement(string requiredRouteId, string requiredRouteDisplayName, int minimumScore)
    {
        if (string.IsNullOrWhiteSpace(requiredRouteId))
        {
            throw new ArgumentException("A required route id cannot be empty.", nameof(requiredRouteId));
        }

        if (string.IsNullOrWhiteSpace(requiredRouteDisplayName))
        {
            throw new ArgumentException("A required route display name cannot be empty.", nameof(requiredRouteDisplayName));
        }

        if (minimumScore < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(minimumScore), minimumScore, "A minimum score cannot be negative.");
        }

        RequiredRouteId = requiredRouteId.Trim();
        RequiredRouteDisplayName = requiredRouteDisplayName.Trim();
        MinimumScore = minimumScore;
    }

    public string RequiredRouteId { get; }
    public string RequiredRouteDisplayName { get; }
    public int MinimumScore { get; }
}
}