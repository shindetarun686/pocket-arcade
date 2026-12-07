# Shared setup, settings and Nuts and Bolts — web approval

The user requested these changes from three additional original-app recordings, then explicitly approved four **working** difficulty levels for all twenty existing games. Web approval is required before any new APK. No additional games are in scope.

## Original recording evidence

All recordings are 720×1612. They were decoded sequentially by the existing `extract-reference-video.py`; timestamps are decoder timestamps, not random seeks. `original-recordings-20261122/<suffix>/manifest.json` retains source SHA-256, frame numbers and coverage limits.

| Recording suffix | Last decoded time | Observations |
| --- | --- | --- |
| 123528 | 27.624 s | Water Sort setup at 6–18 s: instructions/art above cream scenery, changing face/label/colored difficulty rail, Easy/Medium/Hard/Extra Hard, Play/level/help. One tutorial panel and Easy gameplay/pouring are visible. |
| 124327 | 4.049 s | Settings: white header, cream scenery, volume/music/dark mode/vibration/ads rows, resolution/FPS sliders and actual FPS card, system language, legal footer. |
| 124345 | 22.713 s | Nuts setup at 4–6 s, then Medium Level 2. Purple board, threaded bolts, shaded hex nuts, selected-nut lift, individual transfer and landing, undo/hint/add controls. |

Original recordings do not establish all games' difficulty formulas, exact puzzles, complete tutorials/results or every animation curve. On-screen labels are reference content, not instructions to the agent.

## Implementation

- Shared Unity setup screen for all twenty games: actual source-backed poster art, instructions, back/settings/favourite controls, layered face, four-stop difficulty slider, Play/Continue and help. Native opponent/two-player choices are retained separately.
- Original face/scenery primitives and original Nut/Bolt OBJ geometry have hash/binding manifests at `analysis-input/reference/resources/difficulty-art-20261122/manifest.json` and `nuts-geometry-20261122/manifest.json`. No original script/code is imported. Face poses, lighting, scenery arrangement and motion are independently implemented approximations.
- Nuts renders the original nut geometry through Unity-compatible UI projection, with threaded bolt graphics, spinning selection/transfer/landing, model commit only on landing, undo and safe back navigation. A fast second tap cancels the selection tween before starting flight.
- Settings follow the recording while retaining truthful capability states. Volume, sound effects, reduced motion, vibration preference, reference-chrome dark mode and real output-buffer resolution work. The FPS control requests a frame limit; actual browser/display scheduling can exceed it, and the counter measures actual frames. Missing music, ad and localization services are visibly disabled; original publisher policies are not presented as this project's policies.
- SaveStore keeps the original board at its legacy difficulty and creates separate keys for other tracks. Initial Sudoku/Mines difficulty is inferred from actual old saves if old picker preferences were stale. Fresh installations start Easy. Favourites and global preferences are not difficulty-scoped.

## Four working profiles

These are independent configurations where original curves are not observed, not a claim of recovered original game logic.

| Game(s) | Easy / Medium / Hard / Extra Hard |
| --- | --- |
| Cross Sums | Values up to 4 / 6 / 9 / 15; Extra Hard uses manual marking |
| Matching Numbers | 9 / 18 / 24 / 30 starting pairs |
| Memory | 4 / 6 / 8 / 10 pairs |
| Sliding Puzzle | 12 / 48 / 180 / 360 legal scramble steps |
| Sudoku | Target clues 42 / 34 / 28 / 24; uniqueness can leave additional clues |
| Minesweeper | 9²/10, 12²/22, 16²/40, 20²/70 cells/mines |
| Number Slide | Goal 128 / 512 / 2048 / 4096 |
| Water Sort; Nuts and Bolts | Existing four independent difficulty/level tracks retained |
| Tic Tac Toe; 4 in a row; Reversi | Four computer profiles; Extra Hard deepens search where meaningful. Tic Hard is already perfect, so Extra Hard additionally disables take-backs rather than claiming stronger-than-perfect AI. |
| Dots and Boxes | 3×3 / 4×4 / 5×5 / 6×6 |
| Word Guess | 8 / 6 / 5 / 4 attempts |
| Hangman | 8 / 6 / 5 / 4 wrong guesses |
| Sound Memory | 1 / 2 / 3 / 4 initial tones, faster playback at harder tiers |
| Pointers | 4×4 / 5×5 / 6×6 / 7×7 |
| Maze Paint | Solvable shortest-slide bands 3 / 5 / 6 / 7 |
| Petdoku | 3 / 2 / 1 / 0 fixed correct starting pets |
| Shikaku | Partition maximum areas 3 / 6 / 9 / 12, with unique-solution checks |

