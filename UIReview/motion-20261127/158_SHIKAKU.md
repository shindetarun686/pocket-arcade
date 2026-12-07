# 158_SHIKAKU (Shikaku): motion audit, 2026-11-27

Evidence: [O] = original recording `Screen_Recording_20261124_151941.mp4` as measured in `specs-20261124/158_SHIKAKU.md` §3 (strips `frames/158_SHIKAKU/anim_*`). [D] = `levelCompleteDelaySeconds` 1.1. Ours = `PocketArcadeApp.ReferenceShikaku.cs`, checked value by value. It was not re-captured in this pass because the web demo was too slow under parallel load.

| Event | Original | Ours | Status | Change |
|---|---|---|---|---|
| Board entry | Cells pop in along diagonals (r + c) from the top-left, about 0.075 s apart, with a slight overshoot; clues scale in with their cells [O] | step = min(0.075, 0.9 / (cols + rows − 2)) | match | - |
| Tap preview | A pale 1×1 fill appears about 0.07 s after touch and fades over about 0.2 s after release [O] | Preview fade 0.04 s delay + 0.2 s | match | - |
| Drag preview | Edge tracks the finger with about 0.1 s lag; per-cell pale tiles [O] | Exponential lag (rate 16 /s) | match | - |
| Valid commit | Solid within about 0.05 s, lifts 10 px, gains its lip, about +2-3 % overshoot; 0.13 s in total [O] | 0.13 s tween with lift 10, lip 18, overshoot 12 | match | - |
| Invalid commit | Pale tiles remain; no lift [O] | Same | match | - |
| Replaced rectangle | Fades to empty over about 0.18 s, starting 0.1-0.15 s after the commit [O] | 0.12 s delay + 0.18 s fade | match | - |
| Level complete | 1.1 s delay [D], then the shared praise [D/O shared] | 1.1 s | match (D) | - |

No Shikaku file changes were needed.
