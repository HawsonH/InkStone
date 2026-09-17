# 03．订单交付状态

## 当前决策

订单交付尚未进入实现阶段。`Assets/SceneModules/` 当前保持为空，因此不存在 `SceneModules/Order`、`OrderDeliveryCoordinator`、订单场景程序集或订单交付测试。

`GameSystems.Order` 仅负责订单数据、匹配规则、快照与恢复；`GameSystems.Warehouse` 负责成品端砚所有权；`GameSystems.Currency` 负责铜钱变更。它们不包含订单交付的跨系统提交流程。

## 后续接入条件

当订单场景和玩家交付流程被正式排入开发时，再创建一份新的交付设计，明确场景输入输出、仓库／货币／订单的写入顺序、失败策略、保存时机和测试范围。在此之前，不预建协调器、命令模型、程序集或空目录。
