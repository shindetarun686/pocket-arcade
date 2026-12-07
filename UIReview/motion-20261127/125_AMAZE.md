# 125_AMAZE (Maze Paint): motion audit, 2026-11-27

Evidence: [O] = original recording `Screen_Recording_20261124_151914.mp4` and the measured spec `specs-20261124/125_AMAZE.md` §3. The AMAZING! entry was re-decoded every 42 ms (`evidence-sort/m_word.png`). Ours = `PocketArcadeApp.ReferenceMazePaint.cs`, compared with the measured values. A web capture was attempted, but the demo was too slow under load to finish it.

| Event | Original | Ours | Status | Change |
|---|---|---|---|---|
| Ball spawn | Scales in from 0 over about 0.27 s, about 0.26 s after the board appears; ease-out, no overshoot [O] | 0.26 s wait, then a 0.27 s ease-out | match | - |
| Roll | Constant about 2,700 px/s (0.035 s + distance / 2,700), instant paint, comet trail up to about 3.25 tiles, sparkle dots 0.3-0.5 s [O] | Same formula | match | - |
| Trail fade | About 0.08 s [O] | 0.08 s | match | - |
| Impact jelly | Damped oscillation, first squash 0.72 / 1.24, period about 0.11 s, settled by 0.25 s [O] | Same | match | - |
| Blocked swipe | No visible reaction [O, weak] | Sound only | match | - |
| Board complete | Ball shrinks (0.15 s), ghost frames (0.45 s), rising squares and glints (0.54-1.28 s), praise at +1.63 s [O] | Same | match | - |
| AMAZING! entry | Letters revealed left to right with a magenta streak and a star-ring burst. Each new letter appears slightly larger and settles (the right-hand letters look larger at 19.33 s) [O] | Shared `ShowLevelPraise` letter reveal without the per-letter overshoot | **shared issue (minor)** | Reported to the lead |
| Cover / fade-out | 0.95 s fade-in; next level at about +1.3 s; 0.67 s fade-out [O] | Shared | match (shared) | - |

No Maze Paint file changes were needed.
