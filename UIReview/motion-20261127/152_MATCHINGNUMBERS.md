# 152_MATCHINGNUMBERS (Matching Numbers): motion audit, 2026-11-27

Evidence: [O] = original recording `Screen_Recording_20261124_152006.mp4` as measured in `specs-20261124/152_MATCHINGNUMBERS.md` §3 (strips `frames/152_MATCHINGNUMBERS/anim_*`). [D] = `GameCompletePromptView` (from the 2026-11-25 audit). Ours = `PocketArcadeApp.ReferenceMatching.cs`, checked value by value. It was not re-captured in this pass because the web demo was too slow under parallel load.

| Event | Original | Ours | Status | Change |
|---|---|---|---|---|
| Select | Light-blue fill about 0.13 s after the tap [O] | Same | match | - |
| Match | Solid blue squares joined by a connector shrink into a thin line (about 0.25 s); sparkles at both ends at about +0.26 s [O] | Squares 0.25 s, sparkles at 0.26 s (life 0.38) | match | - |
| "+1" | Pops to a peak, then shrinks to rest; holds about 0.37 s; flies to the mode score while shrinking (about 0.22 s); the score updates 1.34 s after the second tap [O] | `MatchingPlusOne` follows the same timeline | match | - |
| Hint | Orange pair in one frame, about 0.15 s after the tap [O] | Same | match | - |
| "Well Spotted!" | Scale keyframes 0.75 → 1.13 → 1 (0.25 s), wink, exit swell 1.09 → 0 (0.16 s); visible for 2.0 s [O] | `WellSpottedTimes` / `Scales` are the measured keyframes | match | - |
| "Well Spotted!" trigger | Shown after the hint-assisted diagonal pair only [O]; rule unknown [?] | Non-neighbour matches | unknown | kept |
| Continue dialog / Restart | Instant; fresh board cuts in with no transition [O] | Same | match | - |
| No more matches | Pop 0.78 → 1.08 → 1 over 0.18 + 0.08 s, hold 2.2 s, fade 0.18 s [D] | `MatchingNoMoreMatches` | match (D) | - |

No Matching Numbers file changes were needed.
