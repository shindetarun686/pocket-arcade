# Final five-game batch evidence — 2026-11-30

This batch adds independent playable reconstructions for the final five released catalog games. It does not copy original source code.

## Observed shipped-artifact evidence

- Artifact: `global-metadata.dat`, SHA-256 `2ab52004dfed1d3c381491c1ca2a74af51afe094e5334f0f4accececd169dfe6`, IL2CPP metadata v31.
- Sea Battle: `JungleFrog.NPlayers.Battleship` contains `BattleshipBoard`, `BattleshipCell`, `BattleshipShip`, `BattleshipDifficultySettings`, `BattleshipGameUI`, and `ControllerBattleship` (REA `ev_ecaf67dac361fe769f769f7b51b6dc30514593e9d32f2a207638ce4b9d5ef74f`).
- Guess The Person: the namespace includes board, character, bot, question/translation, result-screen, and trait types for gender, skin tone, eye colour, hair, accessories, and facial hair (REA `ev_a59c08fa0bab70c430d608a795dd08e7cdcd11980d08055f850e2352306abe88`).
- Animal Stack: the namespace includes animal, drop handler, centre-of-gravity, deviation, platform, score, selection, bot, and persistence types (same REA evidence).
- Snakes: the namespace includes snake, food, boost, collision, bot, leaderboard, simulation, background, camera, tutorial, and save/load types (same REA evidence).
- Sand Fall: a dedicated `JungleFrog.Games.SandFall.SandFallController` with 124 metadata methods is present (REA `ev_fa5195297a8f5ed1100ec3c6d0985e583acaaf2973ea4e2cb5f5c0c459e2c1d1`; full namespace inventory retained in the exported bundle).
- Catalog identities, titles, descriptions, and banner pointers come from `analysis-input/reference/resources/catalog-gameinfo-config.json`.

## Independent implementation

- `84_BATTLESHIP`: two fleets, hit/miss targeting, CPU return fire, sunk-fleet finish, save/restore.
- `121_SANDFALL`: coloured falling grains, gravity/diagonal settling, row clearing, score, save/restore.
- `128_ANIMALTOWER`: horizontal placement, rotation, alternating bot drops, stability loss, save/restore.
- `136_SNAKES`: directional movement, food/growth, wall/body collision, score, save/restore.
- `145_GUESS_THE_PERSON`: twelve generated characters, six yes/no traits, candidate filtering, final guess, save/restore.

## Verification

- `Test-FinalFiveModels.ps1`: 18 assertions passed.
- Full independent model suite: 4,670,862 assertions passed.
- Unity assembly compile check passed against installed Unity assemblies.
- Reference-asset mapping check passed: 43 exact original poster mappings plus 17 intentionally independent launcher illustrations.

## Unknown or unverified

- Exact native method bodies, numeric constants, level data, fleet layouts, physics tuning, AI policy, original artwork, animation timing, audio, and runtime UI placement were not recovered from metadata alone.
- The five screens are functional independent prototypes, not certified pixel-identical or behavior-identical replicas.
- Unity Play Mode, WebGL, and device runtime verification remain blocked until the Unity Editor license is valid.
