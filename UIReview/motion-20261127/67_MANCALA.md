# 67_MANCALA Mancala: motion audit (2026-11-27)

No recording exists. Evidence: [D] `data.unity3d` root `67_MANCALA` (resources.assets 97892) decoded read-only this pass (session scratch `duel-motion/mancala_fx.json`, `mancala_fx.txt`): `MancalaController`, `Hole` fields and the ParticleSystems `CaptureEffect`, `CaptureEffect/Stars` (sprite `RatingStar_Emply`) and `Mancala/FreeMove` (sprite `Cerchio_128`). Earlier sheet: `apk-ui-analysis-20261126/67_MANCALA.md`. Ours: `PocketArcadeApp.ReferenceMancala.cs`.

| Event | Original (evidence) | Ours before | Status | Change |
|---|---|---|---|---|
| Sowing | `delayBetweenBalls` 0.2 s, `moveToCenterDuration` 0.3 s, `moveToCenterCurve` quadratic ease-out [D]; physics heaping (Rigidbody2D) [D] | 0.2 s stagger, 0.3 s ease-out, +30 % lift [I] | match (lift is ours) | - |
| Hole flash on a ball | `enterBallColor` (#34383C pits, #D65C56 / #0190B2 Mancalas) back to normal over `timeToResetColor` 1.5 s along `enterBallCurve` (0 -> 1, slopes 2 -> 0 = **ease-out**) [D] | linear 1.5 s blend | **fixed** | ease-out with a per-hole token |
| Capture effect | per hole: `CaptureEffect` = one white soft flash, size 2 units x (0.30 -> 1), alpha peak 0.29 at 16.5 %, life 0.4 s; `Stars` = 10 white RatingStar_Emply stars from a ring of radius 0.63, speed 3 clamped to 1.23 x (1 -> 0 at 57 % of the life, dampen 1), size 0.78 x (0 -> 0.263 at 68 %), alpha 0 -> 1 at 44 % -> 0, life 0.8-1.0 s (1 unit = S / 0.9 px: Local/Shape scaling ignores the board's 0.9) [D] | 8 gold NutsFx stars flying out 0.6 s | **fixed** | as data, at the capture pit and the opposite pit [I which pits] |
| Free move (+1 Turn) | Mancala `FreeMove`: 20 white dots from a 1.69-unit edge, speed 2.1-6.3 units/s, size 0.08-0.13 units, life 0.5-1.0 s, size held then shrinking to 0 in the last 16 %, noise 0.23 [D] | 7 player-coloured stars | **fixed** | as data; emission side (outwards) and noise omitted [I] |
| "+1 Turn" pill | tutorial pill [D]; motion [?] | pop 0.2 s, fade after 1.1 s [I] | unknown | - |
| Page blend | `timeToChangeBackground` 0.5 s [D] | 0.5 s | match | - |
| Bot delay | `timeToPlay` 2.0 s [D] | 2 s (1.2 s on an extra bot turn) | match / [I] | - |
| "Your turn" arc | shell piece [I] | invisible until the fade (shared bug) | **fixed** (shared) | see `4_TRIS.md` |
| Round end | shell [I] | shell result | unknown | - |
