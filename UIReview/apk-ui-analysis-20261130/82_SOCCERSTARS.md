# 82_SOCCERSTARS (Soccer Pool) - evidence sheet (2026-11-30, flick agent)

Scope (rebuild brief 2026-11-30): the APK is a **gameplay guide only**. No original sprites, posters, fonts,
textures, strings or code are used; all art is procedural and all wording is our own.
Labels: [D] direct serialized data, [F] GameInfo flag, [I] inferred / our design, [?] unknown.
No recording of this game exists; nothing here is runtime-verified.

## Sources
- Catalog row `analysis-input/reference/resources/catalog-gameinfo-config.json` (sharedassets1 path 253).
- Prefabs `resources.assets:82_SOCCERSTARS` (320 nodes) and `82_SOCCERSTARS_TUTORIAL` (309 nodes), dumped with
  `analysis-input/reference/resources/apk-ui-probes-20261124/dump_trees.py`; Rigidbody2D / collider / PhysicsMaterial2D
  values with an own UnityPy probe (scratchpad `flick/phys.py`). No `82_SOCCERSTARS_SETTINGS` root exists.
- Member names: Codex's REA bundle `analysis-input/reference/five-game-batch-rea-evidence-20261130-final.json`
  (SoccerController fields/methods, SoccerBot/Ball/Goal/Player/Wall method ranges).

## GameInfo flags [F]
canPlayVsHuman 1, isTwoPlayer 1, hasTwoPlayerScore 1, hasMinigameSettings 0 (no gear), hasTutorial 1,
tutorialNumPages 6, soloModeUsesDifficulty 1, closeNeedsConfirmation 1, pvpScorePosition 2, pvpExitPosition 0,
gameColor (0.200, 0.376, 0.075) = **#336013**. The GameInfo description is an original string (not reused).

## Tiers and bot [D]
SoccerBot: easyAngleRange 8, mediumAngleRange 4, hardAngleRange 0 (degrees) -> **3 tiers**; minimumScore 0.3;
wallKickUpCorrection 1.0; goal targets Goal Positions Left/Middle/Right at x -2 / 0 / 2, y -15.91 (bot attacks the
bottom goal); bank-shot wall lines Wall Positions x +-9.22; rayMask set. The controller's difficultyInterval
fields are 0 in the prefab (probably set at runtime / AB) [?]. differenceOfScoreForExtremeDifficulty 5 (irrelevant
at 3 goals). How the bot ranks shots is not decoded [?]; ours: direct and one-cushion bank shots per own disc,
ranked by cut angle, disc distance, ball path and clear paths; below 0.3 a clearing kick; angle error uniform
within the tier range, small power noise [I].

## Field and physics [D]
- Camera GameScaler CameraTargetWidth 19.
- Side walls x +-9.72, box 0.16 x scale 5 (faces +-9.32). End-line capsules centred (+-6.62, +-16.3), 6.74 x 0.8
  (faces y +-15.9, mouth |x| < 3.25). Posts x +-3.51 (0.4 x 0.99 capsules at y +-16.66). Net side walls x +-3.58
  (0.4 x 1.74, y 17.12-18.86), back wall face y +-18.48. Corner capsules at (+-9.31, +-15.9) [rounding r 0.8 is I].
- Goal trigger BoxCollider2D 6.58 x 0.85 centred y +-17.71 -> ours: goal when the ball centre passes |y| 16.78
  inside the posts [I].
- Players: CircleCollider r 0.5 x scale 2.02 = 1.01; Rigidbody2D mass 3, linear drag 1, angular 0.05, gravity 0;
  PhysicsMaterial2D "Player" friction 0.1 / bounciness 0.56. Ball: r 2.56 x 0.2 = 0.512 (SoccerBall.radius 0.51);
  mass 0.9, drag 1.3, rotation frozen; "Ball" friction 0.1 / bounciness 0.78. Walls "Wall" friction 0.15 /
  bounciness 0.88. Collision detection continuous.
