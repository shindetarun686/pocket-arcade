# Original-reference evidence audit — 21 November 2026

## Result and scope

There is usable original-app evidence in this workspace. It supports replacing invented launcher art with the actual packaged poster references, matching the recorded launcher/settings layout, and improving Water Sort against recorded gameplay. It does **not** establish exact gameplay-screen or animation parity for all twenty games.

This audit checked repository documentation, relevant Unity and React presentation sources, reference JSON structures/manifests, image paths and selected hashes. Searches excluded dependency/cache/build internals (`node_modules`, Unity `Library`, `Temp`, `obj`, tool environments, `.git`, backup copies and generated build contents). The APK was hash-checked, not exhaustively semantically decoded again. “All files” here means a targeted evidence search across the project, not a claim that every binary byte or dependency file was read.

Current scope is the **twenty existing games only**. Preserve working models, saves, input and current v0.4 animation infrastructure. Historical design instructions inside [CLAUDE.md](../../CLAUDE.md) and old design briefs are project history; the user's newer request to follow original references supersedes their independent-dark-theme direction. No original source code is needed or copied.

## Trustworthy original references

| Evidence | Where | What it establishes / boundary |
|---|---|---|
| Original packaged APK | `base.apk` at workspace root | Original artifact identity. SHA-256 `cb2e5f0bbf6fda5813d6a97244bbe62d6a7698f33df0e28f038330505bc6662a`. Packaging metadata declares `com.JindoBlu.OfflineGames`, version 3.16.1/code 3418; not a verified identity for the recorded installation. |
| Saved REA inventory | [resource-evidence.json](../../analysis-input/reference/resources/resource-evidence.json) | Hash-linked APK and UnityFS container inventory. REA inventory is not a decoded Unity object hierarchy or runtime screenshot. |
| Original Unity data bundle | `analysis-input/reference/resources/data.unity3d` | Unity 2022.3.62f3, UnityFS format 8. SHA-256 `2415163cc945061e48740df166f05cb22745741b162cd4da83a3958b74b99615`. Contains original serialized resources and streamed image data. |
| Checked catalog declarations | [catalog-gameinfo-config.json](../../analysis-input/reference/resources/catalog-gameinfo-config.json) | All 71 GameInfo objects pass the recorded strict length/header/reference checks. Includes exact titles, per-game accent declarations and resolved poster sprite references for all twenty games. Not proof of live availability, final gameplay colors or rules. |
| Checked selected UI configuration | [validated-game-ui-config-header-checked-v2.json](../../analysis-input/reference/resources/validated-game-ui-config-header-checked-v2.json) | Accepted 57-object static pass, including Cross Sums and Matching Numbers controls, layouts and timing defaults. Earlier length-only/canonical files are rejected or superseded, not equivalent evidence. |
| Selected hierarchy and lookup declarations | [selected-ui-declarations.json](../../analysis-input/reference/resources/selected-ui-declarations.json), [selected-resource-links.json](../../analysis-input/reference/resources/selected-resource-links.json), [unity-declarations.json](../../analysis-input/reference/resources/unity-declarations.json) | Source object ownership, native transforms, resource references and scene declarations. Runtime scripts/layout can change final geometry. |
| Six already decoded original banners | [visual-evidence.json](../../analysis-input/reference/resources/ui-review/visual-evidence.json) and adjacent PNGs | Actual decoded 624×800 original artwork for Cross Sums, Matching Numbers, Sudoku, Memory, Water Sort and Nuts and Bolts. Source member/path IDs and output hashes retained. These are posters, **not gameplay screenshots**. |
| User-supplied original-app recording | `C:\Users\shind\Downloads\Screen_Recording_20261120_114731.mp4` | 720×1612 portrait, 1,485 decoded frames, last timestamp 66.340 s. SHA-256 `3558c2b3de82707cc7a85412d79a0f36ac3dc382a8d61b270894e803fe70d5b6`. Direct rendered reference for launcher, settings and Water Sort; installed version remains unverified. |
| Authoritative recording extraction | [timeline/manifest.json](original-recording-20261120/timeline/manifest.json), [recording review](original-recording-review.md) | Sequentially decoded, actual-timestamped frames. Prefer `timeline/` over preliminary parent-folder random-seek frames, which have timestamp drift. Two-second samples omit much intermediate motion. |

