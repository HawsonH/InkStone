using System;
using System.Collections.Generic;

namespace InkStone.GameSystems.Order.Contracts
{

/// <summary>订单系统在某一时刻的完整业务快照。</summary>
public sealed class OrderSnapshot
{
    private readonly IReadOnlyList<OrderData> _orders;
    private readonly IReadOnlyList<OrderCompletionRecord> _completedRecords;

    public OrderSnapshot(
        IEnumerable<OrderData> orders,
        IEnumerable<OrderCompletionRecord> completedRecords = null)
    {
        if (orders == null)
        {
            throw new ArgumentNullException(nameof(orders));
        }

        var copy = new List<OrderData>();
        foreach (var order in orders)
        {
            if (order == null)
            {
                throw new ArgumentException("订单快照不能包含空项目。", nameof(orders));
            }

            copy.Add(order);
        }

        _orders = copy.AsReadOnly();

        var recordCopy = new List<OrderCompletionRecord>();
        if (completedRecords != null)
        {
            foreach (var record in completedRecords)
            {
                recordCopy.Add(record ?? throw new ArgumentException("Order records cannot contain null.", nameof(completedRecords)));
            }
        }

        _completedRecords = recordCopy.AsReadOnly();
    }

    public IReadOnlyList<OrderData> Orders => _orders;
    public IReadOnlyList<OrderCompletionRecord> CompletedRecords => _completedRecords;
}
}