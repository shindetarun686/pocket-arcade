# 116_BLOCKBLAST — Color Blocks: original APK evidence (2026-11-25)

Static, read-only decode of `analysis-input/reference/resources/data.unity3d`. No recording exists. Probe outputs (scratch): `%TEMP%/claude/.../scratchpad/apk-b2-blocks/`. Poster: `analysis-input/reference/resources/original-posters-20261125/116_BLOCKBLAST.png` (dark purple board, bevelled glossy blocks, a yellow piece being placed with a drop shadow). Codex's tap-to-collapse prototype (`colorblocks.v1`) does not match: the original is a placement game.

Labels: **[D]** direct, **[F]** GameInfo flag (none decoded), **[I]** inferred, **[?]** unknown. Our implementation: `Assets/Scripts/PocketArcadeApp.ReferenceColorBlocks.cs` (+ shared engine in `PocketArcadeApp.ReferenceWoodenBlocks.cs`), rules `BlockPuzzleRefModels.cs`, save `colorblocks.v2.<tier>`.

## Controller and rules

| Item | Value | Label |
|---|---|---|
| Controller | `JungleFrog.Games.BlockBlast.BlockBlastController` (+ GridController, BlockOptionController x3, TextCelebrationController, FeatureButtonController x4) | D |
| Board | 8 x 8 (`GridVisuals/SquareRow` x 8 x `Square` x 8; InitialLayoutData 64 cells; test state positions 0..7) | D |
| Clears | full rows / columns (`rowFXPrefab`, `colFXPrefab`, previews) — no squares | D |
| Blocks | 41 shapes (`BlocksConfig.blocksConfig`): groups 0 (12: 1-3 cells), 1 (20: diagonals, 4-cell), 2 (9: 5-lines, big L, 2x3, 3x3); 10 `earlyGameBlock`s (lines, 2x2, 2x3, 3x3) | D |
| Group distribution | d0 (0.5, 0.5, 0), d1 (0.34, 0.33, 0.33), d2 (0.2, 0.4, 0.4) | D (values) / I (Easy/Medium/Hard mapping) |
| Colours | #FDBB18, #FB710D, #E2322B, #00DCE3, #2657A4, #884BE5, #7EDB36, #EB45F5 | D |
| Tray | 3 options at x -2.67 / 0 / 2.67, y -4.5 (grid at +1.51), `scaleAdjustmentFactor` 0.5 | D |
| Safety | `hardness` 1, `safety` 1 | D (values) / I (re-roll until a block fits; counts designed) |
| Streak | tutorial: "build up streaks by clearing at least once every 3 moves"; state `isComboActive`, `currentCombo`, `dropsSinceCombo` | D |
| Combo text | COMBO + "x999" (#FFD600), "COMBO 99" (#D2FFFF), "+000" (#FFBF2F); GOOD #6EFF0D, GREAT #C63DFF, EXCELLENT #FF5F57, BOARD CLEARED #FEBE2F->#FE962F; delays: combo 0.1 s for 1.45 s, score 0.75 s for 1.0 s, board clear 1.75 s; pitch rises 1.0..2.0 by combo | D (texts/colours/timings) / I (word thresholds 2/3/4+ lines) |
| Power-ups | PowerButtonUndo (-283), PowerButtonSweep (Broom, 0), PowerButtonReshuffle (+283), PowerButtonHint (+283), y 373, scale 0.6, yellow #FFBF2F, labels hidden; tutorial shows UNDO / SHUFLE / HINT (POWER hidden) | D / I (we show Undo, Shuffle, Hint) |
| Hammer | `Hammer1x1`, `Hammer3x3`, "Select the Square you want to remove", tutorial page 6 | D (exists) — not implemented |
| Free counts / ads | state `freeRefreshCount`, `freeHammerCount`, `freeUndoCount`, `freeHintCount`; watch-ad badges | D (fields) / designed: 3 free each, then video badge grants offline |
| Revive | state `turnsSinceRevive` | D (exists) / I (offline Save me = fresh tray of fitting blocks, once) |
| Game over | `NoSpaceLeft` label "No Space Left" #FFECC2 above the grid; `endGameCellPopAudio`, per-cell `FinalScoreLabel` "10" #FFE9B8, `LoseSolveEffect` | D (objects) / I (sequence) |
| Scores | not in data | ? — designed: 1 per cell + 10 x lines^2 x combo, +300 board clear |

## Visuals

| Element | Original | Label |
|---|---|---|
| Page (camera) | #382844 | D |
| Grid | frame #1C111F (`Cerchio_128_Bucato`), background #23172A, wells #281A30 | D |
| Block cell | `Cell_Shadow` #00000028 offset (0.12, -0.12) -> (0.5, -0.5) dragging; `TintableBorder` + `BlackFrame` #00000074; `TintableInner`; `3DCover` = BlockStyle sprite (imported as `B2_BlockStyle`) | D |
| Preview | RowPreview / ColumnPreview: Line #FFFFFFDE + Glow #FFFED2 (CircleGlow, imported as `B2_CircleGlow`) | D |
| Clear | FXRowComplete: bar + quads + lines + bomb particles; 0.05 s between lines; camera shake 0.5 | D (structure/timing) / I (drawing) |
| Drag | `extraTouchDeltaYPosition` 2.2, acceleration 1.5; block tween 0.2 s (ease 7) | D (values) / I (mapping) |
| Intro | IntroFakeGridController: InitialLayoutData colours, 0.062 s per cell | D (data) / I (wave order) |
| Sounds | grab Swish_1, drop Tum_1, end Pinball_Perso, intro Corretto, undo Arrow_Throw_2, refresh Dice (1), combo Solve | D (not imported) |

## Tutorial pages (`116_BLOCKBLAST_TUTORIAL`, TextStep01..08 incl. 02b) [D]

1. Tap and drag blocks to place them on the grid
2. Complete full <color=#FF5F57>rows</color> or columns to clear them from the grid
2b. Complete full rows or <color=#FF5F57>columns</color> to clear them from the grid
3. For bonus points, clear multiple lines in one move, or build up streaks by clearing at least once every 3 moves!
4. Tap <color=#FF5F57>Shuffle</color> to receive a new set of blocks
5. Tap <color=#FF5F57>Undo</color> to undo your last move
6. You can use powerup to help you! you can clean one block and gain space
7. The game ends when you can’t fit any blocks on the grid
8. Tap <color=#FF5F57>HINT</color> if you need help placing the blocks

## Not established

The runtime end screen (shell Game Over vs revive offer) [I: revive offer once via the shared Level Failed flow, then the score results panel modelled on 62_BLOCKPUZZLE]; header (shell score pills) [I]; score formulas; whether hammer or hint is the default fourth button; exact particle looks.
