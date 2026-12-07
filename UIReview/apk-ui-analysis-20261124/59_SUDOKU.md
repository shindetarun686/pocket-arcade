# 59_SUDOKU — Sudoku: original in-game UI evidence

Static evidence from the packaged Unity data (`analysis-input/reference/resources/data.unity3d`), decoded read-only with UnityPy + il2cpp-generated type trees. Labels: **[D]** direct serialized object, **[F]** GameInfo flag (static), **[R]** observed in a user recording/spec, **[I]** inferred, **[?]** unknown. Text values are prefab defaults; runtime code can change them. Machine-readable detail: `per-game-ui.json` → `59_SUDOKU`.

## Summary

| Aspect | Finding |
|---|---|
| Header controls | Shell TopBar: back = white circle (36.9u) top-left with 2-bar chevron; restart = white circle top-right with RestartIcon; icons tinted #CE8AAA in light mode via DarkModeToggler [D shell]; streak score header (hasStreakAsScore) [F] |
| Level label | no level label; streak instead [F] |
| Bottom controls | PowerupBar: Undo, Erase, Notes (On/Off pill), Hint (blue #0070AE, labels #A0F0FE); Fill All Notes hidden; number pad 1-9 (blue #0070AE tiles, white digits) [D] |
| Lives / score / timer | Lives row with hearts above board ('Lives' text hidden) [D] |
| Background / theme | camera #1DA4EF (blue) [D]; board bg #C3D9E7 |
| Completion | WinAnimation + shell success screen [D/I] |
| Failure | own GameOver overlay #252830E0: 'Ohh, no more lives left.' + 'Save me!' (green ad icon) + 'Home' [D] |
| Tutorial / how-to-play | _TUTORIAL prefab 6+ steps [D] |
| Notable per-game UI | timer text (hidden by default); settings: Help with notes, Sticky notes [D] |
| Evidence strength | direct object |

## Source objects

- Prefab root `59_SUDOKU`: `resources.assets` transform path_id 102904, GameObject path_id 70107, 414 nodes. Root components: `JungleFrog.MichaelShared.DarkModeToggler`.
- `59_SUDOKU_TUTORIAL`: `resources.assets` transform 89833, 207 nodes.
- `59_SUDOKU_SETTINGS`: `resources.assets` transform 197815, 32 nodes.
- GameInfo `59_SUDOKU`: `sharedassets1.assets` path_id 236 (see `catalog-gameinfo-config.json`).
- Camera `59_SUDOKU/SudokuShared/Camera` (path_id 104793): clear colour `#1DA4EFFF`, orthographic size 4.68. Camera clear colour can be covered by scene/UI backgrounds [D].

## GameInfo UI flags [F]

`gameColor=#17A3EF`, `isLevelBased=0`, `isTwoPlayer=0`, `hasTwoPlayerScore=0`, `hasSinglePlayerScoreWithHighScore=0`, `hasStreakAsScore=1`, `hasLanguage=0`, `hasStatistics=1`, `hasMinigameSettings=1`, `hasTutorial=1`, `tutorialIsPaged=1`, `tutorialNumPages=6`, `tutorialRunsInGame=0`, `closeNeedsConfirmation=0`, `forceShowPlayAgainInGameOver=0`, `supportsProgressReset=0`, `pvpScorePosition=2`, `pvpExitPosition=0`, `disableDifficultySelect=0`, `hideScoreFromTop=0`, `forceDarkMode=0`

Shared in-game shell (level1 `Game`, see `summary.md`) supplies back/restart/settings buttons, the `Level N` label, score/streak panels, turn indicators and the generic end screens; which pieces show is decided at runtime from these flags [I].

## Prefab hierarchy (depth ≤ 3; `#` = inactive by default) [D]

```
59_SUDOKU
  THIS IS THE OFFLINEGAMES PREFAB
  SudokuShared
    Camera
    Canvas
      #GameOver
    Sudoku Canvas
      AllElements
      #Time
      #DebugInfoText
```

## Text objects (TextMeshPro) [D]

| Path | Text | Size | Colour | Active | GameObject |
|---|---|---|---|---|---|
| `SudokuShared/Canvas/GameOver/Value` | Ohh, no more lives left. | 70.0 | `#FFFFFFFF` | yes | 41746 |
| `SudokuShared/Canvas/GameOver/Exit/Text` | Home | 75.0 | `#FFFFFFFF` | yes | 69227 |
| `SudokuShared/Sudoku Canvas/AllElements/Lives/Text` | Lives | 54.79 | `#FFFFFFFF` | no | 34298 |
| `d/Sudoku Canvas/AllElements/PowerupBar/PowerButtonUndo/Available/Label` | Undo | 40.0 | `#A0F0FEFF` | yes | 83334 |
| ` Canvas/AllElements/PowerupBar/PowerButtonFillAllNotes/Available/Label` | Fill All Notes | 36.0 | `#A0F0FEFF` | yes | 18539 |
| `/Sudoku Canvas/AllElements/PowerupBar/PowerButtonErase/Available/Label` | Erase | 40.0 | `#A0F0FEFF` | yes | 83480 |
| `/Sudoku Canvas/AllElements/PowerupBar/PowerButtonNotes/Available/Label` | Notes | 40.0 | `#A0F0FEFF` | yes | 10870 |
| `/AllElements/PowerupBar/PowerButtonNotes/Available/Off/Background/Text` | Off | 50.0 | `#9FEFFFFF` | yes | 18000 |
| `red/Sudoku Canvas/AllElements/PowerupBar/PowerButtonNotes/Active/Label` | Notes | 40.0 | `#5B6B80FF` | yes | 33537 |
| `nvas/AllElements/PowerupBar/PowerButtonNotes/Active/On/Background/Text` | On | 50.0 | `#414852FF` | yes | 24873 |
| `ments/PowerupBar/PowerButtonNotes/ActiveJustOnThing/On/Background/Text` | On | 50.0 | `#414852FF` | yes | 51200 |
| `d/Sudoku Canvas/AllElements/PowerupBar/PowerButtonHint/Available/Label` | Hint | 40.0 | `#A0F0FEFF` | yes | 56376 |
| ` Canvas/AllElements/PowerupBar/PowerButtonHint_Offline/Available/Label` | Hint | 40.0 | `#A0F0FEFF` | yes | 77781 |
| `SudokuShared/Sudoku Canvas/AllElements/Numbers/Number_1/Text` | 1 | 169.39 | `#FFFFFFFF` | yes | 20135 |
| `SudokuShared/Sudoku Canvas/AllElements/Numbers/Number_2/Text` | 2 | 169.39 | `#FFFFFFFF` | yes | 19717 |
| `SudokuShared/Sudoku Canvas/AllElements/Numbers/Number_4/Text` | 4 | 169.39 | `#FFFFFFFF` | yes | 37985 |
| `SudokuShared/Sudoku Canvas/AllElements/Numbers/Number_5/Text` | 5 | 169.39 | `#FFFFFFFF` | yes | 63396 |
| `SudokuShared/Sudoku Canvas/AllElements/Numbers/Number_6/Text` | 6 | 169.39 | `#FFFFFFFF` | yes | 8097 |
| `SudokuShared/Sudoku Canvas/AllElements/Numbers/Number_7/Text` | 7 | 169.39 | `#FFFFFFFF` | yes | 85739 |
| `SudokuShared/Sudoku Canvas/AllElements/Numbers/Number_8/Text` | 8 | 169.39 | `#FFFFFFFF` | yes | 24918 |
| `SudokuShared/Sudoku Canvas/AllElements/Numbers/Number_9/Text` | 9 | 169.39 | `#FFFFFFFF` | yes | 71486 |

## Buttons and power-ups [D]

| Path | Kind | Rect (canvas units) | Icons | Labels | Active |
|---|---|---|---|---|---|
| `SudokuShared/Canvas/GameOver/SaveButton` | Bottone | anchor [0.5, 0.5]-[0.5, 0.5] pos [159.0, -304.4] size [608.1, 169.6] scale [0.8, 0.8] |  | Save me! | yes |
| `SudokuShared/Canvas/GameOver/Exit` | Bottone | anchor [0.5, 0.5]-[0.5, 0.5] pos [-278.0, -304.4] size [306.7, 169.6] scale [0.8, 0.8] |  | Home | yes |
| `uShared/Sudoku Canvas/AllElements/PowerupBar/PowerButtonUndo` | Bottone | anchor [0.0, 0.0]-[0.0, 0.0] pos [0.0, 0.0] size [100.0, 100.0] | Undo, Hint | Undo, New Text | yes |
| `Sudoku Canvas/AllElements/PowerupBar/PowerButtonFillAllNotes` | JButton,PowerButton | anchor [0.0, 1.0]-[0.0, 1.0] pos [340.3, -155.4] size [100.0, 100.0] scale [1.01, 1.01] | PowerButtonFrame, Pencil_Fast, Hint | Fill All Notes | no |
| `Shared/Sudoku Canvas/AllElements/PowerupBar/PowerButtonErase` | Bottone | anchor [0.0, 0.0]-[0.0, 0.0] pos [0.0, 0.0] size [100.0, 100.0] | Erase, Hint | Erase, New Text | yes |
| `Shared/Sudoku Canvas/AllElements/PowerupBar/PowerButtonNotes` | Bottone | anchor [0.0, 0.0]-[0.0, 0.0] pos [0.0, 0.0] size [100.0, 100.0] | Pencil | Notes, Off, On | yes |
| `uShared/Sudoku Canvas/AllElements/PowerupBar/PowerButtonHint` | Bottone | anchor [0.0, 1.0]-[0.0, 1.0] pos [794.1, -129.1] size [100.0, 100.0] | Bulb, Hint | Hint, New Text | no |
| `Sudoku Canvas/AllElements/PowerupBar/PowerButtonHint_Offline` | JButton,PowerButton | anchor [0.0, 0.0]-[0.0, 0.0] pos [0.0, 0.0] size [100.0, 100.0] scale [1.01, 1.01] | PowerButtonFrame, Hint | Hint | yes |

## Game settings panel (_SETTINGS prefab) [D]

- `MiniGameSettingsElement/Title`: “Notes settings” (15.0, `#935B97FF`)
- (hidden) `MiniGameSettingsElement/Description`: “Help with notes” (14.0, `#424952FF`)
- `MiniGameSettingsElement/ToggleElement/Description`: “Help with notes” (13.0, `#424952FF`)
- `MiniGameSettingsElement/ToggleElement/Description`: “Sticky notes” (13.0, `#424952FF`)

## Tutorial pages (_TUTORIAL prefab) [D]

- `TextStep01`: The goal is to fill in all the empty squares on the board with numbers
- `TextStep02`: The board has <color=#DF1B00>9 individual regions</color>, 9 rows and  ⏎ 9 columns
- `TextStep02b`: The board has 9 individual regions, <color=#DF1B00>9 rows</color> and ⏎ 9 columns
- `TextStep02c`: The board has 9 individual regions, 9 rows and  ⏎ <color=#DF1B00>9 columns</color>
- `TextStep03`: Each number from 1 to 9 appears only <color=#DF1B00>once</color> in any of these regions and columns and rows
- `TextStep04`: To solve the puzzle, select an empty square, and choose a number to place in it
- `TextStep05`: You can use <color=#DF1B00>notes</color> to note which numbers you believe to be possible for a square
- `TextStep06`: Use <color=#DF1B00>HINTS</color> when you get stuck

## UI sprites referenced (name, source rect px, uses) [D]

`Alone` 256×256 ×4 (path_id 50), `Bordo` 256×256 ×2 (path_id 21), `BordoCircle` 278×278 ×1 (path_id 69), `Bulb` 118×156 ×2 (path_id 5852), `Cerchio_1024` 1024×1024 ×37 (path_id 25), `Cerchio_128` 128×128 ×124 (path_id 67), `Cerchio_128` 128×128 ×4 (path_id 34), `Cerchio_128_Bucato` 128×128 ×1 (path_id 54), `Erase` 218×218 ×2 (path_id 5900), `Heart` 155×145 ×9 (path_id 5801), `Hint` 218×218 ×6 (path_id 5893), `Mano` 302×458 ×1 (path_id 5929), `Pencil` 218×218 ×3 (path_id 5990), `Pencil_Fast` 218×218 ×1 (path_id 6020), `PowerButtonFrame` 216×216 ×2 (path_id 5955), `Quad` 16×16 ×2 (path_id 75), `TokenValueBackground` 98×98 ×2 (path_id 6010), `TokenValueFreeBackground` 51×98 ×2 (path_id 57), `Undo` 218×218 ×1 (path_id 5905), `UnlockIcon` 313×378 ×6 (path_id 40), `WatchAdIcon` 358×397 ×7 (path_id 58), `loader` 500×500 ×8 (path_id 6037)

Exported reference PNGs (decoded, for viewing only): `sprites/59_SUDOKU/Pencil_Fast__6020.png`, `sprites/59_SUDOKU/Pencil__5990.png`. Shared icons are in `sprites/_shared/` (see `sprites/contact-sheet.png`).

## Limits

- Serialized declarations only: runtime layout, colours set by code, dark-mode switching and animation timing are not established by this pass.
- Canvas units depend on each prefab's CanvasScaler; convert with care (recording specs give pixel measurements).
- No original code was decompiled or copied; sprite PNGs are re-encoded decoded pixels for visual reference only, redistribution rights not established.
