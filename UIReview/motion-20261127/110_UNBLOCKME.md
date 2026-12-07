# 110_UNBLOCKME Escape: motion audit (2026-11-27)

Evidence: `WhatsApp Video 2026-11-24 at 3.24.34 PM.mp4` via spec `specs-20261124/110_UNBLOCKME.md` (per-frame piece tracking) and frames `specs-20261124/frames/110_UNBLOCKME/`. Ours = `PocketArcadeApp.ReferenceEscape.cs`; shared transition `PocketArcadeApp.HowToPlay.cs` (read only).
Labels: [O] recording, [D] APK data, [I] inferred, [?] unknown.

| Event | Original (evidence) | Ours before | Status | Change |
|---|---|---|---|---|
| Entry | Hard cut, no vehicle intro, Undo inactive [O] | Same | match | - |
| Slide after a swipe | Follows the finger, then eases into the cell in ~0.25 s, strong ease-out, no overshoot; 2 cells also ~0.25 s [O] | Cubic ease-out 0.25 s | match | - |
| Motion streak | Faint dark streak behind the vehicle, fades ~0.1 s after it stops [O] | Same (0.1 s fade) | match | - |
| Blocked drag | No motion, no shake [O] | Clamped, no motion | match | - |
| Undo activation | Turns yellow during the first move, instantly [O] | Same | match | - |
| Truck exit | ~0.29 s, fast start decelerating slightly, clipped by the screen edge; orange-brown smoke streaks top/bottom, gold/white star trail fading by ~+0.25 s [O] | 0.3 s, 1-(1-t)^1.5, two smoke streaks, star trail life 0.3-0.5 s | match | - |
| Cover start | 0.05 s after the truck leaves [O] | 0.05 s | match | - |
| NEXT LEVEL word / cover / burst / swap | Shared NextLevelTransition [O] | Shared `ShowLevelPraise(next, "NEXT LEVEL")` | n/a (shared) | - |
| Header sparkle on the new "Level N" | One NewLevelEffect: two white dots cross the label, then a ring of small dots expands and fades [O] | The shared transition already plays `ShellNewLevelEffect`, **and** Escape added its own ring of 14 stars + a label pulse on arrival: a doubled effect | **fixed** | Removed Escape's extra sparkle; only the shared NewLevelEffect runs |
| Hint | Not recorded [?] | Ghost + arrow, pulse | unknown | - |

Compile: PASS.
