# 92_FLOW Color Connect: motion audit (2026-11-27)

Evidence: `Screen_Recording_20261124_152114.mp4` 160.4-162.5 s, re-measured with OpenCV frame by frame (pure-dot mask `b>230`, row profiles through the dot centres (3,2) and (4,4)); spec `specs-20261124/92_FLOW.md`. Crops: `92_FLOW-connect-pulse-ring-crops.png` (160.58 / 160.79 / 161.46 / 161.66 / 161.75 / 161.90 / 162.17 s). Ours = `PocketArcadeApp.ReferenceColorConnect.cs` (code timings; the live web demo is an older build and was not rebuilt).
Labels: [O] recording, [D] APK data, [I] inferred, [?] unknown.

| Event | Original (evidence) | Ours before | Status | Change |
|---|---|---|---|---|
| Entry | Hard cut from the white splash, no board intro [O] | No intro | match | - |
| Press on a dot | 140-unit translucent halo (dot colour ~50%) appears under the finger at once [O] | Same, 140, alpha .5 | match | - |
| Press: partner dot | No pulse. An apparent 87->110 width change at 160.62-160.95 is the halo overlapping the measurement; the crop at 160.79 shows the partner at normal size [O] | None | match | - |
| Drag | 34-unit path, round joins, extends/retracts cell by cell, halo follows the finger [O] | Same | match | - |
| Release on the partner | Halo gone in the same frame, path cells tinted at once [O] | Same | match | - |
| Path cell tint | `#283352` measured on the blue path (spec `#26314F`) [O]; it is lighter than a plain mix of cell and dot (the red channel rises) | Lerp(cell, dot, .2) = `#1D3051` | **fixed** | Lerp(cell, Lerp(dot, white, .22), .2) = `#273652` for blue |
| End-dot pulse on connect | Pure dot radius 43 -> 45 -> 49 -> 53 -> 55 (1.26x) at +0.04/.08/.12/.16 s, 51 / 47 at +.22/.25, back to 43 by **+0.33 s**; both ends equal [O] (the spec's 1.13x / 0.42 s measured the dot plus a darker band) | 1.13x at .16 s, back by .42 s | **fixed** | 1.26x at .16 s, back by .33 s |
| Connected ring | After the pulse a translucent disc of the dot colour (~22% over the tinted cell, `#1F3F72` for blue) of radius ~60 (diameter ~120) stays behind the dot; it spreads to ~64 at +0.35 s with a briefly darker band at the dot edge, then settles [O] | Opaque ring, dot colour x0.72, diameter 95 | **fixed** | Ring = dot colour alpha .22, diameter 120; it pulses 1.08x over 0.55 s (peak .3 s) with the dot |
| Hint | Not recorded [?] | Lays one pair, pulse | unknown | - |
| Level complete | Not recorded [?] | Pairs pulse in turn, then shared praise transition | unknown | - |
| Back | Fade to white 0.15 s (shared shell) [O] | Shared | n/a (shared) | - |

Compile: PASS (`Tests/Compile-WithoutEditor.ps1`).
