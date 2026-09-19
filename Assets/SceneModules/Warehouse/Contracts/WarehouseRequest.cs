using System;
using System.Collections.Generic;
using InkStone.Global.Contracts.Navigation;

namespace InkStone.SceneModules.Warehouse.Contracts
{

public sealed class WarehouseRequest : SceneRequest
{
    public WarehouseRequest(IEnumerable<WarehouseItemSnapshot> items)
    {
        if (items == null)
        {
            throw new ArgumentNullException(nameof(items));
        }

        var snapshot = new List<WarehouseItemSnapshot>();
        foreach (var item in items)
        {
            snapshot.Add(item ?? throw new ArgumentException("Warehouse items cannot contain null.", nameof(items)));
        }

        Items = snapshot.AsReadOnly();
    }

    public IReadOnlyList<WarehouseItemSnapshot> Items { get; }
}
}