REA provenance and the independently decoded UnityPy evidence are intentionally distinguished. The external parser exported artwork, not original source code.

### Recovery and implementation added during this pass

All twenty posters have now been recovered successfully using the exact checked GameInfo sprite pointers, with no missing, ambiguous or failed exports. See [the source-bound manifest](../../analysis-input/reference/resources/original-posters-20261121/manifest.json) and [visual inspection notes](../../analysis-input/reference/resources/original-posters-20261121/visual-inspection.md). Newly encoded PNGs retain the original decoded 624x800 pixels and transparent corners. A recovered Brother1816 Black font is also hash-linked there; extraction does not establish redistribution rights.

The original control assets and Water Sort bottle ownership have also been resolved: [water UI manifest](../../analysis-input/reference/resources/water-ui-bindings-20261121/manifest.json), [binding/inspection notes](../../analysis-input/reference/resources/water-ui-bindings-20261121/inspection-notes.md) and [icon alpha/material checks](../../analysis-input/reference/resources/water-ui-bindings-20261121/icon-channel-checks.json). Four verified control assets (Undo, Hint, RestartIcon, PowerButtonFrame) are imported. Bottle outline/mask references are retained as evidence; the current liquid/glass mesh remains independently implemented. The absence of a recovered back-button sprite is not filled with an invented source claim.

[Dense sequential pour frames](original-recording-20261120/pour-motion-20261121/manifest.json) now cover two motion windows in the supplied recording. The first shows travel/tilt around 50.17-50.46s, visible orange pouring around 50.46-50.63s and return through 51.22s. These approximate recording timings, not engine telemetry, guide the new view-only transfer with a visible stream, fractional drainage/filling and gravity-horizontal liquid interfaces. Other nineteen games' animation reference remains unavailable.

These additions supersede the **at-audit-start** six-poster/low-frequency-motion coverage below. Implementation and fresh playable captures are tracked in [reference-implementation-20261121.md](reference-implementation-20261121.md).

## What can be matched immediately

### Launcher and settings

Original frames [12.02 s](original-recording-20261120/timeline/frame-012.02s.png), [28.00 s](original-recording-20261120/timeline/frame-028.00s.png), [34.01 s](original-recording-20261120/timeline/frame-034.01s.png) and [36.05 s](original-recording-20261120/timeline/frame-036.05s.png) establish:

- White header, small muted-pink navigation icon, warm divider and warm cream scrolling surface (sample approximately `#FEF2E6`). No large centered launcher app title in the recorded states.
- Two columns of tall rounded cards, thick white frames, upper-left titles/underlines and full-card illustrated artwork. Retain only the twenty functioning routes; do not create missing original games or inert promotional cards.
- Recorded top order begins Nuts and Bolts/Petdoku, Snakes/Pointers, Maze Paint/Shikaku, Matching Numbers/Color Blocks. Unsupported cards must be filtered, not added.
- Settings use warm surfaces, dark labels, pink slider tracks and purple thumbs. Only implement controls with corresponding working functionality; the screenshot alone does not justify fake ads/language/FPS controls.

### Water Sort

Frames [48.05 s](original-recording-20261120/timeline/frame-048.05s.png), [50.05 s](original-recording-20261120/timeline/frame-050.05s.png), [60.01 s](original-recording-20261120/timeline/frame-060.01s.png) and [64.05 s](original-recording-20261120/timeline/frame-064.05s.png) establish:

