# Gameplay UI audit — twenty playable modules

**Historical baseline:** the audit and proposal images below record the pre-change build. The user subsequently approved applying the direction to all twenty games. See [gameplay-implementation.md](gameplay-implementation.md) for the live implementation and verification status; baseline captures are intentionally preserved.

18 November 2026. **Audit and two presentation studies only. Unity gameplay, models, saves, rules and the playable build remain unchanged. No rollout is approved by this document.**

## Review first

- [Cross Sums: actual before / proposed after / APK reference](cross-sums-before-after.png)
- [Water Sort: actual before / proposed after / APK reference](water-sort-before-after.png)
- [All twenty actual gameplay screens](gameplay-contact-sheet.png)
- [Full visual review with individual screenshots](gameplay-review.html)

The after panels are **static presentation proposals**, not screenshots of implemented Unity changes, not original-game screens, and not replacement games. The playable Unity demo remains at http://127.0.0.1:4174. Original APK banners are shown beside the proposals to make the evidence boundary visible.

## Evidence and coverage

| Key | Inspected source | Establishes / limitation |
|---|---|---|
| C | [Catalog](../Assets/Scripts/PocketArcadeApp.Catalog.cs) | Exactly twenty registered executable modules, not the entire original app's catalog. |
| U | [Shared UI and first four games](../Assets/Scripts/PocketArcadeApp.cs): `BuildCanvas` line 99, `Clear` 124, `ShowNumberSums` 143, `ShowMatchingNumbers` 211, `ShowSlidingPuzzle` 292, `ShowMemory` 324, `Confirm` 398, `TopBar` 418 | Existing Unity presentation and callbacks. Source inspection, not original-app behavior evidence. |
| D | [Duel UI](../Assets/Scripts/PocketArcadeApp.DuelGames.cs): `ShowDuel` 16, `DuelThink` 187, `ShowDuelRules` 193 | Three games, mode/side/difficulty, piece graphics, statistics and turn/result presentation. |
| N | [Number-game UI](../Assets/Scripts/PocketArcadeApp.NumberGames.cs): `ShowSudoku` 32, `ShowMinesweeper` 100, `ShowNumberSlide` 172 | Three boards, inputs, HUDs and outcome conditions. |
| S | [Sort-game UI](../Assets/Scripts/PocketArcadeApp.SortGames.cs): `ShowColorSort` 20, `ShowDotsAndBoxes` 135 | Three object/edge games, selections, actions, status and confirmations. |
| W | [Word/sound UI](../Assets/Scripts/PocketArcadeApp.WordGames.cs): `ShowWordGuess` 20, `ShowHangman` 83, `ShowSoundMemory` 129, `Replay` 171 | Three games, letter/pad state, generated sound, timed playback and outcomes. |
| L | [Logic-puzzle UI](../Assets/Scripts/PocketArcadeApp.LogicPuzzles.cs): `ShowPointers` 34, `ShowMazePaint` 67, `ShowPetdoku` 122, `ShowShikaku` 151 | Four puzzle presentations, gestures and status. |
| V | [Capture manifest](gameplay-audit/capture-manifest.json), adjacent twenty opening screenshots plus two selected-state screenshots | Actual Unity Web captures at canvas approximately 518 × 922 CSS pixels, isolated browser context, 2026-11-18 06:33 UTC. All twenty pointer routes opened; no console/page errors. Source hashes recorded. Not complete playthroughs. |
| A | [Original visual evidence](../../analysis-input/reference/resources/ui-review/visual-evidence.json) and its six adjacent decoded PNGs | UnityPy 1.25.4 reference-only extraction. Cross Sums sprite `sharedassets1.assets:128`, Matching Numbers `:132`, Sudoku `:87`, Memory `:90`, Water Sort `:86`, Nuts and Bolts `:116`. Packaged banner art, **not gameplay screenshots**. Each PNG has its SHA-256 recorded. No original assets imported into Unity. |
| R | [Checked serialized UI configuration](../../analysis-input/reference/resources/validated-game-ui-config-header-checked-v2.json), [selected hierarchies](../../analysis-input/reference/resources/selected-ui-declarations.json), [catalog configuration](../../analysis-input/reference/resources/catalog-gameinfo-config.json) | Separately labeled external-parser static evidence. Cross Sums/Matching Numbers accent approximately `#02C1EF`; selected controller/HUD/layout declarations. Configuration is not proof of final runtime layout, reachability or animation. |
| P | [Saved REA evidence](../../analysis-input/reference/resources/resource-evidence.json), [resource inventory](../original-resource-inventory.md) | Original container provenance: APK parent `ev_3dc14df22757d4ea8526210d16b59a8082608904c13c8e6fbd07bb86fd41452e`, UnityFS parent `ev_e017be03614d694641a7b7678fb889688c81806df364c21e7fa899b8dc87badf`. REA container evidence and UnityPy object decoding are not interchangeable. Existing evidence reused; no duplicate REA investigation opened. |

