# 4_TRIS Tic Tac Toe: motion audit (2026-11-27)

Evidence: [O] `Screen_Recording_20261124_152114.mp4` 12.25-26.30 s via `specs-20261124/4_TRIS.md` and its `anim_*` strips (re-checked `anim_24.922-26.004s_draw-shrink.png`); [D] none beyond the shell; ours: code `PocketArcadeApp.ReferenceTicTacToe.cs` + shared `PocketArcadeApp.ReferenceVersus.cs`, and a Playwright capture of the live web build (`versus-arc-before-4_TRIS-ours.png`, about 5 fps, before this pass).

| Event | Original (evidence) | Ours before | Status | Change |
|---|---|---|---|---|
| Neutral pause | 0.45 s on `#414A53` [O] | 0.45 s | match | - |
| First turn page blend | 0.5 s neutral to coral [O] | 0.5 s | match | - |
| "Your turn" arc | grows 0.18-0.2 s from the bottom centre with the fill fading in, holds ~0.62 s, fades 0.35-0.4 s even without a move [O] | **invisible while growing and holding; it popped in at full alpha at 0.8 s and only showed during the fade** (capture frames 1.36-1.83 s and 4.33-4.95 s). Cause: the shell grow coroutine sets the CanvasGroup alpha to 0 on its first frame, then stops because `VersusYourTurn` renames the arc | **fixed** (shared) | `VersusYourTurn` now drives the alpha itself (fade-in with the growth, 1 through the hold; the shell fade at 0.8 s is kept). Affects every duel game that uses the arc |
| X pop-in | 58 to 114 px in ~0.16 s, linear, no overshoot [O] | 0.5 to 1 in 0.16 s linear | match | - |
| Turn change to bot | page blend 0.25-0.3 s starting ~0.3 s after the X; pill fades in over the second half (~0.15 s) [O] | 0.3 s after mark, blend 0.3 s, pill 0.13 s delay + 0.15 s | match | - |
| Bot delay | O appears 0.42-0.50 s after the pill is fully shown [O] | 0.47 s | match | - |
| O pop-in | 60 to 119 px in ~0.11-0.12 s, no overshoot [O] | 0.115 s | match | - |
| Pill leaves | fades 0.16-0.2 s after the O, over 0.05-0.1 s (pill visible ~0.8 s) [O] | 0.18 s delay, 0.08 s fade | match | - |
| Turn change to player | coral over 0.3-0.38 s starting ~0.29 s after the O; arc grows 0.17 s [O] | 0.3 s, arc 0.18 s | match (within 0.05 s) | - |
| Draw shrink start | 0.51 s after the last mark is placed (0.38 s after its pop ends) [O] | 0.38 s after placement | **fixed** | delay 0.51 s |
| Draw shrink | all marks shrink linearly to ~30 % in 0.66 s; the **last mark placed jumps to half size at the start and stays at half the others' size** (114 to 56 px at 25.25-25.33 s; 18 vs 37 px at 25.92 s) [O] | same rate (1 to 0 over 0.95 s), last mark like the others | **fixed** | last mark scaled by 0.5 during the shrink |
| After the draw | not shown (Back pressed at 25.81 s) [?] | new round on the same screen [I] | unknown | - |
| Win line / round end | not recorded [?] | white line grows 0.3 s, shell result screen [I] | unknown | - |
| Arc text/fill fade order | text disappears first, fill passes a lighter tint [O] | whole arc fades together (shell fade) | minor difference | not changed (shell timer) |
