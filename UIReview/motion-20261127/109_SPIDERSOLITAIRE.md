# 109_SPIDERSOLITAIRE Spider Solitaire: motion audit (2026-11-27)

Evidence: no recording. APK `109_SPIDERSOLITAIRE` prefab: `SpiderShared` `ClassicCardAnimator` / `CardSoundFx`, `SpiderGameController` (`gameOverPauseSeconds`, `winEffect`, `trailEffect` = `LastCardTrailEffect`, `newColumnEffect`), `ClassicCardPile.dealStaggerSeconds`, tableau column animators [D] (scratch `motion-cards/cards_scan.txt`, `cards_fx.txt`, `misc_fx.txt`); live start captured (`motion-cards/caps/109_SPIDERSOLITAIRE`). Ours = `PocketArcadeApp.ReferenceSpider.cs` (shared with Spiderette) + patience / card kit.

| Event | Original (evidence) | Ours before | Status | Change |
|---|---|---|---|---|
| Card move | `ClassicCardAnimator` moveDuration 0.4 s, moveCurve (0, 0.002, slope 3.19) -> (1, 1, slope 0) = fast start, ease-out [D] | 0.4 s with the Solitaire accelerationCurve (slow start) | **fixed** | `PatienceFx.Curve = CardKitEaseOutCurve` (moves, deals, completed-run flights) |
| Drop settle | tableau column `ClassicCardAnimator` moveDuration 0.133 s [D] (semantics [I]) | 0.16 s | **fixed** | 0.133 s |
| Deal a row from the stock | `StockpilePile.dealStaggerSeconds` 0.02 s [D] | all 10 cards left together | **fixed** | card c starts 0.02 c s later (flip starts with its flight) |
| Completed run -> pile | `trailEffect` = `LastCardTrailEffect`: glow strip + `SparkleEffect` gold Star2 sparkles #FFB900..white, 0.1-0.2 units, size 0 -> 0.98 (38 %) -> 0, life 0.5-1 s, emitted every 1/3.41 unit travelled [D] | ghosts fly A..K (0.25 s + 0.03 s each, 0.35 s) then a designed 12-star burst at the pile | **fixed** | gold sparkle trail behind the last (king) card; burst removed |
| Completed pile king | appears when the run arrives [I] | **Glitch**: the king was drawn on the pile at once, under the cards still flying in | **fixed** | king hidden until the last ghost lands |
| Add column (unlock) | `NewColumnEffect`: `Bar` flat #FFF92D alpha 0.19 over the new column, fading out by 83 % of 2 s; `StarEffect` sweeping in (velocity x -15.9 -> 0) with lime #D6FF75 sparkles (alpha <= 0.24); `LineTop/Bottom` #D2FF61 glow lines [D] | 18 teal (#78ECC4) star burst | **fixed** | yellow bar + 16 lime sparkles sweeping onto the column (lines omitted) |
| Win effect | `Foundation/Win_Effect` at (0.06, 3.2): flat square #FFBF2F to 5 units, life 2 s, opaque to 56 %, gone at 83 %; 5 `Stella` stars along +-2.2 units, life 0.8-1 s [D] | 8 x 14 gold star bursts | **fixed** | `PatienceWinFx("109_...")` |
| Win -> result | `gameOverPauseSeconds` 1.0 s [D] | 1.6 s | **fixed** | 1.0 s |
| Refusal jiggle | `jiggleDuration` 0.4 s (shared animator) / 0.5 s (columns) [D] | shared `UiMotion.Shake` 0.36 s | close | shared file (lead): Shake duration is fixed at 0.36 s |
| Flip | not in data [?] | 0.24 s | unknown | dt capped |
| Initial deal | `Dealer.dealStaggerSeconds` 0.1 s [D] | no deal animation on entry | not done | an entry deal needs a dealer position (not decoded) |

Compile: PASS.

Layout follow-up (coordinator, 2026-11-27): the bottom power-button row (`PatiencePowerSpot`) no longer spreads past the 1612-high reference spacing, so on 21:9 pages (480x1152) Undo no longer touches the left edge and "Add Column" is not cut off. Tall-page empty space under the tableau left as is: the APK uses fixed card offsets (cardOffset 0.27, minFaceUpCardOffset 0.19-0.23) with no stretch, and Solitaire's `CameraAdjuster` per-aspect y offsets (yOffsetFor4d9 -0.3, yOffsetFor3 1.5) have an unknown formula [?].
