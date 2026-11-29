# Home and Process Presentation Stability

## Scope

- Guard fullscreen cover layout against synchronous dimension callback re-entry and avoid writing unchanged RectTransforms.
- Respect Unity object lifetime when dismissing the Home stamina dialog during teardown.
- Remove Carving progress artwork, fill and percentage objects, including inactive legacy bars. Clear workbench references and make progress rendering optional.
- Update Carving replacement and repair tools so they do not restore the removed progress UI. Preserve other authored layout.
- Make BeginStep the authority for Draft/Main -> Carving/001 -> 002 -> ... . Remove the redundant fade that was immediately cancelled by the next step.
- Match transition renderers in world space, including the rear renderer nested under the stone. Do not apply the stone scale twice.
- Fit Polishing/Waxing in the scratch surface parent's coordinate space, using a fixed first-frame alpha reference and the complete source canvas for every layer.

## Verification

Unity 6000.5.0f1, graphics-enabled Windows batch mode:

- `TestResults/LayoutRepair-EditMode.xml`: 45 passed, 0 failed.
- `TestResults/LayoutRepair-PlayMode.xml`: 20 passed, 0 failed.
- Home: 120 consecutive idle frames with explicit cover refreshes; all active RectTransform positions and sizes remain stable.
- Cover: 100 repeated refreshes leave the stable transform unchanged.
- Carving: exact Draft start and every numbered destination verified for all five rectangle and five bar designs; rear/front world position and scale match; no progress bar objects remain.
- Polishing/Waxing: all ten packages complete, keeping surface position and dimensions unchanged through layer transitions. Non-default pivot and differently scaled work area remain alpha-centered.
- RenderTexture capture includes 1080x1920, 1080x2400 and 1080x2520 process views, Chinese and English, with nonblank-pixel checks.
- Inspected `TestResults/Experience/Carving-1080x2400-ChineseSimplified.png`, `Polishing-1080x1920-ChineseSimplified.png`, `Waxing-1080x2400-English.png`, and `Home-1080x1920-ChineseSimplified.png`.

## Limits

The reported intermittent Home flicker has not been reproduced on the user's physical phone. Editor layout stability and screenshots pass; physical-device confirmation remains necessary. Source artwork, content IDs, saving, scoring and navigation contracts are unchanged. No APK was built.