Original `base.apk` SHA-256: `cb2e5f0bbf6fda5813d6a97244bbe62d6a7698f33df0e28f038330505bc6662a`. Original `data.unity3d`: `2415163cc945061e48740df166f05cb22745741b162cd4da83a3958b74b99615`. Original runtime gameplay, pause and results screenshots are absent. The emulator was not restarted.

## Shared current presentation

All twenty use runtime-created Unity **uGUI**, a 1080 × 1920 width-matched CanvasScaler, legacy `Text`/`LegacyRuntime.ttf`, explicit top-left placement and the same paper background. The title/back toolbar is shared. Most actions rebuild the screen with `Clear`; this loses presentation object continuity and makes continuous animation harder. No motion system should be added globally without separating view updates from callbacks. (U; corroborated by V.)

Common action buttons are flat `Image` + `Button` with text and built-in selectable tint feedback, optional generated tap audio and platform haptics. Many disabled board buttons get Unity's gray tint, making stationary puzzle pieces look washed out. The duel module explicitly preserves disc colors while disabled; other families need a presentation-state review. (U/D; V.)

There is **no dedicated pause/resume screen in these twenty module renderers**, and no displayed elapsed/countdown timer found in them. Back returns to the launcher; this must not be represented as equivalent to pausing timed callbacks. Destructive new/restart actions use shared confirmations. The duel rules dialog is an additional modal, not a pause feature. Adding a genuine pause mechanic would require a separate scope decision. (U/D/N/S/W/L.)

Win/loss/draw/completion feedback is generally inline text on the existing board. There is no common implemented result screen to reskin. Presentation-only outcome panels could mirror already-emitted conditions later, but must retain undo/retry availability and must not invent scores, currencies, levels or failure conditions. (U/D/N/S/W/L.)

## Per-game gameplay inventory and change candidates

Every row combines inspected presentation source with its matching V opening capture. End conditions and timings below are **source-observed**, not claims that every end state was played through. “Instant” means no dedicated visual interpolation was found in that module; shared selectable feedback still exists. All share the toolbar, paper background, confirmations and absence of a dedicated pause screen described above.

