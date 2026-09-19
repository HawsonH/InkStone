# Polishing & Waxing Scene Module

`module.polishing-waxing` is an atomic polishing and waxing MVP. It displays an immutable route/process snapshot, scores three one-time operations, and returns one result without navigating to another scene.

## Public contract

- Input: `PolishingWaxingRequest` containing a module-owned `PolishingWaxingProcessSnapshot`.
- Snapshot: route id, route display name, and the fixed process name `打磨与上蜡`.
- Output: `PolishingWaxingResult`, either `Succeeded` with a score from 0 through 100 or `Cancelled` without a score.
- Scene id: `module.polishing-waxing`.

The Contracts assembly references only `InkStone.Global.Contracts` and has no Unity engine references. It does not reference Quarry, Design, or Carving. A future GameSystem owns mapping prior module results into this module's request. This module does not open carving, settlement, inventory, map, or any other scene.

## MVP scoring

- Surface Polish: +35, once.
- Edge Refinement: +30, once.
- Apply Wax: +35, once.
- Finish is available only after all three operations have completed.

## Editor setup

Run these menus in order:

1. `InkStone/Build Polishing & Waxing Scene`
2. `InkStone/Configure Polishing & Waxing Demo Bootstrap`

The first menu generates the UI scene and appends it to Build Settings without removing existing scenes. The second preserves existing installers, removes duplicate PolishingWaxing installers, and appends one `PolishingWaxingDemoInstaller` so this module becomes the current demo entry point. All scene references are assigned automatically; no Inspector wiring is required.