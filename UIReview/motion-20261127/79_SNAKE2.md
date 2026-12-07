# 79_SNAKE2 Snake: motion audit (2026-11-27)

Evidence: no recording. APK `79_SNAKE2` prefab (`SnakeGame` fields, `Pendolo`/`Muovi` tongue tweens) and the `EatEffect` / `CrashEffect` prefabs: every ParticleSystem module decoded (lifetime, speed, size, sizeOverLifetime, colorOverLifetime, limitVelocity, shape, texture-sheet sprite) [D] (scratch `motion-cards/run.py`, `uv.py`; sprites `Star2`, `Stella`, `Cerchio_128`, `HitEffect`). Scale: 1 world unit = 1 cell [I] (`GameScaler` target width 17 = board width). Live run captured to a wall crash (`motion-cards/caps/79_SNAKE2`). Ours = `PocketArcadeApp.ReferenceSnake.cs`.

| Event | Original (evidence) | Ours before | Status | Change |
|---|---|---|---|---|
| Movement | 5 / 7.5 / 10 moves/s, interpolated (`smootheningAmount` 0.65, formula [?]) [D] | linear interpolation per step | match (formula unknown) | - |
| Eat: main flash | `EatEffect` root: 1 white **Star2** sparkle, size 4-6 cells, random angle, size curve 0 -> 1 (slope 3.06), life 0.4 s, opaque to 47 % then fading [D] | none | **fixed** (missing) | added |
| Eat: Stars | 5 white Star2, within 1 cell (cone base r 1), size 0 -> 0.44 cell at 63 %, alpha 0 -> 1 (44 %) -> 0, life 0.8-1 s, speed limited to 1.23 cells/s easing to 0 (nearly still) [D] | 5 white/yellow stars flying 2.6 cells/s, spinning | **fixed** | data values (white, still, no spin) |
| Eat: AppleParts | 5 #FE5F57 discs (Cerchio_128) within 0.17 cell, size 0 -> 0.77 cell (46 %) -> 0 (68 %), life 0.3-1 s, damped (dampen 0.84) [D] | 7 red/dark-red discs flying 3.2-4.8 cells/s with gravity | **fixed** | data values |
| Eat timing | food removed when the head reaches it (half a step) | same | match | - |
| Head chomp pulse | not in data [?] | x1.14 for 0.22 s (designed) | unknown | kept |
| Crash: main | `CrashEffect` root: white **Stella** 3 cells, random angle, size 0 -> 1 (slope 3.06), life 0.3 s, opaque to 47 % [D] | white disc 1.1 cells growing x2.6, 0.35 s | **fixed** | Stella star |
| Crash: Hit | Stella 1.2 cells (0.6 x size curve 2), life 0.2 s, alpha 1 -> 0 [D] | - | **fixed** (missing) | added |
| Crash: Hit/Particle | 3 black `HitEffect` wedges, stretched billboards on a 0.8-cell arc of 100 deg, life 0.3 s [D] (arc orientation [I]: facing the wall) | 8 white/yellow dots flying 4.2 cells/s | **fixed** | 3 black wedges pointing outwards |
| Crash shake | no shake field in `SnakeGame` / `CrashEffect` [?] | board Shake 0.36 s | unknown | kept (not evidenced either way) |
| Tongue | `Pendolo` + `Muovi` tweens exist but the `Tounge` objects are inactive in the prefab [D] | none | match | - |
| Game over card | after 1.1 s [I] | 1.1 s | unknown | - |
| Start hint hand | no tutorial in the original (`hasTutorial=0`) [F]; designed | 1.6 s swipe loop | n/a | - |

Compile: PASS.
