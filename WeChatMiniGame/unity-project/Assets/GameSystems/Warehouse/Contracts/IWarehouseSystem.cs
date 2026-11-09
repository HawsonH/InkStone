using System;

namespace InkStone.GameSystems.Warehouse.Contracts
{

/// <summary>
/// 玩家业务物品的统一仓库边界。
/// 添加和取出表达所有权变化；读取方法只提供当前数据，不控制场景表现。
/// </summary>
public interface IWarehouseSystem
{
    /// <summary>仓库内容发生真实变化后触发，并携带变化后的完整快照。</summary>
    event Action<WarehouseSnapshot> Changed;

    void AddStone(StoneData stone);

    bool TryGetStone(string stoneId, out StoneData stone);

    bool TryTakeStone(string stoneId, out StoneData stone);

    void AddInProgressInkstone(InProgressInkstoneData inkstone);

    bool TryGetInProgressInkstone(string productionId, out InProgressInkstoneData inkstone);

    bool TryTakeInProgressInkstone(string productionId, out InProgressInkstoneData inkstone);

    void AddFinishedInkstone(FinishedInkstoneData inkstone);

    bool TryGetFinishedInkstone(string inkstoneId, out FinishedInkstoneData inkstone);

    bool TryTakeFinishedInkstone(string inkstoneId, out FinishedInkstoneData inkstone);

    WarehouseSnapshot CaptureSnapshot();

    /// <summary>
    /// 以完整快照替换当前仓库。快照中同一分类内的重复 ID 会被拒绝。
    /// </summary>
    void Restore(WarehouseSnapshot snapshot);
}
}