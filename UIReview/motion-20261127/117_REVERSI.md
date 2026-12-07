# 117_REVERSI Reversi: motion audit (2026-11-27)

Evidence: [O] `Screen_Recording_20261124_152114.mp4` 129.4-143.8 s via `specs-20261124/117_REVERSI.md`; new per-frame samples this pass (pill pixel x110 y282 and page pixel) at 131.9-133.5 s and 135.3-137.0 s; ours: `PocketArcadeApp.ReferenceReversi.cs` + `PocketArcadeApp.ReferenceVersus.cs`, Playwright capture of the live build (before).

| Event | Original (evidence) | Ours before | Status | Change |
|---|---|---|---|---|
| Entry | start discs 65 -> 67 px in 0.05 s; neutral 0.45 s [O] | same | match | - |
| Page blends | 0.25-0.33 s [O] | 0.28 s | match | - |
| Pill fade-in | ~0.18 s into the blend, 0.12-0.15 s [O] | 0.18 s + 0.12 s | match | - |
| Pill fade-out | **timed**: starts ~0.82 s after it starts to appear (131.22 -> 132.04, 135.54 -> 136.38) over ~0.25 s; on later turns the bot disc (135.589) lands while the pill is still fading in and the pill stays up through the flips [O, sampled] | dropped 0.03 s before the bot move; on later turns that was ~0.09 s after the blend start, i.e. **before its own fade-in began**, so two fades fought (flicker, then the pill vanished abruptly) | **fixed** | the pill fades 0.82 s after it starts to appear, independent of the move |
| Bot move timing | first: 1.09 s after the blend starts; later: ~1.05 s after your disc (0.08 s after the blend starts) [O] | same | match | - |
| Placement pop-in | 14 -> 67 px in 0.13 s, ease-out, no overshoot [O] | same | match | - |
| Flip | starts 0.2 s after full size; coin flip about the vertical axis, 0.39-0.45 s, face swaps edge-on (width 10/67), all flips together [O] | 0.33 s after placement, 0.42 s, eased halves, swap at 50 % | match | - |
| Turn to player | 0.3 s after the flips end; arc grows ~0.13 s; hint squares at the same time [O] | same | match | - |
| "Your turn" arc visibility | visible while growing and holding [O] | invisible until the fade (shared bug; seen in the capture) | **fixed** (shared) | see `4_TRIS.md` |
| Hints | appear ~0.2 s into the blend, vanish on tap [O] | same | match | - |
| Pass notice, game end | not recorded [?] | toast + shell result [I] | unknown | - |
