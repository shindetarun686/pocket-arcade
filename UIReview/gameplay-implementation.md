# Twenty-game gameplay UI implementation

18 November 2026. User approved the Cross Sums / Water Sort design direction and requested rollout to all twenty existing games. This is a presentation update to independent prototypes, **not certification of an exact original-app clone**. No additional games, rules, modes, timers, rewards or pause mechanics were added.

## Implementation

Unity runtime uGUI only: game-scoped palettes, nine-sliced surfaces, generated decorative meshes, masks, text, buttons and existing scroll views. No HTML game replacement, imported APK artwork/font, external UI package or image-generation asset is used. Existing launcher artwork supplies provisional identity colors for modules without a gameplay reference.

| Module | Actual presentation changes |
|---|---|
| Cross Sums | Cyan header/page, target badges, contiguous white grid, readable values retained under include/exclude state, inclusion ring and small exclusion cross. Same lives/check/hint/undo behavior. |
| Matching Numbers | Cyan identity, contiguous scrolling grid, pale selected/hinted cells with borders, clear empty cells. Same six-column board and existing actions. |
| Memory | Plum page, yellow card backs, white/cream number faces, border and depth. Same numeric pairs and 0.85-second mismatch behavior. |
| Sliding Puzzle | Teal rounded number tiles, recessed gap color, shadows; readonly pieces retain their colors. Same legal moves/undo. |
| Tic Tac Toe | Lavender identity, drawn X/O marks, defined board and existing win-cell highlights. Same turns, AI and results. |
| 4 in a row | Blue board plate, pale holes, colored discs with highlight rings. Same column controls and drop results; no added animation delay. |
| Reversi | Green board with dimensional surround, highlighted black/white discs and legal-move dots. Same flips, pass and end conditions. |
| Sudoku | Blue identity, crisp grid, dark entered numbers, selected border and conflict-cross cue. Same givens, notes, erase, undo and difficulty controls. |
| Minesweeper | Slate identity, differentiated tile surfaces, drawn flag/mine symbols, higher-contrast clues. Same reveal/flag/chord behavior. |
| Number Slide | Rounded tray and value tiles, shadows and contrast-selected numeral colors. Same score/best/merge/spawn/swipe/undo behavior. |
| Water Sort | Plum page; six outlined glass silhouettes; masked fluid bands, highlights, selected-source outline/marker and contrast-backed A–D labels. Same container buttons, amounts, capacity and undo. |
| Nuts and Bolts | Dark-plum page, threaded silver spindles, independently drawn hex nuts with highlights and A–D badges. Same one-nut transfers. |
| Dots and Boxes | Blue identity, round dots, clearer edges and owner fills. Invisible edge hit regions enlarged while drawn line geometry stays fixed. Same box capture/extra turns/CPU/undo. |
| Word Guess | Green identity, rounded letter tiles/keycaps, active-row border, contrast-adjusted feedback colors. Same offline dictionary, duplicate-letter handling and submission. |
| Hangman | Lavender identity, consistent vector gallows/head/limbs, purple word text, distinct guessed/unavailable keys. Same word and six-mistake limit. |
| Sound Memory | Dark page, framed/depth-treated pads, contrast-aware numeral labels. Same generated tones, playback sequence/timing and input lock. |
| Pointers | Terracotta identity, drawn direction arrows instead of font-dependent visible symbols, clean removed state. Same removal checks and grid sizes. |
| Maze Paint | Blue walls, cyan painted path, independently drawn circular ball/highlight. Same walls, slide endpoints, controls, painted cells and undo. |
| Petdoku | Purple identity, drawn pet faces and exclusions, contiguous region fills with boundary strokes and a non-color conflict border. Same mark cycle and constraints. |
| Shikaku | Teal identity, clearer clue/owned-cell colors, outer boundaries on placed rectangles and a corner-selection border. Same two-corner selection, rectangle validation and undo. |

Shared action/confirmation/rules surfaces are rounded and themed, with contrast-selected text and visible keyboard selection outlines. Board pieces retain their appearance when readonly, while action buttons keep a visibly muted disabled state. Decorative meshes have raycasts disabled. Existing inline completion/win/loss/draw messages remain inline; no invented result or pause system was added. No new animation is required for model correctness; existing timing was retained.

## Scope protection and evidence

- All seven `*Models.cs` files, `SaveStore.cs` and `PocketArcadeApp.Catalog.cs` hash-match the recorded pre-change capture manifest. Callback bodies and save keys/formats were retained.
- Model regression run: **1,508,632 assertions passed**, recorded in `Logs/models/results.json`. These tests verify the independent implementations, not their equivalence to the original APK.
- The compile-only check passed after fixing one conditional Color/Color32 type error. Subsequent complete compilation is checked through the actual Unity Editor run.
- Unity Play Mode UI checks passed for all twenty skins, including six tube masks/glass views, sixteen nut objects, non-intercepting decorations, existing tested actions, confirmation/cancel, settings and return navigation. The repeated run after visual QA fixes also passed. Unity Search raised a separately recorded Editor startup indexing exception; this is not an error-free Editor startup. See `Logs/unity-ui-integration.log`.
- First Web build and twenty-route capture passed with no page/console errors. Visual inspection identified excessive corner rounding inherited from the launcher; gameplay now has a separate smaller-radius primitive. Dark-screen notice/error contrast and vessel/back focus were also adjusted. A subsequent review restored Petdoku's fine grid within regions and strengthened Shikaku's grid backing. The delivery Web build succeeded at **2026-11-18T07:34:15.3661753Z** (50,150,195 bytes, development preview, original parity false). Delivery browser rechecks and captures are recorded below.

## UI/UX Pro Max influence

Applied the existing approved direction instead of generating a new palette/system. A focused `disabled selected states --domain ux` lookup supported explicit disabled and interaction feedback. Readability, semantic state cues, stable hit geometry and nonblocking visual treatment informed the implementation. Unity is not a supported skill stack dataset; all actual implementation uses the inspected uGUI project APIs.

## Remaining limits

Original runtime gameplay, pause and results captures are still missing. Six decoded APK banners support identity/object cues, not exact screen geometry. Fourteen other skins are provisional family treatments. Legacy font, fixed portrait-centric layouts, full screen-reader support, physical Android target sizes, dynamic type and exhaustive terminal-state playthroughs remain unverified. Thin Dots and Boxes edges have larger hit regions, but dense grids cannot be claimed to meet 48dp on every phone without device review. Old Windows artifacts are not refreshed by the browser build. No APK or full-clone approval is implied.
