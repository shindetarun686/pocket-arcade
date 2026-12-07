# 70_LUDO Ludo: match pass against the APK data (2026-11-30)

Static evidence only. I decoded `resources.assets:70_LUDO` read-only (UnityPy, il2cpp type trees, a world-transform pass, and a walk of the `Slot.nextSlot` chain). The game was not run. Labels: [D] / [F] / [I] / [?]. Nothing original was copied, and the board, pawns, dice and wording are our own.

Box mock: `<scratchpad>/dice/mocks/70_LUDO-layout-mock.png`.

## Decoded layout and flow [D]
- The camera is 16.4 units wide and one board square is 1 unit. The board is centred on the screen: dark rim 15.48 (#25292E tone), face 14.96 (#424952 tone), white squares 0.93. Bases are solid 5.76 squares with a pale 1.86 centre disc and four pale 1.11 spots 0.72 off the centre.
- **Corner colours and ring order.** `redStart` is at grid (6, 13) and is followed by (6, 12..9), (5..0, 8) and so on. Red is bottom-left, **yellow top-left**, blue top-right and green bottom-right. The ring is the same as ours, square for square, with safe squares only on the four starts.
- Player counts. `objectsToHideIn2P` hides Yellow and Green, so 2 players are red and blue. `objectsToHideIn3P` hides CoverGreen and Yellow, so **3 players are red, blue and green**. An unused base is covered in the board's dark tone.
- Dice: `Dice Positions` puts one slot per colour outside its corner at (±4.55, ±9.25). The single die moves to the active slot, and `ActiveEffect` is a soft glow plus a ring. `BottomRollButton` (153 x 42 canvas units) is at x +52 beside the slot, and `TopRollButton` is at x -52, turned 180°. The re-roll `BonusRollButton` (171 x 42) is at x +42.9 and has a `TimerBar`. `Three6Info` messages appear on the dice row.
- Pieces: pawn figures ("GameCharacter"). Stack sizes are 1 piece 0.6, 2 at 0.4, 3-4 at 0.35, then 0.3 and smaller. `Piece.moveDuration` is 0.3 with an ease-out `moveCurve` (slope 2→0) and a `jumpCurve` that peaks at 0.2 units. `moveToTableDuration` is 0.4 with an ease-out curve.
- Pacing: `delayToShowButtonAtStart` 1.5, `delayToShowButtonAtTurnChange` 1.2, `delayBotTurn` 0.1, `delayBetweenDiceAndMove` 0.2, `diceRollDuration` 0.5, `delayAfterThirdSix` 2.7, `delayAfterGameEnd` 2.0.

## Gap list
| Item | Original [D] | Ours before | Status |
|---|---|---|---|
| Corner colours | red BL, yellow TL, blue TR, green BR | green TL, yellow BR | **fixed** (palette and names reindexed) |
| 3-player colours | red, blue, green | red, green (TL), blue | **fixed** in `LudoRefModels.ColorOf` plus a new test. Ring geometry and rules are unchanged; a saved 3-player game re-maps seat 1/2 colours |
| Board look | dark rim and face, white squares, solid bases, spots 0.72 off centre, unused bases dark | cream board, white inner base square, grey idle bases | **fixed** (own tones) |
| Board placement | centred, 15.48 of a 16.4 width | top-aligned, tray below | **fixed**: centred, scaled down only when the screen is short |
| Dice | a slot per colour by its corner; the die travels to the active player; glow | one die in a tray under the board, with a turn label | **fixed**: per-colour slots, the die glides 0.3 s to the next player [I duration], pulsing glow. Tray and label removed |
| ROLL | beside the slot toward the middle, 153 x 42 u, the player's colour; top seat turned 180° | green pill in the tray | **fixed** (`Ludo.Roll` name kept; it moves and turns) |
| RE-ROLL | same place, 171 x 42 u, timer bar inside | under the tray | **fixed** |
| Three sixes message | on the dice row | board centre | **fixed** |
| Pieces | pawns; stack scales 0.67 / 0.58 / 0.5 relative to one | discs; 0.78 / 0.64 | **fixed**: our own pawn drawing, decoded stack ratios |
| Piece move | 0.3 s, ease-out, 0.2-square hop, no scale | 0.16 s per square, 0.45 hop, 12 % scale pulse | **fixed**: 0.3 s per square [I that it is per square], 0.2 lift, no pulse (new `DiceKitHop` `pulse` argument) |
| Capture return | 0.4 s ease-out | 0.4 s with a high hop | **fixed**: straight 0.4 s ease-out glide |
| Button timing | 1.5 s at start, 1.2 s after a turn change | 0.25 / 0.1 s | **fixed**: 0.3 s plus 1.2 s = 1.5 s at start, 1.2 s at a change, at once for a repeat roll |
| Bot timing | `delayBotTurn` 0.1 | 0.7 / 0.45 s | **fixed**: 0.1 s for a repeat roll. A bot's first roll after a change waits 1.2 s [I] |
| Direction arrows at the bridge squares, padlock slots, 2-player grey squares (`greyIn2PG`, `nextSlot2P`) | present | none | **not fixed**: purpose and behaviour unknown [?]; no rule change without evidence |
| Kill / padlock / one-piece-home particles | ParticleSystems (not decoded) | our bursts | unchanged [?] |

## A/B defaults
- `LudoNumPlayersDefault`: A/B value 0 gives 4 players, 1 gives 3, otherwise 2 (earlier disassembly). `LudoFourToWin` and `LudoAutoRollDice` are also A/B-driven. As with Yatzy, the values come from Firebase remote config or local percentage tests (`ApplyTestToPercentageOfAllUsers`), so they are **still [?]**. A static read of `GetRawAbSetting` was not possible (REA il2cpp linking hit a fixed capacity limit).
- One weak [D] hint: the settings prefab's serialized UI state has the "1 bot" option selected (`Option1/Selected` active, Option2/3 inactive). That is consistent with our 2-player default, so we keep 2 players, one piece home wins, auto-roll off and re-roll offers on.

## Changed
`Assets/Scripts/PocketArcadeApp.ReferenceLudo.cs`, `Assets/Scripts/LudoRefModels.cs` (ColorOf for 3 players), `Tests/Test-LudoRefModels.ps1` (+2 checks), shared `PocketArcadeApp.ReferenceDiceKit.cs`. Save keys and format are unchanged. The UI names `Ludo.Roll/.ReRoll/.DieTap/.Piece.k/.BotPiece.s.k` and the log lines are unchanged. Removed: `Ludo.Tray` and `Ludo.TurnLabel` (nothing referenced them). New: `Ludo.DieSlot.N`, `Ludo.DieGlow`.
