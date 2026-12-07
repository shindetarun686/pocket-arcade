# 98_HEARTS — original APK evidence (2026-11-26)

Labels: [D] decoded from the APK, [F] catalog flag, [I] inferred, [?] unknown.
Sources: `data.unity3d` roots `resources.assets:98_HEARTS` (1441 nodes) and `98_HEARTS_TUTORIAL` (1076 nodes), scriptables `HeartsProfiles`, `FxSettings`, `CardManager`, localisation table (`loc_strings.json`), catalog GameInfo `98_HEARTS`. Probe tools: `apk-ui/dump_trees.py` plus a read-only scriptable dumper (session scratch folder `trick-probe/`). No runtime recording exists, so nothing here is runtime-verified.

## Catalog (GameInfo) [F]
- title `HEARTS`, gameColor `#FE5F57` (0.996, 0.373, 0.341) — SetupScreenData currently uses `#925B5A`.
- description: "Avoid collecting hearts and the queen of spades to win. Players start with 13 cards, aiming to minimize points. Play cards in tricks, following suit if possible. "Shooting the moon" is collecting all hearts and the queen of spades for no points, penalizing opponents."
- isFourPlayer 1, canPlayVsHuman 1 (a pass-and-play mode exists in the original; not implemented [?]), hasMinigameSettings 0 (no gear), hasTutorial 1, 6 paged tutorial pages, disableDifficultySelect 0, hideScoreFromTop 0, includeInRelease 1.

