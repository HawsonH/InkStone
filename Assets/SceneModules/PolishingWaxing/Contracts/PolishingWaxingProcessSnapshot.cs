using System;

namespace InkStone.SceneModules.PolishingWaxing.Contracts
{

/// <summary>
/// Immutable, module-owned process input. A future GameSystem maps prior process data into this snapshot.
/// </summary>
public sealed class PolishingWaxingProcessSnapshot
{
    public const string PolishingWaxingProcessName = "打磨与上蜡";

    public PolishingWaxingProcessSnapshot(string routeId, string routeDisplayName)
    {
        if (string.IsNullOrWhiteSpace(routeId))
        {
            throw new ArgumentException("A route id cannot be empty.", nameof(routeId));
        }

        if (string.IsNullOrWhiteSpace(routeDisplayName))
        {
            throw new ArgumentException("A route display name cannot be empty.", nameof(routeDisplayName));
        }

        RouteId = routeId.Trim();
        RouteDisplayName = routeDisplayName.Trim();
    }

    public string RouteId { get; }

    public string RouteDisplayName { get; }

    public string ProcessName => PolishingWaxingProcessName;
}
}