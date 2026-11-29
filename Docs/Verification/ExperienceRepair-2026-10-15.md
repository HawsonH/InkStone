# Experience Repair Verification

Target editor: Unity 6000.5.0f1. No APK build.

## Contracts

- `LanguageState` owns the active language. `LocalizedText` and
  `LocalizedTextMesh` retain source keys and arguments and subscribe to changes.
  `RuntimeLocalizationController` only applies the saved initial language.
- A carving package is keyed by raw stone ID and design ID. Its presentation
  starts at `Draft/Main`. Transition 0 changes that draft into `Carving/001`;
  transition N changes numbered frame N into N+1. Every numbered frame therefore
  requires one transition. Existing transition 1 and later GUIDs are retained.
- Selection carousel positions remain unwrapped. Only inventory lookup wraps;
  snapping chooses the equivalent target near the current turn.
- Production order capacity is three. Built-in score requirements are minimums
  60, 70 and 90, without maximums. Existing built-in order instance IDs, rewards,
  and completion records are preserved when removing legacy score ceilings.
- Stamina purchases and quarry rounds use a shared mutation gate. An unsaved
  quarry round blocks purchases and further rounds until its original receipt
  saves. Purchase save failure compensates currency and stamina while holding
  the same gate.

## Explicit Migration

`ExperienceRepairMigration.Apply` is a one-time/local migration entry, not a
routine layout builder. It retains scene GUIDs and existing numbered paths,
adds ten initial carving path assets, bakes explicit text bindings, enlarges
selection labels, separates stone work areas from progress bars, removes the
settlement score control and repairs order candidate text space.

New initial path assets are individually editable. Migration version 4 refines
their sampled draft contours. Version 4 assets are not rewritten on later runs.

## Outstanding Art And Location Enablement

Native image generation was requested for crafting tools and location art but
returned no accessible image artifact. No generated image has been imported.
Existing tool images have not been relabeled as newly generated art.
The requested new settlement frame also remains outstanding.

Mazi Pit and Kengzai Quarry have not been enabled as production locations:
independent background, impact-stone and icon assets are not available, and
Kengzai-specific history still requires a verified authoritative source.
Do not duplicate Duanxi's existing art or register null asset packages.

Sources inspected on 2026-10-15:

- China Intangible Cultural Heritage, Duan inkstone making:
  https://www.ihchina.cn/project_details/19604.html
  Confirms the craft and general Duan stone production area, not sufficient
  evidence for the detailed history of the two proposed pits.
- China Intangible Cultural Heritage, "Duan inkstone appreciation and
  collection", 2009-10-22:
  https://www.ihchina.cn/news_1_details/10884.html
  Mentions Mazi Pit; republished material, not sufficient evidence to invent
  dates, geological attributes or Kengzai-specific claims.

## Reports

The XML files under `TestResults/experience-*.xml` are actual Unity test runner
reports. Earlier failed reports are intentionally retained. Use the newest
final report rather than treating successful editor exit as a test pass.
Rendered process and bilingual UI captures are under `TestResults/Experience`.
Visual assertions check differentiated pixels; screenshots must also be viewed.

Final verified runs (2026-10-15, Unity 6000.5.0f1):

- `TestResults/experience-all-editmode-verified.xml`: 236/236 passed.
- `TestResults/experience-playmode-verified.xml`: 25/25 passed. Filter:
  `MaterialSelectionNavigationTests;CraftSceneSmokeTests;SequentialScratchSceneFlowTests;OrderSceneFlowTests`.
- Process captures cover Chinese/English at 1080x1920, 1080x2400 and
  1080x2520. Selection, Design, Settlement and Order captures cover both
  languages at 1080x1920 and 1080x2400.
- Captures use a graphics-enabled RenderTexture and differentiated-pixel
  assertions, not `WaitForEndOfFrame`. Overlay cameras are configured for
  capture after module startup. Failed capture assertions still unload scenes.
- Actual screenshots were viewed, revealing and correcting duplicate/crossed
  progress frames, order title/icon overlap, settlement value/button overlap,
  a redundant preview frame, and the remaining Carving accuracy translation.
- These are targeted editor tests, not complete device/touch or per-design
  visual acceptance. Initial paths remain individually editable and require
  final art-direction review for all ten designs.

No APK was built. The entire requested plan is not complete: generated tool
sprites, a new settlement frame, and the two new location packages and their
authoritative historical verification remain outstanding as described above.

## Art Retry Update, 2026-10-16

The local sub2api Responses API successfully generated the ten requested art
files. Seven isolated assets were converted to verified RGBA cutouts. Prompts,
source images, hashes, processing details and the reviewed contact sheet are
under `Work/GeneratedArtRetry/`; see its README for the final file list.

The native tool still returned no accessible artifact, but direct API generation
worked, so sub2api was not modified or restarted. The earlier art-generation
blocker is resolved for file production, not for scene integration. Unity
references and new location enablement were not changed in this retry; tool
hotspots, historical verification and runtime integration remain outstanding.
