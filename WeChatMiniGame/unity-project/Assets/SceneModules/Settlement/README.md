# Settlement Scene Module

`module.settlement` 显示制作上下文、各工序得分与总分，接收玩家确认或取消；它不自行导航或持久化。

## Public contract

- Input: `SettlementRequest`，包含完整制作上下文、各工序得分和总分。
- Output: `SettlementResult`，为确认或取消；成品身份由流程层在确认后创建。
- Scene id: `module.settlement`.

集中 Contracts 只引用 `InkStone.Global.Contracts`，不含 UnityEngine 或模块间依赖。`GameFlow` 构造 Request；确认后由 `GameFlowOperations` 创建成品、移除在制品并更新仓库。

This module does **not** save to a warehouse, fulfill orders, sell goods, modify currency, or open any other scene.

## MVP rule

```text
TotalScore = StoneBaseScore + sum(ProcessScores.Score)
```

The score is intentionally not clamped: every input component is constrained to `0..100`, while the total represents their sum.

## 接入约束

`SettlementSceneRoot` 只完成 `SettlementResult`。它不保存仓库、不履行订单、不出售成品、不修改货币，也不打开其他场景。