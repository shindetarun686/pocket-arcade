# 62_BLOCKPUZZLE Wooden Blocks: motion audit (2026-11-27)

No recording exists. Evidence: APK data (`scratchpad/apk-b2-blocks/trees/resources.assets__62_BLOCKPUZZLE.json`, `Piece.json`, `Slot.json`), sheet `apk-ui-analysis-20261125/62_BLOCKPUZZLE.md`. Timing fields re-read 2026-11-27, including the game-over fields `durationBeforeFadeOut`, `fadeOutDuration`, `fadeOutCurve`, `uiFadeOutDuration`. Ours = `PocketArcadeApp.ReferenceWoodenBlocks.cs` (shared block-game code, also drives Color Blocks).
Labels: [O] recording, [D] APK data, [I] inferred, [?] unknown.

| Event | Original (evidence) | Ours before | Status | Change |
|---|---|---|---|---|
| Tray spawn | `spawnDuration` 0.3, ease-out curve [D]; stagger [?] | 0.3 s ease-out, 0.06 s stagger | match (stagger [I]) | - |
| Pick up | `Piece.increaseDuration` 0.2, tray `scaleReduction` 0.52, `touchOffset` 0.8 [D] | 0.2 s grow to board scale while rising to the finger | match | - |
| Invalid drop | Return [?] | 0.2 s back to the tray | unknown | - |
| Place | `Slot.fadeInDuration` 0.2 [D] (use [?]) | 0.06 s snap, 1.08x bump 0.16 s | unknown | - |
| Line / square clear | `delayBetweenPops` **0.05** fixed, `Slot.scaleDownDuration` 0.3, `Solve` ring particle [D] | 0.05 s, but capped at 0.5 s / cell count (so 17 cells popped 0.029 s apart) | **fixed** | Fixed 0.05 s between pops |
| Streak | "Nx STREAK" scale 0.4 s, stay 0.8 s, fade 0.25 s; colours/sizes per streak [D] | Same | match | - |
| Score "+N" / combo | Not in data [?] | Floating text | unknown | - |
| Game over | "No Space Left" then results; `durationBeforeFadeOut` **3.0 s**, `fadeOutDuration` / `uiFadeOutDuration` **0.4 s**, `fadeOutCurve` ease-out (slope 2 -> 0) [D] | Hold 1.8 s then hard cut to the results | **fixed** | Hold 3.0 s, then the "No Space Left" layer fades out over 0.4 s (ease-out) before the results |
| Results / NEW DAILY BEST | Panel layout [D]; Pendolo light beams [D] | Fade 0.3 s, pops, swinging beams | match (timing [I]) | - |

Compile: PASS. `BlockPuzzleRefModels.cs` unchanged.
