# 72_FLAPPYDUNK (Flappy jump) - evidence sheet (2026-11-30, realtime agent)

Scope: the APK is a gameplay guide only. No original sprites, fonts, textures or strings are used; all art is
procedural and all wording is ours. Labels: [D] serialized data, [F] GameInfo flag, [I] inferred / our design,
[?] unknown. No recording of this game exists; nothing here is runtime-verified.

## Sources
- Catalog row `catalog-gameinfo-config.json` (sharedassets1 path 244).
- Prefab `resources.assets:72_FLAPPYDUNK` (path 26319, 199 nodes) and `72_FLAPPYDUNK_TUTORIAL`, dumped with
  `apk-ui-probes-20261124/dump_trees.py`; full MonoBehaviour values (FlappyDunkController 286391, BallSingleplayer
  310447, HoopSingleplayer 320703, BallWings, FlappyDunkParallax) and Rigidbody2D / collider / PhysicsMaterial2D /
  Physics2DSettings / TimeManager values with our own probes (scratchpad `realtime/fulldump.py`, `geo2.py`, `pm.py`).
- Member names from `global-metadata.dat` string table (JungleFrog.Games.FlappyDunk + JungleFrog.TwoPlayers.FlappyDunk).

## Flags [F]
canPlayVsHuman 1 but isTwoPlayer 0, supportsSoloMode 0 -> setup screen without VS BOT / FRIEND (same as the other
isTwoPlayer 0 games). hasSinglePlayerScoreWithHighScore 1, hasTutorial 1 (7 pages), hasMinigameSettings 0,
soloModeUsesDifficulty 1, gameColor #FFBC30. The prefab only contains the single-player controller
(`FlappyDunkSingleplayerShared`, isVsComputer 0); the TwoPlayers family (AIController with DelayBetweenJumps /
HeightOffset / ChanceToJumpOut, CamerasManager Player1/2) is not instantiated by this catalog entry -> no 2P mode.

## Tiers [D]
`difficultyConfigs` has **3** entries (Easy / Medium / Hard; difficultyInvervalEasy/Medium/Hard 0.1-0.4 / 0.5-0.75 /
0.75-1). Each has 5 `StartInGroups` (hoop index at which Tilted / Moving / Shield / Hazard / Inverted /
ShrinkingWalls may start; one group per run [I]) and ~28 AnimationCurves. Values used (x = hoops spawned [I]):

| | Easy | Medium | Hard |
|---|---|---|---|
| Hoop Y range | +-1 -> +-1.8 | +-1 -> +-2 | +-2.1 |
| Hoop scale | 0.85 | 0.75/0.8 -> 0.7 | 0.75 -> 0.68 |
| Tilt chance / angle | 15-25 % / -5..10 -> -12..45 | 50 -> 26 -> 45 % / -10..10 -> -20..70 | 84 -> 50 -> 61 % / -20..50 -> -25..70 |
| Moving chance (horizontal) | 10 -> 25 % (5 -> 15) | 10 -> 35 % (15 -> 25) | 50 -> 35 % (36 -> 50) |
| Move distance / speed | 0.8-1.8 / 0.3-0.5 | 0.8-2 / 0.4-0.6 | 0.8-2.2 / 0.5-0.7 |
| Shield chance / cooldown | 10 % / 5 | 10 % / 5 | 5 % / 10 |
| Hazard chance / cooldown / scale | 5 -> 10 % / 10 / 1.1 | 5 -> 15 % / 5 / 0.95 | 7 -> 15 % / 5 / 0.8 -> 0.73 |
| Walls chance / amount / stay | 5 -> 15 % / 1.75 / 8 -> 20 s | 5 -> 15 % / 2 / 8 -> 20 s | 10 -> 15 % / 2.1 / 12.7 -> 20 s |
| Inverted chance | 5 -> 10 % | 20 -> 18 -> 30 % | 50 -> 18 -> 30 % |

Shared: HoopDist 4.2, ShrinkingWalls StartDelay 3 / Time 2 / Cooldown 20, HoopMinWallDist 1.7 / 1.55 / 1.5.
`ballConfigs`: Size 0.9, Speed (2.5, 6.8) on all three, MinBallHeight -7, MaxBallHeight 6, AllowScoreFromBelow 1.

