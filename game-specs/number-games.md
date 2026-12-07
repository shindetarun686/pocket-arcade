# Number games: independent implementation and evidence boundary

These are three additional playable Unity implementations, not a claim that the full application or its original UI has been reproduced. No original method bodies, puzzle data, artwork, audio or other original assets were copied into these implementations. The emulator was not started or used for this work.

## Original declarations inspected

Evidence is the strict, header-checked custom-field parse in [catalog-gameinfo-config.json](../../analysis-input/reference/resources/catalog-gameinfo-config.json), from `data.unity3d` (SHA-256 `2415163cc945061e48740df166f05cb22745741b162cd4da83a3958b74b99615`). This is static resource evidence, not a new REA runtime observation. Each selected record reports exact byte consumption, native-header equality, and resolved non-null references.

| Declared ID | Stored title | Exact GameInfo object | Relevant stored declarations |
| --- | --- | --- | --- |
| `59_SUDOKU` | Sudoku | `sharedassets1.assets:236`, byte start 301360, size 360 | Release flag enabled; single-player; difficulty selection not disabled; minigame-settings/statistics/streak flags enabled; six tutorial pages declared. The description identifies Sudoku but does not establish its full rules or modes. |
| `73_2048` | Number Slide | `sharedassets1.assets:245`, byte start 305072, size 380 | Release flag enabled; single-player; high-score flag enabled; five tutorial pages declared. Stored description specifies directional combining of equal numbers toward 2048. |
| `80_MINESWEEPER` | Minesweeper | `sharedassets1.assets:251`, byte start 307520, size 556 | Release flag enabled; single-player; statistics/streak flags enabled; seven tutorial pages declared. Description specifies revealing non-mines, adjacent-mine clues, optional flags, and levels solvable using logic. |

The three records' titles inform the launcher/screen identities. Their stored color components inform their accent colors. Release flags and tutorial-page counts do not establish runtime reachability or tutorial behavior.

## Implemented independently

### Sudoku

- A 9 by 9 board with row, column and 3 by 3 box uniqueness constraints; fixed givens cannot be edited.
- Seeded generation transforms a valid completed grid, then removes clues only when an independent bounded solution counter still finds exactly one solution.
- Three clue-target settings (42, 34, 28) are implementation choices, **not recovered original difficulty definitions**. A target is a lower bound on remaining givens, not a promise of human logical difficulty.
- Select a cell, enter a digit, erase, toggle pencil notes, see conflicts, undo, and detect completion. Wrong non-conflicting guesses are not automatically rejected.
- Progress and notes are saved. Undo history is session-only. New-board actions require confirmation.

### Minesweeper

- Three independent settings: 9 by 9 with 10 mines, 12 by 12 with 22 mines, and 16 by 16 with 40 mines. These dimensions/counts are not recovered original values.
- A first reveal excludes its entire neighboring region from mine placement, making that reveal a safe zero. Zero-valued regions flood automatically.
- Reveal and flag modes, numbered clues, flag counts, chording, loss on a mine, and victory only after all safe cells are open. Incorrect flags can make a chord lose.
- Generation tries at most 256 seeded random candidates, then at most eight deterministic clustered alternatives. A candidate is accepted only if a clue-based solver can reveal every safe cell using flood, direct deductions and subset subtraction. It never accepts an unproved candidate after the search limit. Failure leaves the board unstarted and asks the player to start another board.
- The solver reads mine locations only to obtain clues for cells already logically deduced safe and to validate the proof; it does not use hidden mine locations as a deduction rule. This is an independently chosen sufficient solvability criterion, **not the original algorithm, puzzle distribution or difficulty grading**.
- Board, flags and loss/completion state survive save/restore. New-board actions require confirmation.

### Number Slide

- A 4 by 4 board; directional slides compress tiles and merge equal adjacent values once per move. Merge value is added to score.
- Two starting tiles; each successful move adds one seeded pseudo-random 2 or 4. No-op moves do not spawn tiles or alter undo state. Board size, spawn distribution and scoring are independently chosen conventional rules, not established original implementation details.
- Swipe, arrow-key and visible directional-button controls. Reaching 2048 is reported while allowing continued play; a full board with no legal merge is terminal.
- One-step undo restores board, score and next-spawn RNG state. Current board, undo, and best score persist. Restart keeps the best score and requires confirmation.
- Digit storage is bounded to signed integer powers of two; the maximum representable positive tile cannot merge further. Score saturates at signed integer maximum. These extreme limits are independent defensive choices.

## Verification

Run `powershell -NoProfile -ExecutionPolicy Bypass -File Tests/Test-NumberModels.ps1` from the project directory.

At implementation time: **5,464 model assertions passed**, including:

- 45 generated Sudokus across all three settings checked for exactly one solution and deterministic seeds; given protection, notes, conflict detection, completion, undo and save validation.
- 135 generated Minesweeper boards spanning the three settings, 15 seeds and three first-click positions, all accepted boards checked by the logical-solvability criterion; exact mine inventories, safe first reveal, deterministic seeds, flood/clear victory, correct/wrong chording, loss, flags and save validation.
- 100 seeded Number Slide runs with undo/replay/save checks, plus merge-once, no-op, terminal, 2048 goal and corrupt-state examples.

These are pure model checks. Unity compilation, actual Unity screen navigation, visual checks and comparison against the original are separate and cannot be inferred from them.

## Not determined or not yet matched

- Original runtime reachability, complete screen layouts, animations, transitions, sounds, interaction timing and localization.
- Original Sudoku generator, puzzle distribution, difficulty definitions, hint/lives/mistake policies, minigame settings, scoring/streak/statistics and exact tutorial content.
- Original Minesweeper dimensions, mine counts, generator/proof technique, flag/chord interaction, first-click rule, difficulty classification, scoring/streak/statistics and tutorials. Our independently verified solvability criterion does not prove these match.
- Original Number Slide dimensions, exact spawn probabilities/sequence, scoring, undo/hint policy, win continuation, high-score/reset semantics and tutorials.
- Original cross-game persistence, migrations, accessibility, portrait/landscape behavior and device-specific layout.
- Pixel-level UI equivalence and whole-app parity. These screens use the project's independent shared UI, not extracted original visual assets.
