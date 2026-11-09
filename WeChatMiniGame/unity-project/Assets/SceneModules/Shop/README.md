# Shop Scene Module

`module.shop` 是由全局 `ISceneNavigator` 通过 `ISceneModule<ShopRequest, ShopResult>` 驱动的商店场景模块。

## Boundary

- 输入是 `ShopRequest.SellableInkstones` 的防御性只读副本，以及当前货币数量。
- 每个不可变快照携带成品身份、显示名、制作路径和总分；`SalePrice` 仅是 `TotalScore` 的显示投影。
- 场景展示可售成品，返回 `ShopResult.SaleRequested(inkstoneId)` 或 `ShopResult.Cancelled()`。
- `SaleRequested` 仅是玩家出售意图，不表示交易已完成，也不携带可信价格。
- 场景不移除砚台、不增加货币、不写入存档也不导航；`GameFlowOperations` 重查并校验后才执行出售。

## Assemblies

- `InkStone.SceneModules.Contracts`: 集中、纯 C# 的 Request/Result 契约；只依赖 Global Contracts。
- `InkStone.Shop`: 模块运行时表现层；依赖 Global Contracts、集中 Contracts 与 UGUI。
- `InkStone.Shop.Editor`: Unity scene builder.
- `InkStone.Shop.Tests`: EditMode contract, lifecycle, scene, and architecture tests.
- `InkStone.Shop.PlayModeTests`: 模块生命周期与导航接入测试。

`ShopSceneRoot` 是唯一场景入口；不得使用 `ShopDemoInstaller`、静态跨场景 Session 或直接场景加载。