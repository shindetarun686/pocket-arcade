# Independent logic-puzzle modules

Source declarations: `analysis-input/reference/resources/catalog-gameinfo-config.json`,
SHA-256 `b5903aced906e611a857ee5298319c52c4a1ad66e72cc872394ef408fd228d31`.
This is strict, header-checked static data, not runtime observation or a recovered
original algorithm. No original level, artwork or code payload is imported.

| Stored ID/title | GameInfo source | Behavior established by its description |
|---|---|---|
| `141_ARROWS` / Pointers | `sharedassets1.assets`, object 218 | Remove pointers with clear exit paths in a suitable order |
| `125_AMAZE` / Maze Paint | Same member, object 210 | Swipe to paint every square and complete levels |
| `154_QUEENS` / Petdoku | Same member, object 222 | One non-touching pet per row, column and color |
| `158_SHIKAKU` / Shikaku | Same member, object 223 | Partition the board into rectangles with one matching area clue each |

All four declare release inclusion, level-based operation and progress reset.
These flags do not prove runtime reachability, actual levels or settings.

## Independent implementation choices

- Pointers: four-through-eight square grids of single-cell, straight-facing
  pointers. Insert cells from the interior outward with clear rays. The reverse
  insertion transcript is a legal full removal witness. Blocked actions do not
  change state; removal, undo and validated save transcripts are implemented.
  Original pointer shapes, movement, grid sizes, levels and resources are unknown.
- Maze Paint: seeded seven-by-seven perfect mazes with seventeen floor squares.
  The ball slides to a wall and paints its path. Generation accepts a layout only
  after a bounded search over complete `(position, painted-set)` states finds a
  winning transcript. Merely finding every floor in a reachable-state union would
  not be sufficient. A proof-checked independent fallback exists. Directional
  buttons, keyboard/swipe, undo and validated saves are implemented. Original
  movement/stopping rules, topology, level sequences and costs remain unverified.
- Petdoku: five-by-five boards with connected color regions. Generation starts
  from a non-touching row/column permutation and grows regions, accepting only
  boards with exactly one solution under the implemented constraints. There is a
  separately authored unique fallback. Mark/exclusion cycling, conflicts,
  completion, undo and saves work. `PET` text is an independent placeholder visual
  for pieces, not a recreation of original animal artwork. Original sizes,
  regions, interaction, mistakes, tutorials and pet visuals are still unmatched.
- Shikaku: six-by-six recursive rectangular partitions with one area clue per
  region. A bounded exact-cover counter rejects ambiguous or unproved candidates;
  the fallback is independently guaranteed unique. Select opposite corners to
  place a valid, non-overlapping rectangle; undo removes the last rectangle.
  Completion and validated transcript saves work. Original board sizes, puzzle
  data, drawing gesture, hints, settings and tutorials remain unverified.

These are playable independent modules, **not completed original-app matches**.
New-puzzle/restart confirmations and shared navigation are implemented. No level
progression identical to the original, exact UI, sound, animation or localization
has been established.

## Verification

`Tests/Test-LogicModels.ps1` passed **52,732 assertions**: 300 Pointer boards
across five sizes and 80 seeds each for Maze Paint, Petdoku and Shikaku. Checks
include full winning witnesses, uniqueness, independent solution searches,
rectangle geometry/area conservation, invalid actions, terminal locks,
undo/replay, deterministic save reconstruction and malformed-save rejection.
These are model tests, separate from Unity UI integration and original parity.
