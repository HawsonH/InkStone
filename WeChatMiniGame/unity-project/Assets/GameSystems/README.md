# GameSystems

GameSystems 是 InkStone 的权威业务状态层。场景不直接修改任何系统；所有跨系统提交由 `GameFlowOperations` 执行。

## 系统所有权

| 系统 | 权威状态 |
|---|---|
| Currency | 铜钱余额 |
| Stamina | 当前和最大体力 |
| Warehouse | 原石、在制砚、成品砚 |
| Order | 活动订单与最近完成记录 |
| Settings | 音乐、音效偏好 |

制作流程中的原石、在制砚和成品砚由 Warehouse 持有。结算计算器一次性生成 `TotalScore`、品质和 `Value`；普通出售按 `Value` 发放铜钱，订单按筛选条件匹配 `TotalScore` 并按订单奖励结算。

## 流程提交

`GameFlowOperations` 在所有提交前重新查询权威实体。采石、设计、工序推进、结算、订单交付和出售均具备失败返回或异常补偿；交付额外同时补偿仓库、订单和货币快照。

存档通过 Currency、Stamina、Warehouse、Order 参与者保存版本化快照。启动时先恢复存档，再补足两条活动订单；成功提交后立即保存，生命周期自动、暂停和退出保存用于兜底。

## 依赖规则

业务 Runtime 仅依赖 Contracts 和纯 C# 代码，不引用 SceneModule 表现层或 Unity UI。SceneModules 只依赖集中 Request/Result Contracts；`SceneModuleGameFlowGateway` 是两个边界之间唯一的映射适配层。