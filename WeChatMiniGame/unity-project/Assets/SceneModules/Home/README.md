# Home Scene Module

`module.home` 是首页场景模块。它显示 GameFlow 提供的体力、货币和待处理订单快照，并返回一个 `HomeAction`。

## Public contract

- Input: immutable `HomeRequest`，包含当前/最大体力、货币与待处理订单数。
- Output: `HomeResult` with one action: `OpenMap`、`OpenWarehouse`、`OpenOrders`、`OpenShop` 或 `QuitRequested`。
- Scene id: `module.home`.

Result 不包含目标 `SceneId`。Home 不打开其他场景也不退出应用；`GameFlowController` 负责把 Action 映射为路由或平台退出行为。

## 接入约束

`HomeSceneRoot` 是唯一的 `ISceneModule<HomeRequest, HomeResult>` 入口。场景内部只处理 UI 与交互；不得使用 Demo Bootstrap、直接导航、持久化或修改业务系统。