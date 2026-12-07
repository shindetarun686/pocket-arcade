# 81_CHESSPUZZLE Chess Puzzles: motion audit (2026-11-27)

Evidence: `WhatsApp Video 2026-11-24 at 3.24.33 PM.mp4` via spec `specs-20261124/81_CHESSPUZZLE.md`; toast entry re-measured 2026-11-27 with OpenCV (dark-bar top edge per frame, 17.0-19.8 s). Ours = `PocketArcadeApp.ReferenceChess.cs`.
Labels: [O] recording, [D] APK data, [I] inferred, [?] unknown.

| Event | Original (evidence) | Ours before | Status | Change |
|---|---|---|---|---|
| Entry | Empty board by hard cut, pieces + prompt together 0.62 s later [O] | 0.62 s | match | - |
| Select | Square colour + 64-unit move dots next frame, no lift [O] | Same | match | - |
| Move slide | 0.25-0.28 s regardless of distance, ease-out; captured piece removed ~0.1 s before arrival, no capture FX [O] | 0.27 s quad ease-out, capture removed at -0.1 s | match | - |
| Bot reply | Starts 1.42 s after landing, ~0.3 s slide [O] | 1.42 s, 0.27 s | match | - |
| Hint pulse | 1.43x in 0.16 s, hold 0.25 s, snap 0.92x, settle 0.17 s; repeats ~2.7 s later [O] | Same curve, 2.68 s period | match | - |
| Check sweat drops | Teardrops from the king, ~3-4/s, ~0.4 s life; ~2 s after mate [O] | 0.27-0.33 s interval, 0.42 s life, 2 s after mate | match | - |
| VIEW SOLUTION | Text instant, first move +0.29 s, text fades 4.9 s later over 0.7 s [O] | 0.29 s, hold 4.9, fade 0.7 | match | - |
| Solve | "Puzzle Solved!/Checkmate!" instant at the start of the mating move; buttons swap 0.66 s later [O] | Same | match | - |
| Next puzzle | Instant; solved texts fade 0.65 s [O] | ~0.7 s fade | match | - |
| Wrong-colour toast | Fades in 0.3 s **while rising ~35-40 units** with ease-out (bar top 608 -> 599 -> 589 -> 584 -> 577 px at 17.47-17.6 s, i.e. ~38 ref units still to go when first visible), holds ~1.75 s, fades out 0.35 s **without moving** [O] | Shared `ShellToast`: slides up **160** units over 0.38 s with fade, hold 1.75 (Chess passes 1.75), 0.35 s fade | differs (shared) | Not changed: `ShellToast` is in `ReferenceShell.cs`. See lead note |
| Wrong move | Not recorded; APK "Wrong move. Try again!" [D] | Independent nudge + text | unknown | - |

Lead note (shared component): the recorded toast rises roughly 50-80 ref units (ease-out, ~0.4 s), not 160. Suggested: in `ShellToast` use `UiMotion.Slide(toast, new Vector2(0, -60), .38f)`; the hold and 0.35 s fade-out already match.
Compile: PASS (no Chess changes).
