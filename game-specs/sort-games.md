# Sorting and Dots and Boxes

Evidence: the checked `catalog-gameinfo-config.json` (SHA-256
`b5903aced906e611a857ee5298319c52c4a1ad66e72cc872394ef408fd228d31`).
Exact source file/object IDs and byte checks are retained per record there.
These are independent code and visuals; no original game code/assets were used.

| ID | Static rule evidence | Implemented choices, not verified original behavior |
|---|---|---|
| `99_WATERSORT` | Sort tubes into individual colors; pour onto a matching color | Six capacity-four tubes, four colors, maximal matching-run pour, move counter and persistent undo |
| `118_RINGSORT` | Sort nuts by color; move onto a matching color | Six capacity-four bolts, four colors, one nut per move, move counter and persistent undo |
| `57_DOTSBOXES` | Alternate horizontal/vertical edges, final edge claims a box, most boxes wins | Four-by-four boxes, extra turn on capture, double capture, local two-player or capture/safe-edge CPU, decision undo |

Sorting starts are seeded color/container permutations of independently authored
alternating stacks. A sixteen-transfer witness solves every initial arrangement
for either transfer rule. This is a small independent puzzle family, not the
original level catalog, difficulty progression or generator. New arrangement,
same-puzzle restart, invalid moves, completion and save/resume are implemented.
Color letters supplement the independently drawn color strips.

Dots and Boxes stores a validated edge transcript and reconstructs scores/turns.
The CPU policy, extra-turn rule, grid dimensions, undo behavior and immediate
computer response are independent choices pending original-app observation.

`Tests/Test-SortModels.ps1` covers 400 solvable sorting starts, every witness
transfer with undo/replay/restore, transfer granularity, invalid moves and saves,
double-box capture, and 240 complete Dots games across sizes two through five.
Unity screen checks and visual comparison are separate verification steps.

Unknown: original reachability, capacities, transfer count, puzzle sets,
progression, hints, costs, scores, CPU strength, settings, tutorials, exact UI,
animation, sound, localization and lifecycle behavior. No parity flag is set.
