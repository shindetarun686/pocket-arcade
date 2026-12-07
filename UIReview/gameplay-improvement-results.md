# Pocket Arcade 0.2.0: gameplay and UI/UX improvements (2026-11-19)

Companion to [gameplay-improvement-audit.md](gameplay-improvement-audit.md). All 20 games keep their names, core rules and save keys. The visual design is Pocket Arcade's own and does not reproduce the original app's art or layout.

## Shared systems (all 20 games)

- **Design system** (`PocketArcadeApp.Kit.cs`): a dark theme tinted with each game's accent colour. It adds a header with back, help (?) and restart buttons, a stat chip row, action bars with icons and hint-count badges, and toasts.
- **Motion** (`UiMotion.cs`): pop, flip, slide, shake, pulse, float, exit and confetti animations, plus press-scale on every button. Only the pieces that changed get animated.
- **Result pop-up** at every win or loss, with stats, a NEW BEST tag, a next action and MENU.
- **Help pop-up**: shows automatically the first time a game opens and can be reopened from the header. It replaces the long rules text that used to sit on screen.
- **Sound**: synthesized effects for tap, place, good, bad, merge, flip, pop, win and lose. Sound is on by default, with LOW/MEDIUM/HIGH volume and vibration on errors and wins.
- **Records**: best times, moves and scores, level progress, streaks and running game clocks. They are saved per game and shown on launcher cards.
- **Settings**: sound, vibration, volume and reset records.
- **Layout**: action rows anchor to the bottom of the screen and boards size to fit it. Tablets and landscape screens get a centred column.
- **Cleanup**: developer and parity disclaimers removed, and colours taken from the original app replaced.

## Per-game gameplay changes

| Game | New gameplay |
|---|---|
| Cross Sums | KEEP/ERASE tools; a wrong choice costs one of 3 hearts; completed lines turn green and fill themselves in; out-of-hearts and next-puzzle flow |
| Matching Numbers | Fully cleared rows disappear for a +10 bonus; score pop; hint highlight; "no pairs, tap ADD" prompt |
| Memory | Card flip animation, coloured symbol faces, best-turns record, timer |
| Sliding Puzzle | Tapping any tile in the gap's row or column slides the whole segment; slide animation; best moves and time |
| Tic Tac Toe / 4 in a Row / Reversi | Turn banner, drop animation (4 in a Row), flip animation (Reversi), last-move marker, pass notice, paced computer turns, result pop-up with match totals |
| Sudoku | Hint (3 per puzzle), mistakes 3/3 with a "keep playing" option, same-digit highlight, remaining count under each digit, automatic note cleanup, best time per difficulty |
| Minesweeper | Long-press to flag, DIG/FLAG toggle, safe-cell hint, timer and best time, wrong-flag reveal, cascading reveal animation |
| Number Slide | Spawn and merge animation, +score float, 2048 and game-over pop-ups, undo from game over |
| Water Sort / Nuts and Bolts | Generated levels from 3 to 7 colours, difficulty label, solver-backed hint (3 per level), lockable spare tube, completed-stack marker, next level and skip |
| Dots and Boxes | Board size 3/4/5, paced computer moves, last-line pulse, box-claim animation, streak |
| Word Guess | Physical keyboard, row shake on invalid word, tile flip reveal, letter hint (2), streak, win rate and games played |
| Hangman | Physical keyboard, letter hint (2), new figure drawing, streak |
| Sound Memory | Playback speeds up each round, pad flash on press, best-round record |
| Pointers | 3 lives, the blocking arrow is highlighted, hint, fly-off animation, levels with a growing grid (4x4 up to 8x8) |
| Maze Paint | Rolling ball animation with paint trail, solver hint, levels, on-screen arrows plus swipe |
| Petdoku | AUTO X, hint (3), timer and best time, puzzle progression |
| Shikaku | Drag to draw rectangles with a live area readout, tap to remove a rectangle, hint that also fixes a wrong rectangle, timer |

## New model methods (all tested in `Tests/Test-ImprovementModels.ps1`)

`NumberSumsPuzzle.Choose/IsRowComplete/IsColumnComplete`, `MatchingNumbersBoard.RemoveClearedRows/Remaining`,
`SlidingPuzzleBoard.CanSlideLine/SlideLine`, `NumberSlideBoard.LastSpawn/LastMerged`,
`SudokuBoard.Solution/IsWrong/PlaceDigit/RevealHint/CountRemaining/IsPeer`, `MinesweeperBoard.FindSafeHint/IsWrongFlag`,
levelled `ColorSortBoard(seed, level)` with `Hint/UnlockExtraTube/IsComplete/IsLocked`, `DotsAndBoxesBoard.LastEdge`,
`PointerBoard.Blocker/Hint`, `MazePaintBoard.Hint/PathOf`, `PetdokuBoard.SetMark/AutoCross/Solution/ApplyHint`,
`ShikakuBoard.RemoveAt/Measure/Hint`.

Saves from 0.1.0 still load. Legacy sort boards finish as "classic" boards and then join the level track.

## Verification

- Compile check: PASS
- Model suites: PASS, 1,635,350 assertions (126,000+ of them new)
- Module inventory: PASS, 20 modules
- Unity Play Mode UI: PASS. All 20 games open, and nearly every game plays at least one real move through its UI. Sound Memory and Number Slide only open and render, because their input is timed or swipe-based.
- Windows player capture: launcher, all 20 games, settings, result and help screens were captured and reviewed (`PocketArcadeApp.Capture.cs`, enabled only with `-pocketarcade-capture`).
- Not done: testing on a physical Android device.
