using System;
using System.Collections.Generic;
using InkStone.Global.Contracts.Navigation;

namespace InkStone.SceneModules.Map.Contracts
{

public sealed class MapRequest : SceneRequest
{
    public MapRequest(IEnumerable<MapLocationSnapshot> locations)
    {
        if (locations == null)
        {
            throw new ArgumentNullException(nameof(locations));
        }

        var snapshot = new List<MapLocationSnapshot>();
        foreach (var location in locations)
        {
            snapshot.Add(location ?? throw new ArgumentException("Map locations cannot contain null.", nameof(locations)));
        }

        Locations = snapshot.AsReadOnly();
    }

    public IReadOnlyList<MapLocationSnapshot> Locations { get; }
}
}