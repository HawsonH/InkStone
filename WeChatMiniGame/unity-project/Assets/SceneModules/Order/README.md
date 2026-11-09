# Order Scene Module

`module.order` 显示调用方提供的订单和成品砚台快照；玩家选择一项订单和一件成品后确认交付或取消。

## Contract

- Input: `OrderRequest`, containing defensive read-only copies of orders and available finished inkstones.
- Matching: exact route id and a total score greater than or equal to the order minimum.
- Output: `OrderResult.DeliveryRequested(orderId, inkstoneId)` 或 `OrderResult.Cancelled()`；结果仅表达交付意图，不携带可信奖励。
- Scene id: `module.order`.

模块只拥有其显示快照，不引用 Settlement、Warehouse 或其他场景模块。

## Explicit non-responsibilities

Order 不移除库存、不增加货币、不写入存档、不选择下一场景也不导航。`GameFlowOperations` 在重新校验订单与成品后执行交付和奖励，`GameFlowController` 负责重新进入订单页或返回 Home。

## 接入约束

`OrderSceneRoot` 只能通过 `OrderResult` 交出玩家交付意图。不得通过静态 Session、Demo Installer 或直接场景加载传递数据。