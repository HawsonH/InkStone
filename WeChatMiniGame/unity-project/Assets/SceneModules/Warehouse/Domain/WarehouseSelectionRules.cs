using System;
using InkStone.SceneModules.Warehouse.Contracts;

namespace InkStone.SceneModules.Warehouse
{

public static class WarehouseSelectionRules
{
    public static void EnsureSelectable(WarehouseRequest request, WarehouseItemSnapshot item)
    {
        if (request == null)
        {
            throw new ArgumentNullException(nameof(request));
        }

        if (item == null)
        {
            throw new ArgumentNullException(nameof(item));
        }

        foreach (var candidate in request.Items)
        {
            if (string.Equals(candidate.ItemId, item.ItemId, StringComparison.Ordinal))
            {
                return;
            }
        }

        throw new ArgumentException("The selected item does not belong to this warehouse request.", nameof(item));
    }
}
}
