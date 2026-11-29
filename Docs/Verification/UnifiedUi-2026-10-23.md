# Unified Portrait UI Verification

Date: 2026-10-23. Unity: 6000.5.0f1. No APK was built.

## Implemented

- Migrated all thirteen registered pages: Home, Settings, Map, Quarry, MaterialSelection, Design, Carving, Polishing, Waxing, Warehouse, Order, Settlement and Shop.
- Shared theme, embedded Source Han Sans SC Regular with SIL OFL license, explicit text/surface roles, reusable authored prefabs and unscaled button feedback.
- Canvas reference 1080x1920 / Expand; one shared safe-area calculation and centered maximum-width 1080 content. Existing scene backgrounds and stone/location source PNGs retained.
- Static upper-left return and bottom actions; shared modal treatment. Shop now uses serialized static UI and its existing sale contract.
- Quarry retains its world composition group. Carving has no right progress bar. Work-area resizing ends contact without clearing completed progress.
- Selection/Design orbit and introduction regions fitted to the available area. Warehouse retains three columns, picture-only items and vertical scrolling. Order cards grow for long translated content instead of overflowing their fixed original height.
- Explicit one-time migration and refinement tools. Daily builder validation uses preview scenes, does not write scene bytes, and does not replace the user's active scene.
- Prefab instance modifications are explicitly recorded before scene serialization.

## Actual Test Reports

- `TestResults/UnifiedUi-EditMode.xml`: 96 passed, 0 failed. Includes thirteen-page structure, font/scaler/root-entry/missing-script checks, read-only validation, reusable Slider/fill regressions, carousel continuity, language, navigation, orders, stamina and save compatibility tests.
- `TestResults/UnifiedUi-PlayMode.xml`: 51 passed, 0 failed. Includes real navigator Home/selection flows, physical Input System clicks for Settings and Design, inventory/detail/sale, orders/records, all registered carving designs and exact polishing/waxing sequences.
- `TestResults/UnifiedUi-Map-PlayMode.xml`: 2 passed, 0 failed, separate final map navigation regression.

Failures encountered and repaired: prefab overrides not surviving reload; sprite-less Image ignoring fillAmount; stretched slider handles; Shop text clipping; hidden/overlapping detail labels; Order layout group ignoring preferred height; smoke fixtures retaining other scenes' Light2D/EventSystem objects.

## Rendered Evidence

`TestResults/Experience/` contains camera RenderTexture captures with a graphics device and sampled nonblank-image assertions. No `-nographics` or `WaitForEndOfFrame`.

- Six dimensions: 720x1280, 1080x1920, 1080x2400, 1080x2520, 1536x2048, 1600x2560.
- Chinese and English: 156 stable page captures and 156 first-frame captures.
- 24 orbit mid-animation captures; purchase, inventory detail, delivery records and Shop confirmation captures in both languages at all six sizes.
- Editor safe-area simulation: normalized `(0, .025, 1, .94)`.
- Inspected representative actual images for all thirteen pages, including repaired Settings, Quarry, inventory detail, Order, Shop, phone/tablet Design animation and process image placement. English orders can require vertical scrolling; long text is not shrunk to force three full cards.

## Remaining Acceptance Limits

- A new generated theme PNG was not imported: image generation yielded a preview without an accessible local output. The shared theme currently strongly references the existing text-free thin-border settlement paper sprite. Existing PNG bytes were not altered. This is not a claim that the requested new artwork set was delivered.
- Full-screen Map Cover may crop the existing off-center location marker at very tall aspect ratios. Coordinate conversion now explicitly passes through the actual map and marker-container transforms, but a crop-safe map framing policy still needs visual acceptance. No location coordinates or content IDs were changed to conceal the issue.
- Settings-alone screenshots intentionally have a dark backdrop; production Settings remains an overlay over the previous scene, not a standalone background scene.
- Automated screenshots are not Android device acceptance. No physical phone/tablet, native safe-area reporting, single-finger hardware input or haptics was verified in this task.
- The fixture's modal screenshots invoke presentation commands; they do not by themselves prove physical input isolation. Settings/Design mouse-click tests use actual Input System input, while all overlay/device combinations remain a manual acceptance item.
- Existing unrelated uncommitted work was retained. No gameplay, save schema, reward or scoring changes were intended.
