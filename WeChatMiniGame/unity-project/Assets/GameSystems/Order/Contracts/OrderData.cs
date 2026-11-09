using System;
using InkStone.GameSystems.Warehouse.Contracts;

namespace InkStone.GameSystems.Order.Contracts
{

/// <summary>一份可供玩家交付成品端砚的订单。</summary>
public sealed class OrderData
{
    public OrderData(string orderId, FinishedInkstoneFilter filter, int price, string definitionId = null)
    {
        if (string.IsNullOrWhiteSpace(orderId))
        {
            throw new ArgumentException("订单 ID 不能为空。", nameof(orderId));
        }

        if (price <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(price), "订单价格必须大于零。");
        }

        OrderId = orderId.Trim();
        DefinitionId = string.IsNullOrWhiteSpace(definitionId) ? OrderId : definitionId.Trim();
        Filter = filter ?? throw new ArgumentNullException(nameof(filter));
        Price = price;
    }

    public string OrderId { get; }

    public string DefinitionId { get; }

    public FinishedInkstoneFilter Filter { get; }

    /// <summary>交付符合条件的成品后应获得的铜钱数量。</summary>
    public int Price { get; }

    public bool Matches(FinishedInkstoneData inkstone) => Filter.Matches(inkstone);
}
}
