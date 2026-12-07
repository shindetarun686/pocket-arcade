# 87_BACKGAMMON Backgammon: match pass against the APK data (2026-11-30)

Static evidence only. I decoded `resources.assets:87_BACKGAMMON` read-only: UnityPy, il2cpp type trees and a world-transform pass. The order of `BackgammonBoard._pilons` and each tray's `_pilonsWithPiecesAtStart` were resolved to world positions. The game was not run. Labels: [D] / [F] / [I] / [?]. Nothing original was copied.

Box mock: `<scratchpad>/dice/mocks/87_BACKGAMMON-layout-mock.png`.

## Decoded layout [D]
- The camera is 12.8 units wide. **The board lies across the screen.** There are 12 points along the top edge and 12 along the bottom, at x ±0.7 … ±5.7 and y ±3.28. A thin vertical centre bar (0.36 x 11.36) runs at x 0. Face 12.66 x 11.33 (#FFC48E tone), frame 13.13 x 11.93 (#90331B tone), alternating "White" and "Gray" points.
- Pilon index 0 is at the top right, indices 0-11 run right to left along the top and 12-23 run left to right along the bottom. RED starts with 2 on idx 0, 5 on idx 11, 3 on idx 16 and 5 on idx 18, so RED's point p = index 24 − p and **RED's home is bottom-right** (point 1 at x 5.7, y −). BLUE's home is top-right. This is the same standard opening as our model.
- Stacks run from the edge (y ±5.21) toward the middle (±1.53), five slots 0.92 apart. `DiceIndicatorPosition` is just outside the board edge (y ±5.93).
- Bear-off trays (`BoardSlot_Red/Blue`) sit at y −7 and +7 over the right half: x 1.9-5.4, 15 edge-on slots 0.25 apart, 4.4 x 1.8 tinted background.
- Dice: `DiceThrower_RED` spawns at (±2.9, −9) and lands at (−5, 0) and (−2.99, 0), in RED's left half. BLUE spawns at (±2.9, +9) and lands at (3.38, 0) and (1.38, 0). `_rollDuration` is 0.5-0.7 s along `_movementCurve` (unchanged). There are 4 used-dice slots per player with a "used" cover.
- Buttons: `ButtonsContainer_RED` at the bottom, with ROLL and COMPLETE (165 x 40 x 1.2 canvas, about 7.52 x 1.82 units) centred at y −9.06 and undo (1.82) at x +5.09. BLUE has the same at the top, turned 180° (undo at −5.09).

## Gap list
| Item | Original [D] | Ours before | Status |
|---|---|---|---|
| Board orientation | across the screen: top and bottom rows, vertical bar | portrait: left and right columns, horizontal bar | **fixed**: geometry rebuilt (point x, stack y, triangles, highlights, tap columns). The model numbering is unchanged |
| Home corners | RED bottom-right, BLUE top-right | RED bottom-left, BLUE bottom-right | **fixed** |
| Trays | above / below the right half, checkers on edge | two trays side by side under the board | **fixed**: thin edge-on checkers 0.25 apart |
| Dice landing | thrown from below (BLUE above) into the roller's own half | both dice on the bar | **fixed** (`placeDice`, `diceSpawn`, `diceTarget`) |
| Target tags | die tag at the point's indicator just outside the board edge | tag inside the board | **fixed** |
| Used dice | 4 slots per player with a used cover | ×N badge only | **fixed**: slots beside the tray [I placement]. The ×N badge stays for doubles |
| Controls | ROLL / COMPLETE centred 7.52 wide at y −9.06, undo at +5.09; BLUE mirrored at the top | pill at left, undo at far left | **fixed**: ROLL in the player's colour, DONE green [I colours] |
| Colours | dark wood frame, peach face, ivory / grey points | brown frame, coral / slate points | **fixed** (own tones in that mood) |
| Centre (bar) pieces | `BoardCenter` at (0,0); layout not serialized | on the horizontal bar | on the vertical bar, RED below the middle and BLUE above [I] |
| Point tap width | 1 unit (≈54 px) | half-board row | **not fixed by design**: the original density makes each column 1 unit wide. That is below the 96 px target, but it matches the board and the tap column runs the whole half-height |
| CPU formula, physics dice, tray / indicator animation timing | [?] | — | unchanged |

## Changed
`Assets/Scripts/PocketArcadeApp.ReferenceBackgammon.cs`. The model, saves, test names (`Backgammon.Point.N`, `.Bar`, `.Off`, `.Off.Blue`, `.Roll/.Complete/.Undo` with `.Red/.Blue` in friend mode) and log lines are unchanged. New objects: `Backgammon.DiceSlot*`, `Backgammon.TrayTint.N`.
