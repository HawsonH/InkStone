# Design Scene Module

`module.design` 让玩家查看不可变原石快照并选择端砚设计。

## Public contract

- Input: `DesignRequest`，包含原石快照和可用设计。
- Output: `DesignResult`，为携带设计 ID/得分的完成结果或取消结果。

模块不直接映射采石数据，也不选择或打开后续场景。`GameFlow` 构造 Request，并在 Result 返回后创建/推进权威在制品状态。