| Game / evidence | Board, tiles, cards or objects | Controls and HUD | Motion, effects and existing outcome | Assets/components needing visual work |
|---|---|---|---|---|
| Cross Sums / NumberSums — U:143, V `111_NUMBERSUMS` | 5 × 5 white square buttons; include = green; exclude replaces numeral with X; row/column current/target sums | Lives, contextual status; Hint, Undo, Check, New Puzzle | Instant marking. Solved/no-lives messages inline; Hint/Check disabled as applicable | Cyan theme; contiguous grid; target badges; dark numeral typography; inclusion ring and exclusion overlay that retain values. A/R support cyan and ring cues, not exact layout. |
| Matching Numbers — U:211, V `152_MATCHINGNUMBERS` | Six-column scrollable number grid; selected/hint fills; empty cleared cells | Score/status; Hint, Shuffle, Add, Undo, New Game; vertical scrolling | Instant match/shuffle/add; successful clear inline | Grid lines, selected/pair indicators, cleared-state treatment, scrolling boundary, clearer action hierarchy. A supports white/dark/cyan art, not changing six-column rules to the banner's depicted board. |
| Memory — U:324, V `49_MEMORY` | 4 × 4 number cards; question-mark backs; green/coral/mint states | Pairs/8, turns; New Game | Mismatch held **0.85 s**, then hides; no geometric flip. All-pairs completion inline | Card-front/back sprites, borders, shadows, optional visual flip that preserves the existing reveal lock and mismatch deadline. A shows plum field and yellow backs; exact face symbols unverified. |
| Sliding Puzzle — U:292, V `60_SLIDINGPUZZLE` | 4 × 4 numbered tiles with one blank; legal controls differentiated by disabled tint | Moves/status; Undo, New Puzzle | Instant relocation; solved message inline | Number tiles, recessed gap, board tray, distinction between piece appearance and disabled control state; optional slide interpolation. Original gameplay styling unknown. |
| Tic Tac Toe — D:16 kind 0, V `4_TRIS` | 3 × 3 white cells; red X / blue O; winning-cell fill | Turn/thinking; wins/draws; mode, side, CPU difficulty, rules; Undo, Restart/Play Again | **0.3 s** AI delay, not a mark animation; win/draw inline | Crisp vector marks, board strokes, winning-line presentation, player/status panels, common rules/confirmation skin. Original board theme unverified. |
| 4 in a row — D:16 kind 1, V `44_CONNECT4` | 7 × 6 white tile grid with procedural discs/empty holes | Same duel controls/totals; column tap input | Same AI delay; discs appear instantly, no fall; result inline | Board plate/holes, disc highlights/shadows, column focus and nonblocking drop effect tied to existing move result. Do not alter column hit behavior. |
| Reversi — D:16 kind 2, V `117_REVERSI` | 8 × 8 green grid, black/white discs, legal-move dots | Turn/pass/thinking; disc counts and match totals; duel controls | Same AI delay; instant flips; pass notice; win/draw inline | Board edge/grid, disc faces, legible legal-move dots and pass banner; optional flip effect without delaying or changing automatic pass. |
| Sudoku — N:32, V `59_SUDOKU` | 9 × 9 grid with 3 × 3 separators; givens/entries, small pencil marks, row/column selection and conflict fills | Difficulty/status; digits 1–9, Notes, Erase, Undo, New Easy/Medium/Hard | Instant entry/notes/conflict; solved text inline | Board separators, selectable cell/related-cell tokens, numeral hierarchy, note layout, number/control keypad. A supports blue/white/cyan visual cues. |
| Minesweeper — N:100, V `80_MINESWEEPER` | Variable-size square grid; covered/revealed cells; F flags and * mines; number colors | Mines/flags/mode; reveal/flag switch; New Easy/Medium/Hard | Instant reveal/chord; loss reveals mines; win/loss inline | Covered/revealed tile states, vector flag/mine icons, clue palette and explicit mode indicator. High-density 16 × 16 targets need sizing review, not unapproved rule changes. |
| Number Slide — N:172, V `73_2048` | 4 × 4 tray, value-colored panels and scaled numeral sizes | Score, best, status; arrows/swipe/keyboard; Undo, New Game | Instant move/merge/spawn; 2048 reached and no-moves messages; continue/undo remain possible | Tray/tile surfaces, value scale, score capsules, optional merge/spawn feedback. Preserve exact spawn/undo state and continuation behavior. |
| Water Sort — S:20, V `99_WATERSORT` | Six rectangular tube cards, four colored rectangular slots each, A–D labels; selected shell fill | Moves/source/destination/invalid notice; Undo, Restart, New Arrangement | Instant transfer; sorted inline, container input disabled on completion | Glass silhouette/outline, fluid masks, rim, highlights/shadow, selected-source ring and readable letter badges. A provides direct object-style cues, not transfer timing. Selected pilot. |
| Nuts and Bolts — S:20, V `118_RINGSORT` | Same container view family, gray spindle and rectangular nut strips with slot holes | Same sorting controls and moves/selection status | Instant top-nut relocation; sorted inline | Distinct hexagonal nut assets, metallic spindle/threads, depth/shadows, selected nut/bolt presentation. A shows this identity; do not merely reuse recolored tube art. |
| Dots and Boxes — S:135, V `57_DOTSBOXES` | 4 × 4 boxes, dots, thin edge Buttons; claimed boxes with player number/color | P1/CPU or P2 score/turn/result; opponent selector, Undo Turn, Restart | Immediate line/claim and CPU response loop; win/draw inline | Expand invisible edge hit regions without changing drawn geometry; crisp dots/edges, owner fills, turn indicator and claim feedback. No timing change to extra turns. |
| Word Guess — W:20, V `74_WORDLE` | Six rows × five letter cells; green/gold/gray feedback; QWERTY keyboard reflects best-known state | Status/validation/target reveal; Delete, Enter, New Word | Instant feedback; win/loss inline; keys disabled at end | Consistent letter tiles/keycaps; active-row focus; position-state indicators beyond color; optional reveal effect retaining existing submission validation. Original dictionary is not validated by a skin. |
| Hangman — W:83, V `76_HANGMAN` | Independently drawn line gallows; O glyph head, limbs; masked word, QWERTY buttons | Mistakes/6 or result/revealed word; New Word | Body parts appear instantly; win/loss inline, guessed keys disabled | Coherent vector illustration/stroke widths, word slots, key states, mistake display; retain six-error prototype rule. Original art/limit not certified. |
| Sound Memory — W:129, V `78_SIMON` | Four rectangular colored numbered pads | Round, watch/your-turn/input progress, completed-round result; Replay Pattern, New Game | **0.4 s** initial wait, **0.45 s** pad flash/tone, **0.2 s** gap. Input locked during playback; wrong pattern ends game | Pad geometry/depth, selected/pressed/disabled states, clear playback vs input indicator, non-color cues. Preserve tone association, session cancellation and playback timing. |
| Pointers — L:34, V `141_ARROWS` | Variable 4–8 square grid of ASCII direction glyphs; removed tile blends into page | Remaining count/error; Grid Size, Undo, Restart, New Puzzle | Instant remove/restore; all-cleared inline | Vector arrow symbols, board spacing, blocked/removed distinction; optional exit effect on successful removals only. No new collision or removal rules. |
| Maze Paint — L:67, V `125_AMAZE` | Square wall/floor grid, white/painted green floors, O-glyph ball | Painted/total, moves; directions/keyboard/swipe; Undo, Restart, New Puzzle | Instant wall-to-wall slide/paint; completion inline | Wall/floor surfaces, true ball sprite/mesh and track; optional model-path-driven visual travel; preserve input and painted cells. |
| Petdoku — L:122, V `154_QUEENS` | 5 × 5 colored regions, PET text and X marks, red conflicts | Rule/status; Undo, Restart, New Puzzle | Instant cycle/conflict highlight; completion inline | Pet icon instead of PET word, exclusion glyph, clear region boundaries and non-color conflict marker; retain exact mark cycle and region data. Original pet art unknown. |
| Shikaku — L:151, V `158_SHIKAKU` | 6 × 6 clue grid, corner selection, owned rectangles shown by pastel cell fills | Selection/error/completion status; Clear Selection, Undo, Restart, New Puzzle | Instant placement; solved inline | Continuous rectangle outlines/fills, clue badges, corner preview and selected state; retain two-corner interaction and overlap validation. |

