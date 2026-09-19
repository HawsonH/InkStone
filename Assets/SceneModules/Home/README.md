# Home Scene Module

`module.home` is an atomic home-screen module. It displays caller-provided title and subtitle text and returns one player intent as `HomeAction`.

## Public contract

- Input: immutable `HomeRequest.Title` and `HomeRequest.Subtitle` values. Both are trimmed and must contain non-whitespace text.
- Output: `HomeResult` with one action: `OpenMap`, `OpenWarehouse`, or `QuitRequested`.
- Scene id: `module.home`.

The result deliberately contains no destination `SceneId`. Home does not open another scene and does not exit the application. A future GameSystem owns mapping the returned action to navigation or platform behavior.

## Editor setup

Run these menus in order:

1. `InkStone/Build Home Scene`
2. `InkStone/Configure Home Demo Bootstrap`

The first command creates and binds all UI, adds an Input System event module, preserves the existing eight Build Settings scenes, removes duplicate paths, and appends Home. The second preserves all existing installers, removes duplicate Home installers, and appends the unique `HomeDemoInstaller` as the current independent demo entry point. No Inspector reference wiring is required.