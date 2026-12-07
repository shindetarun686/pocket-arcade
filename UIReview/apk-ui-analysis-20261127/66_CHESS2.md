# 66_CHESS2 Chess: APK evidence sheet (2026-11-27)

Labels: [D] direct serialized/IL2CPP data, [F] GameInfo flag, [I] inferred / independently designed, [?] unknown.
Probe outputs: scratchpad `board-probe/` (`66_CHESS2*.txt` tree dumps, `raw_ControllerChess2_267242.bin`, `dis_*.txt` disassembly listings, tools `tools/tt.py`, `dis.py`, `raw.py`, `mdfind.py`).
No recording exists. No original sprites, fonts, posters or text strings are used; the board, pieces and effects are drawn by our code.

## GameInfo (catalog-gameinfo-config.json)
- [F] title Chess, isTwoPlayer 1, canPlayVsHuman 1, soloModeUsesDifficulty 1, hasMinigameSettings 0, hasTutorial 1, tutorialNumPages 12, hasTwoPlayerScore 1, pvpScorePosition 2, pvpExitPosition 0, isLevelBased 0.
- [F] gameColor (0.663, 0.353, 0.251) = `#A95A40`. Poster/icon sprite `Banner_66_CHESS2` (sharedassets1 path 120) - not imported.
- [D] Original launcher order (GamesList content): position 61 of 71, directly before 81_CHESSPUZZLE (62) and 23_DAMA (63).

## Difficulty tiers
- [D] `Difficulty` enum: Easy 0, Medium 1, Hard 2, Online 3, ExtraHard 4, UltraHard 5.
- [D] ControllerChess2 serialized: difficultyInvervalEasy (0.25, 0.75), Medium (0.75, 1), Hard (1, 1); difficultyRandomVariationPercentage 0.2; differenceOfScoreForExtremeDifficulty 5.
- [D] Extra Hard exists for Chess but is AB-gated: string "ApplyRestoredDifficultyOverrides() - enabling Chess Extra Hard, as restored progress includes it"; `get_ExtraHardDifficulty` = AB setting 6, `get_NeedOldEngine` tests difficultySetting == 4.
- [D] ChangeTurn, difficultySetting == 4: a weighted depth table is built from AB 6; default (AB <= 0) = {depth 1: 0.125, depth 2: 0.125, depth 3: 0.75}. Other AB values use other weight tables (0.05/0.1/0.7/0.85/0.9/0.95 ... constants).
- [D] Easy/Medium/Hard call `ChessEngine.ChooseCPUMove(difficultyCalculatedInverse)` (old engine, AlphaBeta2.IDASParallel with maxDepth 255 and round(value x 255)); opening book `66_CHESS2/openings_compact_*` + `useOpeningMoveProbs`.
- Ours: 4 tiers (EASY, MEDIUM, HARD, EXTRA HARD). [I] Our own alpha-beta: strength s drawn in the tier interval +-20 %, depth 1/2/3 by s, random-move chance (1-s) x 0.7 on Easy/Medium, none on Hard; Extra Hard depth = APK weighted depth + 1 (2/3/4) with quiescence; opening variety within 25 cp for the first 8 plies.
  If the lead prefers the non-gated set, SetupScreenData can use 3 tiers; the model clamps (`Chess2RefGame.ClampTier`).

## Rules and flow
- [D] 16 pieces per side (numeroPezziRossi/Blu 16); minimumCPUThinkTimeMs 1000; allowPreMoves 0; playTremolo 1.
- [D] Tutorial pages: White starts; each piece type's movement; king may not move into attack; captures; castling; check; checkmate is the only win; stalemate = tie; en passant. (Wording in our tutorial is new.)
- [D] Draw handling: `get_DrawMovesThreshold` table {25, 15, 17, 19, 21, 23, 25, 25, 25, 27, 29, 31, 33, 35} indexed by AB 0 + 1 (15 at AB 0, 25 fallback); `get_DrawFewPiecesMovesThreshold` -1 (off) below AB 6; `movesSinceCapturedOrMovedPawn`; OfferDrawRed / OfferDrawBlue panels (one per seat) with a caption and button; `stateHistory`.
- [D] Undo: PowerButtonUndo; `ConsiderGrantingUndo` grants again after 75 moves (fallback); `get_AllowMultipleUndos` AB 3.
- [D] Perspective: ChessSharedCore.showBlackPerspective / UpdatePerspective; FlipPieces; startingPlayer.
- Ours: full legal moves incl. castling, en passant, promotion picker (Q/R/B/N); checkmate; automatic draws by stalemate, threefold repetition, 50-move rule and insufficient material [I]; draw offer panel after 15 quiet plies [D value, I unit], the bot accepts unless it is > 1.5 pawns up [I], friends must both offer [I]; one undo (vs Bot), re-granted after 75 plies [D]; colours alternate between games vs Bot and the board turns when the player has Black [I from showBlackPerspective/startingPlayer]; Black's pieces turned 180 degrees between friends [I from FlipPieces].

## Motion / effects
- [D] `ChessSharedCore.MakeMove`: JindoTween.Muovi 0.3 s; `CapturePiece`: DelayedCall 0.1 s; `Chess2Piece.Promote`: Punch 1.2, 0.3 s; ChangeTurn: page colour tween (Colore); Avvertimento_Scacco particle on check; Undo processing spinner.
- [D] Colours: PlayerMoveHighlight `#CF5B4159`, OpponentMoveHighlight `#3E9ACA6E`, HintHighlight `#FF986E9D`, ValidMove dot `#DBB2759A`, InvalidMove `#D9696CC5`, board shadow `#00000024`.
- Ours: 0.3 s ease-out slide, capture removed at 0.1 s with a spark burst [I], promotion punch 1.2x/0.3 s, check = red disc under the king + pulse + king shake [I], page blend 0.5 s [I duration], bot thinks >= 1 s.

## Unknown
- [?] Board mesh colours (the board is a MeshRenderer), piece sprites (not used by design), exact AB values on a fresh install, how the old engine maps the 0..1 value to time/depth, the bot's draw-offer answer, whether the player always has White.
