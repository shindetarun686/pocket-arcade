# Turn-based duel modules

These are independent playable implementations, not certified original-app parity.
No original method bodies, scenes, images or sounds were copied. No emulator or
original-app execution was used for this work.

Static source: `analysis-input/reference/resources/catalog-gameinfo-config.json`,
SHA-256 `b5903aced906e611a857ee5298319c52c4a1ad66e72cc872394ef408fd228d31`.
The source reports complete field reads, native-header equality and resolved
nonnull references. This is ordinary external-parser static evidence, not a new
REA runtime observation. The source payload is the original `data.unity3d`,
SHA-256 `2415163cc945061e48740df166f05cb22745741b162cd4da83a3958b74b99615`.

| Catalog identity | Static evidence | Independent implementation |
|---|---|---|
| `4_TRIS`, Tic Tac Toe | `sharedassets1.assets` path ID 233: three in a line wins, cross/circle sides; human-opponent support, difficulty selection and two-player scores declared | 3x3 board; alternating X/O, X first; eight possible lines; filled-board draw; Easy random, Medium two-ply, Hard full-depth minimax |
| `44_CONNECT4`, 4 in a row | Same file path ID 231: four same-color discs in a line wins; human-opponent support, difficulty selection and two-player scores declared | 7-column/6-row gravity board; horizontal/vertical/both-diagonal wins, full-board draw; Easy random, Medium two-ply, Hard five-ply alpha-beta search |
| `117_REVERSI`, Reversi | Same file path ID 205: finish with a greater disc count; human-opponent support, difficulty selection and two-player scores declared | 8x8 board with four center discs; black first; bracket capture in all eight directions, all qualifying lines flipped; automatic pass, game ends when neither side can move; equal-count draw; Easy random, Medium two-ply, Hard four-ply position/mobility/corner search |

Shared functions: computer or local-two-player modes, selectable human side,
three CPU strengths, legal-move enforcement, visible turn/win/draw states,
winning-line highlights, Reversi legal-move dots and current disc counts,
instructions overlay, restart/change-mode/change-side confirmation, per-side win
and draw totals, undo, save/resume through `SaveStore`. CPU turn callbacks cancel
after screen changes or undo. Modal-producing controls are temporarily disabled
during a CPU response so that background rendering cannot dismiss a modal.

Saves store validated legal move transcripts, configuration, match totals and an
outcome-accounted flag. Replaying the transcript reconstructs the board, active
player, result, and undo history. Invalid transcripts are rejected before a live
model is mutated. Computer-mode Undo rewinds the latest human turn and all CPU
responses since it, including Reversi pass sequences; undoing a counted outcome
also removes that outcome from local totals. Restart retains completed totals.

Integration entry points in the partial `PocketArcadeApp` are `ShowTicTacToe()`,
`ShowConnectFour()` and `ShowReversi()`. Pure APIs are `TicTacToeBoard`,
`ConnectFourBoard`, `ReversiBoard`, derived from `DuelBoard`; `Move(int)` uses a
row-major square index except Connect Four, which uses a column index. Models
expose `LegalMoves`, `ChooseMove`, `Undo`, `Reset`, `ExportMoves`, `RestoreMoves`,
`Cell`, `Cells`, `Count`, `CurrentPlayer`, `Result`, `WinningCells`, `MoveCount`
and `CanUndo`. `Result` 0 is ongoing, 1/2 winning side, 3 draw. Cells are 0 empty,
1 first side, 2 second side; exported arrays are copies. `ReversiBoard.Flips`
reports bracketed cells for a hypothetical action without applying it.

UI controls have stable names such as `TicTacToe.Undo`, `ConnectFour.Mode`,
`Reversi.Rules`, `Reversi.CloseRules`; board buttons use
`<TicTacToe|ConnectFour|Reversi>.Cell.<row>.<column>`. Disc art is generated from
an independently authored circle texture rather than original assets.

## Verification and unresolved differences

`Tests/Test-DuelModels.ps1` exercises both-side Hard Tic Tac Toe against every
possible opponent continuation, directional wins, gravity, immediate win/block
CPU actions, invalid/atomic restore, undo, all three CPU strengths and
nonmutation by search. It also simulates 750 deterministic random games with
independent line-win checks, state replay after every move, Reversi flip
conservation, automatic passes and non-full endgames. Record the reported
assertion count with the test result; this is rules/model verification only.
The latest run passed **1,338,401 assertions**.

Original board dimensions, initial positions, CPU policy/strength labels,
timings, undo availability/limits, match scoring persistence, mode menus,
tutorial content, piece styling, animations, audio, layout, colors and exact
interaction behavior are **not runtime-verified**. The static catalog declares
4/6/4 tutorial pages respectively; this implementation provides one readable
rules overlay, not copies of those original pages. Declared support flags do not
prove runtime reachability or exact features. This work does not establish full
game parity, full-app completion, a player build, or APK readiness.
