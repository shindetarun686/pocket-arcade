# Batch 1 evidence gate

Date: 2026-11-24

## Result

| Game | Declaration | Runtime evidence | Implementation status |
|---|---|---|---|
| Color Connect | `92_FLOW` | Directly observed in recording `152114`: launcher, setup, interstitial, Level 1 board and partial path drawing | Playable independent prototype added; visual/rule parity not certified |
| Block Fill | `108_FILL` | No direct runtime capture located | Playable independent prototype; original parity not certified |
| Multi-Color Fill | `108_FILL2` | No direct runtime capture located | Playable independent prototype; original parity not certified |
| Escape | `110_UNBLOCKME` | No direct runtime capture located | Playable independent prototype; original parity not certified |
| Chess Puzzles | `81_CHESSPUZZLE` | No direct runtime capture located | Playable independent prototype; original parity not certified |

## REA evidence

- Metadata parent: `ev_f475e275507174fb74f12ab6340c21bbbf4d548f1feacd302213698618648051`.
- Four relevant namespaces, 61 types: `ev_6d325d66896fd32faabcaf5d91eaab2f6f865fcbbdaef49f7a1b68135cc83db2`.
- Metadata SHA-256: `2ab52004dfed1d3c381491c1ca2a74af51afe094e5334f0f4accececd169dfe6`, version 31.
- The matching ARM64 native-link attempt exceeded REA's fixed native index capacity. The retained partial record is `ev_b9e447de68100e6a8be03cccb0b2eb9a9cba8aae19a79c399ca9cec5129594b0`; native addresses remain unknown.
- Portable REA checkpoint: `analysis-input/reference/batch1-rea-evidence-20261124.json` (20,208,788 bytes, six records).

These are static shipped-artifact facts. Names and member inventories do not prove runtime behavior.

## Runtime availability check

No running BlueStacks/HD-Player/ADB process or standard BlueStacks installation/registry entry was visible during the evidence pass. This is a bounded check, not proof that BlueStacks is absent from the PC. At the user's direction, the other four games were implemented as independent playable prototypes; their original behavior remains unknown until runtime captures are available.

## Color Connect observations

Observed in `contact-sheet-32.jpg` and `contact-sheet-33.jpg`:

- Setup title `COLOR CONNECT`, Medium, Level 1, and the instruction to connect same-colour dots and fill the level.
- White branded interstitial before gameplay.
- Portrait dark slate scene, compact back/restart controls and centered difficulty/level header.
- Dark square grid with coloured endpoint circles.
- Orthogonal thick coloured path following pointer movement.
- Yellow hint control with a count badge.

Unknown: complete Level 1 solution, invalid-path feedback, undo behavior, all difficulty layouts, generator, scoring, save rules, failure behavior, and exact completion choreography.

## Independent implementation disclosure

`FlowBoard` implements the observed core rule—orthogonal non-crossing same-colour paths that must fill the board. Its deterministic generator, five profile sizes, hint behavior, undo, and saves are independent because the recording does not establish the original formulas. A board-level pointer adapter supports continuous orthogonal dragging and tap-to-step input; visual rebuilding currently occurs on pointer release, so live under-finger path rendering still needs comparison and refinement.

## Verification

- `Test-FlowModels.ps1`: passed 38,560 assertions.
- `Test-BatchOneModels.ps1`: passed 1,554 assertions for the four additional independent prototypes.
- `Compile-WithoutEditor.ps1`: passed; only pre-existing unused-code warnings.
- `Test-AllModels.ps1`: passed 1,860,553 assertions.
- `check-module-inventory.cjs`: passed 21 unique playable routes and progress-owner joins.
- `Test-UnityUI.ps1`: passed all 25 launcher routes and four persisted difficulty-profile probes per game. Unity Search still emits the separately recorded startup-indexing exception.
- `Test-SetupWeb.cjs`: passed all 25 gameplay routes, 125 setup states, representative interactions, settings, and 375px layout. Report: `Logs/setup-web-playtest/result.json`.
