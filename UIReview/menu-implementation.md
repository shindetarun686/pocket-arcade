# Main-menu implementation review

Historical menu-only milestone. The later approved twenty-game gameplay rollout is tracked in [gameplay-implementation.md](gameplay-implementation.md); this document preserves the earlier menu scope and evidence.

18 November 2026. User approved the menu direction. This milestone changes the launcher only; setup, instructions, gameplay and results remain scheduled for later review. No original-app visual equivalence is certified.

## Implemented

- A compact dark header with a shape-rendered settings icon and visible label.
- Two-column portrait grid, adapting to four columns when the available menu viewport is short/wide. Rounded portrait cards retain the reviewed 624:800 art proportion.
- Full-card activation using the same twenty catalog callbacks. Catalog order and membership are unchanged.
- Twenty independently drawn Unity mesh illustrations, not imported APK textures. Numeric board glyphs are decorative examples, not saved-game previews.
- Visible scrollbar, UP/DOWN paging controls, increased wheel sensitivity, Page Up/Page Down/Home/End keys, selection visibility and saved menu scroll position on return.
- Menu-only semantic colors and reusable illustration/navigation/focus components. No gameplay palette was changed.

## Deliberate boundaries

The approved study included original banners for reference. This implementation instead uses independently authored Unity shapes: the illustrations are recognizably game-specific but are not pixel-identical original art. No original font or texture was added to `Assets/`.

The first menu prototype retains the existing bundled Unity legacy font. A TextMeshPro/font-asset migration and prefab-wide design-system migration are deferred rather than modifying every game screen or importing an unlicensed original font. The code-native menu components isolate the presentation changes for a later prefab migration.

The charcoal theme, exact spacing, column choices and typography are approved prototype decisions, not recovered original runtime measurements. An original launcher screenshot and short scroll recording are still required for matched-viewport visual comparison. No reference emulator was started.

In-game UI **will be revised in subsequent stages**, starting with Cross Sums and Matching Numbers, after the menu-only working preview is reviewed. Their rules, models, saved-data formats, scoring, AI, hints/lives behavior and game count are outside this visual milestone.

## Verification

- `Tests/Compile-WithoutEditor.ps1`: runtime and Editor scripts compile against the installed Unity assemblies.
- `Tests/Test-AllModels.ps1`: all six suites passed **1,508,632 assertions**. Current model hashes/results are retained in `Logs/models/results.json`.
- `Tests/Test-UnityUI.ps1`: twenty-module Unity Play Mode integration passed after correcting the new illustration component's CanvasRenderer requirement. Checks now include menu artwork count, adaptive grid columns, paging and final-game return position, plus existing game/control checks. The first failed run is retained in `Logs/menu-ui-first-failure.log`.
- Unity Search indexing still reports a separately identified Editor infrastructure exception in `Logs/unity-ui-integration.log`. The passing runtime checks do not mean an exception-free Editor startup or original-app parity.
- Refreshed Unity Web build succeeded. `Tests/Test-WebPreview.cjs` passed all twenty routes using actual canvas pointer input, visible paging controls, keyboard Home and return-position preservation. The 375 × 812 browser wrapper has no horizontal overflow. Results and screenshots are in `Logs/web-preview/`; inspected `launcher.png`, `launcher-small-phone.png`, `launcher-bottom.png` and `last-game.png`. No page/console errors were reported in this run; WebGL capability warnings remain in the retained console log. Route checks are not complete gameplay playthroughs, Android device tests or original-app comparisons.
- Local preview: `http://127.0.0.1:4174`. Reload an existing tab to replace the earlier menu. The older packaged Windows ZIP has not been rebuilt with this menu; native verification here is Editor Play Mode, not a refreshed Windows player package.

## UI/UX Pro Max application

The skill guided stable full-card targets, contrast-conscious per-card title colors, visible selection, scroll alternatives and back-state preservation. Its web/framework and generic marketing recommendations were not transplanted into Unity. The Sites workflow is local-only for serving/testing the Unity Web player; nothing is publicly deployed.
