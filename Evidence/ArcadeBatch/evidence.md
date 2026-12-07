# Arcade batch evidence — games 31–33

Date: 2026-11-25

## Scope

This batch adds independent playable prototypes for Snake (`79_SNAKE2`), Ball Run (`132_SLOPE`) and Tower (`139_TOWER`). The implementation was written independently. No original source code or decompiled method body was copied.

## Artifact identity

- Static artifact: `analysis-input/base/assets/bin/Data/Managed/Metadata/global-metadata.dat`
- SHA-256: `2ab52004dfed1d3c381491c1ca2a74af51afe094e5334f0f4accececd169dfe6`
- IL2CPP metadata version: 31
- REA parent metadata evidence: `ev_f475e275507174fb74f12ab6340c21bbbf4d548f1feacd302213698618648051`
- Portable bundle: `analysis-input/reference/arcade-batch-rea-evidence-20261125.json`

## Static observations

### Snake

- Type inventory includes `Food`, `Snake`, `SnakeGame` and `SnakeSegment` in `JungleFrog.Games.Snake2` (`ev_b4e50f810c0bb4b427c59e9c2db8b4ea9fd185cc6a14b2c4dcee80ec58a9f999`).
- `SnakeGame` methods include `MoveOne`, `Grow`, `PlaceFood`, `OnSnakeCollision`, `GetRotation`, `SetRotation`, `Restart` and `ResetState` (`ev_0933f96b17f14ad9d8ce68b63ba7289a3ce3666790c90dbce15ba023919b304f`).
- Fields include body segments, a head collider, food, direction, queued inputs, initial size, pending growth, grid dimensions, walls, difficulty settings, sound/effect references and movement state (`ev_70f68072af80f71319532344b50d64c47e1cb5c251d425f8b1acfceaca2fce7d`, `ev_5db99640a3022e52ef1b6c96e8a02e0c05f75806543f295cd483598dc6450d7c`).

### Ball Run

- Type inventory includes `ControllerSlope`, `CameraSlope`, `PlatformSlope`, `RampSlope`, `SphereSlope`, `TunnelSlope`, `DeathColliderSlope` and `ObjectRemoverSlope` in `JungleFrog.NPlayers.Slope` (`ev_b4e50f810c0bb4b427c59e9c2db8b4ea9fd185cc6a14b2c4dcee80ec58a9f999`).
- Controller methods include input handling, left/right movement, platform/tunnel spawning, score checks, speed changes, pausing, restarting and player death. Sphere methods include forward/side movement, speed boosts, ground checks, falling death, rotation and extra gravity (`ev_0933f96b17f14ad9d8ce68b63ba7289a3ce3666790c90dbce15ba023919b304f`).
- Fields declare forward and side speeds, speed increases and caps, drag/tap controls, ramps, tunnels, difficulty-specific platform pools, score tracking, active platforms and pause state (`ev_70f68072af80f71319532344b50d64c47e1cb5c251d425f8b1acfceaca2fce7d`).

### Tower

- Type inventory includes `ControllerTower`, `Stack`, `StackMovement`, `StackLost`, `TowerGameState`, `TowerPool` and several perfect-placement effect types in `JungleFrog.NPlayers.Tower` (`ev_b4e50f810c0bb4b427c59e9c2db8b4ea9fd185cc6a14b2c4dcee80ec58a9f999`).
- Methods include touch placement, stack creation, slicing, movement, perfect counters, score changes, speed changes, game over, revive and save/load state (`ev_0933f96b17f14ad9d8ce68b63ba7289a3ce3666790c90dbce15ba023919b304f`).
- Fields declare stack prefabs, base and incrementing speed, scale/platform offsets, colours, perfect/slice sounds, camera movement, saved state and tap debounce (`ev_70f68072af80f71319532344b50d64c47e1cb5c251d425f8b1acfceaca2fce7d`).

## Independent implementation

- Snake: deterministic grid movement, food placement, growth, self/wall collision, five difficulty score profiles and per-tier saves.
- Ball Run: deterministic five-lane forward course, lateral movement, obstacles, increasing score and per-tier saves. Visible buttons provide a single-pointer alternative to drag controls.
- Tower: movable preview block, overlap slicing, perfect placement, progressive tower width, loss on a complete miss and per-tier saves.
- UI uses the existing Unity-compatible gameplay shell, help overlay, restart confirmation, launcher navigation and five-tier setup screen.

## UI guidance applied

The UI/UX Pro Max touch review was used as guidance: large labeled controls, at least 8 px spacing, immediate press feedback, no gesture-only critical action, stable layouts and compatibility with the existing reduced-motion behavior. It did not supply original-app evidence.

## Unknown or unverified

- Original runtime reachability and launcher order have not been observed.
- Exact rules, physics, speed curves, platform generation, collision tolerances, scoring, revive economy, AI, haptics, audio, animations and difficulty formulas are not established by static metadata.
- The attempted linked ARM64 IL2CPP inspection exceeded REA's fixed native pointer-index capacity. Native addresses and method bodies therefore remain unknown.
- No original-runtime recordings for these three games were supplied or captured in this pass.
- These games are functional prototypes, not exact visual or behavioral parity certifications.
