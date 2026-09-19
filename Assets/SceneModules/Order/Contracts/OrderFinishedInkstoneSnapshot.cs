using System;

namespace InkStone.SceneModules.Order.Contracts
{

public sealed class OrderFinishedInkstoneSnapshot
{
    public OrderFinishedInkstoneSnapshot(
        string id,
        string displayName,
        string routeId,
        string routeDisplayName,
        int totalScore)
    {
        Id = RequireText(id, nameof(id));
        DisplayName = RequireText(displayName, nameof(displayName));
        RouteId = RequireText(routeId, nameof(routeId));
        RouteDisplayName = RequireText(routeDisplayName, nameof(routeDisplayName));
        if (totalScore < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(totalScore), totalScore, "A total score cannot be negative.");
        }

        TotalScore = totalScore;
    }

    public string Id { get; }
    public string DisplayName { get; }
    public string RouteId { get; }
    public string RouteDisplayName { get; }
    public int TotalScore { get; }

    private static string RequireText(string value, string parameterName)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new ArgumentException("A required value cannot be null, empty, or whitespace.", parameterName);
        }

        return value.Trim();
    }
}
}