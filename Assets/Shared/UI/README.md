# Unified Portrait UI

Presentation only; this directory must not reference GameSystems or Persistence.

- `Resources/UI/UiTheme.asset`: embedded Source Han Sans SC Regular, paper sprite and editable ink/accent/selection palette. Font license is in `Fonts/LICENSE.txt`.
- `UiTextStyle`: explicit title/emphasis/body/caption roles, fixed reference sizes 60/48/42/36. No scene text discovery or translation inference.
- `UiSurfaceStyle`: nine-sliced paper, fill and button states. `UiPressFeedback` uses unscaled time and restores its resting transform.
- `ResponsivePageLayout`: a centered content column, maximum width 1080, within the existing shared `SafeAreaRect`. Backgrounds remain outside that column.
- `WorldCompositionFit`, `VisibleSpriteImage`, `ResponsiveInventoryGrid` and `ResponsiveOrderCard`: recalculate only when their layout or content inputs change.
- `Prefabs`: authored reusable controls, with independent labels and visuals. Modules retain ownership of their listeners and submission locks.

## Editor Workflow

`InkStone/UI/Apply Unified Portrait Layout (One Time)` migrates unmigrated pages.
`InkStone/UI/Refine Unified Portrait Layout (Explicit)` deliberately applies the authored migration positions; it is not a daily repair command and can overwrite manual adjustments to those target controls.
`InkStone/UI/Validate Unified Portrait Layout` is read-only. Daily module builders use `UiMigrationGuard` for migrated scenes and never run the explicit migration implicitly.

Use 1080x1920, CanvasScaler Expand, full-screen Cover backgrounds and one safe-area layer. Back belongs at the upper left; primary actions at the bottom; modal close belongs at the upper right. Keep work-area geometry shared by sprites, traces and pointer conversion.

The shared paper currently references the existing text-free settlement panel sprite. No background, stone or location PNG was redrawn. New generated theme PNGs were not imported because the image-generation preview did not provide an accessible local output.
