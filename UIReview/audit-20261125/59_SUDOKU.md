# Audit 59_SUDOKU (Sudoku), 2026-11-25

Scope: `Assets/Scripts/PocketArcadeApp.ReferenceSudoku.cs` (presentation), `SudokuBoard` in `NumberGameModels.cs` (unchanged).
Labels: **[O]** observed in a recording, **[D]** serialized APK data, **[F]** GameInfo flag, **[I]** inferred, **[?]** unknown.

Evidence used:
- Recording `Screen_Recording_20261124_152114.mp4` 152.4-155.6 s: setup, then an idle start frame only (`specs-20261124/frames/ui-matrix/59_SUDOKU_t154.472s_f03680_gameplay.png`). No cell is selected, no digit placed, no tool used. Interaction behaviour is therefore not observed.
- APK prefab `resources.assets:59_SUDOKU` (tree dump `apk-ui/trees/resources.assets__59_SUDOKU.json`), plus a partial decode of `SudokuController` done for this audit (first 54 of 64 serialized fields, through `colorSchemes`, `extraGiven*`). Static class/field/method names from `analysis-input/reference/batch1-rea-evidence-20261124.json` (names only, no code).

| Aspect | Original (evidence) | Ours before | Status | Change |
|---|---|---|---|---|
| Page colour | `#1DA4EF` camera [D], recorded `#1DA2EF` [O] | `#1DA4EF` | match | none |
| Header | Back, CURRENT STREAK / ALL TIME pills, Restart; no level [O][F hasStreakAsScore] | same | match | none |
| Hearts | 3 hearts [D] (Lives/Hearts/Heart x3), life tint `#B72B24` [D], recorded `#BB2A27` [O] | 3 hearts `#BB2A27` | match | none |
| Lost heart | Empty heart = Heart sprite `#424952` alpha 0x51 [D]; LifeLost star particles [D] | white heart; rising ghost heart | fixed (colour) | lost hearts now `#42495251`; ghost-heart effect kept (independent stand-in for the particle) |
| Board frame/lines | Board bg `#C3D9E7`, frame and box lines `#424952` [D] | same palette | match | none |
| Cell colours | `SudokuController.colorSchemes` [D]: given ink `#424952`, player ink `#017EC3`, wrong ink `#E5352C`; selected `#A5E6FF`, highlighted (row/col/box) `#E3F3FF`, focused (same digit) `#A5E6FF`; wrong cells white, wrong+selected `#FFC5C2`, wrong+highlighted `#FFEEED`, wrong+focused `#FFDCDA` | independent: player `#167ED6`, wrong `#DE3430`, selected `#9CD7FA`, same `#BEE5FB`, wrong cells always pink | fixed | all colours set to the APK values; wrong cells only red ink unless selected/highlighted/focused. Priority selected > focused > highlighted [I] |
| Highlighting rules | CellState isSelected / isHighlighted / isFocused / isWrong [D names] | selected, peers, same digit | match | none |
| Tool row order | Undo, Erase, Notes (On/Off pill), Hint; Fill All Notes hidden [D][O] | same | match | none |
| Tool colours | `SudokuButtons.lightModeScheme` [D]: active = white icon on `#0070AE` disc, inactive = `#8FDFFF` @ 66 % icon on page colour; recorded start: all four inactive [O] | icon `#A0F0FE` at 40-55 % alpha, never a disc | fixed | active: Undo when an undo exists, Erase when the selected square has an entry/notes, Hint when an editable square holding no correct digit is selected [I from `get_EmptyCellSelected`, `SetUndo/SetClear/SetHint`] |
| Notes ON look | `PowerButtonNotes/Active`: disc `#424952`, pencil `#A0F0FF`, label `#5B6B80`, "On" pill `#9FEFFD` text `#414852` [D]; "Off" pill `#424952` [D], text recorded `#9FEFFF` [O] | ON: pill `#A0F0FE`, icon full alpha, label white | fixed | APK Active colours |
| Digit pad | `SudokuNumbers.colorSchemes` [D]: available `#0070AE`/white; unavailable `#14B5F3D7`/`#8FDFFFA8` (= recorded `#17B0F5`/`#64CDFA` over the page [O]); notes mode available `#414852`/`#A0F0FE`, notes unavailable `#1DA4EF80`/`#17B5F3` | always the unavailable look; used digits 30 % | fixed | scheme applied; "available" = an editable square is selected (and empty in notes mode) and the digit is not complete [I] |
| Digit complete | `SudokuNumbers.PlayCompleteParticle`, `Number_N/NumberComplete` rings [D] | none | fixed | the pad key pops and two white rings grow and fade (timing independent) |
| Row/column/box complete | `TryAnimate`, `AnimateRoutine(cells, beginCell, maxDistance)`, `delayBetweenLayers` [D names; value not decodable] | none | fixed | completed units pulse layer by layer from the placed cell, 0.05 s per layer [I timing] |
| Win | `WinAnimation` Spiral/Snake, `delay` 0.02 [D]; shell success screen [I] | diagonal pulse 0.03 s, result after 0.9 s | fixed | spiral pulse 0.02 s per cell, result after 2.0 s; shared `ShowResult(... "NEXT LEVEL")` kept |
| Mistakes | 3 lives; wrong digit stays red [D]; game over overlay `#252830E0` "Ohh, no more lives left." Home / Save me! [D] | same | match | none |
| Save me | rewarded video [D]; offline grants one life | grants one life | match (offline rule) | none |
| Undo / Erase | plain buttons (`Bottone`, no count) [D] | unlimited | match | none |
| Hint count | `PowerButtonHint_Offline` (counted PowerButton) [D]; no badge visible at start [O]; free-hint AB switch `GiveFreeHint`/`hasFreeHint` [D names]; real count [?] | 3 per puzzle, no badge; at 0 toast "No hints left" and no hint | fixed (at 0) | 3 free kept [?]; at 0 the video badge shows and the hint is granted directly (offline rule) |
| Hint action | `Hint`, `GetCellForHint`, `HintRoutine`, `delayHint` [D names] | fills selected/most-constrained cell | unknown | kept |
| Restart | shared strings "Restart game?" / "If you restart now, it will count as a loss and end your current win streak!" / "... count as a loss!" [D loc]; Sudoku has `OnRestartDialogOpen`, `Restart` [D names] | "Restart puzzle?" no streak effect | fixed | APK strings; confirming resets the streak [I]; same puzzle is cleared (kept) |
| Notes helpers | Settings "Help with notes", "Sticky notes" [D]; `RemoveNotesOfValue` [D name] | placing removes peer notes | match (help on) | settings panel not implemented [?] |
| Timer | `#Time` hidden [D] | hidden clock | match | none |
| How to play | 6 pages [F] (TextStep01, 02/02b/02c, 03, 04, 05, 06) [D] | `HowToPlayPages.cs` 6 pages, same text | match | none (02 contains a double space before the line break, as in the APK) |

Not fixable / unknown: number font (APK Figtree Regular) vs ours; exact hint selection; hint count; whether Hint is active only with a selection; number of free hints; dark mode.
