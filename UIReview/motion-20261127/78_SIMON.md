# 78_SIMON Sound Memory: motion audit (2026-11-27)

Evidence: `Screen_Recording_20261124_152114.mp4` 59.3-77.2 s (spec `specs-20261124/78_SIMON.md`); APK `playbackSpeedMul 0.85`, `playbackSpeedIncreaseStep 0.025` after 4, limit 1.15 [D]. Ours = `PocketArcadeApp.ReferenceSoundMemory.cs`.

| Event | Original (evidence) | Ours before | Status | Change |
|---|---|---|---|---|
| Pad light | Instant switch to a pale tint and back, no scale/glow, lit 0.30-0.33 s [O] | Instant tint, 0.33 s | match | - |
| Playback pitch | 0.62-0.67 s onset to onset [O] | 0.64-0.65 s, scaled by APK speed-up after round 4 [D] | match | - |
| Player press | Lights ~0.08 s after touch-down, stays lit ~0.3 s regardless of release [O] | Lights on click (release), 0.33 s | minor [I] | not changed: switching to pointer-down would change the tested button contract; noted |
| Score +1 | Digit and both pills change on the completing press; digit white > `#FCE908` 0.26 s, hold 0.17 s, back 0.3 s, no scale [O] | Same | match | - |
| Start flash | Same yellow flash on "0" at game start [O] | Same | match | - |
| Round gap | 0.99-1.01 s from the completing press to the next playback; 1.0 s from entry [O] | 1.0 s | match | - |
| ALL TIME ripple | +0.34 s, 23 > 94 px over 0.62 s, two more pulses (0.75 s, 1.08 s), gone 1.37 s, once per session [O] | Same | match | - |
| Exit | Fade to white 0.13 s, no confirmation [O] | Shared exit | n/a (shared) | - |
| Mistake / Save Me | Not recorded [?] | 0.75 s then shared Level Failed | unknown | - |

No change needed. Compile: PASS.
