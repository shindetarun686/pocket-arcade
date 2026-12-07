# 67_MANCALA — Mancala: original APK evidence and reference screen (2026-11-26)

Static evidence from the packaged Unity data (`analysis-input/reference/resources/data.unity3d`), decoded read-only with UnityPy plus il2cpp-generated type trees (probe scripts and raw dumps: `%TEMP%\claude\…\scratchpad\apk-mancala\`). Labels: **[D]** direct serialized object, **[F]** GameInfo flag, **[I]** inferred / independently designed, **[?]** unknown. No recording of this game exists, so nothing here is observed at runtime. No original code was decompiled or copied.

Implementation: `Assets/Scripts/PocketArcadeApp.ReferenceMancala.cs` (`ShowReferenceMancala`, page `Reference.Mancala`), rules `Assets/Scripts/MancalaRefModels.cs` (C# 5), tests `Tests/Test-MancalaRefModels.ps1`, save `mancala.v2.<tier>` + `mancala.v2.mode`. Codex's prototype (`ShowMancala`, `mancala.v1.*`) is untouched.

Layout preview: `67_MANCALA-layout-preview.png` is a **proposed preview** drawn with PIL from the same numbers the screen uses (not a Unity capture and not an original screenshot).

## Source objects

- Prefab `67_MANCALA`: `resources.assets` root transform 97892, GameObject 40489, 317 nodes. Children `THIS IS THE OFFLINEGAMES PREFAB`, `MancalaShared` (components `JungleFrog.NPlayers.Mancala.MancalaController`, `JungleFrog.MichaelShared.TestHelper`).
- Prefab `67_MANCALA_TUTORIAL`: root transform 95772, 650 nodes (`TutorialMancala`, `Timeline` with `TutorialStepsScript`).
- No `67_MANCALA_SETTINGS` prefab.
- Test set `MancalaTestSet` (resources.assets 253949) with six `MancalaTestData` boards (253950-253955).
- GameInfo `67_MANCALA`: `sharedassets1.assets` path_id 241.

## GameInfo [F]

`title=Mancala`, `description="Move your stones counterclockwise across the board and try to collect more stones than your opponent!"`, `gameColor=#325873` (RGB 0.196/0.345/0.451 — **SetupScreenData currently has #935B97**), `isTwoPlayer=1`, `canPlayVsHuman=1` (PLAY VS. FRIEND exists), `hasTwoPlayerScore=1`, `supportsSoloMode=0`, `soloModeUsesDifficulty=1`, `disableDifficultySelect=0`, `hasMinigameSettings=0` (no gear), `hasTutorial=1`, `tutorialIsPaged=1`, `tutorialNumPages=6` (markers 0,2,4,6,8,10), `isLevelBased=0`, `pvpScorePosition=2`, `pvpExitPosition=0`, `usePvpLayoutEvenWhenPve=0`, `usesSmallerYourTurnIndicators=0`, `yourTurnIndicatorsFaceSameDirection=0`. Same flags as 117_REVERSI except tutorial pages.

## Difficulty tiers: **3** (Easy / Medium / Hard)

- [D] `MancalaController`: `difficultyInvervalEasy (0.1, 0.4)`, `difficultyInvervalMedium (0.5, 0.75)`, `difficultyInvervalHard (0.75, 1.0)`, `difficultyInvervalOnline (0,0)`; `easyCurve`, `mediumCurve`, `hardCurve` (keys below); `difficultyRandomVariationPercentage 0.2`; `difficultyRandomSelectedAtStart`; `differenceOfScoreForExtremeDifficulty 5`; `maxDepth 7`; `timeToPlay 2.0`; `coeffs (1, 2, 5)`.
- Only three named intervals/curves exist, as in the other NPlayers duel games shown with 3 tiers (Reversi, 4 in a Row). The setup screen should show **3** stops (SetupScreenData currently says 5). Our code clamps to 0..2 (`MancalaRefGame.ClampTier`).
- Curves [D] (time, value, in/out slope): easy (0, .03, 3.742) (.151, .215, -.27) (.611, .346, .045) (.997, .606, 4.525); medium (0, .009, 8.821) (.179, .634, -.599) (.658, .876, 1.362) (1, .997, 2.72); hard flat 1.0.
- [I] Our use: at game start a strength value is drawn in the tier interval; each bot move varies it ±20 %, maps it through the tier curve to the chance of playing the best alpha-beta move at depth 7, otherwise a random legal pit. Resulting chance: Easy ≈ 0.17-0.27, Medium ≈ 0.80-0.90, Hard 1.0.
- [?] What "Extreme difficulty" (score difference 5) does, and how `coeffs (1,2,5)` enter the evaluation. Our evaluation is independent: 2 × store difference + side-stone difference; ±10000 for a finished game.

## Rules

| Rule | Evidence |
|---|---|
| 14 holes: 0-5 RED pits, 6 RED Mancala, 7-12 BLUE pits, 13 BLUE Mancala | [D] `Hole.index/isMancala/player` |
| 4 stones per pit, 48 balls | [D] `testBoard` 4,4,4,4,4,4,0,4,4,4,4,4,4,0; `MancalaTestBasic4PerHole`; 48 `Ball` objects |
| Opposite pit = 12 - i | [D] `Hole.oppositeHole` links |
| Sow counterclockwise, one per hole, including own Mancala | [D] tutorial 02/02b; GameInfo description |
| Opponent's Mancala skipped | [I] standard rule; tutorial names only the current player's Mancala |
| Last stone in own Mancala → another turn | [D] tutorial 03 |
| Last stone in an empty pit → takes that stone + the opposite pit | [D] tutorial 04; tests `PlayerSteal15`, `BotSteal15` (own side, opposite holds 15) |
| Capture only on the mover's own side; also when the opposite pit is empty | [I] (literal tutorial wording; `CaptureNeedsOpposite` switches to classic Kalah) |
| Game ends when all six pits on one side are empty; the other side's stones go to that side's player | [D] tutorial 05/07; tests `PlayerWinFinalMove` / `BotWinFinalMove` (25-23) |
| Most stones in the Mancala wins; equal = draw | [D] tutorial 06; [I] draw |
| Who opens | [?] tests start with `playerPlaying 0` (RED); ours: RED (you) opens game 1, then the opener alternates [I] |

## Board look [D] (prefab units; `Board` group scale 0.9; camera ortho 8.214, clear #424952)

| Part | Geometry | Colours |
|---|---|---|
| Board shadow `Frame (1)` | sliced Cerchio_1024, 6.27 × 13.70, offset (+0.21, -0.18), corner 1.38 | #00000016 |
| Board frame | 5.88 × 13.38, corner 0.97 | #000000 |
| Board rim `Inner` | 5.51 × 13.00, corner 0.77 | #F1AD55 |
| Board face `Inner (1)` | 5.25 × 12.71, corner 0.66 | #FFC477 |
| RED pits | x +1.8, y -4.0, -2.4, -0.8, 0.8, 2.4, 4.0 (index 0 bottom → 5 top) | |
| BLUE pits | x -1.8, y 4.0 … -4.0 (index 7 top → 12 bottom) | |
| Pit | black ring Ø1.434; bowl Ø1.229; lighter disc Ø1.155 offset (+0.27, -0.21) masked by the bowl | RED #F14941 / #FF5F57; BLUE #0BAFD6 / #00C2F0 |
| Mancalas | RED (0, +5.55) top, BLUE (0, -5.55) bottom: black pill 5.03 × 1.32, fill pill 4.72 × 1.02, light pill 4.44 × 0.87 offset (+0.03, -0.06) | RED #F14741 / #FF5F57; BLUE #0AAFD6 / #00C2F0 |
| Pit count | TMP CocogooseNarrow, size 4.9 (auto 3.9-42.6), box 1 × 0.6 at 1 unit towards the centre, **rotated +90°** | #BE6227 |
| Mancala count | none on the board — totals shown in the score bar (tutorial `TutorialScore` "You" #FF5F56 / "Bot" #00C1EF, "VS", 0-0 and 32-16) | |
| Balls (not under the 0.9 group) | Ø0.32 black rim, Ø0.224 face, shadow offset (+0.0375, -0.04) #0000004C, white gloss ellipse 0.38 × 0.24 of the ball at (-0.086, +0.148), 28.7° | face #FFE9BD |
| `+1 Turn` pill (tutorial) | about half the Mancala width, player colour, black BordoCircle outline, white text, on the Mancala nudged inward | BOT #0AAFD6 |

Sizes in the reference screen: S = min(0.9 × H / 16.43, available / 13.9) px per prefab unit (88.3 px on a 720 × 1612 page; board 519 × 1181 px).

## Motion and sound [D] (meaning [I] where noted)

- `delayBetweenBalls 0.2` s, `moveToCenterDuration 0.3` s with `moveToCenterCurve` (slopes 2 → 0 = quadratic ease-out) — ours: ball k leaves at k × 0.2 s and flies 0.3 s with that ease; a 30 % scale lift mid-flight is [I] (the original drops 2D-physics balls, `Rigidbody2D` + `applyingForce`).
- `Hole.enterBallColor` (#34383C pits, #D65C56 / #0190B2 Mancalas), `timeToResetColor 1.5`, `enterBallCurve` — ours: the ring flashes that colour and blends back to black over 1.5 s.
- `captureParticle` (CaptureEffect + Stars) on pits, `collectParticle` and `FreeMove` on Mancalas — ours: star bursts (NutsFxStar) at both capture pits and on an extra turn [I visuals].
- `timeToChangeBackground 0.5` — ours: page blends to coral (player / RED) or blue (bot / BLUE) over 0.5 s [I colours from the recorded Reversi].
- `timeToPlay 2.0` — ours: bot moves 2 s after its turn starts (1.2 s for an extra bot turn) [I meaning].
- Sounds: click `Layer_FlyIn`, pit drop `ZampaPinguino`, Mancala drop `DiamantePreso`, last drop in Mancala `Special (2)`, capture `SpikeTrappolaSu` — ours map to Sfx.Tap / Place / Pop / Good / Merge.

## Shell (shared versus pieces) [I]

vs Bot: Back (chevron) + Restart + `VersusScoreBar` (tier, YOU red / BOT blue = Mancala totals), `VersusYourTurn` arc, `VersusBotThinking` pill, `VersusConfirm` restart popup, `VersusRoundEnd` (You win! / You lost! / Draw). PLAY VS. FRIEND: `VersusFriendHud(…, 2, 0, …)` (pvpScorePosition 2, pvpExitPosition 0), BLUE's arc and "+1 Turn" pill turned 180°, result RED WINS! / BLUE WINS! / Draw. The tutorial `VictoryScreen` (medal, "You win!") matches the shared versus win screen.

## Tutorial texts [D] (`67_MANCALA_TUTORIAL`, English)

TextStep01 "Each player has six pits and a Mancala (to store all the stones they capture)" (six pits / Mancala in #F14841) · TextStep02 "Each turn, you select one pit. All stones are taken out of this pit, and distributed counterclockwise..." · TextStep02b "Each pit receives one stone, including the current player's Mancala" · TextStep03 "If the last stone lands in the current player's Mancala, they get another turn" · TextStep04 "If the last stone lands in an empty pit, the player wins all stones both from this pit and also the opposite pit " · TextStep05 "The game ends when all six pits on one side of the board are empty" · TextStep06 "The player with the most stones in their mancala wins!" · TextStep07 "Any remaining stones on the other side of the board are captured by that player". Also "You", "Bot", "VS", "+1 Turn", "You win!".

Six pages [F]; grouping [I]: 01 · 02+02b · 03 · 04 · 05+07 · 06.

## Unknown [?]

Runtime appearance (no recording), whether the camera/GameScaler changes the framing, ball physics heaping, exact turn-change and result timing, the opener, Extreme difficulty, evaluation coefficients, any capture variant beyond the tutorial wording, pass-and-play seat orientation. Cerchio sprites are primitives drawn locally; no sprites imported. Redistribution rights of original assets not established.
