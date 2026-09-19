# GameFlow

`GameFlowController` 是跨场景玩家流程的唯一稳定状态机。场景模块只返回玩家意图，
不决定下一场景，也不直接修改业务系统。

## 程序集边界

- `InkStone.GameSystems.GameFlow`
  - `FlowRoute`、`FlowIntents`
  - `IGameFlowSceneGateway`、`IGameFlowOperations`
  - `GameFlowController`
  - 只引用 `InkStone.Global.Contracts`，不引用任何 SceneModules Request/Result。
- `InkStone.GameSystems.GameFlow.Runtime`
  - 跨 Currency、Stamina、Warehouse、Order 的业务提交。
  - 静态内容目录、实体 ID、总分计算。
  - 不引用 SceneModules。
- `InkStone.GameSystems.GameFlow.SceneModules`
  - `SceneModuleGameFlowGateway` 是唯一了解当前十组 Request/Result 的适配层。
- `InkStone.GameSystems.GameFlow.Unity`
  - `GameFlowInstaller` 组合四个业务系统、存档、Gateway、Operations 和 Controller。

## 核心规则

1. Route 只跨场景保存最少目标 ID，完整对象每次从权威业务系统重新读取。
2. 场景 Result 先转换为稳定 Intent，再由 Controller 路由。
3. 业务提交前重新检查实体、阶段、体力和订单条件。
4. 多系统操作在异常时使用提交前快照补偿。
5. 打磨上蜡必须完成当前所需的全部剩余步骤；当前契约不支持“仅完成打磨后退出”。
6. 仓库选择按权威实体阶段续接；选择成品默认进入 Shop。
7. 订单交付和商店出售后留在当前页面，取消后返回 Home。
8. 启动时先加载聚合存档，再进入 Home 流程。

## 接入 Bootstrap

正式 `Bootstrap.unity` 的 Bootstrap GameObject 已配置唯一的 `GameFlowInstaller`，并将其作为
`Bootstrapper._installers` 中唯一的安装器。Inspector 必须完整填写十个场景位置、至少一个采石地点和至少一个设计方案。

Installer 会拒绝空场景位置，避免流程运行到一半才发现模块未注册。不要添加或恢复任何单模块 Demo Installer 或 Demo EntryPoint 作为流程入口。