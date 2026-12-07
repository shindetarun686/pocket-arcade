# 3_POOL (Pool, 8-ball) - evidence sheet (2026-11-27, table agent)

Scope per lead (2026-11-27): the APK is a **gameplay guide only**. No original sprites, posters, fonts,
textures or strings are used in our build; all art is procedural and all wording is our own.
Labels: [D] direct serialized data, [F] GameInfo flag, [I] inferred / our design, [?] unknown.
No recording of this game exists; nothing here is runtime-verified.

## Sources
- Catalog row `catalog-gameinfo-config.json` games[1] (sharedassets1 path 230).
- Prefabs `resources.assets:3_POOL` (tr 102530, 440 nodes), `3_POOL_TUTORIAL` (802), `3_POOL_SETTINGS` (89),
  dumped with `scratchpad/apk-ui/dump_trees.py` to `scratchpad/table/trees/`; world geometry and
  Rigidbody2D / collider / PhysicsMaterial2D values with `scratchpad/table/geo.py` (`geo_pool.txt`);
  particles with `scratchpad/table/ps.py`; class members with `scratchpad/md31.py` (global-metadata).

## GameInfo flags [F]
canPlayVsHuman 1, isTwoPlayer 1, hasTwoPlayerScore 1, hasMinigameSettings 1 (gear), hasTutorial 1,
tutorialNumPages 7, soloModeUsesDifficulty 1, pvpScorePosition 2, pvpExitPosition 0, gameColor #31B743,
gameIcon sprite `Banner_2_POOL` (sharedassets1 path 105; not used). Original launcher banner order:
`Banner_3_POOL` is the 64th of 97 banners under GamesList/Content (hierarchy order; runtime sort unknown).

## Tiers and bot [D]
ControllerPool (shared FourPlayers controller): difficultyInvervalEasy 0.1-0.4, Medium 0.5-0.75,
Hard 0.9-1.0 -> **3 tiers**; difficultyRandomVariationPercentage 0.2; differenceOfScoreForExtremeDifficulty 5.
How the bot uses the value is not decoded [?]; ours: shot search over ghost-ball pots, simulated
outcome ranking (2 + 5d candidates), aim noise (1-d)*4 deg + 0.15, power noise (1-d)*18 %, extreme
difficulty 1.0 while the human leads by 5 [I].

## Table and physics [D]
- Felt (InteriorCenter) 16 x 33.6 units; cushion faces x +-8.375, y +-17.206; end cushions span x +-6.92,
  side cushions y 1.353..15.754; rounded cushion ends CircleCollider r 0.355 (5.07 x 0.07).
- Pockets (CircleCollider triggers): corners (+-8.897, +-17.728) r 0.745; middles (+-9.512, 0) r 0.614.
- Balls: CircleCollider 0.62 x scale 0.82 = r 0.508 (black 0.65 -> 0.533); Rigidbody2D mass 10,
  linear drag 1, angular drag 0.05, gravity 0. PhysicsMaterial2D PallaBiliardo friction 0 / bounciness 1,
  TableWallPhysicsMat bounciness 0.775. Physics2D velocityThreshold 1.0; fixed step 0.02 s.
- Rack (BilliardLayoutFor2Players): apex (0, 8.86), rows 0.9 apart, 1.017 spacing; black at position 5
  (0, 10.67); cue ball (0, -8.864); 7 red + 7 blue for two players (3/4-player layouts exist, unused).
- sogliaFermo 0.1 (stop), potenzaLancio 5, potenzaMassima 20, minimumDragDistance 1,
  onBillardDragRatio 0.5, scoreToCompleteFor2Players 7, TriggerPallaBianca circle (0, -10) r 5.
- No spin/english data; frictionless 2D balls -> no spin modelled [I].
- [I] speed = 2 x power (max 40 units/s): with drag 1 a ball travels one unit per unit of speed, so 20
  would not reach the rack on a full break; the original's force conversion is not decoded.
- [I] jaws (0.9 long capsules at the knuckles), capture = circle overlap with the pocket trigger,
  balls past the rail line go to the nearest pocket.

## Rules (tutorial page meaning, paraphrased; strings not reused) [D]
Pot all 7 of your colour then the black; a valid pot gives another shot; your own colour must be hit
first or it is a foul (Foul celebration object exists); potting the black early loses.
[I] ours: break exempt from the first-hit rule; foul passes the turn; cue ball potted -> rival gets ball
in hand inside the head circle; black + foul on the final shot loses; groups fixed (you red, bot/friend blue
- cue tint player #F2544C / bot #0389D5 [D]).

## Controls and settings [D]
3_POOL_SETTINGS / PoolSettingsModel: Guideline (POOL_USE_GUIDELINE), Split Controls (POOL_USE_SPLIT_CTRL),
Cue On The Left (POOL_SPLIT_CTRL_LEFT), style Classic / 3D (POOL_USE_NEW_STYLE). Tutorial steps describe
both control modes (drag the cue to aim + power bar; or tap-drag back for power and move to aim).
Prediction lines: first-hit target line length 3 (pooking / ball 8), white-ball ghost. CuePowerController
cueFullPowerSize 17, six SpeedColor bands. Defaults are A/B values [?]; ours: guideline on, split off, cue right.
3D style not implemented (flat only) [I].

## Effects [D]
Pocket: PocketRing particle - bursts at 0 / 0.1 / 0.2 s, life 0.5, size 5 -> 0, alpha 0 -> 1 at 16 % -> 0;
PocketGoal - one particle life 0.4, speed 4.5, size 0.3 -> 1 (x5), same alpha; white #E2E2E2 / black #808080
tints. RollingBall rotationSpeed 65 (3D look, not used).

## Our implementation
`Assets/Scripts/PoolRefModels.cs` (C# 5), `Tests/Test-PoolRefModels.ps1`, `Assets/Scripts/PocketArcadeApp.ReferencePool.cs`.
Saves `pool.v1.<tier>` (bot) / `pool.v1.friend`; mode key `pool.v1.mode`; settings `pref.pool.guideline`,
`pref.pool.splitControls`, `pref.pool.cueLeft`.
