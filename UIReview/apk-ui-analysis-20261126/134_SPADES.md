# 134_SPADES — original APK evidence (2026-11-26)

Labels: [D] decoded from the APK, [F] catalog flag, [I] inferred, [?] unknown.
Sources: `data.unity3d` roots `resources.assets:134_SPADES` (3335 nodes; contains its own `SpadesController` UI plus an embedded `HeartsShared` copy), `134_SPADES_SETTINGS` (36), `134_SPADES_TUTORIAL` (1392); scriptables `SpadesPlayerProfiles`, `SpadesFxSettings`, `SpadesTestSet`; localisation table; catalog GameInfo. No runtime recording exists.

## Catalog (GameInfo) [F]
- title `Spades`, gameColor `#317A3B` (0.192, 0.478, 0.231) — SetupScreenData currently uses `#2C3337`.
- description: "4 players in 2 teams. Earn points each round by correctly bidding the number of tricks you will win. Spades beat all other suits."
- isTwoPlayer 1 (team game), canPlayVsHuman 0, hasMinigameSettings 1 (gear), hasStatistics 1 + hasCustomStatistics 1, hideScoreFromTop 1 (own score bar), 8 paged tutorial pages.

## Difficulty [D]
- Three tiers: `SpadesDifficultyLabelController` easyContent / mediumContent / hardContent on every popup; score-bar label "MEDIUM mode".
- Controller intervals: Easy 0.1–0.4, Medium 0.5–0.75, Hard 0.75–1.0, variation 0.2 (use by bots [?]).
- **Report: 3 tiers.**

