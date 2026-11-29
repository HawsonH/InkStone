# GameFlow

`GameFlowController` 是唯一的顶层流程状态机。SceneModule 只显示 Request、返回 Result；业务修改仅发生在 `GameFlowOperations`。

## 已接入流程

```text
Home → Map → Quarry → Warehouse → Design → Carving → PolishingWaxing → Settlement → Warehouse
Home → Order ↺
Home → Shop ↺
Warehouse 的成品 → Shop；在制品 → 当前待完成工序
Settings 以 Additive 模态覆盖任一主场景
```

- Route 只携带稳定 ID；Gateway 每次从 Currency、Stamina、Warehouse、Order 的权威快照构造 Request。
- Operations 在提交前重新核验实体、阶段、体力、订单条件，并对跨系统操作使用快照补偿。
- 结算、订单和出售失败后重新显示当前页面及提示；成功后刷新权威快照。
- 每次成功修改体力、仓库、货币或订单后立即保存；自动、暂停和退出保存继续作为兜底。
- 启动先恢复聚合存档、补足两条活动订单，再固定进入 Home；不恢复上次页面。
- Home 请求退出时，GameFlow 先同步保存，再由 Unity 生命周期在构建版本退出应用、在 Editor 停止 PlayMode。

## 组合边界

- `InkStone.GameSystems.GameFlow`：Route、Intent、Gateway/Operations/Lifecycle 接口和 Controller。
- `InkStone.GameSystems.GameFlow.Runtime`：纯业务操作、订单补足、结算计算。
- `InkStone.GameSystems.GameFlow.SceneModules`：唯一的 Request/Result 映射适配层。
- `InkStone.GameSystems.GameFlow.Unity`：Bootstrap 组合、存档生命周期和 Unity 退出实现。

`GameFlowInstaller` 已注册 Home、Settings、Map、Quarry、Warehouse、Design、Carving、PolishingWaxing、Settlement、Order、Shop 十一个场景位置，并验证所有路径与初始内容配置。