## Physics [D]
Ball Rigidbody2D gravityScale 1.8 (Physics2D gravity -9.81), mass 1, no drag, CircleCollider r 0.292; hoop rim
end colliders at x +-0.782 (y -0.021), r 0.48 x 0.367; ScoreArea trigger 0.5 x 0.1; hoopGameOverOffset 1.0;
floor/roof BoxColliders (height 1) at y -+4.2 relative to the camera, FloorMat friction 0.6 bounciness 0.5;
camera ortho size 5, _cameraTargetOffset x 1.5; fixed timestep 0.02; invincibleTime 2 with 50 blinks.
[I] the ball keeps x speed 2.5 (relaxes back after a rim push), a tap sets vy = 6.8, rim contact removes the
normal velocity (default material bounciness 0).

## Rules as built
- Tap anywhere = one jump [D Touchable TouchArea]. The run starts on the first tap (isWaitingForStart [D name]).
- Pass through each hoop: from above, or from below (AllowScoreFromBelow 1 [D]). An inverted hoop must be entered
  from below; entering it from above ends the run (OnInvalidDirection [D name], rule [I]).
- Passing 1 unit beyond a hoop without scoring ends the run (hoopGameOverOffset [D], OnHoopMiss [D name]).
- Rim touch: bounce + ring sound (audioRingHit [D]); it breaks the clean streak. Hazard hoops (spinning blades)
  end the run on contact [I from EnableHazards / BeyBlade sprite].
- Clean pass (no rim) = swish [D names isSwish / swishMultiplier]: points 1 + streak (2, 3, 4 ... capped at 10) [I];
  plain pass 1 point. Fire hoops from a 3-swish streak [I threshold, EnableFireHoops D name]; ball tint pink /
  navy at streak 2 / 4 (swishBallColor1/2 [D], thresholds [I]).
- Shield hoops give a shield that absorbs one fatal event, then 2 s invincibility [D times; I rule].
- Shrinking walls: 3 s warning, close by Amount over 2 s, stay, reopen; touching a closing wall ends the run
  (OnWallLimitHit / enableShrinkingWallsLimits [D names], rule [I]). Floor/roof otherwise bounce (0.5).
- Background colour steps at 50/100/.../350 points (#FFF8C9 ... #B07CFF, 0.5 s) [D].
- Game over: failed mark, then the shared score card after 0.91 s [D showGameOverDelay].
- Not built: extraLife / Save me [?] (score games use the shared Game Over card), original audio [?].

## Unknown [?]
Exact curve x axis (score vs hoops), tangent shapes (read piecewise-linear), real scoring numbers of swish combos,
hazard behaviour, whether the floor is ever fatal outside wall events, 2P AI values.

## Pass 2 (2026-12-01): visual match
Reference renders made in scratch from the prefab tree + sprites (scratch `realtime/pass2/`, never in Assets).
- [D] Camera ortho 5: the playfield is the full screen height (10 units); floor/roof #93462E from +-3.70 with a black
  0.06 line; "2 Yellow Desert": sky #E3E0C4, clouds #F1EFD9 (6 clouds: circle + puff + flat base per 13.4-unit period),
  dunes #D3CAA5 (4 circles d 9.39), two cacti #D3CAA5; parallax "-4" 0.4 (dunes), "-1" 0.3 (cacti).
- [D] BackgroundCover (Quad, inactive until 50 points) takes the backgroundColors steps (0.5 s).
- [D] Ball sprite 204 px @ 350 ppu x 0.9 = 0.525 units, tint #FF8B36, black outline + seams + inner shade; wings
  0.343 x 0.236 at (-0.183, 0.10) front / (-0.057, 0.179) back; shield CircleBlur #00FFDF 1.15 units.
- [D] Hoop: Hoop_1 back / Hoop_0 front, 1.92 units x scale, #FF5F57 (inverted #00C2F0), black outline, highlight
  #FFFFFFC5; BeyBlade 0.436 units at +-0.775; shield icon #00FFDF 0.557 x 0.634 at (-0.216, -0.267) + glow.
- [D] Effects: JumpParticle 2 x (2 x 0.5 ellipse, alpha 0.5, 0.5 s, 0.1 s apart, +0.25 u/s); Score/Swish particle
  15-20, life 0.4-0.5, speed 2-4, size 0.3-0.7 -> 0, cone tilted 70 deg; hoop particle 1.8 x 0.6, 1.5 u/s, rate 4,
  alpha 0.39 (used for fire hoops [I]); trail 0.4 s, width 0.7 -> 0, white alpha 0.31.
- [D] Canvas 915 x 1931 (match width): Swish/Combo texts at +338, Shield text #00FFBC at +564, JTransition scale
  0.3 -> 1 in 0.2 s; Failed = Tris_X #C03737A5 246.3, scale 0 -> 1 in 0.5 s, then 0.91 s to the card.
- [?] Ease curves (truncated in the decode; ease-out-back used), Shaker amplitudes, which layer the clouds belong to.
