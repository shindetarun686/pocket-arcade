# 71_YAZY — Yatzy: APK gameplay evidence and Pocket Arcade screen (2026-11-27)

Static evidence only (UnityPy + il2cpp type trees, scratchpad `apk-dice\trees\`; metadata names; getter disassembly in `apk-dice\dis\out1.txt` and `out2.txt`). The game was not run. Labels: **[D]**, **[F]**, **[I]**, **[?]** as in the other sheets. Nothing original was copied. The sheet, dice and text are our own; the APK guides gameplay only.

Implementation: `Assets/Scripts/PocketArcadeApp.ReferenceYatzy.cs` (`ShowReferenceYatzy`, page `Reference.Yatzy`), `Assets/Scripts/YatzyRefModels.cs` (C# 5), `Tests/Test-YatzyRefModels.ps1`, shared `PocketArcadeApp.ReferenceDiceKit.cs`. Saves `yatzy.v1.<tier>` (versus / friend) and `yatzy.v1.solo` (keeps `best`); mode `yatzy.v1.mode`.

## Source objects
- Prefab `71_YAZY` (2049 nodes): `YazyController`, 13 `Row`s (26 `RowElement`s = 2 players), `YazyBonusController` + two `YazyBonus` bars, `DiceAnimation` + 5 `DicePlace`s, `YazyScaler`, `YazyButtonAdjuster`. Root `YazyBonusCheck` (multiple-Yatzy check marks).
- `71_YAZY_SETTINGS`: `YazySettingsUI` with "Show points previews" and "Allow multiple Yatzies". `71_YAZY_TUTORIAL`: 6 pages.
- GameInfo sharedassets1 path_id 243; gameIcon Sprite path_id 81 (not imported).

## GameInfo [F]
`title=Yatzy`, `isTwoPlayer=1`, `canPlayVsHuman=1`, `supportsSoloMode=1`, `soloModeUsesDifficulty=0`, `hasMinigameSettings=1`, `hasTutorial=1`, `tutorialNumPages=6`, `noteScoreInStatsIfTwoPlayer=1`, `usesSmallerYourTurnIndicators=1`, `gameColor=#A3563F`, `pvpScorePosition=2`, `pvpExitPosition=0`. Launcher position: **37 of 71**.

## Tiers: 3
- [D] `easyCurve`, `mediumCurve`, `hardCurve` (keys in the dump); the difficulty intervals are all (0, 1). The bot odds getters (`BestChoiceOddsEasy/Medium/Hard`, `WorseRollOdds*`, `IncreaseWorse*WhenBehind`) read A/B setting slots 1-16, so their values are server-side [?]. `get_UseNewBotLogic` returns true.
- [I] Our bot: one-roll look-ahead over all 31 keep masks (expected best box value, with a cache per dice multiset) and box choice by score above a typical result plus an upper-bonus pace. The chance of keeping the best plan is 0.45 (Easy), 0.78 (Medium) and 0.97 (Hard).

## Rules
| Rule | Evidence |
|---|---|
| 5 dice, 3 rolls per turn, tap dice to keep | [D] `turns 3`, 5 `DicePlace`s, tutorial 8 |
| 13 boxes in the board order 1s-6s, 3x, 4x, FH, small, large, Yatzy, chance; `Score` enum values | [D] Row objects |
| 3x / 4x / chance = sum of all dice; FH 25; sequence of 4 = 30; large 40; Yatzy 50 | [D] Row messages |
| Each box once per game; pick a box, then Play | [D] tutorial 7b/10, ROLL / Play buttons |
| 63 on the upper section gives 35 | [D] `YazyBonus maxScore 63, bonusAmount 35`, tutorial 11 |
| Multiple Yatzies: another Yatzy scores a 100 bonus and goes into another open box | [D] setting + toast string (100-point bonus) + `ProcessYatzyJokerRules` |
| Joker order: the matching upper box first, then any lower box at full value, else an upper box at 0 | [I] standard joker rule |
| Default for multiple Yatzies / joker rules: `JokerRulesDefault` = A/B value > 0 | [D] code; live value [?]. Ours: on |
| Points previews: `PreviewScoresDefault` = A/B value > 0 | [D] code; live value [?]. Ours: on |
| Solo mode: `YazySoloMode` = A/B value == 1 | [D] `MinigameSettings.get_YazySoloMode`; ours: a setting (`pref.yatzy.solo`) turns PLAY VS. BOT into a solo game, with no difficulty (soloModeUsesDifficulty 0) |
| Opener alternates per game; draws possible | [I] |

## Timings [D] → our use
`diceRollDuration 0.5` · `DiceAnimation.delayBetweenDiceMovements 0.1` (dice land 0.1 s apart) · `botDiceRollDelayStart 0.5`, `botDiceRollDelayBetweenRolls 0.3`, `itemSelectionDelay 0.5`, `botDiceRollDelayAfterItemSelection 0.31` · `bonusObjectScreenDuration 2.4` (upper-bonus toast) · `changeColorSpeed 5` → 0.5 s page tint [I]. `DiceAnimation.durationDiceToTarget 1.2` (collect animation), the board move on the bot's turn (`boardChangesDuration 0.4`) and `rotationDuration 1.0` are not reproduced [I].

## Screen (our design)
A cream score sheet with a column per player (header YOU / BOT, RED / BLUE, or SCORE in solo). Each upper row has a small die icon and a hint ("sum", 25, 30, 40, 50). Grey preview numbers appear for open boxes; the picked box fills green. There is a bonus row (n/63 → +35) and a total row (* marks a Yatzy bonus). Below: five clay dice (kept dice rise and show a KEEP tag, so state is not shown by colour alone), a ROLL pill with dots for rolls left, and a PLAY pill. Celebration bursts fire on a Yatzy or bonus. Shared shell: Back, Restart confirm, `VersusScoreBar` (totals), `VersusFriendHud`, `VersusRoundEnd` (versus) and `NumbersGameOver` (solo score / best).

## Test hooks
Page `Reference.Yatzy`; `Yatzy.Back`, `.Restart`, `.Roll`, `.Play`, `Yatzy.Dice.<0..4>` (keep), `Yatzy.Box.<0..12>` (pick); field `_yatzyRef` (`FirstAllowed()`, `Allowed`, `Dice`). Seed 71 under MotionInstant; the bot turn plays through at once. Click path: `Yatzy.Roll` → `Yatzy.Box.<_yatzyRef.FirstAllowed()>` → `Yatzy.Play`. Log lines: `ReferenceYatzy enter|turn|roll|keep|score|end ...` with `mode tier round turn rolls dice totals multiple sheet`.

## Unknown [?]
The live A/B values (solo, previews, joker, bot odds), the exact joker placement order, the bonus-check visuals, runtime look.
