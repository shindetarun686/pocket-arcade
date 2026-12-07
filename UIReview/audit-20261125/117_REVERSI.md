# 117_REVERSI (Reversi) audit, 2026-11-25

Scope: targeted audit of `PocketArcadeApp.ReferenceReversi.cs` (+ shared `PocketArcadeApp.ReferenceVersus.cs`). Board, discs, pop-in and flips were rebuilt from the recording in the previous pass (`specs-20261124/117_REVERSI.md`).
Labels: **[O]** observed in a recording, **[D]** serialized APK data, **[F]** GameInfo flag, **[I]** inferred, **[?]** unknown.

Evidence: recording `Screen_Recording_20261124_152114.mp4` 129.37-143.81 s; prefab `resources.assets__117_REVERSI.json` (`ControllerReversi` difficulty intervals; `_spawnSound`, `_flipSound`); `_TUTORIAL` (7 text objects); shell `level1__Game.json`; GameInfo `tutorialNumPages=4`, `pvpScorePosition=2`, `pvpExitPosition=0`, `closeNeedsConfirmation=0`.

| Aspect | Original (label, source) | Ours before | Status | Change |
|---|---|---|---|---|
| Page colours / blends | neutral `#414A53` 0.45 s, blue / coral blended 0.25-0.33 s [O] | same (0.28 s) | match | - |
| Back / Restart | Back 18-115, Restart 605-700 [O] | same | match | - |
| Score bar | same bar as Tic Tac Toe **with the centre tab** rising to y 113 and names/scores at x 252 / 468; numbers are disc counts [O] | shell `ShellVersusBar` (no tab, names centred at 233 / 486) | fixed | `VersusScoreBar` |
| "Bot thinking" pill | fades in 131.22-131.34 s (0.12 s, ~0.18 s into the blend), fades out 0.25 s just before the bot disc [O] | shell pill **popping** in (scale), shell colour | fixed | `VersusBotThinking` (alpha fade, `#1E2730`@57 %), `VersusEndThinking` 0.25 s |
| "Your turn" arc | r 282 arc, text ~80 pt at y 1492-1556, grows ~0.13 s, auto-hides [O] | shell `ShellYourTurn` (44 pt text at the wrong height, slides in) | fixed | `VersusYourTurn` (0.13 s grow); fades 0.3 s on the player's move |
| Board | black 21 px frame x 32-688, green `#2FB748` cells, `#414B54` lines, 4 star points [O] | same | match | - |
| Sides / first move | bot = black moves first, player = white [O] | same | match | - |
| Hints | full-cell `#378C49` squares on legal moves when the arc grows [O] (APK sheet mentions legal-move dots [D], not seen in the recording) | full-cell squares | match | observed wins |
| Pop-in / flips | 0.13 s pop, coin flips 0.39-0.45 s starting 0.2 s after full size, all together [O] | same | match | - |
| Bot timing | bot disc ~1.0-1.1 s after the player's disc [O] | 1.05 s | match | - |
| Pass | tutorial "If there there are no place to put a piece, the player play again" [D]; on-screen notice [?] | in-game toast | unknown | kept |
| Restart dialog | shell `RestartPopup` "Restart game?" / "You will lose all your progress!" [D] | generic app `Confirm` with our own text | fixed | `VersusConfirm` with the [D] texts (`Reversi.ConfirmNo/Yes`) |
| Game end | `*WithButtons` shell screens [D]; not recorded | own `ReversiDotsOutcome` (score line "YOU n - n BOT", coloured medals) | fixed | shared [D] `VersusRoundEnd`; `ReversiDotsOutcome` removed |
| Score persistence | disc counts on the bar [O]; wins counted in `duel.Reversi.v2` | same | match | - |
| PLAY VS. FRIEND | `PvPLayout` [D] (score disc bottom-left, EXIT top-right [F]); BLUE arc rotated 180 degrees `#479ABE` [D] | top bar with RED/BLUE, no arc in friend mode | fixed | friend HUD (white = RED, black = BLUE [I]), arcs for both seats, BLUE's at the top; no Restart in friend mode [I] |
| Back | exits directly [O]; `closeNeedsConfirmation=0` [F] | direct | match | - |
| Bottom controls | none [O] | none | match | - |
| How to play | `tutorialNumPages=4` [F]; `_TUTORIAL` has TextStep01, 02, **03a/03b/03c** ("All pieces trapped in a line are flipped to your color after your turn" + row/column/diagonal variants), 04, 05 [D] | 4 pages: 01, 02, 04, 05 | difference (not edited) | reported to the lead: which 4 of the 5 steps (03a-c look like one animated page) are shown is unknown |
| Bot strength | Easy 0.1-0.4, Medium 0.5-0.75, Hard 0.75-1.0 [D] (meaning [?]) | existing `ReversiBoard.ChooseMove` | unknown | kept |
