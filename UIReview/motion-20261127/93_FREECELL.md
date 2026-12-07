# 93_FREECELL FreeCell: motion audit (2026-11-27)

Evidence: no recording. APK `93_FREECELL` prefab (`FreecellController`, `WinEffect` / `Finish` / `Particle_Street` ParticleSystems, `FreePile.unlockEffect` JTransition + SpriteRenderer) [D] (scratch `motion-cards/cards_fx.txt`, `misc_fx.txt`); live web build start captured (`motion-cards/caps/93_FREECELL`). Ours = `PocketArcadeApp.ReferenceFreecell.cs` + shared patience / card kit.

| Event | Original (evidence) | Ours before | Status | Change |
|---|---|---|---|---|
| Card move | `moveDuration` 0.4 s, `accelerationCurve` (same as Solitaire) [D] | same | match | dt capped at 1/30 s (shared card kit) |
| Auto moves home | cadence not in data [?] (`smallMoveCardSound` exists) | one card every 0.16 s, 0.4 s flight | unknown | - |
| Free-cell unlock | `UnlockEffect`: `BordoRounded` #00C2F0 frame 4.06 x 5.68 x 0.15 = 0.61 x 0.85 units; JTransition scale 0 -> 1 (curve slope 2 at 0) and opacity 1 -> 0 over 0.8 s [D] | lock just disappeared on re-render | **fixed** (missing effect) | cyan rounded frame on the unlocked cell, scale t(2-t), alpha 1-t^2, 0.8 s |
| Win effect | `WinEffect` (0, 1.59), scale 0.5: flat cube square #09669A to 10 x 0.5 = 5 units, life 1.5 s, opaque to 46 %, gone at 81 %; `Finish`: 10 `RatingStar_Emply` outlines from r 0.36 at 6.45 u/s (limit 1.23 u/s easing to 0, dampen 0.24), 45 deg/s spin, size 0 -> 0.6 units, life 1 s; sub-emitter `Particle_Street`: white dots 0.1 unit every 1/2.48 unit, alpha 0.67 -> 0 in 0.69 s [D] | 4 x 14 gold star bursts with gravity | **fixed** | `PatienceWinFx("93_FREECELL")`: blue square + 10 spinning star outlines with dotted trails |
| Win -> result | `winAnimationDelay` 1.1 s [D] | 1.1 s | match | - |
| Lock icon disappear | `lockIconDisappearEffect` JTransition (default 0.2 s) [D, values partly decoded] | instant | unknown | - |

Compile: PASS.
