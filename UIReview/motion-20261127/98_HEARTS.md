# 98_HEARTS Hearts: motion audit (2026-11-27)

Evidence: no recording. APK `98_HEARTS` prefab: `HeartsShared` timings, `FxSettings` ScriptableObject (`dealDuration`, `delayBetweenPlayerDeal`, `moveCardCurve`, `moveCardDuration`, `discardCurve`), `HeartsHudController`, `HeartsPlayerFrame`, `HeartsScoreTable`, `Card Placements/Dealer` position [D] (scratch `motion-cards/cards_fx.txt`); live start captured (`motion-cards/caps/98_HEARTS`). Ours = `PocketArcadeApp.ReferenceHearts.cs` + shared `ReferenceTrickTable.cs` / card kit.

| Event | Original (evidence) | Ours before | Status | Change |
|---|---|---|---|---|
| Card played to the trick | `moveCardDuration` 0.4 s, `moveCardCurve` (0,0,0) (0.101, 0.099, slope 1.90) (1,1,0) = short ease-in, long ease-out [D] | 0.4 s with the Solitaire accelerationCurve | **fixed** | `TrickFlyTo` default curve = `CardKitDealCurve` |
| Trick collected to the winner | `discardCurve` (0,0,0) -> (1,1, slope 2) = accelerating [D]; `trickDiscardDelay` 0.9 s, `collectAnimationNextTrickBufferTime` 0.1 s [D] | delay 0.9 / buffer 0.1 matched; curve = Solitaire | **fixed** | collection uses `CardKitDiscardCurve` (0.4 s [I]) |
| Round deal | `dealDuration` 1.325 s, `delayBetweenPlayerDeal` 0.015 s, Dealer placement (-2.41, -6.54) [D] | none: hands appeared at once | **fixed** (missing effect) | `TrickDealIn`: 52 cards round the table 0.015 s apart from the dealer spot, 0.4 s each with moveCardCurve (total ~1.2 s); seat order left, top, right, you [I] |
| Pass presentation | `passedCardsPresentationTime` 0.5 s [D] | 0.5 s | match | - |
| Hearts broken notice | `secondsToShowNotification` 1.0 s [D] | 1.0 s banner | match | - |
| Shooting the moon toast | `moonShotToastDuration` 7 s [D] | 3 s toast + 1.6 s banner | differs | kept (flow timing; not a motion glitch) |
| Player frame resize | `resizeAnimationDuration` 0.2 s, linear curve [D] | no resize animation | not done | frame layout change not modelled |
| Score table rank move | `_rankMoveDuration` 1.0 s, `_totalSequenceDelay` 0.077 s [D] | rows static | not done | - |
| Illegal card | jiggle not in Hearts data [?] | shared Shake | unknown | - |
| Win sparkle | no win particle in the Hearts prefab [?] | 14 gold stars on the result | unknown | kept |

Compile: PASS.
