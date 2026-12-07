# 62_BLOCKPUZZLE — Wooden Blocks: original APK evidence (2026-11-25)

Static, read-only decode of `analysis-input/reference/resources/data.unity3d` (UnityPy + il2cpp type trees). There is no recording of this game. Probe outputs (scratch, not durable): `%TEMP%/claude/.../scratchpad/apk-b2-blocks/` (`trees/*.json` prefab dumps, `decoded1.json` full MonoBehaviour fields, `sprites/`). Poster: `analysis-input/reference/resources/original-posters-20261125/62_BLOCKPUZZLE.png`.

Labels: **[D]** direct from the APK data, **[F]** GameInfo flag (none decoded for this game), **[I]** inferred, **[?]** unknown. Our implementation: `Assets/Scripts/PocketArcadeApp.ReferenceWoodenBlocks.cs` + `BlockPuzzleRefModels.cs` (save `woodblocks.v2.<tier>`).

## Controller and rules

| Item | Value | Label |
|---|---|---|
| Controller | `JungleFrog.TwoPlayers.BlockPuzzle.BlockPuzzleController` on `62_BLOCKPUZZLE/BlockPuzzleShared` | D |
| Board | 9 x 9 slots, 3 x 3 boxes (frame children at +-75.17 frame units = 3 cells) | D |
| Clears | row, column, 3 x 3 square (tutorial page 3) | D |
| Pieces | 25 shapes, difficulty tags 0/0/0/0/0/1/1/2/1/1/1/1/1/1/1/2/2/2/2/2/2/2/2/2/2 (1, 2, 2, 2-diagonal, L3, 3-lines, 3-diagonal, 4-lines, 2x2, L4/T4, S/Z, 5-lines, plus/T5/L5/U5/V5) | D |
| No rotation | tutorial: "Blocks can't be rotated!" | D |
| Tray | three anchors Left / Middle / Right at x -1.5 / 0 / 1.5, y -2.8 world units | D |
| Piece weights | `difficulty` = (0.25, 0.40, 0.35) | D (value) / I (used as Medium category weights) |
| Hard grid | `grids[0]` = centre 3 x 3 (3..5, 3..5) with `difficulty 2`; `Slot.blockedColor #352328`, `blockedScaleMultiplier 1.15` | D (data) / I (blocked centre on Hard+, counts as filled for lines) |
| Streak | `streakColors` white, white, #76CA3E, #FFBF2F, #FF5F57, #00C2F0, #D700FF; `streakSizes` 1, 1, 1.1, 1.2, 1.3, 1.4, 1.6; scale 0.4 s, stay 0.8 s, fade 0.25 s; text "2x STREAK" on #424952 pill | D |
| Combo | tutorial: combo = more than one row/column/square in one move; tutorial "Combo" text | D (text) |
| Scores | formulas not in data | ? — designed: 1 per cell + 18 x units^2 x min(streak, 6), +300 board clear |
| Game over | `gameOver` object, "No Space Left" when no piece fits (tutorial page 5) | D |
| Revive / power-ups | none in the prefab (no PowerButton, no revive fields) | D (absence in prefab) |
| Difficulty UI | Easy / Medium / Hard elements only | D; tiers 3-4 designed |

## Visuals

| Element | Original | Label |
|---|---|---|
| Page (camera) | light #7D535F, dark #35292C (DarkModeToggler) | D |
| Frame | rounded #FFAC78 | D |
| Box fills | #A4593F (light), #83432D (centre + corners) | D |
| Box divider lines | #B76649 | D |
| Empty slots | `color1` #783823 / `color2` #954931 (Slot.originalColor #A95A40) | D (colours) / I (color1 in dark boxes, matches poster) |
| Placed / piece tile | #FFC578 | D |
| Placement highlight | #FFAC78 at 35 % (`highlightColor #FFAC7859`) | D |
| Lines about to clear | white (`scoreHighlightColor`) | D (colour) / I (when) |
| Unplaceable piece | #B05C72 (`unavailableColor`) | D |
| Piece shadow | small (0.2, -0.2) #00000031 -> big (0.8, -0.8) #00000016 while dragged | D (values) / I (pixel mapping) |
| Drag | `touchOffset` 0.8, `scaleReduction` 0.52 (tray), `increaseDuration` 0.2 s | D |
| Clear | `delayBetweenPops` 0.05 s, `Slot.scaleDownDuration` 0.3 s, `Solve` ring particle | D (timings) / I (drawing) |
| Spawn | `spawnDuration` 0.3 s ease-out curve | D |
| Sounds | pick ZampaPinguino, drop Tum_1, return PowerUp_Bomba, score Special (5/2/6), game over MassoRotto | D (not imported) |

## Game over / results (Canvas 1242 x 2150, match height)

- Veil #7D535FEF + "No Space Left" (90 pt, y +394). [D]
- `ScoreResult`: panel #4B2F3DC9 870 x 1308 at +127; difficulty character (white 315 / black 254 / face 196: Easy #76CA3E, Medium #FFBF2F, Hard #E257FF) at +830 with label (EASY #76CA3E, MEDIUM #FFBF2F, HARD #DD58FF); "Your results" (92 pt, +449); HighscoreBadge #FF9B9B (scale 0.6) with "Score" and value #424952; rows "Today's best" #FFCA52, "Week's best" #FF918B, "Month's best" #AFF97E, "All-time best" #73E3FD at -75 / -185 / -294 / -403; cyan "Continue" (#00C2F0 over #0095BC) at -673. [D]
- `NewHighscore`: "NEW DAILY BEST" (86 pt), Impatto light beams #FE9B9B38 swinging (Pendolo), badge scale 0.8, "Great" button. [D]
- Which variant shows when, and what Continue does next: [I] NEW DAILY BEST when the score beats today's best, Great -> results, Continue -> new game.

## Tutorial pages (`62_BLOCKPUZZLE_TUTORIAL`, TextStep01..06; no 03) [D]

1. Fill spaces on grid with the blocks that appear to be used
2. Use your finger to select a block and drag it to the desired location on the grid. <color=#F14841>Blocks can't be rotated!</color>
3. A complete <color=#F14841>3x3 square</color>, <color=#F14841>row</color> or <color=#F14841>column</color> will disappear, creating more space to use
4. Clear with consecutive moves to score a <color=#F14841>streak</color>. Score a <color=#F14841>combo</color> by clearing more than one row / column / square in a single move!
5. The game ends when you can no longer place any more blocks on the grid due to a lack of space

## Not established

Header choice (shell score pills vs the prefab's own `scoreText`/`badge` above the board, `scoreTopDistance` 125) [I: shell MODE / ALL TIME pills]; exact pixel sizes (world units -> screen mapping designed: 1 u = 160 px, cell pitch 72 px); score formulas; animation curves beyond the listed durations; tiers Extra Hard / Ultra Hard.
