using System;
using System.Collections.Generic;
using InkStone.GameSystems.Warehouse.Contracts;

namespace InkStone.GameSystems.Order.Contracts
{

/// <summary>
/// 订单数据的统一业务边界。
/// 只维护订单及筛选结果，不负责从仓库交付成品或向货币系统发放奖励。
/// </summary>
public interface IOrderSystem
{
    event Action<OrderSnapshot> Changed;

    void AddOrder(OrderData order);

    bool TryGetOrder(string orderId, out OrderData order);

    bool TryRemoveOrder(string orderId, out OrderData order);

    bool TryCompleteOrder(string orderId, OrderCompletionRecord record, out OrderData order);

    /// <summary>按当前顺序返回给定成品满足的全部订单。</summary>
    IReadOnlyList<OrderData> FindMatchingOrders(FinishedInkstoneData inkstone);

    OrderSnapshot CaptureSnapshot();

    /// <summary>以完整快照替换当前订单；重复订单 ID 会被拒绝。</summary>
    void Restore(OrderSnapshot snapshot);
}
}