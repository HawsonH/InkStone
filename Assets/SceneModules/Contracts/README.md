# 场景 Request / Result 契约

`InkStone.SceneModules.Contracts` 是全部十一项 SceneModule 共享的纯 C# 边界程序集。它不引用 UnityEngine、具体模块实现或 GameSystems。

| 场景 | Request 重点 | Result | 流程层职责 |
|---|---|---|---|
| Home | 体力、铜钱、活动订单数 | 页面入口或退出 | 路由 |
| Map / Quarry | 已配置地点、体力、采集结果 | 地点或原石玩法结果 | 重查地点、扣体力、入库 |
| Warehouse | 原石、在制砚、成品砚快照 | ItemId + 类型 | 重查并续接正确阶段 |
| Design / Carving / PolishingWaxing | 原石、设计、工序上下文 | 方案或工序得分 | 原子推进在制品 |
| Settlement | 已确定得分、品质、价值与反馈 | 确认或返回 | 仅确认时入库成品 |
| Order | 活动订单、成品、记录、反馈 | OrderId + InkstoneId | 校验匹配、交付、奖励、记录 |
| Shop | 可售成品、状态、反馈 | InkstoneId | 按权威 `Value` 出售 |
| Settings | 音乐、音效设置 | 保存或取消 | 保存 PlayerPrefs 设置 |

Result 的 ID、分数和意图都不可信。GameFlowOperations 必须重新查询权威状态，并且 UI 不能提交可信价格、品质、价值或奖励。

Order 按 `TotalScore` 和订单条件匹配，奖励使用订单价格；Shop 的普通出售使用成品 `Value`。两类交易成功后均由流程层刷新当前页面。