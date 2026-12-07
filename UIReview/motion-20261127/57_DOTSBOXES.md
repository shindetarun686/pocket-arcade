# 57_DOTSBOXES Dots and Boxes: motion audit (2026-11-27)

Evidence: [O] `Screen_Recording_20261124_152114.mp4` 81.9-100 s via `specs-20261124/57_DOTSBOXES.md` and its strips; [D] `DotsBoxesController` / `DotsBoxesCPU` values already in the code; ours: `PocketArcadeApp.ReferenceDotsBoxes.cs` + `PocketArcadeApp.ReferenceVersus.cs`.

| Event | Original (evidence) | Ours before | Status | Change |
|---|---|---|---|---|
| Neutral pause | 0.5 s lavender [O] | 0.5 s | match | - |
| Page blends | 0.5 s every turn [O] | 0.5 s | match | - |
| First arc | starts 0.2 s into the blend, grows 0.27 s [O] | same | match | - |
| Line draw | appears ~0.04 s after the tap, grows from its midpoint 37 -> 85 px in 0.12 s, ease-out [O] | 0.43 -> 1 in 0.12 s ease-out | match | - |
| Previous line to grey | instant, same frame [O] | instant | match | - |
| Box fill | 0.22 s after the tap, grows from a ~12 px square at the centre in 0.17 s, ease-out [O] | 0.21 s, 0.17 s | match | - |
| Score change | on the tap frame [O] | on the tap | match | - |
| Turn to bot | blend starts 0.37 s after your line; pill fades in 0.05 s into it over 0.16 s [O] | same | match | - |
| Bot delay / pill out | line 1.13 s after the blend starts; pill starts fading 0.08 s before the line (visible ~1.0 s) [O]; APK `_delayToStartTurn` 1.2/1.1/1.0 [D] | same | match | - |
| Turn to player | blend 0.42 s after the bot line, arc grows 0.17 s [O] | same | match | - |
| "Your turn" arc visibility | visible while growing and holding [O] | invisible until the fade (shared bug) | **fixed** (shared) | see `4_TRIS.md` |
| Extra turn | page stays, no arc, no pill [O] | same | match | - |
| Quit dialog | fades in 0.13 s, no scale [O] | 0.13 s fade | match | - |
| Bot box colour, end of game | not recorded [?] | APK blue box colour, shell result after 1.5 s [D]/[I] | unknown | - |
