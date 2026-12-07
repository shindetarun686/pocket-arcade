# 141_ARROWS (Pointers): motion audit, 2026-11-27

Evidence: [O] = original recording `Screen_Recording_20261124_151334.mp4` (Medium Level 1), decoded every 42 ms (`evidence-sort/p_entry2.png`, `p_heart.png`). [D] = APK `ArrowsPanZoom` / `ArrowsProgressBar` fields (from the 2026-11-25 audit).

| Event | Original | Ours before | Status | Change |
|---|---|---|---|---|
| Board entry zoom | The board zooms in about its centre from about 0.55× to 1× between 3.665 and 4.27 s (about 0.6 s, ease-out quad fits) [O]. `ArrowsPanZoom` zoom-in 0.75 s [D]; the start is hidden by the splash fade | Static board (the earlier audit missed this) | **fixed** | `PointerBoardEntry`: scale 0.55→1 over 0.6 s, ease-out, centre kept fixed |
| Pointer draw-in | During the zoom every pointer grows back from its arrow head to full length, from short stubs to full length in about 0.35 s [O 3.665-4.0 s] | Full lines at once | **fixed** | New `PointerPathGraphic.Reveal` (1 = full, the default). Grows 0.15→1 over 0.36 s, ease-out |
| Tap → exit | Head-first rainbow slide with sparkle trail [O; 2026-11-25 audit] | Same | match | - (`Reveal` is forced to 1 on exit) |
| Blocked bump | Turns red and slides to the blocker in about 0.2 s, then returns in about 0.1 s [O 26.76-27.10 s] | Out and back at equal speed | **fixed** | Return now takes half the outward time |
| Heart loss | When the pointer hits, the right-most heart swells to about 1.55× (0.17 s), then floats up about 60-70 px and fades (about 0.35 s). A white heart is left in the slot [O 26.88-27.43 s] | `UiMotion.Pop` on the heart at tap time; it turned white after the bump | **fixed** | `PointerHeartLoss`: a red ghost heart swells, then rises and fades; the slot turns white at the hit |
| Progress bar | 1.0 s out-cubic tween [D] | Same | match | - |
| Level complete / game over | Not recorded [?] | Confetti + shared praise | unknown | kept |
