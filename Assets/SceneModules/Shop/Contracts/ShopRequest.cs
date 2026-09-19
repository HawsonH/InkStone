using System;
using System.Collections.Generic;
using InkStone.Global.Contracts.Navigation;

namespace InkStone.SceneModules.Shop.Contracts
{

public sealed class ShopRequest : SceneRequest
{
    public ShopRequest(IEnumerable<ShopFinishedInkstoneSnapshot> sellableFinishedInkstones)
    {
        SellableFinishedInkstones = CopyInkstones(sellableFinishedInkstones);
    }

    public IReadOnlyList<ShopFinishedInkstoneSnapshot> SellableFinishedInkstones { get; }

    private static IReadOnlyList<ShopFinishedInkstoneSnapshot> CopyInkstones(
        IEnumerable<ShopFinishedInkstoneSnapshot> sellableFinishedInkstones)
    {
        if (sellableFinishedInkstones == null)
        {
            throw new ArgumentNullException(nameof(sellableFinishedInkstones));
        }

        var copy = new List<ShopFinishedInkstoneSnapshot>();
        foreach (var inkstone in sellableFinishedInkstones)
        {
            copy.Add(inkstone ?? throw new ArgumentException(
                "Sellable finished inkstones cannot contain null entries.", nameof(sellableFinishedInkstones)));
        }

        return copy.AsReadOnly();
    }
}
}