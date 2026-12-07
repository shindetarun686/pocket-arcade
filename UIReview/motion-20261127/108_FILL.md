# 108_FILL Block Fill: motion audit (2026-11-27)

Evidence: `WhatsApp Video 2026-11-24 at 3.24.35 PM (1).mp4` via spec `specs-20261124/108_FILL.md` (per-frame tile classification, 23.7 fps) and frames `specs-20261124/frames/108_FILL/`. Ours = `PocketArcadeApp.ReferenceBlockFill.cs` (shared with Multi-Color Fill).
Labels: [O] recording, [D] APK data, [I] inferred, [?] unknown.

| Event | Original (evidence) | Ours before | Status | Change |
|---|---|---|---|---|
| Entry | Hard cut to the drawn board, Restart inactive [O] | Same | match | - |
| Tile entered | Turns pink in one frame [O] | Instant fill + 0.28 s lighter inner-square flash (flash is [O] in 108_FILL2, hidden by the halo here) | match | - |
| Line | 45-unit line, round joins, tip follows the finger inside the tile [O] | Same (tip reach 0.32 tile) | match | - |
| Finger halo | ~135-unit disc, line colour ~35-40% [O/I] | 135, alpha .38 | match | - |
| Backtrack | Retracted tiles grey again at once [O] | Same | match | - |
| Restart | Active from the first committed line / when the last tile fills [O] | Same | match | - |
| End star | Disc + star scale up in ~0.1 s at the last tile [O] | 0.3 -> 1 over 0.1 s | match | - |
| Start dot | Appears +0.2 s, 54 -> 70 (overshoot) at +0.28 s, settles ~55 by +0.95 s [O] | Same curve (1.27x at +.08 s after a .2 s delay, settle .6 s) | match | - |
| White wave | Starts at the start tile with the last tile (0 s), 0.07 s per tile, each tile light ~0.3-0.4 s with a 3-unit grey edge, all pink at +1.17 s [O] | 0.072 s per tile, hold .32 + fade .14 | match | - |
| Pause before overlay | 0.67 s after the wave [O] | 0.67 s | match | - |
| CONGRATS! overlay, next level swap, header sparkle | Shared NextLevelTransition [O] | Shared `ShowLevelPraise` (not audited here) | n/a (shared) | - |
| Hint | Not recorded; APK HintLineRenderer [D] | Translucent line of the next 3 tiles | unknown | - |

No change needed for Block Fill. The shared completion routine gained a Multi-Color Fill branch (see `108_FILL2.md`); Block Fill timings are unchanged.
Compile: PASS.
