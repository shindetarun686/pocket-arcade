# 44_CONNECT4 (4 in a Row) audit, 2026-11-25

Scope: targeted audit of `PocketArcadeApp.ReferenceConnectFour.cs` (+ shared `PocketArcadeApp.ReferenceVersus.cs`). The screen was rebuilt from the recording in the previous pass (`specs-20261124/44_CONNECT4.md`); this pass re-checked it and fixed what still differed.
Labels: **[O]** observed in a recording, **[D]** serialized APK data, **[F]** GameInfo flag, **[I]** inferred, **[?]** unknown.

Evidence: recording `Screen_Recording_20261124_152114.mp4` 1.75-11.04 s; prefab `resources.assets__44_CONNECT4.json` (`ControllerConnect4`: `_pinBounciness 0.28`, `_changeTurnAnimationDuration 0.15`, `_delayBeforeWinnerAnimation 1.25`, `_delayToStartTurnForAI 0.5-3.0`, minimax levels 4/5/7, `WinnerLine`); shell `level1__Game.json`; GameInfo `pvpScorePosition=2`, `pvpExitPosition=0`, `closeNeedsConfirmation=0`, `hasTwoPlayerScore=1`.

| Aspect | Original (label, source) | Ours before | Status | Change |
|---|---|---|---|---|
| Page colours | neutral `#50596A`, player `#F49778`, bot `#61ACD4`, blends 0.17-0.22 s [O] | same, 0.2 s | match | - |
| Header | white Back 19-114 and Restart 605-700, `#CC89AB` icons; **no score bar / title** [O] (GameInfo `hasTwoPlayerScore=1` [F] but nothing visible in the recording) | same | match | observed beats the flag |
| Restart dialog | shell `RestartPopup`: cover `#332A3A`@95 %, gold "Restart game?", white "You will lose all your progress!", two buttons [D]; not recorded | generic app `Confirm` ("Restart" / "Are you sure?", CANCEL / START NEW) | fixed | `VersusConfirm` in the recorded Dots dialog style with the [D] texts (NO / YES, names `ConnectFour.ConfirmNo/Yes`) |
| Board slab | `#1E2730` full width, y 527-1215, top corners r 55, 8 px outline, 77 px grey holes `#545967` with black rings, pitch 100.7 x 101.9 [O] | independently drawn slab, same geometry | match | - |
| Discs | red `#FC5F58`, blue `#00BFF3`, 76-77 px, fall behind the slab [O] | same | match | - |
| Drop | appears at cy 496, a ~3400 px/s^2, 0.53-0.55 s for 6 rows, bounce ~52 px settling in 0.38 s [O]; `_pinBounciness 0.28` [D] | same | match | - |
| Preview disc | red, 12 px black outline, above centre column, appears ~0.03 s after the bot impact [O]; drag-and-release or tap (tutorial page 1) [D] | same, drag + tap | match | - |
| Pill / bot delay | pill fade 0.13-0.15 s; bot 0.57-0.59 s after the pill (first 0.14 s) [O]; `_delayToStartTurnForAI 0.5-3.0` [D] | 0.57 s | match | first-move 0.14 s not reproduced (cause unknown) |
| "Your turn" arc | grow 0.2 s, hold 0.62 s, fade 0.35-0.4 s [O] | `VersusYourTurn` | match | - |
| Neutral start | 0.6 s [O] | 0.6 s | match | - |
| Who starts | bot started in the recording [O]; rule [?] | new profile: bot; then alternates | unknown | kept |
| Win line | `WinnerLine` sprite, `_delayBeforeWinnerAnimation 1.25` [D]; look/timing not recorded | white 18 px line at +0.1 s, result at ~1.3 s | unknown | kept (total delay already ~1.25-1.3 s) |
| End screens | `*WithButtons` shell screens [D] (see 4_TRIS) | purple dim / yellow coin | fixed | shared `VersusRoundEnd` rebuilt to [D] |
| Draw | "If the whole grid is full ... it's a draw!" (tutorial) [D]; presentation [?] | "Draw" result screen (`DrawWithButtons` [D]) | match [I] | restyled with the shared screen |
| PLAY VS. FRIEND | `PvPLayout` [D], `pvpScorePosition=2` (bottom-left score disc), `pvpExitPosition=0` (top-right EXIT) [F]; BLUE arc rotated 180 degrees, `#479ABE` [D] | Back + Restart, blue arc at the bottom | fixed | friend HUD; no Back/Restart in friend mode [I]; BLUE arc at the top |
| Back | exits directly (no dialog) [O], `closeNeedsConfirmation=0` [F] | direct | match | - |
| Bottom controls | none [O] | none | match | - |
| How to play | 6 pages [F], TextStep01-06 [D] | identical | match | - |
| Bot strength | minimax levels 4/5/7 per tier [D] | existing `ConnectFourBoard.ChooseMove` | unknown | kept (model is shared; not changed) |

Open: first bot move faster (0.14 s) [O] unexplained; `gameRotationSinglePlayer=-90` [D] meaning unknown; preview tracking vs snap [?].
