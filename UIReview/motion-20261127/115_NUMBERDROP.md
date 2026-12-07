# 115_NUMBERDROP Number Merge: motion audit (2026-11-27)

No recording exists. Evidence: APK data `data.unity3d` (dumps `scratchpad/apk-b2-numbers/trees/resources.assets__115_NUMBERDROP*.json`, `EliminationEffect.json`, `NewHighNumberEffect.json`), sheet `apk-ui-analysis-20261125/115_NUMBERDROP.md`. Controller timing fields re-read 2026-11-27. Particle-system module values (lifetimes, speeds, colours) are not in the dumps [?]. Ours = `PocketArcadeApp.ReferenceNumberDrop.cs` (also holds `NumbersGameOver`, signature unchanged).
Labels: [O] recording, [D] APK data, [I] inferred, [?] unknown.

| Event | Original (evidence) | Ours before | Status | Change |
|---|---|---|---|---|
| Drop | `dropDuration` 0.13 [D]; per-row scaling [?] | 0.13 + 0.012/row, ease-in | match (scaling [I]) | - |
| Land bounce | `landBounceHeight` 0.06 / `landBounceDuration` 0.14 [D] | 0.06 cell, 0.14 s | match | - |
| Soft land | `softLandBounceHeight` 0.04 / `softLandBounceDuration` 0.10 [D]; when it applies [?] | Not used: blocks settling after a merge stopped dead | **fixed** ([D] values, [I] trigger) | Fall steps now end with a 0.04-cell / 0.10 s bounce |
| Land particles | Tutorial `PlaceEffect`: three white squares 8/6/4 [D] | Same three squares | match | - |
| Merge | `SquareMergeEffect` x6, merged-block particles [D]; slide/pop timing [?] | 0.12 s slide-in, 0.2 s pop to 1.16x, glow + 6 squares, "+N" | unknown (designed) | - |
| Combo | `ComboInfo` scale-in 0.2 s, value 0.18 s after 0.1 s [D] | Same | match | - |
| Upcoming block | `newPreviewBlockScaleInTime` 0.3 after 0.1, `previewToDropPointMoveTime` 0.5, `previewBlockScale` 0.7 [D] | Same | match | - |
| Elimination | `EliminationEffect` ring/glow/dots/beam/light [D] | Beam, ring, 6 stars, 0.3 s shrink | match (look [I]) | - |
| New high number | `NewHighNumberEffect` ring [D] | White ring | match (look [I]) | - |
| Top warning | `topWarningFrequencyWhenJustWarning` 2.5, bar alpha 0.2-0.5, gradient 0.1-0.3, fade 0.5 [D]; unit of "frequency" [?] | sin(t·2.5π) pulse between those alphas | unknown | - |
| Can't move / game over | `cantMoveFadeDuration` 0.2, frame `#902F30`, curtains `#935B9726`, JTransition scale 0.2 s [D] | 0.2 s red frame + curtain fade, panel after 1.1 s | match (delay [I]) | - |

Compile: PASS. Model unchanged (no model tests needed).
