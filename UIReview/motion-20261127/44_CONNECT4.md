# 44_CONNECT4 4 in a Row: motion audit (2026-11-27)

Evidence: [O] `Screen_Recording_20261124_152114.mp4` 1.75-11.04 s via `specs-20261124/44_CONNECT4.md` and its strips; ours: `PocketArcadeApp.ReferenceConnectFour.cs` + `PocketArcadeApp.ReferenceVersus.cs`.

| Event | Original (evidence) | Ours before | Status | Change |
|---|---|---|---|---|
| Neutral pause | 0.6 s on `#50596A` [O] | 0.6 s | match | - |
| Page blends | 0.17-0.22 s linear RGB [O] | 0.2 s | match | - |
| Pill fade-in | 0.13-0.15 s, ~0.1 s into the blend [O] | 0.14 s after 0.1 s | match | - |
| Pill duration | fades out ~0.82-0.9 s after it starts to appear on every turn (4.10-5.00, 6.97-7.79, 9.84-10.67 s), whatever the drop timing [O] | faded 0.12 s after the bot disc spawned (same as recorded on moves 2-3, but on an opening move it would vanish ~0.5 s early) | **fixed** | pill now ends 0.92 s after the turn starts, independent of the drop |
| Bot delay | 0.57-0.59 s after the pill is fully shown; the **opening** bot move only 0.14 s [O] | always 0.57 s | **fixed** | 0.14 s when the bot opens the game |
| Disc spawn | appears instantly at full size at cy 496 above the column [O] | same | match | - |
| Fall | behind the slab, a = ~3400 px/s^2 from ~280 px/s, 0.53-0.55 s for 6 rows [O] | v0 280, g 3400 | match | - |
| Bounce | 52 px for a 6-row fall, back at +0.30 s, settle 1101 -> 1100 by +0.38 s; ~27 px for row 5 [O] | 52 x ratio^3 (29.7 px row 5), sine over 0.3 s, 0.08 s settle | match | - |
| Preview disc | appears instantly ~0.03 s after the bot impact [O] | 0.03 s | match | - |
| Turn to player | page ~0.2 s after impact, arc grows ~0.2 s ease-out [O] | 0.2 s / 0.2 s | match | - |
| "Your turn" arc visibility | visible while growing and holding [O] | invisible until the fade (shared bug) | **fixed** (shared) | see `4_TRIS.md` |
| Arc auto-hide | hold ~0.62 s, fade 0.35-0.4 s [O] | shell 0.62 / 0.35 s | match | - |
| Win line / draw / round end | not recorded [?] | white line 0.3 s, shell result [I] | unknown | - |
| Preview following the finger | not evidenced [?] | follows drag [I] | unknown | - |
