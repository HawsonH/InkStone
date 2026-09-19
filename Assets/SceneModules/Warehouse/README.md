# Warehouse Scene Module

`module.warehouse` is an atomic item-selection scene. It renders the item snapshots supplied by its caller and returns the selected snapshot or a cancellation result.

## Public contract

- Input: `WarehouseRequest.Items`, an immutable defensive copy of zero or more Warehouse-owned `WarehouseItemSnapshot` values.
- Snapshot fields: `Id`, `DisplayName`, `State`, and optional `Score`.
- States: `RawStone`, `WorkInProgressInkstone`, and `FinishedInkstone`.
- Only a finished inkstone has a non-negative score.
- Output: `WarehouseResult.Selected(item)` or `WarehouseResult.Cancelled()`.
- Scene id: `module.warehouse`.

The snapshot deliberately does not reference `FinishedInkstone`, `Stone`, or any other module type. An upper-level GameSystem maps source objects into module-owned snapshots before navigation.

## Explicit non-responsibilities

This scene does not own inventory data, modify a collection, save data, open another scene, or choose the next gameplay step. Those responsibilities belong to upper-level systems and the global navigator.

## Editor setup

Run these menus in order:

1. `InkStone/Build Warehouse Scene`
2. `InkStone/Configure Warehouse Demo Bootstrap`

The first command creates the dynamic selection UI and appends the scene without removing existing Build Settings entries. The second preserves existing installers, removes duplicate Warehouse installers, and appends the unique `WarehouseDemoInstaller`. Both commands are safe to repeat.