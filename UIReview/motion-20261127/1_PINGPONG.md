# 1_PINGPONG Ping Pong: motion audit (2026-11-27)

No recording exists. Evidence: [D] `apk-ui-analysis-20261126/1_PINGPONG.md` and its full scene probe (`scratchpad/apk-pingpong/pp_full.json`): the scene has **no ParticleSystem, Transizione or Animator** for hits or points; only the ball trail, height scaling and shadows. Ours: `PocketArcadeApp.ReferencePingPong.cs`, `PingPongRefModels.cs`.

| Event | Original (evidence) | Ours | Status | Change |
|---|---|---|---|---|
| Shot flight | `tempoAnimazione` 0.9 s, Bezier handles 3.99 / 2.86, `curvaAnimazione` Hermite slopes 1.3627 / 0.3368, spin 0.3 [D] | same constants in the model | match | - |
| Ball height scale | `ScalaInBaseAdAltezza`: 1 -> 1.4 between heights 1 and 5, 1 -> 0.7 between -1 and -5 [D] | same | match | - |
| Trail | TrailRenderer 0.3 s, width 1.5 -> 0, alpha 0 -> 1 at 57 % -> 1, white [D] | 18 samples at 60 Hz, same width/alpha ramps | match | - |
| Shadows | table shadow offset with height (`modificatoreAltezza` 0.8), floor shadow +0.3 [D] | 0.25 x height offset, floor +0.3 | partly ([I] factor) | - |
| Racket follow | `lerpVelocitaRacchetta` 0.5, CPU 0.15-0.2 [D] | same | match | - |
| Hit effect | only the "PingPong1" sound [D]; no visual effect object exists | racket scale pulse 1.08 for 0.15 s [I] | ours only | kept (small, not evidenced either way) |
| Point scored | no effect object [D] | score digit pop 0.25 s [I] | ours only | kept |
| Serve hint hand | tutorial `Mano` [D]; in-game use [?] | swipe loop until the first serve [I] | unknown | - |
| Round end | shell victory screen [D tutorial] | shared versus result | match (shell) | - |

No changes were needed in this file; the shared arc fix does not apply (Ping Pong has no "Your turn" arc).