- Dark plum page (sample approximately `#29203A`), circular white back/restart controls, small MEDIUM pill and Level 1 heading.
- Six liquid colors; eight usable tubes plus a locked ninth; four tubes in the first row and five positions in the second. This recorded content differs from some current difficulty configurations. Do not silently change models or relabel an Easy board as Medium.
- Narrow flared glass rims, pale-lilac outlines, rounded bottoms, side reflections, selected-tube lift and actual transfer between tubes.
- Large gold Undo/Hint controls near the bottom corners; hint badge changes from 2 to 1. Locked spare-tube plus/reward-video graphic is visible, but its underlying reward flow is unverified.
- Denser sequential frame extraction is required before claiming measured original pour duration, tilt curve, stream behavior or liquid-surface motion. The current two-second samples cannot establish these timings.

## Twenty-game static and visual coverage

All sprite IDs below are resolved `.gameIcon` targets in the checked catalog, not inferred solely from a `Banner_` name. `S1` means `sharedassets1.assets`; `R` means `resources.assets`. Accent is the stored GameInfo accent, **not a complete gameplay palette**. At audit start only six original posters had already been decoded; remaining references are available for source-bound extraction.

| Existing game / ID | Original poster target | Stored accent | Already decoded original poster | Original gameplay pixels |
|---|---|---|---|---|
| Cross Sums — `111_NUMBERSUMS` | S1:128 | `#02C1EF` | Yes | None; selected checked UI/configuration exists |
| Matching Numbers — `152_MATCHINGNUMBERS` | S1:132 | `#02C1EF` | Yes | None; selected checked UI/configuration exists |
| Memory — `49_MEMORY` | S1:90 | `#4E343C` | Yes | None |
| Sliding Puzzle — `60_SLIDINGPUZZLE` | S1:83 | `#325873` | No | None |
| Tic Tac Toe — `4_TRIS` | S1:133 | `#10A8CF` | No | None |
| 4 in a row — `44_CONNECT4` | S1:118 | `#325873` | No | None |
| Reversi — `117_REVERSI` | S1:75 | `#325873` | No | None |
| Sudoku — `59_SUDOKU` | S1:87 | `#17A3EF` | Yes | None |
| Minesweeper — `80_MINESWEEPER` | S1:72 | `#424952` | No | None |
| Number Slide — `73_2048` | R:5919 | `#7D5360` | No | None |
| Water Sort — `99_WATERSORT` | S1:86 | `#483452` | Yes | User recording, approximately 48–66 s |
| Nuts and Bolts — `118_RINGSORT` | S1:116 | `#483452` | Yes | None; lower-confidence historical flow report only |
| Dots and Boxes — `57_DOTSBOXES` | S1:93 | `#935B97` | No | None |
| Word Guess — `74_WORDLE` | S1:91 | `#FFBF2F` | No | None |
| Hangman — `76_HANGMAN` | S1:110 | `#E1310D` | No | None |
| Sound Memory — `78_SIMON` | S1:131 | `#325873` | No | None |
| Pointers — `141_ARROWS` | S1:121 | `#17B2B7` | No | None |
| Maze Paint — `125_AMAZE` | S1:73 | `#E12F67` | No | None |
| Petdoku — `154_QUEENS` | S1:123 | `#925B5A` | No | None |
| Shikaku — `158_SHIKAKU` | S1:122 | `#876B52` | No | None |

Selected static animation values can inform, but not certify, presentation: Cross Sums wrong-tap delay 0.75 s, highlight pulse 0.5 s, auto-win pre-delay about 1.4 s and duration about 0.8 s; Matching Numbers add-button bump about 1.15 scale with 0.12/0.16 s settings, shuffle move duration about 0.6 s and variance about 0.3 s. See the checked `-v2` JSON and [resource inventory](../original-resource-inventory.md) for exact source objects and limitations.

The font inventory names `15-Brother1816-Black`, CJK NotoSans variants, `PerfectDOSVGA437` and `LiberationSans`. Names establish packaged candidates, not their assignment to every text element or font redistribution rights. The current Lilita/Baloo resources are not proof of original typography.

## Do not mistake these for original evidence

