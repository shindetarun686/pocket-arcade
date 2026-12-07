# Pocket Arcade: gameplay and UI/UX improvement audit (2026-11-19)

Scope: the 20 existing Unity games. Game identities and core rules are kept.
The visual design is Pocket Arcade's own; nothing is copied from the original app's art, layout or code.
REA was used only for feature-level names (class and method names in `global-metadata.dat`). Those names show which features exist, such as hints, lives and levels. Every implementation is independent.

Baseline before changes: compile PASS, 1,508,632 model assertions PASS, module inventory PASS.
Backup: `backups/PocketArcadeOffline-2026-11-19-pre-improvements`.

## Problems shared by every game

| # | Finding | Impact |
|---|---|---|
| S1 | Every tap destroys and rebuilds the whole screen | No animation is possible, so moves "teleport" and feel flat |
| S2 | Wins and losses only change a status line | No reward moment, and no clear next action |
| S3 | No timers, best records or level progression in most games | Little reason to replay |
| S4 | Long "HOW TO PLAY" text stays on screen, plus developer and parity disclaimers | Clutter, unfinished feel |
| S5 | One beep for every action; sound is off by default | Weak feedback |
| S6 | Invalid moves are reported only as text | Easy to miss |
| S7 | Some cyan and banner colours came from the original app | Replaced with Pocket Arcade's own palette |
| S8 | Action buttons sit at fixed heights that ignore screen height | Wasted space on tall phones |

## Per-game findings and planned changes

| Game | Gameplay gaps (genre features flagged by REA) | Planned improvements |
|---|---|---|
| Cross Sums | Lives are lost only on CHECK; no keep/erase tool; rows don't auto-complete | Keep/Erase tool, wrong action costs a life, completed rows and columns light up and auto-clear, out-of-lives pop-up |
| Matching Numbers | No stage-clear moment; no prompt when stuck; no score feedback | Score pop, hint highlight, "no pairs, tap ADD" prompt, clear pop-up |
| Memory | Instant card swaps; no records; numbers as faces | Flip animation, coloured symbol faces, timer and best-turns record, win pop-up |
| Sliding Puzzle | One tile per tap only | Multi-tile slide along a row or column, slide animation, timer and best record |
| Tic Tac Toe / 4 in a Row / Reversi | Setup buttons crowd the board; no move feedback | Compact setup bar, last-move marker, disc drop and flip animations, pass notice, result pop-up |
| Sudoku | No hint, no mistake limit, no same-digit highlight, notes don't auto-clear | Hint, mistakes 3/3, same-digit highlight, remaining-digit counts, auto note cleanup, timer and best time |
| Minesweeper | Flagging needs a mode switch; no hint; no timer | Long-press flag, safe-cell hint, timer and best time, result pop-up |
| Number Slide | Tiles teleport | Spawn and merge animation, +score pop, 2048 and game-over pop-ups |
| Water Sort / Nuts and Bolts | Every puzzle has the same easy structure; no levels | Generated levels with rising colour count, solver-backed hint, lifted selection, completed-tube marker, next-level flow |
| Dots and Boxes | Fixed 4x4; CPU moves instantly | Board size 3/4/5, paced CPU turns, last-line highlight, result pop-up |
| Word Guess | No hint, no stats, no keyboard input | Letter hint, physical keyboard, shake on invalid word, streak stats, result pop-up |
| Hangman | No hint, no keyboard input | Letter hint, physical keyboard, streak stats, result pop-up |
| Sound Memory | Constant speed, no record | Speed rises each round, best-round record, pad flash on press |
| Pointers | No lives or hints; no levels | Lives, blocked-pointer highlight, hint, level progression with growing grid |
| Maze Paint | Ball teleports; no hint or levels | Slide animation, solver hint, level counter, next level |
| Petdoku | No hint; no automatic exclusion marks | Hint, optional auto-X around placed pets, timer, next puzzle |
| Shikaku | Two-tap corners only; can't remove one rectangle | Drag to draw, tap to remove, live area readout, hint, timer |

## Verification plan

Model tests are extended for every new model method. Then the compile, model, inventory and Unity Play Mode UI suites run. After that, the Android APK is built and verified.
