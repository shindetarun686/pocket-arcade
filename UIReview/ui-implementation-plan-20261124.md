# UI implementation plan — match every game to the original app (2026-11-24)

Evidence used:
- Original APK decode: `apk-ui-analysis-20261124/summary.md`, per-game sheets `apk-ui-analysis-20261124/<id>.md`, `per-game-ui.json`, decoded UI sprites in `apk-ui-analysis-20261124/sprites/`.
- Recordings: `specs-20261124/<id>.md` (13 games measured frame by frame) and `specs-20261124/ui-matrix-recordings.md` (16 games, ours vs original).

## Why games still look "old"

Our build uses **one template for every game**: title bar, "?" button, stat cards, NEW GAME / SKIP buttons and the same setup screen. The original has **one shared shell configured differently per game**, and no gameplay screen has a title, "?" button, stat cards or NEW GAME.

## The original's building blocks (from the APK)

| Block | Variants in the original |
|---|---|
| **Header** | A) difficulty pill + "Level N" (or "Stage N" in Matching Numbers); B) score/streak header: "MEDIUM mode" score pill + crowned ALL TIME / This week / Today best; C) versus score bar "You" `#FF5F57` vs "Bot" `#00C2F0` with "Your turn" arc and "Bot thinking" pill. Back: white circle, `#CE8AAA` chevron. Restart: white circle, inactive `#424952`. Settings gear `#9DBCD3` only in some games. |
| **Power buttons** | One component: big circle with ring, white icon, optional label, count badge / "Free" pill / green video badge, inactive grey. Colour per game: yellow `#FFBF2F` (default), pink `#DE669E` (Block Fill, Multi-Color Fill, Word Guess), blue `#0070AE` (Sudoku). Labels only in Nuts, Water Sort, Matching Numbers, Petdoku, Shikaku, Number Slide, Sudoku. |
| **Level complete** | Shared transition: purple cover, glow, big title with scale-in, fireworks/confetti, praise word from "Amazing! / Well Done! / Congrats! / Awesome! / Brilliant! / Great! / Outstanding!". Special colours every 10th, 100th and 1000th level. Auto-advances. |
| **Score-game end** | "Game Over" overlay with Today's / Week's / All-time best and Home / PLAY NEXT / Stats. |
| **Versus end** | "You win!" / "You lost!" / "Draw" (2-player: "BLUE WINS!" / "RED WINS!"). |
| **Failure** | "Level Failed" (+ "The correct answer is:" for word games), "Save me" extra-life offer; Sudoku "Ohh, no more lives left."; Hangman "Word not Solved". |
| **Setup screen** | Level games "PLAY / Level N"; score games plain "PLAY"; versus "PLAY VS. BOT" / "PLAY VS. FRIEND". Gear only in Water Sort, Nuts, Maze Paint, Pointers, Petdoku, Shikaku, Sudoku, Dots and Boxes; no "?" in Sound Memory. |
| **How to play** | Each game has its own page count and texts in the APK (3–12 pages); Petdoku and Shikaku teach inside the game. |

## Game types

| Type | Games | Header | End |
|---|---|---|---|
| Level puzzles | Nuts, Water Sort, Pointers, Maze Paint, Petdoku, Shikaku, Cross Sums, Color Connect, Block Fill, Multi-Color Fill, Escape, Chess Puzzles | A | Level-complete transition |
| Score / streak | Matching Numbers, Sound Memory, Minesweeper, Sudoku, Hangman, Word Guess, Number Slide | B (Matching Numbers also "Stage N") | Game Over / failure screens |
| Versus | Tic Tac Toe, 4 in a Row, Reversi, Dots and Boxes, Memory | C (turn-coloured page) | You win / You lost / Draw |
| Other | Sliding Puzzle | minimal | final-image reveal |

## Phases (each ends with a web demo + side-by-side images for your approval)

**Phase 0 — shared shell (affects all 25 games at once)**
1. Header component with the three variants A / B / C and per-game settings (gear, restart, level format).
2. Power-button component with colours, labels, badges and inactive state.
3. Remove titles, "?", stat cards and NEW GAME / SKIP from every gameplay screen.
4. Setup screen per type (PLAY / Level N, PLAY, PLAY VS. BOT / VS. FRIEND; gear and "?" per game).
5. End screens: level transition with 10th/100th/1000th variants, score Game Over, versus result, Level Failed.
6. How to play: per-game page texts and counts from the APK.

**Phase 1 — finish level puzzles with recordings:** Water Sort, Maze Paint (specs ready), polish Pointers, Petdoku, Shikaku, Matching Numbers, Nuts (listed deltas).

**Phase 2 — versus games with recordings:** 4 in a Row, Tic Tac Toe, Reversi, Dots and Boxes (turn-coloured pages, score bar, falling discs, win lines). Memory uses the same shell (APK only).

**Phase 3 — score/streak games with recordings:** Hangman (notebook card, bare-letter keyboard), Sound Memory (round wheel, SCORE centre), Minesweeper (white tiles, shovel/flag toggle, Level Failed + Save me), Sudoku (bright blue page, blue tool row, plain digits).

**Phase 4 — games with APK evidence only (no recording):** Cross Sums, Word Guess, Number Slide, Memory, Sliding Puzzle — built from the APK layout data; parity cannot be confirmed without recordings.

**Phase 5 — Batch 1 new games:** Color Connect (recording spec ready); Block Fill, Multi-Color Fill, Escape, Chess Puzzles (APK only until recorded).

## Needed from the user

1. **Recordings** of: Cross Sums, Word Guess, Number Slide, Memory, Sliding Puzzle, Block Fill, Multi-Color Fill, Escape, Chess Puzzles.
2. **End screens** (win and lose) for: Tic Tac Toe, 4 in a Row, Reversi, Dots and Boxes, Pointers, Petdoku, Shikaku, Sudoku, Color Connect — none of the recordings reach them.
3. **Decisions:**
   - Ad features (video badges, "Save me" extra life, paid hints): show the badge but give the reward free (current approach), or hide them?
   - Stats / language flag / streak buttons: copy their look only (no real stats screen), or leave them out?
   - Difficulty tiers: keep our 5 tiers everywhere (the original Matching Numbers has 3)?

## Rules kept throughout

Rules, saves and progress per difficulty stay intact; no original source code is copied; every change is shown on the web demo with side-by-side images before any APK.