## Settings [D]
`134_SPADES_SETTINGS` → `SpadesSettingsUI.pointsToWinToggle`: title "Points to win" (#935B97), options **250** / **500** (ImageToggle, selected ring #76CA3E). Default 250 [I] from the tutorial text "first team to reach 250 points". Saved data also has `extendedPointsMode` [?].

## Rules [D] (tutorial page texts, localisation formats)
- 4 players, 2 teams; first team to reach {0} (250) points across rounds wins.
- Bids: 14 buttons "nil", 1..13 (`ChooseBetPopUpController.betButtons`).
- Must follow suit; highest card wins; any spade beats other suits. "Spades Broken" notice (`spadesBrokenShowPopupDuration` 1.0, `spadesBrokenDelayBeforeResumingGame` 0.75) → spades cannot be led before broken [I].
- Bid made: 10 points per bid trick + 1 per excess trick; set: −10 per bid.
- Bags: excess tricks accumulate; lose 50 each time 6 bags accumulate (tutorial: "You lose 50 points each time you accumulate 6 bags"; format string "{0} points … {1} bags"); popup shows "x/6".
- Nil: +50 if 0 tricks, −50 otherwise.
- Not established: whether a nil bidder's tricks count for the partner / as bags (ours: they count as bags only) [I]; first lead / dealer rotation [I]; tie at the target (ours: play another round) [I].
- Loaded-data fields: sandbagsActive, player/bot team game points and bag counts, sandbagged-this-round, isSpadesBroken, isFirstTrick, currentRound, firstDealerIndex, extendedPointsMode.
- Test-set names (behaviour hints only): PlayerAboutToNilLost/Win, DoubleNil…, PlayerTeamAboutToSandbag, Player0GoesFirst, Player1GoesFirstNoAce, CrowFlip/CrowGone.

## Layout [D]
- Table: field #262B3E, stroke #874D69, logo `Solitaire_Spades_White` #0000001F.
- Placements: user hand (0,-3.92) cardScale 1.7 (sort spades 3 / hearts 2 / clubs 1 / diamonds 0), opponents (±2.65, 0.25) and (0,3.55), trick slots as in Hearts.
- `GameScoresWithGoal/ScoreBar` (394×100 at top −71): Score_Red (US) #FF5F57 at −78, Score_Blue (THEM) #00C2F0 at +78, Goal "Goal" / "250", "MEDIUM mode" in a white mask pill.
- `NameScoresAndBetsUI`: team panels "Our Bid" / "Their Bid" with "tricks/bid" and a check; player tabs (name pill #FE5F57, bid bubble #415373 "1/7"; BidStart bubbles cream #FEF2E1 with "Bid" / "Your Bid" / "Partner Bid", values #00C2F0 or #FD6057); intro US (#FF5F57 @25%) VS THEM (#00C2F0 @25%), VS flash #A44271; tab final positions (0,−320) (−240,0) (0,320) (240,0), nudged (0,−390)…
- ChooseBetPopup: cover #1A131FD5, content #252A3D, difficulty strip + spade badge, "Round N" #A78F8D, "Select your Bid", grid panel #533A52 / #C05357, 14 cream (#FEF2E1, lip #F3E0C2) buttons with #FD6057 text (4 per row), US / THEM rows, "Reach {0} to Win!", Details (text #A78F8D), green "Place Bid", Hint power (count 3, "Unlocks at level 12" tooltip — level gating not applicable offline), "You must choose a bet before proceeding".
- EndOfRoundPopup / EndOfGamePopup2 / ResumeGamePopup: rows #533A52 (labels #A78F8D): US / THEM header with crown #FFBF2F (crownOnUsColor #FE5E57, crownOnThemColor #00C2F0), Bags "x/6", This Round, Total (Score in resume), footer, Details, Continue; end of game adds GameResultLabel (#FFBF2F, ScaleIn) — wording [I] "You win!" / "You lost!" (shell strings); sounds PositiveHoly1 / Pinball_Perso.
- DetailsPopup rows: Bids, Tricks, Bags, Bid Points, Nil Points, Bag Points, Total Bags, Round Points, Total Points; OK.
- Floating texts (tutorial): "+10", "+1", "-10", "BAG PENALTY\n-50", "NIL'S BONUS\n+50".

## Timings [D]
ScoresAndBets: globalStartDelay 2.0, globalEndDelay 1.5, bg fade 0.5, player move/rotate 0.5, firstBetDelay 0.5, otherBetsDelay 0.45, nudge 0.45, delayBetweenLastBetAndPlaysStart 1.25. Round results: sumScoreDelay 0.5, increaseScoreStartDelay 1.0, increaseScoreDuration 0.4, sandbags 1.0, nil delay 0.75 / duration 1.0, game score 1.0, crown 0.25 / 0.4, tick 0.15. Fx: deal 1.325, move 0.4, card sound Layer_FlyIn.

## Names [D]
`SpadesPlayerProfiles` userName "YOU" + the same 50 npcNames as Hearts. Tutorial shows partner "Anna", opponents "Ada", "Rose".

## Statistics (shared shell, not in this screen) [D]
"Best Round Score", "Rounds Completed", "Average Round Score", "Player`s Nil Bets", "Player`s Nil Success", "Team Bids Met".

## Tutorial pages (8) [D] — for HowToPlayPages.cs
1. Spades is played with 4 players in 2 teams. The first team to reach 250 points across multiple rounds wins
2. Earn points by correctly bidding the number of tricks you expect to win that round
3. The same suit MUST be played unless you have no cards of that suit. The highest card wins the trick
4. If a Spade is played, it beats all cards of other suits, even if higher. It can only be beaten by a higher Spade
5. If your team meets their bid for the round, you win 10 points per trick bid, plus 1 point per excess trick won
6. If your team wins fewer tricks than they bid, you lose 10 points per BID
7. If your team wins more tricks than bid, the excess “bags” add up across rounds. You lose 50 points each time you accumulate 6 bags
8. Any player bidding NIL and successfully winning 0 tricks earns 50 bonus points. But if they win any tricks, they lose 50 points!

## Unknown [?]
Bot bidding / play strategy, exact intro choreography, tab colours for the opponents, page background, extendedPointsMode, how the Hint chooses its bid.
