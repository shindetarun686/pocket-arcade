# 107_DOMINO (Dominoes) - evidence sheet (2026-11-27, table agent)

Scope per lead (2026-11-27): the APK is a **gameplay guide only**. No original sprites, posters, fonts,
textures or strings are used in our build; all art is procedural and all wording is our own.
Labels: [D] direct serialized data, [F] GameInfo flag, [I] inferred / our design, [?] unknown.
No recording exists; nothing here is runtime-verified.

## Sources
- Catalog row `catalog-gameinfo-config.json` games[38] (sharedassets1 path 195).
- Prefabs `resources.assets:107_DOMINO` (tr 100660, 2404 nodes) and `107_DOMINO_TUTORIAL` (2104), dumped to
  `scratchpad/table/trees/`; particles `scratchpad/table/ps.py`; classes via `scratchpad/md31.py`
  (DominoModel, DominoBoardModel, DominoPlayerModel, DominoHelper, DominoSettingsModel).

## GameInfo flags [F]
canPlayVsHuman 0 (bot only), isTwoPlayer 1, hasMinigameSettings 0 (no gear), hasTutorial 1,
tutorialNumPages 8, hideScoreFromTop 1 (own score-with-goal bar), usesSmallerYourTurnIndicators 1,
gameColor #016E59, gameIcon sprite `Banner_107_DOMINO` (path 96; not used). Original launcher banner order:
`Banner_107_DOMINO` is the 30th of 97 banners under GamesList/Content (hierarchy order).

## Tiers and bot [D]
DominoController difficulty intervals Easy 0.1-0.4, Medium 0.5-0.75, Hard 0.75-1.0; round popup has
Easy / Medium / Hard label content (DominoDifficultyLabelController) -> **3 tiers**; variation 0.2.
DominoAI internals not decoded [?]; ours: with probability d play the best heuristic move (points x10,
pip dump, doubles, kept options; Hard also subtracts the rival's best scoring reply), else a random legal move.

## Rules [D] (tutorial meaning, paraphrased; strings not reused)
Double-six set (28 piece controllers); 7 dominoes each, rest in the boneyard; highest double starts;
match end values; blocked -> draw until playable, pass when the boneyard is empty; placing scores the open
ends' sum when it is a multiple of 5; round ends when a hand empties or both are blocked; at round end each
player also scores the pips left in the rival's hand; rounds continue to a target score.
Board: spinner with Up/Right/Down/Left sides (DominoHelper sides, DominoBoardModel.AreSidesOfSpinnerUsed).
- [?] target: tutorial pages say 150, the in-game popup note says 100; DominoSettingsModel has
  TargetScoreAbValue / GetGameTargetScore (A/B). Ours: 150.
- [I] doubles count both halves at an open end; spinner counts once while a long side is open; up/down open
  after both long sides are used; no double dealt -> highest piece opens; a tie at/over the target plays on.

## Layout and timings [D]
DominoBoardController turnAfterSizeFirstTurn [2,3,2,3], turnAfterSizeSecondTurn [8,7,8,7] (per side),
pieceMoveCurve Hermite (0, 0.002, s 6.565) (0.224, 0.714, s 1.103) (1, 1, s 0), extraMoveDuration 0.25;
DominoController pieceFlyToBoardHold 0.5, playerBoneyardDelay 0.5, botBoneyardDelay 0, delayBetweenFxAtEnd 0.15,
delayBeforeTotalGameEnd 0.5, touchPlaceholderMaxDistance 1.5; hand pieceInterval 1.5; boneyard interval 2 x 2.
FlyingPoints moveUpBy 1.9, lifeTime 0.55, red #FF5E57 / blue #00C2F0. GoalEffect: 6-particle burst, speed 40-50
clamped to 1 (dampen 0.2), life 0.5-1, size 2-3 with a twinkle curve, colour #FFBF2F, gravity 0.1.
Shaker one-shot 0.5 / 0.15 s (uniform shake). Popups: round complete (Player / Round / Total rows,
medals, Next Round / Restart), skip-turn sign, "no placeable pieces left" sign, boneyard-empty sign.
[I] ours: 0.4 s flight on the decoded curve, a "Hand" bonus column, 0.7 s bot think, 0.22 s bot draws.

## Our implementation
`Assets/Scripts/DominoRefModels.cs` (C# 5), `Tests/Test-DominoRefModels.ps1`,
`Assets/Scripts/PocketArcadeApp.ReferenceDomino.cs`. Save `domino.v1.<tier>`.
