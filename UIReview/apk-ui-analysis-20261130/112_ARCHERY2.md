# 112_ARCHERY2 (Archery) - evidence sheet (2026-11-30, flick agent)

Scope (rebuild brief 2026-11-30): the APK is a **gameplay guide only**. No original sprites, posters, fonts,
textures, strings or code are used; all art is procedural and all wording is our own.
Labels: [D] direct serialized data, [F] GameInfo flag, [I] inferred / our design, [?] unknown.
No recording of this game exists; nothing here is runtime-verified.

## Sources
- Catalog row `analysis-input/reference/resources/catalog-gameinfo-config.json` (sharedassets1 path 202).
- Prefabs `resources.assets:112_ARCHERY2` (497 nodes) and `112_ARCHERY2_TUTORIAL` (521 nodes), dumped with
  `analysis-input/reference/resources/apk-ui-probes-20261124/dump_trees.py`; colliders with an own UnityPy probe.
  No `112_ARCHERY2_SETTINGS` root exists.
- Member names: Codex's REA bundle `analysis-input/reference/five-game-batch-rea-evidence-20261130-final.json`
  (ControllerArchery2 fields/methods: LissajousCurve, RandomizeWindDirection, MoveTarget, EndRound, NextPlayer...).

## GameInfo flags [F]
canPlayVsHuman 1, isTwoPlayer 1, hasTwoPlayerScore 1, noteScoreInStatsIfTwoPlayer 1, hasMinigameSettings 0,
hasTutorial 1, tutorialNumPages 5 (six TextStep objects exist), soloModeUsesDifficulty 1, closeNeedsConfirmation 0,
pvpScorePosition 2, pvpExitPosition 0, gameColor (0.039, 0.471, 0.0) = **#0A7800**. The GameInfo description is
an original string (not reused).

## Tiers and settings [D]
ControllerArchery2._difficultySettings has **3 entries** (Easy / Medium / Hard):
| tier | TargetDistancePerRound | WindSpeedMinMax | AimSpeed |
|---|---|---|---|
| Easy | 15 / 20 / 25 | 0 - 0.2 | 0.08 |
| Medium | 30 / 35 / 40 | 0 - 0.8 | 0.11 |
| Hard | 30 / 38 / 45 | 0 - 1.0 | 0.12 |
Defaults (used for the friend game, soloModeUsesDifficulty) 28 / 35 / 42, wind 0 - 0.8, aim speed 0.1 [D values, I use].
Bot difficulty intervals Easy 0.01-0.1, Medium 0.1-0.7, Hard 0.4-0.9, random variation 20 %, extreme difficulty
when the human leads by 5. Archery2Bot: _delayToTouch 1, _delayToShoot 4, _variance 2, _precision 0.1.
How the bot combines these is not decoded [?]; ours: error radius precision + variance x (1 - d) x |gaussian|,
wind read 50-100 % by d, release between 0.8 and 3.8 s, sway steadied [I].

## Shooting [D]
_numberOfRounds 3, _shotsPerRound 3, _arrowSpeed 50, _maxAimTime 5, _aimDelay 0.3, _aimDelayToShowCircle 2,
_initialMoveDamping 0.9 over _initialMoveDampingTime 1, _aimDistanceMultiplier 3, _aimMaxRadius 3.8,
_initialAimOffsetMinMax 1 - 3, _bowAimPositionOffset -3, camera default distance 10 / zoom-in offset 7 / aim offset 2.5,
_cameraTravelTimeOffset 1.07, _targetMoveTime 0.2, _targetMoveTimeCountdown 0.5, Archery2Bow _pullAnimationDuration 0.7.
Aim crosshair Archery2Aim scale curve 1.25 -> 0.9. Touch area graphic = lower 45 % of the canvas with a dashed top edge.
[I] ours: crosshair follows the finger 1:1 at the zoomed scale; sway = 3:2 Lissajous figure (LissajousCurve [D name]),
amplitude 0.015 x distance, phase speed 25 x aim speed rad/s, ramped from 10 % over the first second; wind drift
1.35 x wind x flight time (distance / 50); release within 0.3 s cancels.

