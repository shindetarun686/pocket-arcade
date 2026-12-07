# 134_SPADES Spades: motion audit (2026-11-27)

Evidence: no recording. APK `134_SPADES` prefab: `SpadesController` (`spadesBrokenShowPopupDuration`, `spadesBrokenDelayBeforeResumingGame`), `SpadesFxSettings` (same deal / move / discard values as Hearts), `ScoresAndBetsController` intro + bet timings, `RoundResultsPopUp` timings, `DoTweenMoveUI`, `Dealer` placement [D] (scratch `motion-cards/cards_scan.txt`, `cards_fx.txt`); live intro captured (`motion-cards/caps/134_SPADES`). Ours = `PocketArcadeApp.ReferenceSpades.cs` + shared trick table / card kit.

| Event | Original (evidence) | Ours before | Status | Change |
|---|---|---|---|---|
| Card played | `moveCardDuration` 0.4 s, `moveCardCurve` ease-in/out [D] | 0.4 s Solitaire curve | **fixed** | `CardKitDealCurve` |
| Trick collected | `discardCurve` accelerating [D] | Solitaire curve | **fixed** | `CardKitDiscardCurve` |
| Round deal | `dealDuration` 1.325 s, 0.015 s between cards, Dealer (-2.41, -6.54) [D] | none | **fixed** (missing effect) | `TrickDealIn` at the start of each bidding round; the first bot bid waits for the deal (otherwise a re-render cut it) |
| Intro US / VS / THEM | `moveStartPlayerDelay` 0.5, `movePlayerDuration` 0.5, `globalEndDelay` 1.5, `bgFadeDuration` 0.5 [D] (the original also rotates/moves the player frames: not modelled) | panels slide 0.35 s after 0.1 s, fade at 1.6 s for 0.35 s, play at 1.95 s | **fixed** | slide 0.5 s after 0.5 s; fade at 2.5 s for 0.5 s; play at 3.0 s |
| Bids | `firstBetDelay` 0.5, `otherBetsDelay` 0.45, `delayBetweenLastBetAndPlaysStart` 1.25 [D] | same | match | - |
| Spades broken | popup 1.0 s, resume after 0.75 s [D] | same | match | - |
| Round results | `sumScoreDelay` 0.5, `increaseScoreStartDelay` 1.0, `increaseScoreDuration` 0.4, sandbags 1.0, nil 0.75/1.0, game score 1.0, crown 0.25/0.4, ticks 0.15 s, `ScaleIn` text effect 0.3 s per char [D] | static numbers, result Pop 0.3 s, floating bag/nil labels 1.1 s | not done | count-up sequence not modelled (layout change) |
| Bid bubble | not in data [?] | Pop 0.2 s | unknown | - |

Compile: PASS.
