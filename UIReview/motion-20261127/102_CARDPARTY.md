# 102_CARDPARTY Color Cards: motion audit (2026-11-27)

Evidence: no recording. APK `102_CARDPARTY` prefab: `CardPartyCardAnimator` (moveDuration, moveCurve), pile `dealStaggerSeconds`, `CardPartyHudController` delays, `CardPartyPlayerTurnIndicator` (_moveDuration, _moveCurve), `CardPartySelectColorWidget`, `CardPartyFlash`, `ChangeColorEffect` / HUD `WinEffect` ParticleSystems, `LastCardAnimation` Scala [D] (scratch `motion-cards/cards_scan.txt`, `misc_fx.txt`); live start captured with a CDP screencast (`motion-cards/caps/102_CARDPARTY`). Ours = `PocketArcadeApp.ReferenceColorCards.cs`.

| Event | Original (evidence) | Ours before | Status | Change |
|---|---|---|---|---|
| Card flight curve | moveCurve (0,0,0) (0.101, 0.099, slope 1.90) (1,1,0) [D] | piecewise approximation | **fixed** | exact keys (`CardKitDealCurve`) |
| Opening deal | moveDuration 0.5 s, `_playerDealStaggerSeconds` 0.021 [D] | 0.4 s flights; **glitch [O ours]**: each dealt card vanished on landing, seats empty for up to 0.7 s (capture 1168-1309 ms) | **fixed** | 0.5 s flights; landed cards stay until the hands are drawn |
| Discard / draw flights | 0.5 s [D] | 0.5 s; landed card vanished until the next table redraw (old discard / short hand visible meanwhile) | **fixed** (glitch) | landed flight cards stay until the redraw (`ColorCards.Dealt`, cleared in `pump`) |
| Turn indicator | `_moveDuration` 0.3 s, `_moveCurve` = ease-in-out quad (0.143 -> 0.041, 0.286 -> 0.163, 0.5 -> 0.5) [D] | 0.3 s ease-out | **fixed** | ease-in-out quad |
| Field colour change | `_colorTweenDuration` 0.5 s; `_suitColorFieldDiscardDelay` 0.6, `_suitColorFieldSelectedDelay` 0.1 [D] | 0.4 s; delays 0.6 / 0.1 | **fixed** | 0.5 s |
| Wild colour chosen | `ChangeColorEffect`: white Star2 flash 0.71 units (size 0.29 -> 1, life 0.4 s, opaque to 47 %); `Rings`: soft glows 4 units (x 0.82 -> 0.94) at 0 / 0.3 / 0.6 s, life 1 s, alpha 0 -> 1 (48 %) -> 0; `Stars`: 8 still Star2 sparkles on a 0.61-unit ring, size peak 0.26 units, life 0.3-2.35 s [D] | 12 suit-coloured stars flying out and rising | **fixed** | data effect (glow alpha 0.8 instead of additive 1.0 [I]) |
| Winner | HUD `WinEffect`: `Explosion` #FFBB00 glow 1.52 units growing (slope 2), alpha in 8 % / out from 63 %, 0.74 s; root `Rotazione` 1 turn/s carrying `SparkleEffect` 1.71 units out, gold Star2 sparkles every 1/3.41 unit, life 0.5-1 s [D] | 26 rising multi-colour stars | **fixed** | gold glow + 2.6 s orbiting sparkle trail (TrailRenderer omitted) |
| HUD flashes (skip / +1 / +4 / reverse) | `CardPartyFlash.ShowTime` 0.25 s [D] | 0.25 s in, hold, 0.25 s out | match | - |
| Last card pulse | `LastCardAnimation` Scala velocita 1.6, 0 -> 1 -> 0 [D] | 1.6 Hz pulse | match | - |
| Direction arrows reverse | `_playDirectionAnimationReverseDelay` 0.5 s [D] | 0.5 s | match | - |
| Take 1 / 4 | `_drawCardsDealDelay` 0.75 s [D] | 0.75 s | match | - |
| Game over pause | `_gameOverPauseSeconds` 3.0 s [D] | 3.0 s | match | - |
| Colour picker | `_showColorSelectPopupDelay` 0.5, `_buttonSequenceDelay` 0.25 [D] | Pop after 0.5 s (buttons together) | partly | button sequence not modelled |

Compile: PASS.