## Difficulty [D]
- Three tiers only: `HeartsDifficultyContent` has easyContent / mediumContent / hardContent ("EASY Mode" #62AD30, "MEDIUM Mode" #F3B52A, "HARD Mode" #FF5F57; faces #76CA3E / #FFBF2F / #FF5F57).
- Controller fields: difficultyInvervalEasy 0.1–0.4, Medium 0.5–0.75, Hard 0.75–1.0, difficultyRandomVariationPercentage 0.2. How bots use these numbers is [?]; our bots draw a skill in the interval and play the smart move with that probability [I].
- **Report: 3 tiers (setup screen should show 3, not 5).**

## Rules [D]
- `HeartsShared._targetScore = 100`; tutorial: "The game ends when any player reaches 100 points. The player with the lowest score at that time is the winner!"
- Hearts 1 point each, Q of spades 13 (tutorial scene: "+1 Point each", "+13 Points").
- Moon: "When this happens, the player scores 0 points for the round, and 26 points are added to everyone else's scores!"; `moonShotDescription` "When all hearts and the queen of spades are taken by one player they win the round!", `moonShotToastDuration` 7.0.
- Passing: "Select 3 cards to pass left / right / across", "No passing this round!" — the cycle order left → right → across → none is [I] (standard).
- "Hearts broken" notice (`secondsToShowNotification` 1.0) — leading hearts before they are broken is therefore restricted [I].
- 2 of clubs lead and no points on the first trick: [I] (standard rules; not found in the data).

## Table layout (world units) [D]
- Field `Cerchio_1024` #145771, stroke #F4A842 (scale 0.11 vs 0.10), big `Heart` sprite #13526A at scale 1.73.
- Player frames: bottom (0,-2.5) 95×57, left (-1.9,0), top (0,2.5), right (1.9,0) 57×57 (canvas scale 0.01). Background #F4A842, PlayerCircle #FFCF8F, PlayerName #BB4242 ("You", "P1".."P3" placeholders), hidden `#Spades` (Solitaire_Spades + "13") and `#Hearts` (Solitaire_Hearts + count) counters, hidden gold position coin (#CF463F medal, #FFC209 rim, #FFD317 face, white number).
- Hands: user (0,-3.92) cardScale 1.7, layoutWidth 5, min/max visible ratio 0.2/0.5, standOutOffset 0.5, sort values hearts 3 / spades 2 / diamonds 1 / clubs 0; opponents (±2.9, 0.25) and (0, 3.55) cardScale 1.4, cardOffset 0.1, face down.
- Trick placement (+0.2 y): player (0,-1.17), left (-0.8,-0.17), top (0,0.83), right (0.8,-0.17), cardScale 1.3, placeholder `Cerchio_1024_Bucato` #293A3A.
- Pass selection places (-0.76/0/0.76, -0.17); received-card presentation (0.73,-2.11).

## Popups [D]
- `#CardsToPass Underlay`: cover #000000C2, panel #9F3A3E 586×776, cards area #C05357 391×175, line #BF5258, title "Round 1" #FFBF2F, description #FFFFFF, green "Pass" button (#31B743 / shadow #31B042).
- `#NoPassingThisRound`: cover #181F13F2, panel #135771 710×949, "No passing this round!", "Round N", OK.
- `#Hearts Broken Notification` (y -161): black band, Solitaire_Hearts icon, "Hearts broken".
- Score popups (`HeartsPopup_Statistics` / `_RoundComplete` / `_GameComplete`): cover #181F13F2, panel #7D2F2B 974×1619, difficulty strip with BackgroundCrown badge, titles "Round {RN}" / "Round {RN} Complete" / "Game Finished!" #FFBF2F, note "When any player's total is {TS} or more the game ends" #FDE6BD, header Player | Round | Total ("Previous Total" in Statistics), rows `HeartsScoreRow` (rank 1 #FFE46D, others #FEDB9A; default text #424952, user #DE443C, game ender #A60050; total #CE453F; coins 1–4), buttons "Next Round"/"Next" (green) and Restart Game (red #D36A60, RestartIcon).

## Bots / names [D]
- `HeartsProfiles.userName` "YOU", npcNames (50): Rachel, Albert, Isaac, Niels, Ada, Alan, Marie, Jane, Rosa, Alex, Ava, Liam, Emma, Noah, Ella, Jack, Lucy, Owen, Grace, Luke, Maya, Evan, Ruby, Eric, Lily, Sean, Zoe, Adam, Mia, Max, Anna, Cole, Nora, Ryan, Abby, Finn, Rose, Leo, Kate, Kyle, Lea, Dean, Jude, Paul, Alex, Gwen, Eric, Iris, Anna, Jess. Selection rule [I] (random, distinct).
- Bot heuristics: [I] (independent).

## Timings [D]
dealDuration 1.325, delayBetweenPlayerDeal 0.015, moveCardDuration 0.4 (ease curve), trickDiscardDelay 0.9, collectAnimationNextTrickBufferTime 0.1, passedCardsPresentationTime 0.5, `_pauseAfterDiscardTime` 0.3, `_delayBetweenCollects` 0.1, `_preMoonshotResultsPause` 0.5, popup doubleTapDelay 0.25, card sound `LamaRotante`. Bot think time: `turnDuration` 0 → our 0.55 s is [I].

## Tutorial pages (6) [D] — for HowToPlayPages.cs
1. The goal is to get the <color=#B70006>least</color> points, by avoiding winning any hands containing <color=#B70006>Hearts</color> or the <color=#062340>Q of Spades</color>
2. A card of the <color=#DF1B00>same suit</color> as the first card played in each hand must always be played if you have any cards of that suit
3. <color=#DF1B00>Any card</color> can be played if you are <color=#DF1B00>out of the suit played first</color>
4. The player with the <color=#DF1B00>highest card</color> of the suit played first wins the hand, thus adding to their score all cards worth points played in the hand (any <color=#DF1B00>Hearts</color> or the <color=#062340>Q of Spades</color> )
5. <color=#DF1B00>"Shooting the moon" </color>means winning all cards worth points (<color=#B70006>13</color> + <color=#062340>Q</color> ). When this happens, the player scores 0 points for the round, and 26 points are added to everyone else's scores!
6. <color=#DF1B00>The game ends when any player reaches 100 points</color>. The player with the lowest score at that time is the winner!
(The originals embed `<sprite="HeartsAsset" index="0">` / `<sprite="SpadesAsset" index="0">` after Hearts / Q of Spades.) Tutorial scene labels: "+1 Point each", "+13 Points", "Shooting the moon", "+0 Points", "Game Finished!", bots "Ann", "Joe", "Rose".

## Unknown [?]
Pass-and-play (canPlayVsHuman), exact runtime frame/turn highlight, page background colour, how the Statistics popup is opened, AI strategy, deal animation details, sounds beyond names.
