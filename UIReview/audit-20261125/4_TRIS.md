# 4_TRIS (Tic Tac Toe) audit, 2026-11-25

Scope: targeted audit of `PocketArcadeApp.ReferenceTicTacToe.cs` and the shared duel helper `PocketArcadeApp.ReferenceVersus.cs` against the original app. The screen was already rebuilt from the recording in the previous pass (`specs-20261124/4_TRIS.md`); this pass re-checked it and fixed what still differed.
Labels: **[O]** observed in a recording, **[D]** serialized APK data, **[F]** GameInfo flag, **[I]** inferred, **[?]** unknown.

Evidence: recording `Screen_Recording_20261124_152114.mp4` 12.25-26.30 s (spec + `specs-20261124/frames/4_TRIS/`); prefab `resources.assets__4_TRIS.json` (`ControllerTris`: `scoreToWin=1`, `botStartAtCenterPercentage=0.7`, difficulty intervals, `turnDelayRange`); shell `level1__Game.json` (`OfflineGamesGameView`: `useVictoryScreensWithButtons=1`, `TurnBot/TurnRed/TurnBlue`, `PvPLayout`, `*WithButtons` end screens); `gameinfo25.json` (`pvpScorePosition=1`, `pvpExitPosition=1`, `closeNeedsConfirmation=0`).

| Aspect | Original (label, source) | Ours before | Status | Change |
|---|---|---|---|---|
| Page colours | neutral `#414A53`, player `#F49778`, bot `#61ACD4` [O]; shell `redBackgroundColor #F79877` / `blueBackgroundColor #62AED1` [D] | same as [O] | match | - |
| Turn blends | first 0.5 s after 0.45 s neutral, later 0.25-0.35 s [O] | 0.5 / 0.3 s | match | - |
| Back | white circle 18-115 x 110-208, `#CC89AB` chevron [O] | same | match | - |
| Restart | none [O] | none | match | - |
| Score bar (vs bot) | 392x80 bar x 164-555, centre tab x 284-435 y 113-124 with "MEDIUM", red YOU/score centre x 252, white VS, blue BOT/score x 468 [O] | `VersusScoreBar` (tab + measured centres) | match | - |
| Grid | four black 25 px bars, pitch 161, no plate [O]; `Barre` x4 [D] | same | match | - |
| Marks | `Tris_X` red `#FC5F58` 114 px, `Tris_O` blue `#01ADF5` 118 px [O] [D sprites] | same sprites/sizes | match | - |
| Mark pop-in | X 0.16 s, O 0.11 s, no overshoot [O] | same | match | - |
| "Bot thinking" pill | x 78-641 y 225-339 `#3B6170`, alpha fade-in ~0.15 s in the second half of the blend [O] | `VersusBotThinking` fade | match | - |
| Bot delay | 0.42-0.50 s after the pill is full [O]; `turnDelayRange 1-4` [D] (runtime use unknown) | 0.47 s | match | - |
| Bot opening move | `botStartAtCenterPercentage=0.7` [D] | AI only (minimax/random by tier) | fixed | when the bot opens a round it takes the centre 70 % of the time |
| "Your turn" arc | circle r 282 at (360,1592), fill `#E47C5F`, 13 px ring, text y 1492-1556 (~80 pt), grows 0.18 s, holds ~0.6 s, fades even without a move [O] | `VersusYourTurn` | match | - |
| Win line | white `RigaBianca_0..7` + "Matita" sound [D]; timing/look [?] | white 24 px line grown 0.3 s | unknown | kept |
| Draw | marks shrink linearly from 0.38 s after the last mark (~30 % at 0.66 s), no text, no score change [O]; `scoreToWin=1` [D] so a draw cannot end the match | shrink to 30 %, then a "Draw" result screen | fixed | marks shrink to 0 (0.95 s) and a **new round starts on the same screen** with no result screen [I continuation] |
| Win / loss end screen | `VictoryWithButtons` / `DefeatWithButtons` (`useVictoryScreensWithButtons=1`) [D]: win = cover `#1A1917`@93 %, red `#CF463F` medal disc with ribbon bands + gold coin "1", "You win!" `#CF463E` 46.9 u; loss = cover `#332A3A`@95 %, white "You lost!" 45 u; Home + "Play Again" bar 212.9 u below centre [D]. Not recorded | purple dim, yellow coin + white ribbon, buttons at y 1069 | fixed | `VersusRoundEnd` rebuilt to the [D] colours, sizes and positions (2.69 px/u); button colours kept from the recorded LEVEL FAILED screen [I]; corner star sparkles from `VictoryParticles` [D] |
| Score persistence | `differenceOfScoreForExtremeDifficulty=5` [D] implies cumulative YOU/BOT totals | cumulative per tier (`duel.TicTacToe.you/.bot`) | match [I] | - |
| Who starts next round | [?] (player started in the recording) | alternates | unknown | kept |
| PLAY VS. FRIEND | APK `PvPLayout` [D]: no top bar; white 60 u disc on the left edge with rotated red/blue scores and a `#424952` dot; white "EXIT" disc on the right edge; position flags `pvpScorePosition=1`, `pvpExitPosition=1` = middle [F]; BLUE's "Your turn" (`TurnBlue`, fill `#479ABE`) is rotated 180 degrees [D]; RED wins = cover `#F79877`@96 % + gradient `#854227`, BLUE `#62AED1` + `#23546A`, "RED\nWINS!"/"BLUE\nWINS!" [D] | same top bar with RED/BLUE labels, blue arc `#428CBE` at the bottom | fixed | `VersusFriendHud` (score disc mid-left, EXIT mid-right, exit named `TicTacToe.Back`), BLUE arc `#479ABE` at the top turned 180 degrees, friend end screens. That the top bar is hidden in PvP is [I] |
| EXIT long-press | `Exit` JButton has `onLongPress` + `BackgroundFill` (fill 0) [D]; behaviour [?] | tap | unknown | tap exits |
| Back confirmation | none (`closeNeedsConfirmation=0`) [F]; Back exits directly [O] | direct | match | - |
| Bottom controls | none [O] | none | match | - |
| How to play | 4 pages [F], `_TUTORIAL` TextStep01-04 [D] | identical | match | - |
| Bot strength | intervals Easy 0.1-0.5, Medium 0.4-0.8, Hard 1.0 [D]; meaning [?] | existing `TicTacToeBoard.ChooseMove(strength)` | unknown | kept |

Not fixable / open: the last X shrinking at half size during the draw [O] (cause unknown); win-line timing; next-round starter; exact easing; sound.
