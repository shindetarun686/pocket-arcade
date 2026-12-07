# REA-based original UI parity plan

## Current approved scope

Only the 20 existing playable Unity games are in scope. Use the original app to collect visual and behavioral evidence for these games, plus shared launcher/settings/navigation. Do not add games from the original app's larger catalog. Preserve current rules and saves during the visual pass; record any discovered mechanical differences separately.

User-supplied recording evidence now covers launcher, settings and Water Sort: see [original-recording-review.md](original-recording-review.md). It supersedes the earlier lack of reference screenshots for those screens.

The user has authorized running the original app in BlueStacks and capturing evidence on this PC. Initial host checks found no running `HD-Player`/BlueStacks process, no standard BlueStacks install/shortcut/registry entry, and no device in `adb devices -l`. The installed ADB executable is available at `analysis-input/tools/reference-android/sdk/platform-tools/adb.exe`. BlueStacks access remains pending launch or the actual install location; do not describe BlueStacks gameplay as captured yet.

Inspected source APK: `base.apk` (SHA-256 `cb2e5f0bbf6fda5813d6a97244bbe62d6a7698f33df0e28f038330505bc6662a`).

## Evidence recovered

- REA archive inventory: `ev_3dc14df22757d4ea8526210d16b59a8082608904c13c8e6fbd07bb86fd41452e`.
- UnityFS member inventory: `ev_939bd126e5f25acacacd6afef8be8225d7ddef22e752ddcfcf86fbcb365e3478`.
- The original Unity data bundle is UnityFS format 8, Unity 2022.3.62f3, with 1,815 blocks and 12 internal members. The large resource containers are present, including `resources.assets` (111,655,504 bytes) and its streamed companion (60,154,848 bytes).
- REA safely extracted the UnityFS container members to `analysis-input/rea-original-ui`; extraction evidence is `ev_342eeeb36b517a82661f671989d4ce16dd1c1f760bf2006bdf3bec1be6db00d9`.
- Static configuration evidence already records 915x1931 NumberSums CanvasScaler reference resolution, 800x600 MatchingNumbers main Canvas, #02C1EFFF game accent values, TMP labels, and selected button/image geometry. These are stored declarations, not proof of final runtime rendering.

## What this proves and what it does not

REA can identify and hash the original UI/resource containers, but its UnityFS reader does not decode serialized Unity objects, textures, meshes, fonts, or runtime layout. The original emulator capture is also unavailable in this pass. Therefore an exact screenshot-level clone cannot honestly be claimed from static APK evidence alone.

## Implementation plan for the 20 existing games

1. Build one shared Unity visual system from the recovered declarations: reference-resolution handling, safe-area behavior, cyan accent, dark text/neutral surfaces, TMP hierarchy, rounded controls, HUD spacing, and shared result/pause navigation.
2. Map each current game screen to that shared system without changing its model, rules, input handling, save state, or progression.
3. Apply per-family visual tokens for number, board, sort, duel, word, and logic games; keep game-specific tiles/boards and feedback states distinct.
4. Compare launcher, setup/instructions, gameplay, results, and pause states against captured original screens. Record each mismatch before changing the next screen.
5. Rebuild and run the existing 20-game test suite plus Android packaging verification.

## Required evidence for true pixel-level parity

- Original APK screenshots or a working original-app emulator/device capture at the target viewport and locale.
- At least one complete flow for each UI family: launcher, setup/instructions, active play, win/lose, pause, and restart.
- If original screenshots cannot be supplied, the result will be an evidence-based visual approximation, not an exact clone.

No original source code was copied, and no original APK asset was imported into the Unity project.
