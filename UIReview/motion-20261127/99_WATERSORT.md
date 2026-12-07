# 99_WATERSORT (Water Sort): motion audit, 2026-11-27

Evidence: [O] = original recording `Screen_Recording_20261124_113945~2.mp4` and the measured spec `specs-20261124/99_WATERSORT.md`. Ours = the live web demo (Easy Level 1), played through all 8 moves and captured with CDP screencast (`evidence-sort/o_ws_win.png`). Original strip: `evidence-sort/w_win.png`.

| Event | Original | Ours | Status | Change |
|---|---|---|---|---|
| Board entry | None (hard cut) [O] | None | match | - |
| Select | Straight lift of 51 px, about 0.22 s; measured curve fits smoothstep [O] | 51 px, smoothstep, 0.22 s | match | - |
| Pour travel / tilt / pour / return | 0.28-0.31 s; tilt follows the liquid (40-90°); 0.18 + 0.12 × units; return 0.33-0.41 s; lip fixed at (target x + 1, rim − 150) [O] | Same formulas; travel about 0.3 s, return about 0.26-0.3 s in the capture | match | - |
| Stream and splash | Full length on the first frame, cut instantly; crown settles in 0.05 s [O] | Same | match | - |
| Controls during a pour | Keep their enabled look [O] | Same | match | - |
| Tube complete | Glow, bubbles, ball cluster above the mouth (t0+0.05 to 0.55 s), white dot burst (t0+0.58 to 0.95 s) [O 18.22-19.1 s] | Same sequence: cluster about 0.3-0.55 s, burst about 0.62 s | match | - |
| Level choreography | Bubbles in every tube (+0.75 s), rising stars (+0.9 s), three white dot swooshes (+1.54 s), praise 2.33 s after the final return [O] | Same; praise at +2.34 s in the capture | match | - |
| CONGRATS entry | Letter reveal with streak; the cover fades in over about 0.7 s; next level appears under the cover at +1.0 s [O 20.72-21.64 s] | Shared `ShowLevelPraise`: letter reveal, streak, 0.8 s cover, swap at about 1.1 s | match | - |
| CONGRATS particles | A dense radial burst of about 30-40 pink, purple and gold stars flying about 330 px and lasting about 0.6 s, then small ring outlines (21.39-21.55 s), then twinkles [O] | Shared: 20 stars (0.55 s) plus twinkles, no rings | **shared issue** | Reported to the lead (`PocketArcadeApp.HowToPlay.cs`, not editable by me) |

No Water Sort file changes were needed.