## Target and scoring [D]
Target Graphics scale 0.3; ten Archery2TargetSection circles (collider r 5.12 x section scale 0.99 ... 0.10) scoring
1..10 -> radii 1.52, 1.37, 1.21, 1.06, 0.91, 0.75, 0.60, 0.45, 0.29, 0.15 units; board BoxCollider 12 x 12 x 0.3
= 3.6 units scoring 0; outside the board = miss (_missTextColor #808080). Section colours #DDDDDD (1-2), #7D91AD
(3-4), #03C5EC (5-6), #FE5F58 (7-8), #FECB5D (9-10) -> ours are own tones of the same five bands. Each section's
onHit switches on its Highlight (ours: white ring flash).

## Wind display [D]
Archery2WindDisplay: three arrow graphics, strength colours #99DAFF / #FFD475 / #FF948F, arrow animation speed
0.5 - 3, shown speed 0 - 5 with one decimal (tutorial shows "3.3"). [I] ours: eight directions re-rolled every arrow,
strength thirds -> colour + 1-3 chevrons + number.

## Rules (tutorial pages, paraphrased; strings not reused) [D]
Nine arrows each, aim for the centre; hold to aim and release to shoot; a timer circle appears if you take too
long, then the arrow is released automatically; mind the wind; the closer to the centre, the more points; three
sets of three arrows taking turns; highest total wins. [I] ours: each player shoots a full set of three before
the turn passes, the same player opens every round (rematch swaps), arrows stay in the board until the round ends,
equal totals are a draw.

## Effects [D -> ours]
_hitParticle / _hitParticleBullseye / _hitParticleMiss -> white burst / gold star burst / no burst + grey MISS;
ScoreTextUI with Transizione -> rising "+N" pop; BotsTurnText banner -> shared Bot thinking pill; sounds exist for
bow pull, launch, flight, board hit, wood hit, miss (we use the shared Sfx set).

## Our implementation
`Assets/Scripts/ArcheryRefModels.cs` (C# 5), `Tests/Test-ArcheryRefModels.ps1`, `Assets/Scripts/PocketArcadeApp.ReferenceArchery.cs`.
Saves `archery.ref.v1.<tier>` (bot) / `archery.ref.v1.friend`; mode key `archery.ref.v1.mode`. Codex's
`archery.v1.<tier>` saves are untouched.

## Pass 2 (2026-12-01) - visual match
Reference = own UnityPy perspective render of the prefab (camera fov 60, 10 units behind the target root, 1 unit
below the board centre; zoomed = 7 units closer); sheets `pass2-flick/archery-idle.png`, `archery-aim.png`.
Now from data [D]: sky #D8FDFD, floor #76CA3E from the horizon, 277 landscape/target primitives (mountains #53C8D4,
fog #D8FDFD @ 20 %, trees #32B744/#31B745/#76CA3E/#A95A3F, bushes #31B745, board #934A32 + #A95A40 stripes + black
outline, rings #E9E3DB/#36465C/#00C5EC/#EF5545/#FFCB5C with outlines) placed in 3D and projected each zoom step,
clipped at the ground line; the board is ~200 px wide on Easy round 1 (was ~530). Canvas 1440-wide UI at x 0.5:
wind pill 162 x 80 #28282880 360 px above the centre with a white ring and 1-3 chevrons in #99DAFF/#FFD475/#FF948F;
crosshair = four white rounded bars 10 x 30 with #FF5F57 fills, 20 px off centre, scale 1.25 -> 0.9, timer ring
200 px (#80808080 / #FB5951); touch area = lower 45 % white @ 50 % with dashed top edge, 0.2 s in / 1 s / 0.2 s out
(the first-shot hint now sits inside it, on the HUD layer above the target - bug fixed); score = centred 90 px
number (miss #808080), scale-y in 0.3 s, out after 0.7 s; bot's turn = #46303AC8 pill + #00C2F0 glow pulsing
0.195 -> 0.235 every 0.675 s; ring highlight 0.6 s (1.0 bullseye); hit particles per HitParticle2x /
HitParticleBullseye / HitParticleMiss values. Round pill removed (not in the original).
[I] camera-to-board distance = round distance + 10; banner moved under the shell score bar; strength colour on the
chevrons; hint text (own addition). [?] the 3D bow (inactive in the prefab; mesh placement unclear) - ours keeps a
top-view bow, now in the shooter's colour with a black outline; arrow flight / camera travel (MoveCamera) not decoded.
