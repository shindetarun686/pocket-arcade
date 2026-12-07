# 132_SLOPE Ball Run: motion audit (2026-11-27)

Evidence: no recording. APK `132_SLOPE` prefab: `ControllerSlope` (camera bump, speed-up, death timings), `SphereSlope`, `Ball_Trail` TrailRenderer, `Speed_Up_TEXT` Scala, helper `Muovi`/`Scala`, moving `DeathCube` Muovi, and the `VFX_Ball_Destroyed` ParticleSystems (root + `Bordo_Purple`, `Quad_Pink`, `Quad_Blue`, `Quad_White`: lifetime, speed, size, colour, limitVelocity, shape, sprites `Bordo` / `Quad`, transform scale 0.47 under Player 0.75, rotation 30 deg, maxParticleSize 0.5) [D] (scratch `motion-cards/run.py`, `pos.py`). Live run captured (`motion-cards/caps/132_SLOPE`, no death in 4.5 s). Ours = `PocketArcadeApp.ReferenceBallRun.cs`, shaders `Resources/BallRun/*` (unchanged).

| Event | Original (evidence) | Ours before | Status | Change |
|---|---|---|---|---|
| Landing camera bump | 0.2 s, intensity 2, curve 0 -> 1 (t 0.25) -> 0 [D] | same | match | - |
| Ball trail | time 0.3 s, width 0.717 -> 1, #EE5CFF -> white alpha 0 [D] | same | match | - |
| "Speed Up" text | Scala velocita 0.5 (2 s), 0 -> 1 -> 0 [D] | 1.1 x sin over 2 s | match | - |
| Boost zoom | `ZoomDuringBoost` name only [M] | FOV +6 designed | unknown | - |
| Drag helper hand | Muovi velocita 0.6 (1.67 s), sine +-200 px [D]; disappears 2 s after start [D] | same | match | - |
| Moving blocks | Muovi velocita 0.4, +-3 [D] | 2.5 s period | match | - |
| Death: ball | `deathScaleDownDuration` 0.2 s [D] | shrink 0.2 s | match | - |
| Death: frame flash | root particle, delay 0.1 s: `Bordo` square frame, 4.5 x 0.47 = 2.1 units, size 0 -> 1 by 50 % of 0.5 s, white -> #ED93ED (57 %) -> white, opaque to 58 %, gone at 79 %, camera-facing [D] | none | **fixed** (missing) | 3D frame (four bars) facing the camera, tinted per frame; fade drawn as a shrink (opaque shaders) [I] |
| Death: pieces | delay 0.3 s: 2 purple `Bordo` frames #F57FF5 0.9, 3 pink `Quad` #F16EF2 0.72, 5 cyan #2BFEFF and 2 white 0.3-0.6 (x 0.35 hierarchy scale); start speed 30 / 20-25 / 10-15 (x 0.35) from a 0.145-unit ring, speed limit 1.23 easing to 0 at 75 %, dampen 0.46, drag 1.36, no gravity, life 0.5-1 s, opaque to 42 % [D] | 16 3D cubes (pink / tower blue / white, 0.16) thrown 4-6 u/s with gravity 14, spinning, 0.8 s | **fixed** | flat camera-facing squares/frames with the data colours, sizes, damping and timing |
| Game over card | after 1.0 s [I] | 1.0 s | unknown | - |
| Reduced motion | - | no bump/zoom/particles | kept | - |

Compile: PASS.

Device-quality follow-up (coordinator, 2026-11-27): the 3D RenderTexture now matches the real screen size (long side capped at 2400 px) on devices; the 1600 px cap applies only under `#if UNITY_WEBGL` (`Reference3DTextureScale` in `ReferenceBallRun.cs`), still recreated on resize; Ball Run MSAA 2 -> 4 (Tower already 4). Headless Null-device guards unchanged.
