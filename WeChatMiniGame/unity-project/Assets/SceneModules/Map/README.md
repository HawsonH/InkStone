# Map Scene Module

`module.map` 是采石地点选择场景模块。它渲染调用方提供的地点快照，返回选择或取消。

## Public contract

- Input: `MapRequest.Locations`, an immutable defensive copy of zero or more `MapLocationSnapshot` values.
- Snapshot fields: `Id`, `DisplayName`, `Description`, `Material`, and `MaterialDisplayName`.
- Materials: `DuanStone`, `SonghuaStone`, and `SheStone`.
- Output: `MapResult.Selected(location)` or `MapResult.Cancelled()`.
- Scene id: `module.map`.

模块不打开 Quarry 或其他场景、不产出石材、不消耗体力、不修改仓库或持久化数据。`GameFlow` 重新校验所选地点，构造 Quarry Request 并决定下一路由。

## 接入约束

`MapSceneRoot` 是唯一模块入口。新增地图 UI 行为必须由其模块内 View/Controller 协调，并仅完成 `MapResult`；不得引入独立 Demo 入口或直接导航。