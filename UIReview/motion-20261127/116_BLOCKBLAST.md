# 116_BLOCKBLAST Color Blocks: motion audit (2026-11-27)

No recording exists. Evidence: APK data (`scratchpad/apk-b2-blocks/trees/resources.assets__116_BLOCKBLAST.json`, `GridCell.json`, `Block.json`, `FXRowComplete.json`), sheet `apk-ui-analysis-20261125/116_BLOCKBLAST.md`. Re-read 2026-11-27: `IntroFakeGridController.cellIntroAnimationDuration` 0.062 and the `GridCell` prefab (`FinalScoreLabel` JTransition, `LoseSolveEffect`). The end-bonus implementation also touched `BlockPuzzleRefModels.cs` and `Tests/Test-BlockPuzzleRefModels.ps1`. Ours = `PocketArcadeApp.ReferenceColorBlocks.cs` + shared code in `ReferenceWoodenBlocks.cs`.
Labels: [O] recording, [D] APK data, [I] inferred, [?] unknown.

| Event | Original (evidence) | Ours before | Status | Change |
|---|---|---|---|---|
| Intro grid | `IntroFakeGridController` shows `InitialLayoutData`; `cellIntroAnimationDuration` **0.062 s** [D]; stagger/hold [?] | Each cell popped in/out over 0.15 s (the 0.062 value was cited but not used) | **fixed** | Per-cell pop-in and pop-out 0.062 s; diagonal stagger 0.035 s and 1 s hold unchanged [I] |
| Tray spawn | Block `tweenDuration` 0.2, ease 7 [D]; `BlockAppearEffect` | 0.2 s OutBack + colour glow | match | - |
| Drag | `extraTouchDeltaYPosition` 2.2, acceleration 1.5 [D] | Lift above the finger | match (mapping [I]) | - |
| Clear | FXRowComplete/FXColComplete, `fxDelayBetweenColsAndLines` 0.05, camera shake 0.5 [D] | Bar flash per line 0.05 s apart, cells pop + burst, shake on 2+ lines | match (look [I]) | - |
| Celebration text | combo delay 0.1 for 1.45 s, score delay 0.75 for 1.0 s, board clear 1.75 s [D] | Same values | match | - |
| Game over: No Space Left | `NoSpaceLeft` label [D] | Label pop + cells darken in sequence, then (if no revive used) Level Failed / Save me | match (sequence [I]) | - |
| Game over: end bonus | See "End bonus" below [D/I] | No bonus, no per-cell labels or particles | **added** (user approved 2026-11-27) | +10 per remaining block, animated on the board before the results |
| Hint ghost | Not in data [?] | Pulsing ghost | unknown | - |

## End bonus (added 2026-11-27, user approval: "yes add bonus points")

Evidence. The fields were decoded with UnityPy and the il2cpp type tree (probe `scratchpad/motion-b/probe_bb.py`):
- `GridCellController` has `endGameExtraScoreLabel` = child `FinalScoreLabel` and `endGameParticleFX` = child `LoseSolveEffect` (TintableFXController). `GridController.endGameCellPopAudio` is "ZampaPinguino" and `BlockBlastController.endGameSound` is "Pinball_Perso". [D]
- The two `FinalScoreLabel` TextMeshPro instances hold the static text **"+10"** (size 7) and **"10"** (size 5). Their colour is `#FFE9B8`. [D] → **10 points per remaining block.** The value is a static label, so it could be rewritten at runtime [?]. No score/bonus number field exists on the controllers.
- `FinalScoreLabel` JTransition, entry: delay 0.2 s, duration 0.5 s, movement from −0.2 units to rest (rising), opacity 0 → 1. Exit: movement +0.2 units over 0.5 s, `disableOnExit`. [D]
- `LoseSolveEffect` particle systems [D]:
  - "Quads": burst of 3, lifetime 0.24–0.54 s, size 1–1.8.
  - Ring / Glow / Block: 1 particle each, lifetime 0.6 s, size 2.
  - All are tinted with the cell's colour by TintableFXController.
- Only Color Blocks' `GridCell` carries these objects. Nothing equivalent exists in 62_BLOCKPUZZLE, so **Wooden Blocks is unchanged**.

Our sequence (APK values where stated; the rest is [I]):
1. The bonus applies only when the game really ends: after **No thanks**, or at the next game over once the Save me revive has been used (`BlockRefBoard.ApplyEndBonus()`). It is applied once (`endBonusApplied` save flag; older saves load as false). After it, Revive and Undo are refused.
2. Remaining blocks are processed in board order, 0.06 s apart [I]. Each one:
   - plays a colour-tinted glow (0.6 s) [D] and 3 quads (0.24–0.54 s) [D] that fly out a little [I];
   - plays a pop sound on every second block [I];
   - pops away: scales to 1.15x, then to 0 over 0.3 s [I].
3. "+10" label in `#FFE9B8` [D]:
   - appears after 0.2 s, rising 0.2 cell while fading in over 0.5 s [D];
   - then rises another 0.2 cell while fading out over 0.5 s [D exit motion, I fade and the exit starting right away].
   - The header score counts up by 10 as each label appears [I].
4. The results card appears 0.3 s after the last label ends [I]. The final score, including the bonus, is what is recorded for today, week, month and all time.
5. With `MotionInstant` the bonus is applied and the results open immediately.
6. Log line: `ReferenceColorBlocks endBonus cells=N points=P score=S`.

Tests: `Tests/Test-BlockPuzzleRefModels.ps1` checks:
- no bonus while playable;
- 10 × remaining blocks on a full board, in board order, applied once;
- no revive or undo afterwards;
- save round trip, and old saves load without the flag;
- Wooden Blocks gets no bonus;
- no bonus while a revive tray still fits.

Compile: PASS. Block model test: PASS (2542 assertions).
