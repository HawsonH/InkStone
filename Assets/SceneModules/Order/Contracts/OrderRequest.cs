using System;
using System.Collections.Generic;
using InkStone.Global.Contracts.Navigation;

namespace InkStone.SceneModules.Order.Contracts
{

public sealed class OrderRequest : SceneRequest
{
    public OrderRequest(
        IEnumerable<OrderOfferSnapshot> orders,
        IEnumerable<OrderFinishedInkstoneSnapshot> availableFinishedInkstones)
    {
        Orders = Copy(orders, nameof(orders));
        AvailableFinishedInkstones = Copy(availableFinishedInkstones, nameof(availableFinishedInkstones));
    }

    public IReadOnlyList<OrderOfferSnapshot> Orders { get; }
    public IReadOnlyList<OrderFinishedInkstoneSnapshot> AvailableFinishedInkstones { get; }

    private static IReadOnlyList<T> Copy<T>(IEnumerable<T> source, string parameterName) where T : class
    {
        if (source == null)
        {
            throw new ArgumentNullException(parameterName);
        }

        var copy = new List<T>();
        foreach (var item in source)
        {
            copy.Add(item ?? throw new ArgumentException("A request list cannot contain null entries.", parameterName));
        }

        return copy.AsReadOnly();
    }
}
}