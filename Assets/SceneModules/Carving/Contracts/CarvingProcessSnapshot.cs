using System;

namespace InkStone.SceneModules.Carving.Contracts
{

/// <summary>
/// Immutable, module-owned process input. A future GameSystem maps a selected design route into this snapshot.
/// </summary>
public sealed class CarvingProcessSnapshot
{
    public const string CarvingProcessName = "雕刻";

    public CarvingProcessSnapshot(string routeId, string routeDisplayName)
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

    public string ProcessName => CarvingProcessName;
}
}