# 57_DOTSBOXES (Dots and Boxes) audit, 2026-11-25

Scope: targeted audit of `PocketArcadeApp.ReferenceDotsBoxes.cs` (+ shared `PocketArcadeApp.ReferenceVersus.cs`). The band, dots, lines, box fills and quit dialog were rebuilt from the recording in the previous pass (`specs-20261124/57_DOTSBOXES.md`). The model (`DotsAndBoxesBoard`, `SortGameModels.cs`) and the save key `dotsboxes.v1` are unchanged.
Labels: **[O]** observed in a recording, **[D]** serialized APK data, **[F]** GameInfo flag, **[I]** inferred, **[?]** unknown.

Evidence: recording `Screen_Recording_20261124_152114.mp4` 81.9-100 s; prefab `resources.assets__57_DOTSBOXES.json` (`DotsBoxesController`: colours, `_turnChangeDelay 0.4`, `_turnEnableInputDelay 0.6`, `_victoryScreenDelay 1.5`, `_numberOfBoxesToEndgame 25`, `_doAutocomplete 1`; 25 `BoardBox` + 60 `BoardLine`; `DotsBoxesCPU` percentages and delays; `DotsBoxesAutoplay _delayBetweenPlays 0.2`); `_SETTINGS` ("Choose the rule" / "Auto complete boxes"); GameInfo `closeNeedsConfirmation=1`, `hasMinigameSettings=1`, `tutorialNumPages=4`, `pvpScorePosition=2`, `pvpExitPosition=0`.

| Aspect | Original (label, source) | Ours before | Status | Change |
|---|---|---|---|---|
| Board size | MEDIUM 5 x 5 boxes [O]; the prefab holds one static 5 x 5 board (25 boxes, 60 lines, `_numberOfBoxesToEndgame=25`) [D]: difficulty does not change the size | 3 x 3 / 4 x 4 / 5 x 5 by tier (independent design) | fixed | every new board is 5 x 5; a saved smaller board in progress is finished at its size (save compatible) |
| Bot difficulty | `DotsBoxesCPU`: find-three-liner Easy 0.5 / Normal 0.75 / Hard 1.0, avoid-two-liner 0.2 / 0.75 / 1.0 [D] | one fixed greedy AI on all tiers | fixed | `DotsBotMove` (independent code) applies those chances: take an open box, otherwise avoid handing one over; Hard falls back to the model's least-risk move |
| Bot delay | `_delayToStartTurnOn` Easy 1.2 / Normal 1.1 / Hard 1.0 s [D]; recorded MEDIUM 1.13 s from the blend start [O] | 1.13 s turn change, 0.9 s extra turn | fixed | per-tier [D] delay (+0.03 s on a turn change) |
| Colours | lines red `#FF746D`, blue `#0DD1FF`, older `#434343`; boxes red `#FF5F57`, **blue `#00C2F0`** [D] (recording `#FE7271`, `#0ECEFC`, `#434142`, `#FC5F58`) | recorded values; bot box `#0FC8F5` (guess) | fixed | [D] values (all within a few units of the recording) |
| Page colours / blends | lavender `#E1D2FD` 0.5 s, coral / blue blends 0.5 s [O] | same | match | - |
| Header | Back 19-115, **no restart**, score bar with the centre tab [O] | shell `ShellVersusBar` (no tab, shifted names) | fixed | `VersusScoreBar` |
| Pill | fades in 84.64-84.80 s (0.16 s, 0.05 s into the blend); fades before the bot line [O] | shell pill popping in | fixed | `VersusBotThinking` / `VersusEndThinking` |
| "Your turn" arc | first turn starts 0.2 s into the blend and grows 0.27 s; later 0.17 s; auto-hides [O] | shell arc (wrong text size/position, slides) | fixed | `VersusYourTurn` with those grow times |
| Input after a turn change | `_turnEnableInputDelay 0.6` [D] | immediate | fixed | taps accepted 0.6 s after the turn starts |
| Line draw / box fill | grows from the middle 0.12 s; previous coloured line turns grey; box grows from the centre 0.17 s; score changes on the tap frame; extra turn keeps the page [O] | same | match | - |
| Turn change delay | `_turnChangeDelay 0.4` [D]; 0.37-0.42 s [O] | 0.37 / 0.42 s | match | - |
| Game end | `_victoryScreenDelay 1.5` [D]; `*WithButtons` shell screens [D]; not recorded | 1.0 s, own outcome screen | fixed | 1.5 s, shared [D] `VersusRoundEnd` |
| Quit dialog | "Are you sure?" / "If you quit this game now, then next time you play you will start a new game." NO / YES [O] [D `ConfirmClosePopup`]; `closeNeedsConfirmation=1` [F] | same | match | - |
| PLAY VS. FRIEND | `PvPLayout` [D]; score disc bottom-left, EXIT top-right [F]; BLUE arc rotated 180 degrees `#479ABE` [D] | top bar with RED/BLUE; no arc between friends | fixed | friend HUD (EXIT keeps the quit confirmation), arcs for both seats, BLUE's at the top |
| Auto complete rule | settings gear "Choose the rule: Auto complete boxes" (`_doAutocomplete=1`, `DotsBoxesAutoplay 0.2 s`) [D]; behaviour [?] | none | unknown | not implemented (meaning not evidenced; the setup gear belongs to the shared lobby) |
| Bottom controls | none [O] | none | match | - |
| How to play | `tutorialNumPages=4` [F]; `_TUTORIAL` TextStep01-05 [D] (05: "The player who drew the most boxes wins the game!") | 4 pages (01-04) | difference (not edited) | reported: which 4 of the 5 texts are pages is unknown |
