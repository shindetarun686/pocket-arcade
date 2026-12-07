# Seven-game REA reconstruction evidence

Date: 2026-11-30

This checkpoint covers the seven playable modules previously described as the
Claude-built group: Dominoes, Pool, Backgammon, Ludo, Yatzy, Chess and
Checkers. The current playable implementations were retained because they are
substantially more complete than a replacement scaffold: each has its own rule
model, Unity screen, persistence and automated model tests. This pass verifies
and documents their REA basis so later work can concentrate on visual polish.

No original source code was copied. Names and structural facts below came from
the shipped IL2CPP metadata; rules not established by metadata were implemented
independently from public game rules and are labelled inferred.

## Artifact

- Path: `analysis-input/base/assets/bin/Data/Managed/Metadata/global-metadata.dat`
- SHA-256: `2ab52004dfed1d3c381491c1ca2a74af51afe094e5334f0f4accececd169dfe6`
- Metadata version: 31
- Parent REA evidence: `ev_f475e275507174fb74f12ab6340c21bbbf4d548f1feacd302213698618648051`
- Portable bundle: `analysis-input/reference/rea-seven-rebuild-20261130.json`

## Observed structural evidence

Controller/type selection is retained as
`ev_7c38b1dcd15cda99af7e29c07fa4e97886994339fac2915c3ccfed325f1d4f24`.
It establishes these original families:

| Pocket Arcade module | Original metadata family | Observed primary controller |
|---|---|---|
| Dominoes | `JungleFrog.Games.Domino` | `DominoController` |
| Pool | `JungleFrog.FourPlayers.Pool` | `ControllerPool` |
| Backgammon | `JungleFrog.NPlayers.Backgammon` | `BackgammonController` |
| Ludo | `JungleFrog.NPlayers.LudoClassic` | `LudoController` |
| Yatzy | `JungleFrog.NPlayers.Yazy` | `YazyController` |
| Chess | `JungleFrog.TwoPlayers.Chess2` | `ControllerChess2` |
| Checkers | `JungleFrog.TwoPlayers.Dama` | `ControllerDama` |

The wider family inventory is retained as
`ev_c9eb65d6bd91520b674a2a4e5ae7e572f9b8f350bf6925e2dac421688a50ef90`.
It includes board/model/AI/settings components such as `DominoBoardModel`,
`DominoModel`, `BackgammonCPU`, `LudoSettingsModel`, `YazySettingsModel`,
`PoolSettingsModel`, and `DamaSettingsModel`.

Controller fields are retained as
`ev_babeb8f352a874dce1ca6e3b4c98d86c03abbd05cc9eeeb5281b315a1bc30092`
(551 examined rows). Examples include Pool ball/cue/guideline/foul state,
Chess undo/draw/starting-player state, Checkers forced-capture and promotion
state, and save/load state across the controller families.

Controller methods are retained as
`ev_ff51797be22221d026abdda100cd0885937cdb9c37345d4506ee317126bb234b`
(609 examined rows). Examples include save/load/restart flows and family-
specific actions: Domino boneyard/placement/round flow, Ludo roll/move/extra
turn/bot selection, and board-game undo/draw/end-turn flows.

## Independent implementation mapping

| Game | Rules/model | Playable Unity screen | Test suite |
|---|---|---|---|
| Dominoes | `Assets/Scripts/DominoRefModels.cs` | `PocketArcadeApp.ReferenceDomino.cs` | `Test-DominoRefModels.ps1` |
| Pool | `Assets/Scripts/PoolRefModels.cs` | `PocketArcadeApp.ReferencePool.cs` | `Test-PoolRefModels.ps1` |
| Backgammon | `Assets/Scripts/BackgammonRefModels.cs` | `PocketArcadeApp.ReferenceBackgammon.cs` | `Test-BackgammonRefModels.ps1` |
| Ludo | `Assets/Scripts/LudoRefModels.cs` | `PocketArcadeApp.ReferenceLudo.cs` | `Test-LudoRefModels.ps1` |
| Yatzy | `Assets/Scripts/YatzyRefModels.cs` | `PocketArcadeApp.ReferenceYatzy.cs` | `Test-YatzyRefModels.ps1` |
| Chess | `Assets/Scripts/Chess2RefModels.cs` | `PocketArcadeApp.ReferenceChess2.cs` | `Test-Chess2RefModels.ps1` |
| Checkers | `Assets/Scripts/CheckersRefModels.cs` | `PocketArcadeApp.ReferenceCheckers.cs` | `Test-CheckersRefModels.ps1` |

Catalog routing remains on these complete screens via `ShowReferenceDomino`,
`ShowReferencePool`, `ShowReferenceBackgammon`, `ShowReferenceLudo`,
`ShowReferenceYatzy`, `ShowReferenceChess2`, and `ShowReferenceCheckers`.

## Verification performed

All seven dedicated model suites pass with 42,065 assertions:

- Dominoes: 5,756
- Pool: 9,424
- Backgammon: 1,483
- Ludo: 23,657
- Yatzy: 548
- Chess: 775
- Checkers: 422

The tests establish internal rule consistency, legal-move handling, bot
completion and save/model invariants. They do not establish original-app pixel
or native-algorithm equivalence.

## Inferred reconstruction choices

- Standard public rules fill behavioral gaps that names and component shapes
  cannot prove.
- Bot evaluation functions are independent implementations informed by the
  observed AI/controller structure, not copies of native method bodies.
- Unity graphics are procedural Pocket Arcade assets. Metadata component names
  guide the required UI states, but do not define their exact pixels.
- Timings and easing values documented in the per-game evidence sheets are
  serialized-data observations where marked `[D]`; values marked `[I]` remain
  reconstruction choices.

## Not determined

- Native IL2CPP method bodies, exact bot scoring formulas and random decisions.
- Exact Pool physics behavior across devices, collision tolerances and shot
  prediction details.
- Exact original runtime animation curves where they were not serialized.
- Pixel-perfect layout, sprites, fonts, particles, audio and haptics for every
  state; these require runtime captures and asset-by-asset visual comparison.
- Several A/B-controlled defaults and thresholds identified in the individual
  evidence sheets.
- Global behavioral equivalence. REA metadata proves structure and names, not
  that an independently written implementation is identical.

The next safe phase is Claude visual polishing against recordings/screenshots,
while keeping these rule models and their tests intact.
