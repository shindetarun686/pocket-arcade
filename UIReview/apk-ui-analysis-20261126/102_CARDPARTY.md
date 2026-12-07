# 102_CARDPARTY — Color Cards (APK evidence sheet, 2026-11-26)

Labels: **[D]** direct serialized APK data / metadata / localisation, **[F]** GameInfo flag, **[I]** inferred or independently designed, **[?]** unknown.
No runtime recording exists for this game. Nothing below is runtime-verified.

Probe outputs (read-only, scratch): `scratchpad/colorcards/` — `trees/resources.assets__102_CARDPARTY(.json|_TUTORIAL.json)` (dump_trees.py), `outline.txt`, `sr.txt` (SpriteRenderer sizes/transforms), `mb1.txt` (CardPartyCardSettings, HeartsProfiles), `meta_members.txt` (IL2CPP type/field/method names from `analysis-input/reference/card-batch-rea-evidence-20261126.json` record 6), `sprites/manifest.json`.

## GameInfo [F]
title "Color Cards"; isFourPlayer=1, isTwoPlayer=0, canPlayVsHuman=1, supportsSoloMode=0, soloModeUsesDifficulty=1, disableDifficultySelect=0, hasMinigameSettings=0 (no gear), hasTutorial=1 (tutorialIsPaged, 8 pages), isLevelBased=0, hasStatistics=0, gameColor = (0.576, 0.290, 0.196) = **#934A32** (SetupScreenData currently uses #EB5E58 — wrong band colour).
Description (setup screen): "In Color Cards, players take turns matching a card in their hand with the current card shown on top of the deck by either color or number. \n\nIf a player has no matching card, they must draw from the central deck until they find a playable card."

## Difficulty tiers
- [D] `CardPartyOfflineController` serialized fields: `difficultyInvervalEasy (0.1, 0.4)`, `difficultyInvervalMedium (0.5, 0.75)`, `difficultyInvervalHard (0.75, 1.0)` — three intervals, no Extra/Ultra.
- [D] `CardPartyOfflineController.CreateAbConfiguredAi(difficulty)`, nested enum `CardPartyAbAiConfig { OriginalShip, EasyAlwaysFavorUser, EasyAlwaysFavorUser_MinUserDiscards }`, `CpDistributedBiasAi(userFavorWeight, cpuFavorWeight, minPlayerDiscardsBeforeDiscardLastCard)`, `CpBiasedAi(favorKind, minPlayerDiscardsBeforeDiscardLastCard)`.
- **Tier count: 3 (Easy / Medium / Hard)** [D intervals + F disableDifficultySelect=0]. Per-tier weights are native code [?]; ours: user-favour 1.0 / 0.45 / 0, min user discards before a CPU plays its last card 6 / 2 / 0 [I].

## Rules
- [D] Players: user + 3 CPUs (`CardPartyHudController._playerFrames` ×4; `CardPartyCardController._playerHands` ×3; frames User/Left/Top/Right; names "You", P1..P3 replaced at runtime by `GeneratePlayerNames` from `HeartsProfiles.npcNames`: Rachel, Albert, Isaac, Niels, Ada, Alan, Marie, Jane, Rosa, Alex, Ava, Liam, Emma, Noah, Ella, Jack, Lucy, Owen, Grace, Luke, Maya, Evan, Ruby, Eric, Lily, Sean, Zoe, Adam, Mia, Max, Anna, Cole, Nora, Ryan, Abby, Finn, Rose, Leo, Kate, Kyle, Lea, Dean, Jude, Paul, Gwen, Iris, Jess). Name choice per game [I].
- [D] Suits `CpSuit {Red, Yellow, Green, Blue, Wild}`; ranks `CpRank {Zero..Nine, Skip, DrawTwo, Reverse, Wild, DrawFour}`. Card texts (`CardPartyCardSettings._ranks`): 0-9, Skip "S", Wild "W"; prefab Take1 shows "+1", Take4 "+4".
- [D] Tutorial: 8 cards each, rest face down as draw pile; play matching colour, number or symbol; if none playable **or if you don't want to**, draw a card; Wild changes colour; **Draw +1** = next draws 1 and skips; Reverse flips direction; Skip skips next; **Draw +4** = next draws 4 and skips; first to empty their hand wins.
- [D] `CpGameState {SelectDealer, DealerSelected, PlayerTurnSelectWildInitialDiscard, PlayerTurnDiscardOrDraw, PlayerTurnDiscardOrKeep, PlayerTurnSelectWild, GameOver}`; `CpDrewEvent(player, card, canDiscard)` → Keep / Play widget; `CpGame.NInitialCardsDealt`, `NCardsForDrawTwo`, `VulnerablePlayer`, `DeclareLastCard`, `ChallengeLastCard`; `CpDiscardsReclaimed`; literals "{0} can't challenge last card because nobody is vulnerable", "{0} can't declare last card because they are not vulnerable", "{0} {1} lost last card challenge to {2}".
- [D] `CpPlayDirection {Clockwise, CounterClockwise}`; `CpWonDealerDrawEvent` (dealer chosen by a draw).
- [I] Deck composition 108 (one 0, two of 1-9/Skip/+1/Reverse per colour, 4 Wild, 4 +4); dealer = random seat, play starts next to the dealer; initial +4 buried; initial action cards have no effect; challenge penalty 2 cards; vulnerability ends after the next player acts; draw only one card (description says "until playable" — tutorial + Keep/Play state say one card; we follow the tutorial).
- [?] Scoring: none observed (hasTwoPlayerScore=0, hasStatistics=0; `CpCard.ActionPointValue / WildPointValue / get_Points` exist, values unknown).

