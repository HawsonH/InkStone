# Carving Scene Module

`module.carving` is an atomic carving MVP. It displays an immutable route/process snapshot, scores three one-time carving operations, and returns one result without navigating to another scene.

## Public contract

- Input: `CarvingRequest` containing a module-owned `CarvingProcessSnapshot`.
- Snapshot: route id, route display name, and the fixed process name `雕刻`.
- Output: `CarvingResult`, either `Succeeded` with a score from 0 through 100 or `Cancelled` without a score.
- Scene id: `module.carving`.

The Contracts assembly does not reference UnityEngine, Quarry, or Design. A future GameSystem owns the mapping from a `DesignRoute` into `CarvingRequest`; this module neither accepts `DesignRoute` nor opens Design, polishing, inventory, map, or any other scene.

## MVP scoring

- Outline Carving: +30, once.
- Detail Carving: +40, once.
- Polish Edges: +30, once.
- Finish is available only after all three operations have completed.

## Editor setup

Run these menus in order:

1. `InkStone/Build Carving Scene`
2. `InkStone/Configure Carving Demo Bootstrap`

The first menu generates the UI scene and appends it to Build Settings without removing existing scenes. The second preserves existing installers, removes duplicate Carving installers, and appends one `CarvingDemoInstaller` so Carving becomes the current demo entry point.