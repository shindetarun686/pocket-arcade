# 128_ANIMALTOWER (Animal Stack) - evidence sheet (2026-11-30, drop agent)

The APK is a gameplay guide only: no original sprites (animals, platform), fonts or strings are used. Animals are our
own convex outlines with procedural faces; wording is ours. Labels: [D] serialized data / metadata, [F] GameInfo flag,
[I] inferred or our design, [?] unknown. No recording exists; nothing here is runtime-verified.

## Sources
- Catalog row; prefab `resources.assets:128_ANIMALTOWER` (160 nodes), `128_ANIMALTOWER_TUTORIAL` (209 nodes);
  `AnimalTowerSettings` asset (resources.assets 253855) and 24 `AnimalTowerAnimalData` objects decoded with scratch
  `drop/probe.py`; metadata names via `md2.py`.

## GameInfo [F]
canPlayVsHuman 1, isTwoPlayer 1, supportsSoloMode 1, soloModeUsesDifficulty 1, hasMinigameSettings 0,
hasTutorial 1, tutorialNumPages 5, gameColor #00C2F0. Description: take turns dropping animals; the first to drop
one off the platform loses; drag left / right, tap to rotate.

## Settings [D] (AnimalTowerSettings)
- Tiers: controller difficulty intervals Easy / Medium / Hard -> **3 tiers**. Bot settings per tier: linearDrag
  0 / 0 / 2.5, angularDrag 0.05 / 0.5 / 1, rotationIndexRange 1 / 0 / 0, positionOffsetRange 0.3 / 0.1 / 0.
- Animal class weights (easy, medium, hard animals): Easy 5/3/1, Medium 3/5/2, Hard 2/3/4; roundsToResetWeight
  5/3/1, 3/5/2, 2/3/4. scoreToRemoveBigAnimals 40 / 50 / 60.
- Physics: animalGravityScale 0.38 (Physics2D -9.81), initialMass 0.01 -> massAfterStable 1, initial drag 0 / 0.05,
  0.5 / 0.5 after the first collision, stableLinear 0.2, stableAngular 3, stableDurationToConsiderStackStable 0.4,
  maxWaitTimeToAnimalStabilize 20, stabilizationCurve 0 until 8 s then 1 at 15 s.
- Controls: spawnOffset 1, rotationAmountOnTouch 30, rotationDuration 0.18, maxHoldTimeForRotation 0.3,
  instantRotationRatio 0.4. Bot: delayForBotPlay 2, botAnimalMovementVelocity 1.5, botRotationIntervalTime 0.21,
  numRaycasts 61, raycastSpreadWidth 5.9, contactCountPercentage 0.8, deviation coefficients deviation 1,
  floorDeviation 0.2, size -0.006, position 0.075 (AnimalTowerDeviationCalculator: GetBestDropPositionAndRotation).
- Score: heightToScore 10, minimumScoreToShowHighScore 50, dotted best line with trophy, "All-Time" label.
- Camera: GameScaler CameraTargetWidth 6.5; cameraDurationToMove2Units 1, min 0.5, rotation 0.5 (PvP turns).
- UI: Button Bottom (anchor y 0.164) / Button Top (0.836) "Drop", colour backgrounds GameRed #D05A4E / GameBlue
  #0975A6; Overlay Bottom #F79976 / Overlay Top #64ADCD; Bot_Turn_Message; platform grass #B0CF42 / #89B420; sky
  #67CCF6 (solo default). Death colliders left / right / bottom.
- Animal data: 30 default animals (Seal, Red Panda, Pelican, Wolf, Panda, Koala, Kangaroo, Horse, Giraffe, Elk, Ounce,
  Dolphin, Heron, Hawk, Turtle, Orca, Camel, Cow, Elephant, Capybara, Lion, Ostrich, Gorilla, Peacock, ...) each with a
  difficulty class 0-2 and 4-8 bottom profiles (`shapes`) for the bot; a separate "brainrot" set (not used).
- Game states: Loading, PreparingCamera, SpawningAnimal, ControllingAnimal, WaitingForStabilization,
  AfterSuccessfulMove, ChangingTurn, UpdatingHighScore, WaitingForExtraLife, GameOver, Restart.

## Our reading [I]
- 15 own animals (5 per class) as convex outlines 1-2.1 units wide; platform 4 x 1 units, top at y 0.
- Solver: SAT polygon contacts, 2 x 0.01 s substeps, 14 iterations, Baumgarte 0.2, friction 0.7; the stack is frozen
  while a player aims (FreezeAllAnimals) and simulated from the drop until stable. stableAngular read as deg/s.
- Bot: our combination of the deviation terms (+ resting height, top roughness, platform-edge penalty, centre-of-mass
  margin), the best few fits are tried in a copy of the world; tier noise = rotation index ±1 (half the time) and
  position offset as above. Player animals switch to drag 0.5 after first contact; bot animals keep the tier drag.
- Loser = the player whose drop sends any animal off the platform (body below -2.5 or |x| > 6). Rounds counted in the
  versus bar; friend mode puts player 2's DROP button at the top, turned round. Solo mode not offered (the shared
  setup screen only has bot / friend); the best height is still tracked (`best.128_ANIMALTOWER.ref.height`).

## Unknown [?]
Animal collider outlines and sizes, platform width, friction, exact bot scoring, roundsToResetWeight use, extra-life
flow, solo-mode presentation, the camera flip in PvP (not implemented: we keep one orientation).

## Implementation
`Assets/Scripts/AnimalStackRefModels.cs`, `Tests/Test-AnimalStackRefModels.ps1`,
`Assets/Scripts/PocketArcadeApp.ReferenceAnimalStack.cs`. Saves `animalstack.ref.v1.<tier>` / `animalstack.ref.v1.friend`,
mode `animalstack.ref.mode`.

## Pass 2 (2026-12-01): visual match
[D] animals are flat-coloured low-poly meshes (20 x 20 palette texture) with thick black outlines and a small eye;
sizes 0.8-2.3 units (PolygonCollider2D x scale 2); platform Outline&Collider = black rounded bar 5.98 x 0.42 units with
#B0CF42 / #89B420 halves, top 3.29 units under the camera centre; camera background #636E8A (used for bot / friend
matches; #67CCF6 is the solo-mode colour); Drop button 120 x 48 x 1.65 canvas units (800 x 600, match 0.5) at 16.4 %
from the bottom, #D05A4E over #C05146 (blue #0975A6 / #066995 at the top for player 2); overlays #64ADCD / #F79976
250 canvas units tall; best line #00259F @ 27 % with trophy. Our animals are now 15 own outlines built from convex
parts at the original sizes, classes and palette colours (Seal, Wolf, Koala, Turtle, Capybara / Horse, Dolphin, Orca,
Ostrich, Ounce / Giraffe, Elephant, Cow, Camel, Panda); the solver handles compound bodies. Platform half-width 2.99.
Saves moved to animalstack.ref.v2.* (v1 stacks used the old shapes).
[I] our outlines are simplified (blocky legs, no traced silhouettes); "Bot's turn" text sits under the shell bar.
