# 121_SANDFALL (SAND FALL) - evidence sheet (2026-11-30, drop agent)

The APK is a gameplay guide only: no original sprites, fonts, textures or strings are used. Colours, icons (except
the shared shell Broom / Erase / Undo) and wording are ours. Labels: [D] serialized data / metadata, [F] GameInfo flag,
[I] inferred or our design, [?] unknown. No recording exists; nothing here is runtime-verified.

## Sources
- Catalog row (sharedassets1 path 208); prefabs `resources.assets:121_SANDFALL` (764 nodes),
  `121_SANDFALL_TUTORIAL` (402 nodes) via `dump_trees.py`; metadata names via scratch `drop/md.py`, `md2.py`, constants
  via `dv.py` (field default values).

## GameInfo [F]
description: lines of one colour across the board clear the sand; drag / tap to rotate / swipe down to drop.
canPlayVsHuman 1, isTwoPlayer 0, supportsSoloMode 0, hasSinglePlayerScoreWithHighScore 1, hasTutorial 1,
tutorialNumPages 6, hasMinigameSettings 0, gameColor #2C375E.

## What the original does (metadata + serialized data) [D]
- `SandFallController` (124 methods): CheckInputs / TryToMove / Drag / Release / CheckSwipe, StartPieceFalling,
  DropPiece, OnDropPiece, OnPieceMerge, CheckScore / ShowScore(score, combo, y), CheckGameOver, GameEndAnimationFlow,
  Revive, Undo history, power-ups UseRainbow / UseClear / OnColorPickedRoutine (colour remover) / UseUndo, A/B getters
  (CountDiagonalsAsConnecting, LineStartsVertical, StartInMiddle, Explosiveness, MinFramesBetweenClears).
- `SandFallSimulator` (114 methods): grid of colour ids, SimulateNextFrame / SimulatePixel (falling sand with roll
  speed adjustments), MergeDroppingPiece, IsMergePieceGameOver, CheckForCompletions / CheckCluster(y, colorId) /
  CheckRainbowCluster / RemoveCompletedCluster, ScoreLine, RemoveAllByColorId, RemoveAllByBottomPercent, DoRevive,
  NearToGameOver; `SandFallExitSimulator` animates removed grains (FRAME_TO_LIVE 30).
- `SandPieceTypes` Cross 0, Square 1, Line 2, L 3, Z 4; `SandFallPreviewer` MAX_PIECE_TILES 4, NEXT_PREVIEW_SIZE 8,
  AddBorder, RandomColorTone; `SandFallColorType` Default / Alternate1 / Alternate2 / Border tones, RAINBOW,
  COLOR_RANGE 10, LIMIT_BAR, TOTAL_COLORS_POSSIBLE 7.
- Tier settings (3 tiers: difficulty intervals Easy / Medium / Hard). AutoFall (autoFall 1): stageScale 6.5,
  colours 3->4 / 4->5 / 5->6, linesToIncreaseColors 5, fallSpeedStart 0.2 / 0.3 / 0.4, per line +0.009 / 0.011 /
  0.013, max 0.67 / 0.75 / 0.78. colorAltChance 0.25, clearStagePercentage 0.2, removeColorDelay 0.2, dragDelta 250.
- Stage RectTransform 560 x 1344, limit bar 218 below the top (dashed line); tutorial stage 80 x 160 grains at
  stageScale 7. Power column on the right: Preview, Rainbow, Sweep (Clear), Erase, Undo; colour picker pop-up.
- Celebration: Good / Great / Excellent / BoardCleared, showScoreDelay 0.2, showScoreDuration 1.0,
  showComboDuration 1.45, showBoardClearDuration 1.75. Falling piece fade-in 0.3 s, trail, sparkle.
- Tutorial steps (meaning): drag to choose where it falls; tap to rotate; swipe down to drop; connect one colour
  across the board; Rainbow makes a wild piece; Erase wipes one colour.

## Our reading [I]
- Grid 80 x 192 grains (stage aspect), 8 grains per tile (10 tiles across), limit row 31.
- Fall speed = grains per 0.02 s step; swipe-down speed 5 grains per step; two settle passes per step.
- 4-neighbour connectivity (diagonal-only contact does not connect); rainbow grains join any colour.
- Score: one point per 8 grains x combo (clears from the same piece), +500 for an empty stage.
- Clear power removes the bottom 20 % of the stage; Erase removes all grains of the picked colour; Undo restores
  the board before the last landing; stock 3 each (tutorial badges show 3). No revive offline: game over goes to the
  shared score card.
- Piece starts in the middle at the top; game over when a landing piece has grains above the limit row.

## Unknown [?]
pixelsPerTile, real fall-speed units, roll speeds, scoring formula, power stock / prices, revive amount, line-start
and diagonal A/B defaults, burst-simulator differences.

## Implementation
`Assets/Scripts/SandFallRefModels.cs`, `Tests/Test-SandFallRefModels.ps1`, `Assets/Scripts/PocketArcadeApp.ReferenceSandFall.cs`
(one 80 x 192 point-filtered texture, no object per grain). Saves `sandfall.ref.v1.<tier>`.

## Pass 2 (2026-12-01): visual match from the decoded canvas
[D] camera background #2D2F37; canvas 915 x 1931 matched on height; Stage 560 x 1344 at (-81, +28) with background
#2C365D, frame #2C3E73, inner shadow #1D2544 @ 13 %; limit line #2B3E73 (10 units) with #B5F4F2 30 x 10 dashes every 40,
218 units under the stage top; right column at x +346: preview (#121D46 inside a #2C3E73 frame) at y +396, Rainbow /
Sweep / Erase / Undo at y 174 / -6 / -186 / -366, scale 0.6, all pink #DE669E (inactive #2E333A, icon #646E7B);
sand colours = SandFallStageWritter.Colors Default / Alternate1 / Alternate2 / Border and RainbowColors exactly;
game-over bar #FF5F57CE with #FF5F576F gradients. Rainbow icon redrawn as our own plus-shaped colour mosaic.
[?] celebration label colours and particle tints (SandFallCelebration children not decoded).