- SoccerPlayer maxDragDistance 4, maxFrontLength 6, maxCircleScale 4, weakColor #3ECA7996 -> strongColor #C34C6096
  (aim line colour by power; ours are own tones).
- SoccerController: slowSpeedLimit 2, slowSpeedReduction 0.95, delayBetweenGoalAndReset 2, movePlayerDuration 0.5,
  changePlayerColorDuration 0.5, changeColorSpeed 5, goalsToWin 3 (scoreToWin 3), delayBetweenLastGoalAndVictory-
  Screen 1.5, maxDist 1.5 / minDiff 0.25 / baseMove 0.1 (reset spacing, unused), maxThrowForce (runtime) [?].
- Six formations (Formations/Formation 0..5, bottom team; top team is the point mirror), method names
  SetNewFormation, get_ChangeFormEachRound, PREV_FORMATION_KEY.
- [I] ours: launch speed 25 units/s at 4 units of drag (maxThrowForce is not serialized); restitution combined as
  the larger value; slow reduction x0.95 per 0.02 s step below 2 units/s; stop below 0.05; 4 sub-steps.

## Rules (tutorial pages, paraphrased; strings not reused) [D]
First to 3 goals; 5 pieces each; drag to aim and set strength; players alternate one kick each; score in the
rival goal; the ball returns to the centre after each goal. HandleOwnGoal exists -> own goals count for the rival
[D name, I rule]. [I] ours: the conceding team kicks off; both teams get a new random formation after each goal
(never the same twice); match opener alternates on rematch.

## Effects [D -> ours]
Goal: GoalEffect/Finish particles at x +-3.5 behind each goal line (ParticlePlayerWinner) and a "GOAL" info card;
ours: star bursts from both posts in the scorer's colour + own "GOAL!" / "OWN GOAL" banner. Ball TrailRenderer
-> fading dots. BallHit particle -> small white burst. ActivePiece circle with Rotazione -> rotating dashed ring
round the discs that may kick. UpdateColorsAfterTurn -> the waiting team is shaded.

## Our implementation
`Assets/Scripts/SoccerRefModels.cs` (C# 5), `Tests/Test-SoccerRefModels.ps1`, `Assets/Scripts/PocketArcadeApp.ReferenceSoccer.cs`.
Saves `soccer.ref.v1.<tier>` (bot) / `soccer.ref.v1.friend`; mode key `soccer.ref.v1.mode`. Codex's
`soccerpool.v1.<tier>` saves are untouched.

## Pass 2 (2026-12-01) - visual match
Reference = own UnityPy render of the prefab's SpriteRenderers with the original camera rule (scratch only,
never in Assets); comparison sheet `pass2-flick/soccer-idle.png` (reference | web demo before | mock of the new code).
Now from data [D]: grass #51B144 + #4DA741 bands (5 x 3.2 + 1 x 1.15 units), 0.304 white lines, centre ring 3.64,
penalty boxes 10.41 wide to 12.92, white boards 0.8 thick, goals in the defender's colour (#04C2F0/#01A9D1 top,
#FE5F57/#E2433B bottom) with #FFFFFF63 net lines and white frame drawn above the discs; discs #FF5F57 / #00C2F0 with
a black band (0.748-1.0 of the radius) and a white star, shadow #0000003F at (0.28, -0.28); ball white/black with
#F9FF0022 glow 2.7 and #00000022 shadow; 8-dash black "your piece" ring 1.37 x the disc, scaling in over 0.4 s;
aim = triangle back (width 1 -> 0) + front band (width 1, up to 6) tinted #3ECA7996 -> #C34C6096 + power circle;
trail 0.25 s tapering; turn-change swap effect (#FEC643 flash, white puffs, #FFBF2F dots); goal = black band 9.05 deep
fading in + growing "GOAL!" over 2 s + white streams from both posts (14/s, speed 16-48). Scale 33.94 px/unit.
[I] pitch moved below the shell score bar on short screens; curves of the goal word / band; power-circle tint;
penalty-arc mask reading; inactive-team colour change not applied (target colours unknown). [?] page colour outside
the boards (camera clear colour of this prefab not decoded), BallHit particle values.