## Two representative studies

### Cross Sums — number-grid family

Why: fixed board, row/column targets, three mark states, lives, help/undo/check and an existing solved/failure branch. It tests board readability and HUD/action styling without a new mechanic.

The study uses the **same captured twenty-five values**, selected top-left 6, column totals `6/29, 0/8, 0/3, 0/13, 0/7`, row totals `6/6, 0/16, 0/12, 0/9, 0/17`, Lives 3, and the existing actions. Source and capture are U/V; cyan identity, light targets and circle cue are A/R. Header shape, pale background, exact spacing, rounded controls and button hierarchy are **design choices**, not recovered original measurements. Do not adopt the banner's tilted composition as a functional board.

Proposed Unity assets/components: game-scoped theme data; nine-sliced target/control surfaces; grid/separator renderer; numeral Text styles; procedural ring/X overlays with `raycastTarget=false`; semantic selected/excluded/error state. Keep current sum computation, mark cycle, life decrement, hint, undo, saves and callbacks. An exclusion overlay should preserve the original displayed value rather than turning it into a different number.

### Water Sort — object-rendering family

Why: unlike a numeral board, this requires silhouettes, clipping, depth, selectable empty containers and a clear source/destination state. This pilot exposes graphics needs that a grid-only pair would miss.

The study keeps six tubes, four slots, Moves 0, selected Tube 1 and the exact captured **top-to-bottom** contents: `B D B D`; empty; empty; `D B D B`; `C A C A`; `A C A C`. All current actions remain; Undo is disabled. Background/plum and glass/fluid cues come from A. Tube spacing, outline highlight, label badges and toolbar/button composition are provisional. The banner's tilted pouring tube is not proof of a required runtime animation.

