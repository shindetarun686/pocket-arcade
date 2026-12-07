# 60_SLIDINGPUZZLE Sliding Puzzle: motion audit (2026-11-27)

Evidence: `WhatsApp Video 2026-11-24 at 3.24.35 PM (2).mp4` (spec `specs-20261124/60_SLIDINGPUZZLE.md`), five slides re-measured with a per-cell gap fraction (`motion-b/slide.py`); APK `moveSpeed 4.0`, `FinalImage/Solve` particle systems [D]. Ours = `PocketArcadeApp.ReferenceSliding.cs`.

| Event | Original (evidence) | Ours before | Status | Change |
|---|---|---|---|---|
| Entry / scramble | Game fades in already scrambled; arrangement changes every frame (~24/s) for 1.95 s, then stops at once [O] | 1.95 s, new arrangement every 1/24 s | match | - |
| Slide | 0.16-0.18 s per slide (7.34, 12.05, 15.63, 20.26, 26.21 s); source-cell gap fraction 0.19/0.38/0.67/0.85/1.0 at ~0.02/0.05/0.105/0.14/0.19 s: **almost linear with a soft stop** [O, re-measured] | 0.15 s cubic ease-out (70 % of the way after one third) | **fixed** | 0.17 s, 1-(1-t)^1.25 |
| Slide trigger | Tap or drag toward the gap; motion starts ~0.08 s after touch-down (at the drag) [O] | Tap (release) or drag start | match [I] | - |
| Repeat rate | Fastest 0.37 s between slides [O] | Input blocked only during the slide | match | - |
| Final image | APK `FinalImage` + `Solve`/`Stars` particles [D, values not decoded]; not recorded | Picture fades in 0.5 s + sparkle, result 0.9 s later | unknown | - |
| Quit dialog | `closeNeedsConfirmation=1` [D]; recorded look from Dots and Boxes, 0.13 s fade [O] | Same | match | - |

Compile: PASS.
