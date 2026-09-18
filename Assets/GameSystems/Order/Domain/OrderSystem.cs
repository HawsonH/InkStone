using System;
using System.Collections.Generic;
using InkStone.GameSystems.Order.Contracts;
using InkStone.GameSystems.Warehouse.Contracts;

namespace InkStone.GameSystems.Order.Domain
{

/// <summary>订单系统的纯 C# 实现。</summary>
public sealed class OrderSystem : IOrderSystem
{
    private readonly List<OrderData> _orders = new List<OrderData>();
    private readonly Dictionary<string, OrderData> _ordersById =
        new Dictionary<string, OrderData>(StringComparer.Ordinal);

    public event Action<OrderSnapshot> Changed;

    public void AddOrder(OrderData order)
    {
        if (order == null)
        {
            throw new ArgumentNullException(nameof(order));
        }

        if (_ordersById.ContainsKey(order.OrderId))
        {
            throw new InvalidOperationException($"订单 ID 已存在：{order.OrderId}");
        }

        _orders.Add(order);
        _ordersById.Add(order.OrderId, order);
        NotifyChanged();
    }

    public bool TryGetOrder(string orderId, out OrderData order)
    {
        EnsureId(orderId, nameof(orderId));
        return _ordersById.TryGetValue(orderId, out order);
    }

    public bool TryRemoveOrder(string orderId, out OrderData order)
    {
        EnsureId(orderId, nameof(orderId));
        if (!_ordersById.TryGetValue(orderId, out order))
        {
            return false;
        }

        _ordersById.Remove(orderId);
        _orders.Remove(order);
        NotifyChanged();
        return true;
    }

    public IReadOnlyList<OrderData> FindMatchingOrders(FinishedInkstoneData inkstone)
    {
        if (inkstone == null)
        {
            throw new ArgumentNullException(nameof(inkstone));
        }

        var matches = new List<OrderData>();
        foreach (var order in _orders)
        {
            if (order.Matches(inkstone))
            {
                matches.Add(order);
            }
        }

        return matches.AsReadOnly();
    }

    public OrderSnapshot CaptureSnapshot() => new OrderSnapshot(_orders);

    public void Restore(OrderSnapshot snapshot)
    {
        if (snapshot == null)
        {
            throw new ArgumentNullException(nameof(snapshot));
        }

        var restoredOrders = new List<OrderData>();
        var restoredById = new Dictionary<string, OrderData>(StringComparer.Ordinal);
        foreach (var order in snapshot.Orders)
        {
            if (restoredById.ContainsKey(order.OrderId))
            {
                throw new InvalidOperationException($"订单快照包含重复 ID：{order.OrderId}");
            }

            restoredOrders.Add(order);
            restoredById.Add(order.OrderId, order);
        }

        if (HasSameOrders(restoredOrders))
        {
            return;
        }

        _orders.Clear();
        _orders.AddRange(restoredOrders);
        _ordersById.Clear();
        foreach (var pair in restoredById)
        {
            _ordersById.Add(pair.Key, pair.Value);
        }

        NotifyChanged();
    }

    private bool HasSameOrders(IReadOnlyList<OrderData> orders)
    {
        if (_orders.Count != orders.Count)
        {
            return false;
        }

        for (var index = 0; index < _orders.Count; index++)
        {
            if (!ReferenceEquals(_orders[index], orders[index]))
            {
                return false;
            }
        }

        return true;
    }

    private static void EnsureId(string value, string parameterName)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new ArgumentException("订单 ID 不能为空。", parameterName);
        }
    }

    private void NotifyChanged() => Changed?.Invoke(CaptureSnapshot());
}
}