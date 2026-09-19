# Settlement Scene Module

`module.settlement` is an atomic settlement MVP. It receives module-owned snapshots, calculates and displays a finished inkstone result, and returns that result without navigating to another scene or persisting it.

## Public contract

- Input: `SettlementRequest` with route id/display name, stone base score (`0..100`), and an immutable copied list of `SettlementProcessScoreSnapshot` values.
- Process snapshot: process name and score (`0..100`).
- Output: `SettlementResult`, either `Succeeded` with a `FinishedInkstone` or `Cancelled` with `FinishedInkstone == null`.
- Finished product: id, display name, route data, stone base score, copied process scores, and total score.
- Scene id: `module.settlement`.

The Contracts assembly references only `InkStone.Global.Contracts`, has no Unity engine references, and does not reference Quarry, Design, Carving, or PolishingWaxing. A future GameSystem owns mapping results from those modules into `SettlementRequest` and handing the returned `FinishedInkstone` to a warehouse system.

This module does **not** save to a warehouse, fulfill orders, sell goods, modify currency, or open any other scene.

## MVP rule

```text
TotalScore = StoneBaseScore + sum(ProcessScores.Score)
```

The score is intentionally not clamped: every input component is constrained to `0..100`, while the total represents their sum.

## Editor setup

Run these menus in order:

1. `InkStone/Build Settlement Scene`
2. `InkStone/Configure Settlement Demo Bootstrap`

The first menu generates the UI scene and appends it to Build Settings without removing existing scenes. The second preserves existing installers, removes duplicate Settlement installers, and appends one `SettlementDemoInstaller` so Settlement becomes the current independent demo entry point. Both operations are safe to repeat.