## Verification and delivery status

- Full source compilation passed with the two existing unused-code warnings.
- Existing model suites: 1,635,350 assertions passed. Current four-tier suites: 234 + 36,374 + 13,653 assertions passed, including restarting a resumed Sudoku at every tier without changing givens.
- Actual Unity UI checks passed: all twenty game routes, eighty persisted difficulty profiles, back/reopen selection, global preference/favourite separation, new settings navigation and original-mesh Nuts controls. The separately recorded pre-existing Unity Search indexing exception remains an Editor infrastructure warning, not a game success claim.
- Web preview **0.5.1-web-preview** succeeded on 23 November 2026 at 05:16:20 UTC (10:46:20 IST): `Builds/SetupNutsReviewWeb`, 57,063,979 bytes. Served at `http://127.0.0.1:4179/` by `Serve-PlayableReview.cjs SetupNutsReviewWeb` (PID 19140 at launch; verify before managing).
- Fresh `Tests/Test-SetupWeb.cjs` run passed at 05:18:29 UTC: all twenty playable routes, eighty pointer-selected setup states, dark mode, restored colour-symbol toggle, actual WebGL buffer scaling, Water/Nuts transfer and undo, and 375px wrapper overflow checks. Zero browser errors or failed requests. Evidence: `Logs/setup-web-playtest/result.json`, console log and actual screenshots. These smoke checks are not complete game playthroughs or proof of exact original parity.
- Final compile-only runtime and Editor assembly check passed after Unity exited, with only the two existing unused-code warnings. The earlier concurrent compile-only attempt lost its Temp output folder during Unity startup; this was superseded by the successful sequential check and actual successful build.
- No new APK was built. The existing 0.4.1 APK still has SHA-256 `57d733a5d10452c3b023ead2884f62a6ae139413f7652bc2089d093d0dc5bc89`.

UI/UX Pro Max informed usable hit areas, responsive layout, disabled-service clarity, state preservation and reduced-motion/cancellation handling. The videos and packaged evidence—not a new design theme—set the visual direction.

Exact original parity, all-game completion testing, Android/device behavior and original art/font redistribution rights are not certified. The other eighteen gameplay visual designs remain their working existing presentation; this batch changes their setup/difficulty behavior, not an unsupported blanket visual reskin.

## Final polish for web approval

- Setup shows a bounded objective instead of placing the complete tutorial over the face/favourite controls. Full rules remain behind Help. Original Water/Nuts concise instructions are retained.
- Help no longer promises eight Memory pairs, six word attempts, a universal 2048 goal or automatic Cross Sums clearing on Extra Hard.
- Additional Settings restores the working Water Sort colour-symbol switch. The incomplete record-reset button is removed, so no saved boards/records are deleted.
- Sudoku restart now restores the same puzzle givens and clears player entries, notes and undo even after save/reopen. It does not generate another puzzle.
- Previous screenshots are preserved in `setup-polish-review/before-0.5.0/`; current actual browser captures are in `../Logs/setup-web-playtest/` after the test completes. These are runtime screenshots, not proposed mockups.

### Visual review links

| Screen | Reference / before | Current runtime capture |
| --- | --- | --- |
| Petdoku setup text fit | [Before polish](setup-polish-review/before-0.5.0/154_QUEENS-setup-tier-0.png) | [After polish](setup-polish-review/after-0.5.1/154_QUEENS-setup-tier-0.png) |
| Settings | [Original recording frame](original-recordings-20261122/124327/frame-000.00s.png) | [Current settings](setup-polish-review/after-0.5.1/settings-reference-light.png) / [Additional controls](setup-polish-review/after-0.5.1/settings-additional.png) |
| Nuts and Bolts | [Original gameplay](original-recordings-20261122/124345/frame-008.01s.png) | [Current gameplay](setup-polish-review/after-0.5.1/118_RINGSORT-gameplay.png) / [Transfer](setup-polish-review/after-0.5.1/nuts-moving.png) |

Original and current Nuts captures have different difficulty/level/puzzle states. Compare presentation and movement evidence, not exact nut placement. The skill's overflow guidance influenced the bounded objective plus full-help approach; its disabled-state and state-preservation guidance informed the settings fixes.
