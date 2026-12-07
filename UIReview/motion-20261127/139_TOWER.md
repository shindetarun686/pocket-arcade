# 139_TOWER Tower: motion audit (2026-11-27)

Evidence: no recording. APK `139_TOWER` prefab (`ControllerTower` start animation, `Stack`/`StackLost` fields, `Background Elements` Stars / Shooting star ParticleSystems, cloud `Muovi`, `JTransition`s) and the perfect-effect prefabs `PerfectEffectSimplePrefab` (`_particleSystem` = `PerfectSimplePlacement (3)`) and `PerfectEffectBonusAltPrefab` (`_particleSystem` = `PerfectPlacement`; active child `Flash`; `FireworksWin`, `Explosion`, `Firework` inactive) [D] (scratch `motion-cards/tower_fx.txt`, `psgo.py`). Live intro + taps captured (`motion-cards/caps/139_TOWER`). Ours = `PocketArcadeApp.ReferenceTower.cs`, shader `Resources/Tower/TowerSlab.shader` (unchanged).

| Event | Original (evidence) | Ours before | Status | Change |
|---|---|---|---|---|
| Intro camera | `startAnimDuration` 1.5 s, `startAnimEase` 3 (OutSine) [D] | 8-unit drop, 1.5 s OutSine | match (offset [I]) | - |
| Slab slide | `baseSpeed` 8.1, `incrementSpeed` 0.8 [D] | same | match | - |
| Overhang falls | `sliceTime` 0.2, `sliceForce` 450, gravity [D] | simple push + gravity 30 | match (approx.) | - |
| Placement brighten | `Brighten` name only [M] | 0.25 s flash | unknown | - |
| Perfect: glow square | sprite `stackEffectGradientFadeOut` under the slab, `perfectEffectDelayUntilClose` 0.5 [D] | expanding soft square ring 0.5 s | match | - |
| Perfect: particles | `PerfectSimplePlacement (3)`: 33 glow dots from the slab's edges (BoxEdge 6.4 x 6.4), speed 5 u/s, life 1 s, size 0.054 -> 0.11 units, colour #FFD2FC -> #F9FF8F, alpha 0 -> 0.56 (19 %) -> 0 [D]; direction up [I] | 9 white stars flying sideways, spinning | **fixed** | 33 rising glow dots on the edges; effects now follow the slab while the camera rises |
| Perfect streak counter | `PerfectStackFeedback` diamond + number [D] (timing [?]) | 0.7 s rise/fade | unknown | - |
| Bonus (slab grows) flash | `PerfectPlacement/Flash`: #FF00AB glow 7 units, size 0.46 -> 1 (ease-out), alpha 0 -> 0.87 (18 %) -> 0, life 0.6 s [D] | 300 x 220 px pink glow, linear grow | **fixed** | 7-unit round glow with the data curves |
| Bonus sparks | `PerfectPlacement`: 16 sparks from the edges, speed 0.06-21 limited to 1 u/s (dampen 0.4, drag 2.38), 0.18-0.3 units, #FFD2FC -> #F9FF8F, life 0.5 s, cream #FFFAB1 trails [D] | 12 gold/white stars with gravity (FireworksWin look, but that object is **inactive** in the prefab) | **fixed** | edge sparks with dotted cream trails; gold burst removed |
| Sky colour change | `clicksPerTransition` 10 [D], blend time [?] | 1 s blend | unknown | - |
| Stars | `Stars` PS: 150/s, life 5 s, flickering size curve [D] | static points with alpha twinkle | approx. | - |
| Shooting star | velocityOverLifetime (-2, -2): moves **down-left**, trail 0.17 s [D] | streak moving down-right | **fixed** | travels right -> left, streak angle mirrored |
| Clouds / Sun / Rim | inactive in the prefab [D] | not drawn | match | - |
| Miss -> Level Failed | `GameOver` + revive [M]; 1.1 s [I] | 1.1 s | unknown | - |

Compile: PASS.

Device-quality follow-up (coordinator, 2026-11-27): the 3D RenderTexture now matches the real screen size (long side capped at 2400 px) on devices; the 1600 px cap applies only under `#if UNITY_WEBGL` (`Reference3DTextureScale` in `ReferenceBallRun.cs`), still recreated on resize; Ball Run MSAA 2 -> 4 (Tower already 4). Headless Null-device guards unchanged.
