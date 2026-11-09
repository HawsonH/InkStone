# Carving Scene Module

`module.carving` 是雕刻场景模块。它显示不可变制作快照，记录一次性雕刻交互得分，并返回结果而不自行导航。

## Public contract

- Input: `CarvingRequest`，包含制作 ID、来源石材和设计快照。
- Output: `CarvingResult`，为携带雕刻分数的 `Succeeded` 或无分数的 `Cancelled`。
- Scene id: `module.carving`.

集中 Contracts 不引用 UnityEngine 或具体模块。`GameFlow` 负责将权威制作状态映射为 `CarvingRequest`，并在 Result 返回后校验、提交工序和决定下一路由。

## MVP scoring

- Outline Carving: +30, once.
- Detail Carving: +40, once.
- Polish Edges: +30, once.
- Finish is available only after all three operations have completed.

## 接入约束

`CarvingSceneRoot` 只消费 `CarvingRequest` 并完成 `CarvingResult`。它不打开 Design、打磨、仓库、地图或其他场景，也不直接更新仓库、存档或体力。