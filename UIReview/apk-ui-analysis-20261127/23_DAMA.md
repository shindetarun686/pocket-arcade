# 23_DAMA Checkers: APK evidence sheet (2026-11-27)

Labels: [D] direct serialized/IL2CPP data, [F] GameInfo flag, [I] inferred / independently designed, [?] unknown.
Probe outputs: scratchpad `board-probe/` (`23_DAMA*.txt` tree dumps, `raw_ControllerDama_291378.bin`, `dis_get.txt`, `dis_dama.txt`, `dis_ms.txt`, `dis_motion.txt`).
No recording exists. No original sprites, fonts, posters or text strings are used.

## GameInfo
- [F] title Checkers, isTwoPlayer 1, canPlayVsHuman 1, soloModeUsesDifficulty 1, hasMinigameSettings 1 (gear), hasTutorial 1, tutorialNumPages 6, hasTwoPlayerScore 1, pvpScorePosition 2, pvpExitPosition 0.
- [F] gameColor (0.490, 0.325, 0.376) = `#7D5360`. Poster/icon sprite `Banner_23_DAMA` (sharedassets1 path 77) - not imported.
- [D] Original launcher order: position 63 of 71, directly after 81_CHESSPUZZLE (62), before 3_POOL (64).

## Difficulty tiers
- [D] ControllerDama serialized: difficultyInvervalEasy (0.5, 0.5), Medium (0.75, 0.75), Hard (1, 1); variation 0.2. No Extra Hard reference found -> 3 tiers.
- [D] `MaybeDoCleverMove`: roll < p -> `FindCheckersEngineMove` (CheckersEngine.GetBestMovesForPlayer); p = 0 on Easy, 0.5 on Medium (AB 2 table 0.3-0.7), 0.925 on Hard (AB 3 table 0.925-0.995); AB 0/1 tables also exist.
- Ours: EASY / MEDIUM / HARD with those chances [D]; the "clever" move is our own alpha-beta (depth 2/4/6, material + advancement) [I]; otherwise a random move that avoids handing over a piece at once when possible [I].

## Rules
- [D] 12 pieces per side (numberOfRedPieces/Blue 12) on 8 x 8 (Trigger scale 8).
- [D] DamaSettingsUI: one card "Choose the rule" with one toggle; DamaSettingsModel.TakesForced, default = MinigameSettings.CheckersTakesForcedDefault = AB boolean 0, default true.
- [D] Tutorial (6 pages): men move one square diagonally forwards onto free dark squares; capture a piece diagonally in front when the square behind is empty; several captures in one turn with the same piece; far row -> King; Kings move diagonally forwards and backwards; win by capturing all pieces or blocking every move.
- [D] ControllerDama fields/methods: takesForced, canContinueMoveAfterPromotion (value [?]), EnableEndTurnButton / EndTurnRed / EndTurnBlue (stop an optional chain), haveToTakeToast, haveToKeepTakingToast, selectPieceToMoveToast, movesSinceCapturedOrMovedNonKing, `get_DrawMovesThreshold` (AB 8, same table as Chess: 15 at AB 0, 25 fallback), OfferDraw panels, `get_AllowUndos` = true, ConsiderGrantingUndo (75 fallback).
- Ours: compulsory capture from the setting (on by default); men move and capture forwards only [D tutorial wording]; Kings move/capture one square in any diagonal, no flying Kings [I]; multi-jumps with the same piece, forced to continue when captures are compulsory, optional with an "End turn" button otherwise [D]; promotion ends the turn [I]; no longest-capture rule [I]; draw offer after 15 quiet plies [D value, I unit], automatic draw after 80 quiet plies [I]; one undo vs Bot [D allowUndos, I count]; starter alternates between games [I].

## Motion / effects
- [D] `ControllerDama.MovePiece`: Muovi 0.4 s with an animation curve; DelayedCall 0.8 s; `StartTurn` DelayedCall 1 s; `ChangeTurn` page colour tween; Selettore (spinning BeyBlade sprite) on mandatory pieces; promotion -> Corona shown.
- [D] Colours: RED pieces `#FFFFFF`, BLUE pieces `#424952`, piece shadow `#00000026`, ring `#0000000B`, Evidenziatore (move dot) `#DBB2759A`, board shadow `#00000021`.
- Ours: 0.4 s ease-in-out slide with a small hop [I curve], 0.8 s between the bot's chained jumps, bot starts 1 s after its turn begins, captured piece removed with a burst [I], crown pops (1.2x, 0.3 s, as Chess promotion) [I], mandatory pieces ringed by spinning gold dots [I style].

## Unknown
- [?] Board mesh colours, whether men may capture Kings in the original (allowed here), canContinueMoveAfterPromotion value, the fallback (non-clever) bot move, fresh-install AB values, who opens the first game.
