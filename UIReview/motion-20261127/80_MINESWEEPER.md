# 80_MINESWEEPER Minesweeper: motion audit (2026-11-27)

Evidence: `Screen_Recording_20261124_152114.mp4` 113-122.3 s (spec `specs-20261124/80_MINESWEEPER.md`; mine cascade 117.5-120.3 s re-measured by pink-tile detection, `motion-b/mines.py`); APK `floodDelayStep 0.04`, `explodeDelayStep 0.07` [D]. Ours = `PocketArcadeApp.ReferenceMinesweeper.cs`.

| Event | Original (evidence) | Ours before | Status | Change |
|---|---|---|---|---|
| Flood reveal | Ring by ring, 0.04-0.05 s per ring [O]; `floodDelayStep 0.04` [D] | 0.045 s per ring | **fixed** (tiny) | 0.04 s per ring |
| Tile crumble | Tile breaks into 5-10 px white crumbs that drop and fade in 0.4-0.5 s; numbers at once [O] | Same | match | - |
| Mine explosion | Red cell + black mine, 4-5 black shards out to ~80 px and fading in 0.22 s, grey smoke ~100 px until ~0.6 s [O] | 5 shards ~86 px, 0.24 s; 3 puffs to 0.6 s | match | - |
| Level Failed modal | 0.6 s after the tap; 0.21 s fade [O] | 0.6 s; shared 0.26 s fade, dim instant | shared issue | see lead notes |
| NO THANKS > mine cascade | Modal gone at once; exploded mine flashes +0.24 s; first new mine +0.405 s; then one at a time in random order, 0.05-0.13 s apart (118.046, .129, .212, .265, .331, .430, .497 ...), last at +2.29 s; each pale pink with a small burst + puff (~0.3 s) [O]. `explodeDelayStep 0.07` [D] | Flash +0.24 s, then **all mines squeezed into 0.8 s** because the final screen came at the shared default 1.2 s | **fixed** | first mine +0.405 s, random 0.06-0.14 s gaps (seeded per board) |
| LEVEL FAILED screen | Fades 0.26 s, ~1.0 s after the last mine (+3.28 s after NO THANKS) [O] | +1.2 s (during the cascade) | **fixed** | `ShowLevelFailed(..., finalDelay)` = 0.405 + gaps + 1.0 s |
| Flag place / remove | Not recorded [?] | Pop 0.2 s | unknown | - |
| Win | Not recorded; streak game [I] | Pills +1.18 s, overlay +2.2 s (Hangman timings) | unknown | - |

Compile: PASS.
