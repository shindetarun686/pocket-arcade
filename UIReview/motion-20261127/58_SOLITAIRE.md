# 58_SOLITAIRE Solitaire: motion audit (2026-11-27)

Evidence: no recording. APK `58_SOLITAIRE` prefab (`SolitaireController` fields, `Win_Effect` + `Stars` ParticleSystems, decoded with UnityPy + TypeTreeGenerator; scratch `motion-cards/cards_fx.txt`, `cards_scan.txt`) [D]; our live web build captured with a CDP screencast (`motion-cards/caps/58_SOLITAIRE`, stock taps). Ours = `PocketArcadeApp.ReferenceSolitaire.cs` + shared `ReferencePatience.cs` / `ReferenceCardKit.cs`.

| Event | Original (evidence) | Ours before | Status | Change |
|---|---|---|---|---|
| Card move (tap / auto target) | `moveDuration` 0.4 s, `accelerationCurve` (0,0) (0.368,0.434 slope 2.61) (1,1) [D] | 0.4 s, same curve | match | dt capped at 1/30 s so the first frame after a page rebuild no longer eats part of the flight |
| Stock -> waste | `bigPileDuration` 0.3 s [D] (name; semantics [I]) | 0.4 s | **fixed** | drawn card(s) 0.3 s |
| Waste -> stock recycle | `bigPileReturnDuration` 0.2 s [D] | 0.4 s | **fixed** | 0.2 s |
| Waste pile during a draw | Previous waste card stays until covered [I, card-game convention] | **Glitch [O ours]**: with Draw 1 the previous top waste card vanished the instant the draw started (capture `c-stock2`, 175 ms: empty waste) | **fixed** | the card under the fan is drawn (`Solitaire.WasteUnder`, no raycast) |
| Flip (stock card turning up) | Duration not in the data [?] | 0.24 s scale-x flip; the first half was often skipped after the rebuild hitch (capture: card appears face-up thin) | fixed (glitch) | same 0.24 s, dt capped (see card move) |
| Drop on a pile | not in data [?] | 0.16 s settle from the finger | unknown | - |
| Refused move | `showingCantMoveCard` toast [D]; jiggle not in this prefab [?] | shared Shake 0.36 s + toast | unknown | - |
| Win effect | `Win_Effect` at y 1.26: one flat square particle (built-in cube, Sprites-Default) #FFBF2F growing 0 -> 4.7 units (size curve slope 4.72, full at 81 %), life 1.5 s, opaque to 46 %, gone at 81 %; `Stars`: 7 white `Stella` along a +-1.96-unit edge, rising under a speed limit 1.23 u/s easing to 0 at 57 %, size 0 -> 0.65 units at 68 %, alpha 0 -> 1 (44 %) -> 0 (88 %) [D] | 5 x 14 gold/white `NutsFxStar` bursts flying out with gravity and spin | **fixed** | `PatienceWinFx("58_SOLITAIRE")` = `CardKitWinSquare` + `CardKitWinStars` with those values (end blink at 90-93 % omitted) |
| Win -> result | `winAnimationDelay` 2.0 s [D] | 2.0 s | match | - |

Unknown: flip duration/shape, how many cards fly at once on auto-finish, whether the win square sits behind or in front of the cards (we draw it behind).
Compile: PASS.

Layout follow-up (coordinator, 2026-11-27): the bottom power-button row (`PatiencePowerSpot`) no longer spreads past the 1612-high reference spacing, so on 21:9 pages (480x1152) Undo no longer touches the left edge and "Add Column" is not cut off. Tall-page empty space under the tableau left as is: the APK uses fixed card offsets (cardOffset 0.27, minFaceUpCardOffset 0.19-0.23) with no stretch, and Solitaire's `CameraAdjuster` per-aspect y offsets (yOffsetFor4d9 -0.3, yOffsetFor3 1.5) have an unknown formula [?].
