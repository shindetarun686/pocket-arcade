# 95_WATERMELON (Fruit merge) - evidence sheet (2026-11-30, drop agent)

The APK is a gameplay guide only: no original sprites, fonts, textures or strings are used. Fruit art is drawn
procedurally (`FruitRefSprite`), all wording is ours. Labels: [D] serialized data / metadata, [F] GameInfo flag,
[I] inferred or our design, [?] unknown. No recording of this game exists; nothing here is runtime-verified.

## Sources
- Catalog row `catalog-gameinfo-config.json` (sharedassets1 path 260).
- Prefabs `resources.assets:95_WATERMELON` (301 nodes), `95_WATERMELON_TUTORIAL` (1006 nodes), decoded with
  `apk-ui-probes-20261124/dump_trees.py` into scratch `drop/trees/`; fruit / material / Time / Physics2D objects
  with scratch `drop/probe.py`; class members from `global-metadata.dat` (scratch `drop/md.py`, `md2.py`, `dv.py`).

## GameInfo [F]
canPlayVsHuman 1 but isTwoPlayer 0 / supportsSoloMode 0 (single-player score game), hasSinglePlayerScoreWithHighScore 1,
soloModeUsesDifficulty 1, hasMinigameSettings 0, hasTutorial 1, tutorialNumPages 8, isLevelBased 0, gameColor #FC5D51.

## Tiers [D]
WatermelonGame difficulty intervals Easy / Medium / Hard -> **3 tiers**. Per tier: easySettings outOfBoundsTopY 6.7,
numPreviewFruits 3; medium 6.4 / 2; hard 6.1 / 1.

## Physics and rules [D]
- 11 fruits, `modelFruitSizes` 52 67 98 116 139 177 210 255 290 356 424 inside `modelGameArea` 731 x 903.
- Physics2D gravity -9.81 x `gravity` 2.0; `initialDropSpeed` -6; `linearDrag` 0.1, `angularDrag` 0.6; `baseWeight` 1,
  `weightIncreasePower` 1.3; first drop extra weight x1.75 + 0.2. Fruit material friction 0.15 / bounciness 0.16, wall
  material 0.4 / 0.1. Fixed timestep 0.02. `overlapFixAmountPerFrame` 0.1 (const), `pushAwayMinOverlap` 0.11.
- `useOnlyCircleColliders` option (circle colliders exist on every fruit; raspberry / peach always circles).
- `outOfBoundsBaseTimeLimit` 2200 ms, `outOfBoundsLeniency` 0.17, warning circle on the fruit, BoardFull popup.
- `initialHighestIndex` 4, `newPreviewFruitDelay` 0.4, `previewToDropPointMoveTime` 0.5, `newPreviewFruitScaleInTime` 0.3,
  `mergeDelay` 0.11, `mergeZoomInTime` 0.15, `undoDuration` 0.15, `maxSweepsPerGame` 1, `sweepFruitsDelayPerFruit` 0.2,
  `showUndoButton` 1, `limitUndosToOne` 0. Sounds Pop (drop), Bolla (merge), Success (new high), Terra (undo).
- Tutorial steps (meaning, paraphrased): drag the line to aim; equal fruits combine; pile reaching the top loses;
  undo; sweep away the smallest fruits; two watermelons vanish; next 3 fruits shown; the evolution bar shows the order.
- Layout: Sweep and Undo power buttons top-left, preview area top-right, striped box (AlternatingColoursGrid), dashed
  top line, vertical dotted drop line, FruitEvolution bar under the box, BoardFull and WatermelonCreated popups.

## Our reading [I]
- World unit = 731 / 17 px (allFruitRowWidth 17); floor top at -13.3 -> top line 860 / 847 / 834 px above the floor.
- Circle-only collision, impulse solver with 4 substeps, combined friction tuned so piles do not slide like ice.
- Mass = 1.3^kind; score = triangular number of the created fruit (3, 6, 10 ... 66); a watermelon pair scores 78.
- Offline power stock: Undo 3 per game (history of 3 drops), Sweep 1 per game (removes the three smallest kinds up to
  the peach). Undo never refunds a used sweep. The game over goes straight to the shared score Game Over card.
- Spawn kinds 0-4 uniformly; drop re-arms after 0.5 s.

## Unknown [?]
Exact scoring, real undo / sweep stock, polygon collider shapes, the meaning of mergePointX/Y, recenterAfterEachDrop,
bottomEvolutionBar behaviour, any versus mode behind canPlayVsHuman=1.

## Implementation
`Assets/Scripts/FruitMergeRefModels.cs`, `Tests/Test-FruitMergeRefModels.ps1`,
`Assets/Scripts/PocketArcadeApp.ReferenceFruitMerge.cs`. Saves `fruitmerge.ref.v1.<tier>`; best `best.95_WATERMELON.ref.<tier>`.

## Pass 2 (2026-12-01): visual match from the decoded scene
Reference render (scratch `drop/p2/ref/ref_fruit_start.png`) composed from the prefab's SpriteRenderers / UI images.
[D] camera background #C0DDBE; camera 17.25 units wide (MaxCameraAspect 0.465) centred on the origin; arena
#FFEAB0 x +-7.82, y -13.32..7.24 with #FFC578 @ 22 % bands both ways (1 unit wide, 2-unit period); terracotta
#CA6442 wall bars (0.8 wide, rounded tops at y 8) and a 1-unit floor; #E27C58 @ 24 % inner shadows; 13 rounded
#E37A58 dashes 1.2 apart on the top line; pink #DE669E Sweep / Undo buttons (2.49 units) at (-6.53 / -2.64, 10.7);
glass preview ring (white 22 %, #AFD4AF ring) at (6.72, 11.03); evolution pill #D1E7CF / #AFD4AF at y -15.9 with the
11 fruits at their FruitEvolution x positions; BoardFull cover #594064 @ 67 % with #43213E glow, WatermelonCreated cover
#FF7739 @ 70 % with #F5FF58 glow and four stars; merge particles in each Fruit.dotColor. Fruit set (obj1-obj11):
blueberry, strawberry, raspberry, peach, lemon, plum, orange, apple, pineapple, melon, watermelon - redrawn by our
own SDF painter (flat fill, darker crescent, outline, simple faces). Model unit changed to 731 / 15.64 px (arena width).
[I] multi-preview ring spacing for 2-3 next fruits; report-issue button omitted (not used offline).
