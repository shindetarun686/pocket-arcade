# 70_LUDO — Ludo: APK gameplay evidence and Pocket Arcade screen (2026-11-27)

Static evidence only, decoded read-only from `analysis-input/reference/resources/data.unity3d` (UnityPy + il2cpp type trees; probe output in scratchpad `apk-dice\trees\`), the IL2CPP metadata, and a disassembly of a few small getters (`apk-dice\dis\out1.txt`). The game was not run, so none of this is observed at runtime. Labels: **[D]** direct serialized data or code constant, **[F]** GameInfo flag, **[I]** inferred or our own design, **[?]** unknown. No original code, sprites, fonts, textures or text were copied. Per the lead (2026-11-27), the APK is a guide to gameplay only. Board, pieces, dice, effects and every string are our own work in Pocket Arcade's style.

Implementation: `Assets/Scripts/PocketArcadeApp.ReferenceLudo.cs` (`ShowReferenceLudo`, page `Reference.Ludo`), rules `Assets/Scripts/LudoRefModels.cs` (C# 5), tests `Tests/Test-LudoRefModels.ps1`, shared dice view `Assets/Scripts/PocketArcadeApp.ReferenceDiceKit.cs`. Save `ludo.v1.<tier>`, mode `ludo.v1.mode`.

## Source objects
- Prefab `70_LUDO` (resources.assets, 3123 nodes): `LudoShared` with `JungleFrog.NPlayers.LudoClassic.LudoController`, 76 `Slot`s and 16 `Piece`s.
- `70_LUDO_SETTINGS`: `LudoSettingsUI` (fourToWinToggle, autoRollDiceToggle, numBotsToggle, offerRerollsToggle). `70_LUDO_TUTORIAL`: 7 paged steps.
- GameInfo `70_LUDO`: sharedassets1 path_id 242; gameIcon Sprite sharedassets1 path_id 89 (not imported).

## GameInfo [F]
`title=Ludo`, `isTwoPlayer=1`, `canPlayVsHuman=1`, `hasMinigameSettings=1` (gear), `hasTutorial=1`, `tutorialNumPages=7`, `gameColor=#325873`, `supportsSoloMode=0`, `soloModeUsesDifficulty=1`, `pvpScorePosition=2`, `pvpExitPosition=0`, `isLevelBased=0`. Launcher position in the original GamesList: **47 of 71**.

## Tiers: 3 (Easy / Medium / Hard)
- [D] `difficultyInvervalEasy (0.1, 0.4)`, `Medium (0.5, 0.75)`, `Hard (0.75, 1.0)`, `difficultyRandomVariationPercentage 0.2`, `botEasyCurve` / `botMediumCurve` / `botHardCurve` (keys in the probe dump).
- [I] Our bot draws a strength in the tier interval at game start, varies it ±20 % per move, and plays its best-scored move with that probability (otherwise a random legal move). Scoring: capture, reaching home, leaving the base, entering the home lane, safe square, escaping and avoiding threats, progress. [?] What the APK curves map to.

## Rules
| Rule | Evidence |
|---|---|
| 4 pieces per colour, 2-4 players (1-3 bots); the prefab default is `playersCount 2` | [D] Controller, settings "Choose bot players" 1/2/3 |
| A/B `LudoNumPlayersDefault`: A/B value 0 → 4 players, 1 → 3, otherwise 2; stored value valid for 2..5, else 2 | [D] `LudoSettingsModel.get_LudoNumPlayersDefault/get_LudoNumPlayers` disassembly |
| Our default: 2 players (prefab value) | [I] the live A/B assignment is server-side [?] |
| 6 needed to leave the base; a 6 gives another roll; the third 6 in a row ends the turn unplayed | [D] tutorial steps 2/4/4c, `delayAfterThirdSix 2.7`, message about the third six |
| Landing on an opponent sends it home | [D] tutorial 5, `killEffect` |
| Safe squares = the four coloured start squares | [D] `Slot.isSafePlace` ×4 + tutorial 7 |
| Exact roll needed to reach the home triangle | [D] tutorial 6b |
| Win with one piece home (default) or all four (setting) | [D] GameInfo description + tutorial `TextStep06OneWin` / `TextStep06FourWin`; `get_LudoFourToWin` default = A/B value −1 (unset) or 4 [D], so the live default is [?]. Ours: one piece |
| Auto-roll setting (default off: A/B value 4 turns it on) | [D] `get_LudoAutoRollDice` |
| Offer re-rolls (default on) | [D] `get_OfferReRolls` GetBool(..., true) |
| With all pieces locked, a 6 comes up with probability 0.33 | [D] `chanceOf6WithAllLocked 0.33` |
| 52-square ring, 5-square home lane, capture takes every opponent piece on the square, a 6 with no move still rolls again | [I] standard Ludo (the 76-slot layout fits 52 + 4 × 6) |
| Re-roll offer: once per turn, for a roll with no move, on a 3 s timer bar | [I] (the APK has `timerBar` and `ExtraRollTime`; its re-roll is ad-based) |
| Padlock slot at each home-lane entry (`Slot.hasPadlock`, `unlockPadlockSound`) | [?] purpose unknown; not implemented |

## Timings [D] → our use
`diceRollDuration 0.5` (die tumble 0.5 s) · `delayBetweenDiceAndMove 0.2` · `Piece.moveDuration 0.3` + `jumpCurve` (peak 0.2) → leaving the base takes 0.3 s; a normal move hops 0.16 s per square [I] · `moveToTableDuration 0.4` (captured piece returns in 0.4 s) · `delayToShowButtonAtTurnChange 1.2`, `delayAfterThirdSix 2.7`, `delayAfterGameEnd 2.0` · `changeColorSpeed 5` → 0.5 s page tint [I].

## Screen (our design)
Our own drawing: a 15 × 15 cream board, rounded base corners in seat colours (idle seats grey), white track squares, coloured start squares with a star (safe), coloured home lanes, four centre triangles. Pieces are layered discs with shadow, rim, head and gloss; shared squares fan out. Movable pieces get a breathing white ring. Below the board is a tray with the die, the turn label and a ROLL pill, which a RE-ROLL pill with its timer bar replaces when offered. Toasts use our own wording. Shared shell: Back, Restart confirm, `VersusScoreBar` (pieces home: YOU vs best BOT), `VersusFriendHud`, `VersusRoundEnd`.

## Test hooks
Page `Reference.Ludo`; `Ludo.Back`, `Ludo.Restart`, `Ludo.Roll`, `Ludo.DieTap`, `Ludo.ReRoll`, `Ludo.Piece.<k>` (vs bot, your pieces) / `Ludo.Piece.<seat>.<k>` (friend), `Ludo.BotPiece.<seat>.<k>`; field `_ludoRef` (`FirstLegalPiece()`, `LegalPieces()`). Under MotionInstant the random seed is 70, everything resolves at once, auto-roll and the re-roll offer are off, and bot turns play through to your next roll. Click path: `Ludo.Roll` → if `_ludoRef.Phase == 1` click `Ludo.Piece.<_ludoRef.FirstLegalPiece()>` (a single legal piece moves by itself). Log lines: `ReferenceLudo enter|turn|roll|move|pass|reroll|end ...` with `mode tier players four turn phase die sixes moves pieces winner`.

## Unknown [?]
The live A/B defaults (players, four-to-win), what the bot curves mean, padlock slots, the ad re-roll flow, particle details of the kill / padlock / one-piece-home effects (not decoded), runtime look.
