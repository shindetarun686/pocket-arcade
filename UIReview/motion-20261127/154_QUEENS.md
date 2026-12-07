# 154_QUEENS (Petdoku): motion audit, 2026-11-27

Evidence: [O] = original recording `Screen_Recording_20261124_151829.mp4` as measured in `specs-20261124/154_QUEENS.md` §3 (strips `frames/154_QUEENS/anim_*`). [D] = `QueensController.levelCompleteDelaySeconds` 1.0. Ours = `PocketArcadeApp.ReferencePetdoku.cs`, checked value by value. It was not re-captured in this pass because the web demo was too slow under parallel load.

| Event | Original | Ours | Status | Change |
|---|---|---|---|---|
| Board entry | Diagonal wave from bottom-left; 0.062 s per step; each tile goes from 30 % to 100 % scale with alpha 0→1 over about 0.2 s; the content appears with its tile [O] | step = 0.62 / (2n − 2) (0.062 for 6×6); 0.2 s from 0.3×, ease-out | match | - |
| X mark | Stroke 1 about 0.10 s, a white rounded-square flash (about 0.35 alpha), then stroke 2 about 0.12 s; ease-out; no tile bounce [O] | 0.10 s / 0.08 s flash (0.36) / 0.12 s | match | - |
| Drag marking | Each entered tile plays its own X animation, overlapping in time [O] | Same | match | - |
| Tap on a given cat | Nothing happens [O] | Nothing | match | - |
| Hint modal | Panel appears in one frame; dim fades in 0.21 s to black 65 %; the flagged tile pops above the dim in about 0.13 s, about 0.33 s later [O] | 0.21 s dim, highlight 0.33 s + 0.13 s | match | - |
| APPLY | Modal vanishes in one frame; the X shrinks away in about 0.09 s [O] | 0.09 s shrink | match | - |
| Wrong cat / heart loss | Not recorded [?] (Pointers shows a heart swell-and-float, but Petdoku uses a different lives view [D]) | Ghost cat, shake, heart pop | unknown | kept |
| Level complete | 1.0 s delay [D], then the shared praise; the board animation is not recorded [?] | 1.0 s, then shared praise | match (D) | - |

No Petdoku file changes were needed.
