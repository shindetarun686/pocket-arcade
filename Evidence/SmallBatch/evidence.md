# Ping Pong, Mancala and Darts evidence boundary

Date: 26 November 2026. These three modules are independent Unity implementations informed by shipped static declarations. They are not decompiled source ports and are not certified as exact original-runtime replicas.

## Shipped-artifact evidence

Source: `analysis-input/base/assets/bin/Data/Managed/Metadata/global-metadata.dat`, SHA-256 `2ab52004dfed1d3c381491c1ca2a74af51afe094e5334f0f4accececd169dfe6`, metadata version 31.

- Type inventory: `ev_43e9a3880d52425d490612aec13da460c610d1f0605e9ae9cd21a4c0faf70dd1`.
- Selected methods: `ev_de9c4b2c2487ba5ba40e4ab9ceaee932cc7c37cfdf7392ed375ede457d3a4e4e`.
- Selected fields: `ev_84c27123298af5acb7b65946aeddaad8ebdb7d969fdcf711bc009d8f1e0c6071`.
- Portable evidence bundle: `analysis-input/reference/small-batch-rea-evidence-20261126.json`.

### Ping Pong

Static metadata contains `ControllerPingPong`, `Pallina`, `Racchetta`, collision and shadow components. Declared member names cover two rackets, CPU speed/ranges, sampled shot gestures, ball direction, spin, power, bounce, serve positions, collision history, trail cleanup and point award. The checked GameInfo description declares finger-driven racket movement/spin and a seven-point win target.

The Pocket Arcade model independently implements a fixed-step court, movable user racket, CPU tracking, angled returns, rally acceleration, serves and first-to-seven scoring.

### Mancala

Static metadata contains `MancalaController`, `Hole`, `Ball` and `Bot`. Declared methods include legal-hole selection, counterclockwise transfer, extra-turn/capture rule application, game-over collection, save/load and bot minimax. Fields declare player pits, stores, balls, difficulty curves, bot depth, move timing, capture effects and opening refill state. The checked GameInfo description declares counterclockwise movement and collecting more stones than the opponent.

The Pocket Arcade model independently implements standard six-pit Kalah with four stones per pit, skipped opponent store, extra store turns, opposite-pit capture, end collection and deterministic CPU play.

### Darts

Static metadata contains `ControllerDarts`, `Dart`, `DartsBot`, `DartsSlider`, `DartsTarget`, collider and slice components. Declared methods cover horizontal/vertical slider input, camera zoom, throw, score/multiplier lookup, target highlights, turns, bot targeting and save/load. Fields include target score, darts per player, target radius, throw timing, slider speed, focus/FOV settings, hit particles and current player state. The checked GameInfo description declares alternating turns, 301 points and an exact final dart.

The Pocket Arcade model independently implements a 20-sector board with single/double/triple/bull scoring, aim controls, three-dart turns, exact-zero checkout, bust restoration and deterministic CPU throws.

## Unknown or not established

- No original-runtime recording was supplied or captured for these three games.
- Exact layouts, colors, sprites, camera positions, physics constants, gesture curves, timing, audio, particles and transitions are unknown.
- Exact Ping Pong serve ownership, spin formula, collision sampling and CPU tuning are unknown.
- The original Mancala opening animation, bot evaluation/depth and any ruleset variation are unknown.
- Exact Darts ring geometry, checkout variant, slider motion, bot accuracy and camera/throw animation are unknown.
- The five difficulty profiles in Pocket Arcade are independently tuned; static metadata proves difficulty-related systems but not their numeric runtime settings.
- Poster sprites are packaged static assets and do not prove runtime reachability or redistribution rights.
