# Map Scene Module

`module.map` is an atomic quarry-location and stone-material selector. It dynamically renders the location snapshots supplied by its caller and returns the selected snapshot or a cancellation result.

## Public contract

- Input: `MapRequest.Locations`, an immutable defensive copy of zero or more `MapLocationSnapshot` values.
- Snapshot fields: `Id`, `DisplayName`, `Description`, `Material`, and `MaterialDisplayName`.
- Materials: `DuanStone`, `SonghuaStone`, and `SheStone`.
- Output: `MapResult.Selected(location)` or `MapResult.Cancelled()`.
- Scene id: `module.map`.

The module does not open Quarry or any other scene, produce a stone, consume stamina, modify inventory, or persist data. A future GameSystem owns mapping the selected material into a Quarry request and deciding the next navigation step.

## Editor setup

Run these menus in order:

1. `InkStone/Build Map Scene`
2. `InkStone/Configure Map Demo Bootstrap`

The first command creates all UI and appends the unique Map scene after the existing scenes in Build Settings. The second preserves all existing installers, removes duplicate Map installers, and appends the unique `MapDemoInstaller`, making Map the current independent demo entry point. No Inspector reference wiring is required.