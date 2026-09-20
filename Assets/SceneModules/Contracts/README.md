# 场景 Request / Result 契约

`InkStone.SceneModules.Contracts` 是十个 SceneModule 唯一共享的场景边界程序集。它不引用 UnityEngine、具体 SceneModule 或 GameFlow 实现，也不直接修改仓库、体力、货币或订单。

## 统一规则

- `Request` 是流程层进入场景前创建的不可变显示快照。
- `Result` 只描述玩家意图或该场景产生的玩法成绩。
- 场景返回的稳定 ID 必须由流程层重新查询并校验，不能直接视为业务提交成功。
- `StoneId`、`ProductionId`、`InkstoneId` 等持久 ID 均由流程层生成。
- HUD 不属于本契约范围。
- 模块内不得重新创建 `InkStone.<Module>.Contracts` 私有程序集；新增或演进跨场景字段时，在此集中契约中完成，并同步由 `SceneModuleGameFlowGateway` 映射。

## 场景矩阵

| 场景 | Request | Result | 流程层后续职责 |
|---|---|---|---|
| Home | 体力、货币、待处理订单数 | 打开 Map / Warehouse / Order / Shop，或退出 | 决定导航分支 |
| Map | 地点、材质、体力成本、当前体力 | 请求前往某地点，或取消 | 重查地点配置、推导材质并构造 Quarry Request |
| Quarry | 地点、材质、当前体力、体力成本 | 采得石材属性和基础分，或取消 | 成功后重查成本、调用 `IStaminaSystem.TryConsume`，再生成 StoneId 与 `StoneData` 并写入仓库 |
| Design | 原石快照、可用设计 | 设计 ID 与设计得分，或取消 | 生成 ProductionId，创建/更新在制品 |
| Carving | ProductionId、来源石材、设计 | 雕刻得分，或取消 | 写入 Carving 工序分并推进阶段 |
| PolishingWaxing | 制作上下文、起始工序、已有得分 | 从打磨开始则返回两项分数，从上蜡恢复则只返回上蜡分，或取消 | 只写入本次实际完成的 Polishing / Waxing 工序分 |
| Settlement | 完整制作上下文、各工序得分、总分 | 确认或取消 | 生成 InkstoneId，移除在制品并加入成品 |
| Warehouse | 原石、在制品、成品列表 | 所选项目 ID + 类型，或取消 | 按 ID 和类型重新查询，并决定恢复哪个流程 |
| Order | 订单条件与成品快照 | OrderId + InkstoneId 的交付请求，或取消 | 重查双方、调用 `Matches`、取出成品、移除订单并发放 `OrderData.Price` |
| Shop | 可售成品、当前货币 | InkstoneId 的出售请求，或取消 | 重查并取出成品，按真实 `TotalScore` 增加货币 |

## Order 与 Shop 的区别

- Order 是按 `FinishedInkstoneFilter` 交付，收益来自 `OrderData.Price`。
- Shop 是自由出售，`ShopItemSnapshot.SalePrice` 固定等于成品 `TotalScore`。
- 两者的 Result 都不携带可信价格，防止过期快照或表现层数据被误当成业务事实。