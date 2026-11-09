# Polishing & Waxing Scene Module

`module.polishing-waxing` 是打磨与上蜡场景模块。它显示不可变制作快照，完成当前所需工序并返回结果，不自行导航。

## Public contract

- Input: `PolishingWaxingRequest`，包含制作上下文、开始工序与已有分数。
- Output: `PolishingWaxingResult`，从打磨开始时含打磨/上蜡分数，从上蜡恢复时只含上蜡分数；也可取消。
- Scene id: `module.polishing-waxing`.

集中 Contracts 只引用 `InkStone.Global.Contracts`，不含 UnityEngine 或具体模块依赖。`GameFlow` 映射前序权威状态、提交实际完成的工序，并决定后续 Settlement 或 Warehouse 路由。

## MVP scoring

- Surface Polish: +35, once.
- Edge Refinement: +30, once.
- Apply Wax: +35, once.
- Finish is available only after all three operations have completed.

## 接入约束

`PolishingWaxingSceneRoot` 只消费对应 Request 并完成对应 Result；不得加载雕刻、结算、仓库、地图或其他场景，亦不得自行写入跨场景状态。