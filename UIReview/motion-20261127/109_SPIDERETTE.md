# 109_SPIDERETTE Spiderette: motion audit (2026-11-27)

Evidence: no recording. APK `109_SPIDERETTE` prefab: same `SpiderShared` controller and animators as Spider Solitaire (`ClassicCardAnimator` moveDuration 0.4 s with the ease-out moveCurve, `jiggleDuration` 0.4, `CardSoundFx`, `gameOverPauseSeconds` 1.0, `StockpilePile.dealStaggerSeconds` 0.02, `Win_Effect` + `Stars`, `NewColumnEffect`, `LastCardTrailEffect`), only `tableauDefaultScale` 1.36 / `tableauUnlockedScale` 1.22 differ [D]. Ours = `PocketArcadeApp.ReferenceSpiderette.cs` -> `ReferenceSpider.cs` (`single = true`).

Every row of `109_SPIDERSOLITAIRE.md` applies unchanged (same code path):

| Event | Original | Ours before | Status | Change |
|---|---|---|---|---|
| Card move | 0.4 s ease-out moveCurve [D] | Solitaire curve | **fixed** | ease-out curve |
| Drop settle | 0.133 s [D] | 0.16 s | **fixed** | 0.133 s |
| Row deal | 0.02 s stagger [D] | simultaneous | **fixed** | staggered |
| Completed run | gold sparkle trail [D] | star burst at pile | **fixed** | trail |
| Completed king | arrives with the run [I] | drawn before the run landed (glitch) | **fixed** | hidden until landing |
| Add column | yellow bar + lime sparkles [D] | teal burst | **fixed** | as Spider |
| Win | gold square 5 units / 2 s + 5 Stella [D] | gold star bursts | **fixed** | as Spider |
| Win -> result | 1.0 s [D] | 1.6 s | **fixed** | 1.0 s |

Compile: PASS.

Layout follow-up (coordinator, 2026-11-27): the bottom power-button row (`PatiencePowerSpot`) no longer spreads past the 1612-high reference spacing, so on 21:9 pages (480x1152) Undo no longer touches the left edge and "Add Column" is not cut off. Tall-page empty space under the tableau left as is: the APK uses fixed card offsets (cardOffset 0.27, minFaceUpCardOffset 0.19-0.23) with no stretch, and Solitaire's `CameraAdjuster` per-aspect y offsets (yOffsetFor4d9 -0.3, yOffsetFor3 1.5) have an unknown formula [?].
