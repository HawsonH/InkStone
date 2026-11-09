# Warehouse Scene Module

`module.warehouse` 是物品选择场景模块。它渲染调用方提供的物品快照，返回所选项目或取消。

## Public contract

- Input: `WarehouseRequest.Items`, an immutable defensive copy of zero or more Warehouse-owned `WarehouseItemSnapshot` values.
- Snapshot fields: `Id`, `DisplayName`, `State`, and optional `Score`.
- States: `RawStone`, `WorkInProgressInkstone`, and `FinishedInkstone`.
- Only a finished inkstone has a non-negative score.
- Output: `WarehouseResult.Selected(item)` or `WarehouseResult.Cancelled()`.
- Scene id: `module.warehouse`.

快照刻意不引用 `FinishedInkstone`、`Stone` 或其他模块类型。`GameFlow` 在导航前把权威对象映射为模块快照。

## Explicit non-responsibilities

本场景不拥有库存数据、不修改集合、不保存数据、不打开其他场景也不选择下一步骤。这些职责属于 `GameFlow`、业务系统与全局导航器。

## 接入约束

`WarehouseSceneRoot` 只能通过 `WarehouseResult` 返回玩家选择。`GameFlow` 重新查询项目及阶段后，决定继续设计、雕刻、打磨上蜡、结算或进入商店；模块不得自行导航或使用 Demo Bootstrap。