| Files | Actual identity |
|---|---|
| `UIReview/gameplay-audit/`, `gameplay-implemented/`, `gameplay-final/`, `gameplay-delivery/`, `screenshots-0.2.0/`, `screenshots-0.3.0-preview/`, `video-review-demo/` | Captures of our Unity implementation. Useful before/after baselines and regression evidence, not screenshots from the original app. |
| `UIReview/*-after.png`, `*-before-after.png`, `main-menu-concept.*`, `gameplay-review.html` | Static design studies or composites. Original banner panels inside composites do not turn proposed gameplay panels into original screenshots. |
| `UIReview/approval-2026-11-21/*.png` | Original recording frame versus an older actual Unity capture, with mismatch annotations. Not a capture of a newly completed matched build. |
| `Assets/Resources/Posters/`, `PocketArcadeReact/public/posters/`, `backups/posters-3d/` | Existing recreation poster artwork, not the decoded original banner set. Example: Water Sort in current Unity and React folders shares SHA-256 `bd98ad83713d664fb3c7ca990803ebd91cacb52435c21a612b69d7e4958d1c3c`; decoded original Water poster is `1c6b749f5d80fe1d4dfb12336b01a22e7951603cca361c11a1fe0cab35b97230`. |
| `PocketArcadeReact/src/` | Separate playable React implementation with its own dark theme and motion. It contains no additional original-app captures or evidence manifest. Its copied recreation posters do not resolve the original-art mismatch. |
| [original-vs-pocketarcade.md](original-vs-pocketarcade.md) | Historical report claiming an original-app run via 32-bit ARM translation on an Android 11 emulator. It reports lobby/favorite/sort flow differences, but supplies no original screenshot links, device/ADB commands, capture manifest, installed APK hash or reproducible emulator path. Treat as a reported observation, not independently reverified visual evidence. It does **not** document a successful BlueStacks connection. |

Historical statements in [original-app-parity.md](../original-app-parity.md), [gameplay-audit.md](gameplay-audit.md) and [rea-ui-parity-plan.md](rea-ui-parity-plan.md) that no original screenshots are available are superseded only for the recording's launcher/settings/Water Sort coverage. Their unknowns for the other nineteen games still matter.

## Current implementation to preserve

[ux-animation-pass.md](ux-animation-pass.md) documents v0.4 choreography for all twenty games. [PocketArcadeApp.Motion.cs](../Assets/Scripts/PocketArcadeApp.Motion.cs) currently implements animate-then-redraw, reduced-motion handling and session/ticket cancellation. Do not replace these working games with static mockups or overwrite newer models with historical prototype versions.

The normal Unity launcher and isolated `POCKET_ARCADE_VIDEO_REVIEW` launcher are separate render paths. The latter follows the recorded warm layout but still uses procedural art. An improvement only behind that define does not automatically reach the normal APK. Likewise, React-only changes do not update the Unity APK.

Existing Unity APK checked during this audit: `Builds/AndroidPreview/PocketArcadeOffline-Preview-universal.apk`, 61,288,847 bytes, SHA-256 `c9d11ede93486ad95d9ce53125a00004bde694f22f188affd97f3ccd927218bc`. This hash identifies the current stored artifact, not a newly rebuilt or visually certified APK. User-reported successful installation is not automated physical-device verification.

## Still not determined

- Original gameplay layouts, objects, active themes, complete palettes, transitions and animation curves for the other nineteen games.
- Original setup/instructions, pause, win/lose, results and next-level layouts for any complete flow; the video does not show these states.
- Exact installed version in the video and whether its art/configuration equals the packaged 3.16.1 artifacts.
- Which static declarations are modified or selected at runtime; exact mode-to-content mapping, puzzle data, hint costs, reward behavior and complete scoring/rule parity.
- Original typography assignment, font rights, audio timing, physical-device performance and responsive/safe-area behavior across devices.
- Pixel-exact equivalence of any current build. Shared controls can be evidence-led, but Water Sort cannot serve as a substitute reference for every game.

No emulator was started and no original app interaction was performed by this audit. Source-linked poster extraction and actual playable before/after captures should be added as their own evidence, without relabeling existing studies as completed gameplay parity.