Proposed Unity assets/components: independent glass rim/body/highlight meshes or sprites; a tube-shaped `Mask`/stencil view; fluid-band children clipped inside that body; selected-source outline; A/B/C/D labels with backing. Keep full original container Button hit regions even where the graphic narrows. Decorations must not consume input. No fluid simulation, new physics or 3D mechanic is needed. Keep container count/capacity, seed, transfer amount, top-color matching, undo/restart and saves unchanged.

## Shared component/asset work after pilot approval

1. **Game-scoped tokens and backgrounds.** Avoid changing global `Background`/`Purple` and accidentally restyling all twenty. Separate page/board/tile/control/HUD state tokens. Use each game's verified references; leave unknown palettes provisional.
2. **Readable type and states.** Use an independently licensed font if a font migration is approved; exact original font assignment and rights are unknown. Do not import packaged fonts. Audit normal text at 4.5:1 and meaningful controls at 3:1. Keep numerals, color letters, player numbers and selection/conflict shapes; color alone is insufficient.
3. **Unity-compatible views.** Continue uGUI Canvas, RectTransform, Image, Button, Text, ScrollRect and lightweight custom `Graphic`/mesh or nine-sliced sprites. No React/CSS controls in the actual game. HTML/SVG here is only the review artifact. No Unity stack dataset exists in UI/UX Pro Max.
4. **Sizing and navigation.** Separate decorative size from hit region. Check effective Android 48dp targets after Canvas scaling, not 48 Unity units. Verify dense grids/keyboard/edge controls, notch and gesture insets, short/tall portrait and PC preview. Update safe-area layout on resize in an approved UI pass; the present safe area is initialized once.
5. **Motion only where it helps.** The skill's `game feedback motion --domain ux` lookup emphasized reduced/excessive motion. Use short, interruptible presentation effects with reduced-motion alternatives. Preserve Memory, Sound Memory and AI timing; do not turn effects into model delays. A future view refresh should preserve keyed objects rather than destroying them every move, but that is a scoped UI refactor, not permission to change rules.
6. **Outcomes/overlays.** Audit existing conditions and allowed post-result actions first. Skin confirmation and rules panels separately. Capture an actual reference before matching a result panel. Do not silently add pause, rewards, levels, timer, advertisements or currencies.

## Rollout gate and regression plan

**Await approval.** Recommended next approval is the visual direction of these two studies and implementation of **only those two live Unity skins**. This does not authorize all-twenty rollout. After the two live skins have been compared and accepted, explicitly approve the remaining families with per-game references/difference lists.

For each live pilot: baseline/after captures at identical viewport and fixed seed/state; exercise normal/selected/excluded/invalid/help/undo/restart-confirmation and existing terminal states. Keep model/save/catalog interfaces unchanged. Rerun the existing model suite, Unity UI checks and twenty-route Web checks; then test interaction at phone sizes and PC. Verify no transparent decoration intercepts input, no clipping, stable disabled/pressed/focus states, return navigation and persistence. Screenshot similarity alone does not certify rule or original-app parity.

Current verification: [review checks](gameplay-review-checks.json) confirms twenty figures, all review images loaded, two rendered comparisons, no review page errors, and unchanged source hashes since capture. Capture routing succeeded for twenty games with no page/console errors. No Unity source edits were made, so no new Unity build or model test run is claimed.

## What could not be determined

- Exact original gameplay layout, active/default theme, typography assignment, icon geometry, board materials, pause/result screens, transitions and responsive rules: no original runtime captures are available.
- Per-game original object styles for fourteen modules beyond the six decoded banners. Their local Unity interfaces are inventoried, but no visual parity conclusion is made for them. Even the six banners are not complete screen references.
- Whether stored original animation/config values are active in a particular mode. For example, NumberSums wrong-action/highlight/auto-win and MatchingNumbers bump/shuffle declarations are static settings, not measured live timing; they were not adopted as prototype rules.
- All current win/loss branches and dialog layouts in rendered terminal states: this pass captured opening states and two selected states, and inspected outcome source paths; it did not solve/play through every game.
- Accessibility certification, Android physical target sizes, screen-reader behavior, performance of future masks/effects, font redistribution rights, original game-logic parity, and full-app completion. None is established by this audit.

Useful reference input next: original Cross Sums and Water Sort screenshots/short recordings covering normal, selected, invalid, help/settings, win and loss where supported; include app version, screen size and desired theme. User-provided captures are sufficient; no emulator restart is necessary.
