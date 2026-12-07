# 136_SNAKES (Snakes) - evidence sheet (2026-11-30, realtime agent)

Scope: the APK is a gameplay guide only. No original sprites, fonts, textures or strings (including the bot name
list in SnakesPlayerProfiles) are used; art, names and wording are ours. Labels: [D] serialized data, [F] GameInfo
flag, [I] inferred / our design, [?] unknown. No recording exists; nothing here is runtime-verified.
Separate from the classic grid Snake (79_SNAKE2 / ReferenceSnake.cs), which is untouched.

## Sources
- Catalog row `catalog-gameinfo-config.json` (sharedassets1 path 215).
- Prefabs `resources.assets:136_SNAKES` (path 28763, 57 nodes), `136_SNAKES_SETTINGS`, `136_SNAKES_TUTORIAL`,
  `SnakeSegment`; MonoBehaviours SnakesController 260443, SnakesSimulatorConfig 253885 (ScriptableObject),
  SnakesPlayerProfiles 253884, SnakesGamepad 292721, SnakesCamera 274852, Snake 262680, SnakeFoodPickup,
  SnakesLeaderboardWidget 309949, LeaderPointerWidget 311520, SnakesSettingsUI, SnakeEyes, BackgroundConfig
  (scratchpad `realtime/fulldump.py`). Member names from the `global-metadata.dat` string table
  (JungleFrog.Games.Snakes: SnakesSettingsModel, BotState, SnakesController getters, SnakeMath ...).

## Flags [F]
isTwoPlayer 0 (canPlayVsHuman 1 is the default on nearly every game) -> solo only, no VS layout. forceDarkMode 1,
hideScoreFromTop 1, hasMinigameSettings 1 (gear), hasTutorial 1 (6 pages), hasSinglePlayerScoreWithHighScore 1,
soloModeUsesDifficulty 1, gameColor #6402AC.

## Tiers [D]
SnakesSimulatorConfig.BotDifficultyWindows has **4** windows: 0-40, 35-80, 45-100, 75-100 (percent of the bot
config range) -> Easy / Medium / Hard / Extra hard. DeathLootByDifficulty {0.8, 0.5, 0.3, 0.2, 0.2} (share of a dead
snake's mass dropped as food; index = tier [I]). 20 BotConfigs (CrashAvoidance, Aggressiveness, rotation Smoothing,
MaxSpeed 30 ... 477): a tier spawns bots from its window [I ordering by MaxSpeed]. ProgressiveDifficulty 600 s / 40
(windows drift upward during a long run [I use]). Also AB getters MoveSpeedAdjEasy/Hard [D names, values ?].

## Simulation values
[D] DefaultGlobalSpeed 14.5, DefaultGlobalBoostFactor 220 %, DefaultGlobalRotationSpeed 6, MoveSpeedFactor 100,
DefaultInvulnerabilityDuration 4, FoodPacks 10/20/40/100 (weights 10/2/1/0.3), ten FoodColors, ScoreSpawnCurve
100 .. 270000, CrashAvoidance 98 / vs player 90, AggressivenessMid 53, OutlineThickness 0.2, ShadowColor
#00000066, FoodPickup PickupDuration 0.2, MaxSegmentCount 280, PlayAreaSize 750 x 750, DefaultTargetBotCount 150,
SnakesCamera GameOverZoomCurve 1 -> 1.23 (0.64 s) -> 1.34 (1.15 s) -> 1.4 (2 s), LeaderPointer gold #FFE900 /
silver #C0C0C0, ArrowRotationOffset 90, leaderboard row height 45.
[I] scaled world: 220 x 220 arena with 13 bots (same density as 150 bots on 750 x 750), 1400 food pellets
(cap 2600), segments 8 + 0.9 sqrt(score) (max 120), width 1.4 + 0.9 log10(1 + score / 400), spacing 0.42 width,
bot MaxSpeed read as deg/s x 3, bot spawn score from the curve capped per tier (1500 / 2500 / 4000 / 6000),
boost cost 12 + 2 % of score per second with 70 % dropped behind as a trail, minimum 120 to boost, leaving the
arena is fatal, view 52 world units tall growing with width.

## Rules as built
- Steer: dynamic joystick under the finger (default; fixed or "finger points" via settings [D ControlsEnum
  Joystick/Finger, DynamicJoystick, IsLeftHanded]); keyboard arrows/WASD + Space in WebGL.
- Hold BOOST (left; joystick right; swapped when left-handed) [D SnakesGamepad positions] for 2.2x speed.
- Eat glowing food to grow; pellets fly into the mouth over 0.2 s [D].
- Your head touching another snake's body ends the run; head-on, the smaller snake dies [I]; leaving the arena
  ends the run [I]. 4 s spawn invulnerability (blinking) [D duration].
- Dead snakes burst into food (tier loot share [D]); bots respawn after 1.2-2.5 s away from you [I].
- Bots: states Relaxed / Chasing / Attacking / DeathInvestigation [D names]; behaviour ours [I].
- Leaderboard top 5 + your row when outside, gold crown on the leader, edge pointer to the leader (runner-up with a
  silver crown while you lead) [D widgets, I layout].
- Game over: camera zoom-out (curve [D]) then the shared score card at 1.6 s [I]. Score = length score at death.
- Not built: extra life [? ShowExtraLifeAnimation], landscape orientation / rotate hint [D exists], name tags of
  150 bots, original audio.

## Pass 2 (2026-12-01): visual match
Reference composition made in scratch from the original sprites (scratch `realtime/pass2/`, never in Assets).
- [D] Camera clear #2D2F37; BackgroundBase = BackgroundPattern (dark squiggles) tinted #D6D6D6, tiling 0.08.
- [D] Snake: Default_Body / Default_Head (egg) / Default_Bod_Shadow sprites tinted with the 25 BotColors gradients;
  outline 0.2 black; shadow #00000066; eyes Eyeball white + Eyepupil black (EyeDistance 0.8).
- [D] Food AnotherFood_src (white centre -> black rim) tinted with the 10 FoodColors + a black Bg copy.
- [D] UI canvas 1931 (match height): Score 90 white + Mode on a #00000050 pill (top centre; hideScoreFromTop),
  leaderboard top right (no background, rows 45, #B0B0B0 text 40.35/36), joystick (408.8, border #FFFFFF31, shadow
  CircleBlur #00000079, head CircleBlur #00000034 + knob #FFFFFFB3 128) at (520, 550) bottom-LEFT, boost (388.9,
  #FFFFFF31, CircleGlow #00000060 823, three #FFFFFF24 arrows, Indicator "Alone" #D24CF8) at 357 from the RIGHT;
  LeaderPointer DirectionArrow + crown #FFE900 with black 4-unit outlines.
- [I] Portrait mapping: 720 / 1931 page units per canvas unit (the canvas spans the short side; the original has a
  rotate-to-landscape hint and an IsPortrait option); gradient period 24 segments; eye sizes; leaderboard moved below
  the shell Restart button; arena edge drawn as a black line.