## Layout (world → page: GameScaler CameraTargetWidth 5.0 ⇒ 144 px/unit; HUD canvases 0.01 ⇒ 1.44 px/unit) [D]
- Table centre = world origin. Turn indicator: Cerchio_1024 ×0.3411 (503 px) #A95A40 with tab (sliced 40×30 ×0.0341 ⇒ 196×147 px, r≈25) at 5.226 local (257 px), rotates to the current player in 0.3 s; trails. Suit field ×0.3311 (488 px) default #82354A, suit tints #BF444A / #BF7B33 / #226C39 / #30447E; Stroke ×0.3311 #74341F masked at ×0.3208 (7.5 px ring); InnerColor #914228.
- Direction arrows: ArrowOnRing #3D170A, 4 per group at (±3,±4)/(±4,±3) ×0.41 u (r 295 px), 70×54 px, rot 0/180/−90/90; CW group rot −6°, CCW mirrored; `Rotazione` z ∓0.2 (slow spin).
- Draw pile (−0.7, 0) u, 3 stacked backs 0.05 u apart, text "Card\nParty"; discard pile (0.7, −0.1) u with 4 stagger slots. Card scale 1.5 (132×184 px).
- Hands: user (0, −3.41) u scale 1.8 (159×220 px), standout 0.2 u (29 px) for playable cards, `Cover` #222222A3; left (−2.7, 0) rot −90, top (0, 3.24) rot 180, right (2.7, 0) rot 90, scale 1.2 (106×147), offset 0.3 u, face down.
- Player names (frames ×0.01) at (0,−2)/(−2,0)/(0,2)/(2,0) u: "You" #F48965, CPUs #301919, 28 canvas units.
- Card (root 36×50 card units): outline #0C0A0A, white front 0.925×0.948, suit body 0.870×0.912 (colours #FF5F57, #FFBF2F, #32B846, #1068B8; wild neutral #424952), white centre plate 0.687×0.453, centre rank in suit colour, white corner ranks at (∓0.246 W, ±0.336 H); Skip = no-entry sign; Reverse = ChangeDirection icon ×45°; Wild = WildCard sprite + four Circle3b quarters (blue TL, green TR, red BR, yellow BL); +4 = WildCard + "+4" #424952. Back: white rim, #84716B body, "Color\nCards" #A19490. LastCardAnimation #A7365C pulse (Scala 1.1×1.07, speed 1.6).
- HUD canvas: DRAW pill (131.6×40) at y −75.5 with green button (#31B743 / lip #31B042) "DRAW"; Keep/Play pill (181.7×39.1), buttons at x ∓44 "Keep" / "Play"; LastCardButton (0, −242) 120×45 purple #935B98 / #8D5590 "Last Card"; SelectColor: white disc 222, four Circle3b 111 buttons (blue #0F68B7/#0E599C TL, green #76CA3E/#65B232 TR, red #FF5F57/#E54C44 BR, yellow #FFBF2F/#FF9E2F BL), centre "?" #424952; flashes 236 (dark disc 182.8 #00000089): Change (ChangeDirection + stroke), Skip (BordoCircle rings + bar, "Skip"), Take1 (ArrowOnRing + "+1"), Take4 (4 arrows + "+4"); per-frame skip flash; WinEffect sparkles.
- Timings [D]: CPU pause 0.5–2.0 s; game-over pause 3.0 s; deal stagger 0.021 s; draw-X deal delay 0.75 s; card move 0.5 s (curve 0→0.099@0.101→1); jiggle 0.5 s; suit field delay 0.6 s after discard / 0.1 s after select; colour popup delay 0.5 s; skip frame flash delay 1.0 s; reverse arrows delay 0.5 s; flash ShowTime 0.25 s; wild tween 0.4 s + 0.25 s delay; buttons lock 1.0 s after a press.

## Tutorial pages (102_CARDPARTY_TUTORIAL, TextStep01–09; 8 pages, marker indexes 2..16) [D]
1. Each player starts with 8 cards. The remaining of cards sit face down as a draw pile on the board
2. Each turn, you can play any card that matches the color, number, or symbol on the discard pile
3. If none of your cards are playable (or if you don't want to play any), draw a card from the draw pile
4. You can use "special" cards to help you win the game: / <color=#B70006>Wild Cards</color> allow you to change the current color to any color you choose
5. The <color=#B70006>Draw +1 Card</color> forces the next player to draw a card and skip their turn
6. The <color=#B70006>Reverse Card</color> reverses the direction of play (clockwise becomes counter-clockwise and vice versa)
7. The <color=#B70006>Skip Card</color> skips the next player's turn
8. The <color=#B70006>Draw +4 Card</color> forces the next player to draw 4 cards and skip their turn / The player who gets rid of all their cards first wins! (tutorial end text "You win!")
Page grouping of 04a/04b and 08/09 onto 8 pages is [I] (10 text objects, 8 pages).

## Sprites imported (Assets/Resources/ReferenceUI/ColorCards/, new GUIDs; redistribution rights not established)
WildCard (resources.assets 5995, 299×436), ChangeDirection (5916, 215×317), ChangeDirectionStroke (6038, 229×331), ArrowOnRing (6012, 441×338), ArrowOnRingStroke (6043, 462×360). Circle3b and BordoCircle already existed in ReferenceUI. Card faces are composed from primitives in the original too (sliced Cerchio_128 + TMP text), so no card-face sprites exist.
