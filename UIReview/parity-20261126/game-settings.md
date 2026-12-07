# Per-game settings popup behind the setup gear (2026-11-26)

Section owner: game-settings agent. Gap matrix items 4, 6-9, 12-15, 18-21 (`games-gap-matrix.md`).

Labels: [O] seen in a recording of the original app, [D] APK data, [F] GameInfo flag, [I] inferred or our own design, [?] unknown.

Evidence used:
- `level1__Main.json` → `Popups/SettingsMiniGame` (`SettingsMiniGamePopupView`, `contentBottomScreenMargin` 10) [D].
- `<id>_SETTINGS` prefabs: the existing dumps for 57, 59, 110, 111, 118, 141, 154 and 158, plus new dumps for 58_SOLITAIRE, 93_FREECELL, 134_SPADES and 115_NUMBERDROP. The new dumps were made with `dump_trees.py` and saved in the scratchpad at `gs/trees/` (not durable) [D].
- `*SettingsUI` field names [D]: Sudoku `notesAssistanceToggle`, `stickyNotesToggle`; Arrows `comboEffectToggle`; Ringsort `colorblindToggle`; NumberSums `miniSumModeUp/DownToggle`, `autoFinishToggle`; Queens `placementModeToggle`, `visualThemeToggle`, `randomPetToggle`, `autoFillToggle`, `colorblindToggle`; Shikaku `liveDragSizeToggle`, `styleSelector`, `replaceOverlappingRectanglesToggle`; DotsBoxes `dotsBoxesToggle`; UnblockMe `useCarsLookToggle`; NumberDrop `autoFallToggle`; Spades `pointsToWinToggle`; Solitaire `cardLookToggle`; Freecell `autoMoveToggle`, `cardLookToggle`.
- `hasMinigameSettings=1` [F] for 57, 58, 59, 93, 110, 111, 115, 118, 134, 141, 154 and 158 (in our catalog).
- No recording shows the popup open. Its layout comes from [D] only.

Units: original canvas units × `SettingsUnit` (2.687 px). Top-anchored items are shifted so the original TitleBar y = 29.6 lands on our gear centre (160·f px), the same offset the setup screen uses.

## Popup shell

| Element | Original (evidence) | Ours before | Status |
|---|---|---|---|
| What the gear opens | The game's own `SettingsMiniGame` popup [D] | App-wide Settings page | **fixed** for the 6 games with a working option. Other gear games still open the app Settings (fallback) |
| Dim | Full-screen `Panel` #000000D0, a JButton [D] | n/a | **fixed**: #000000D0. A tap on the dim closes the popup ([I]: the JButton's action is not decoded) |
| Game band above the dim | `GameBar` is drawn after the dim: poster, game colour and cover, `GameTitle` 22 units white. `GameDescription` and `GameIcon` are inactive [D] | n/a | **fixed**: the setup-screen band layers are repeated above the dim, with the title and no description. The back button and star are covered |
| Close button | `CloseButton` 36.9 units: white `Cerchio_128` disc, two 21.3 × 3.8 bars #CD89AB, at the gear position (−25, −29.6) [D] | n/a | **fixed**: 96·s px white disc at (654.5, 160·f) with two capsule bars at ±45°. `GameSettings.Close` |
| Other title-bar items | TitleBar backgrounds, "Offer" title, BackButton, MiniGameSettings and SettingsButton are inactive [D] | n/a | match (not drawn) |
| Cream panel | `Content` #FFF3DF, 263.4 wide, top 66.1, sized to its contents, bottom margin 10 [D] | n/a | **fixed**. Corner radius 14 units is [I] (Cerchio_1024 slicing scale not decoded) |
| Panel title | "Settings" 19 units #424952, centred at y 98.1 [D] | n/a | **fixed** (`GameSettings.Title`, `Loc.T("Settings")`) |
| Scroll viewport | Starts 42 units below the panel top, 12 above its bottom. Spacer 1 + spacing 16. Cards 16 units apart [D] | n/a | **fixed**. A clamped ScrollRect is used if a short screen needs it |
| Reset Progress card | `#ResetProgress` is inactive [D] | n/a | match (not shown) |
| Card | `MiniGameSettingsElement`: white, 239.6 wide. Title 15 units #935B97, centred 20.6 below the card top [D]. Dark mode: card #232129, text white (`DarkModeToggler`) [D] | n/a | **fixed**. Card radius 12 units is [I] |
| Toggle row | 43.8 units from y 41.1. Description 13 units #424952 at x 8.1, width 159.5. `ButtonToggle` pill centre 202.7 units from the card's left edge. On: pink pill #E5BFD2, check #AD71B2, knob #935B98. Off: #D2D2D2 pill, knob #606060, cross #848484 [D] | n/a | **fixed**. Built with `ReferenceSettingsToggle` (app Settings), then moved to the card layout (button −20.4 px, label re-placed at 13 units) |
| Row separator | `Line` #FEF3DF is active only between rows in Cross Sums [D] | n/a | n/a: no shown card has two rows |
| Option tiles (style) | 100.7 × 103.5, #394C65 (#394D66). Preview of A♥, 9♠, Q♥ (26.3 × 36.6 at scale 1.4) centred 18.3 above the tile centre. Title 11.1 units white, left. Unchecked `BordoCircle` ring #4E6682 (24 units) at (+34.3, −35.6). Selected: #76CA3E outline 3.35 units + green disc with white check [D] | n/a | **fixed**. The preview uses our `CardKitFace` with the existing Modern/Classic art. The outline is a green plate behind the tile [I equivalent] |
| Option pills (Spades) | 100.7 × 24.8 (#374E66), centres −58.2 and +57.6. Title 11 units white, left. Ring at right −12.3; selected disc at right −14.3. `Ring` outline 2 units #76CA3E [D] | n/a | **fixed** |
| Transition | Popup `Transizione`: 0.3 s fade in, 0.2 s fade out (as in our app Settings, [I]) | n/a | **fixed**. Instant when `MotionInstant` |

## Options per game

| Game | Original rows [D] | Shown in our popup | Effect implemented | Key and default |
|---|---|---|---|---|
| 58_SOLITAIRE | Choose your style: Modern / Classic | **yes** | `CardKitClassic` (all CardKit games, existing) | `cards.style.v2`, default Modern (existing) |
| 93_FREECELL | Behaviour: "Automatically move cards to target pile" (11-unit text); Choose your style | **both** | Auto-move read by the Freecell screen (existing hook); card style as above | `freecell.automove.v2` default on (existing); `cards.style.v2` |
| 134_SPADES | Points to win: 250 / 500 | **yes** | `SetReferenceSpadesPointsToWin` (+ Flush). Applies to the next new game. A game in progress keeps its target (existing save rule) | `pref.spades.pointsToWin`, default 250 (existing) |
| 141_ARROWS (Pointers) | Visual Effects: Sparkle trail (`comboEffectToggle`) | **yes** | Off: no sparkles when a pointer leaves the board (`PointerLeave`). [I]: the field name suggests a combo effect. Our only sparkle effect is the exit trail | `pref.pointers.sparkleTrail`, default on (current look; prefab On) |
| 59_SUDOKU | Notes settings: Help with notes, Sticky notes | **Help with notes only** | On = placing a digit removes it from peers' notes (existing `PlaceDigit`). Off = `SetCell` only (the cell's own notes are cleared). Meaning is [I] from `notesAssistanceToggle` | `pref.sudoku.helpWithNotes`, default on (current behaviour) |
| 158_SHIKAKU | Game Assistance: Show size while drawing, Draw over rectangles; Choose your style: Classic / Colorful | **Draw over rectangles only** | Off: a drag that covers an existing rectangle is refused, and the preview hides. Hints and the test hook `_shikakuTry` are unaffected. Off behaviour is [I] (`replaceOverlappingRectanglesToggle`) | `pref.shikaku.drawOver`, default on (recorded replace behaviour) |

### Omitted rows (original has them, effect not implemented)

| Game | Row | Why omitted |
|---|---|---|
| 59_SUDOKU | Sticky notes | Behaviour [?] (`stickyNotesToggle`; no recording) |
| 158_SHIKAKU | Show size while drawing | Our screen has no live size label. It would be a new UI element whose look is [?] |
| 158_SHIKAKU | Classic / Colorful style | Only the preview colours are in the prefab (Classic #E96073/#419FD1/#FD9580 on #FEF2E1; Colorful #FFCB21/#19B24D/#F1569D on #2E2854). The in-game Colorful palette is not decoded |
| 118_RINGSORT | Game Assistance: Colorblind mode | The original swaps in a separate `nutColorBlindPrefab` with `colorblindIcon`, and `colorBlindModeShowOnlyOne=1` [D]. Our nuts already show the recorded embossed symbols. Matching the toggle would need the colorblind nut prefab decoded |
| 111_NUMBERSUMS | Notes counter: Count Up / Count Down; Auto Finish: Automatic | Notes counter meaning [?]. Auto-finish is `NumberSumsPuzzle.AutoCompleteEnabled`, a read-only field set by difficulty in `GameModels.cs`, which this section may not edit |
| 57_DOTSBOXES | Choose the rule: Auto complete boxes | Behaviour [?] (`dotsBoxesToggle`, `DotsBoxesAutoplay 0.2 s`) |
| 110_UNBLOCKME (Escape) | Choose your style: Traffic / Classic | Our Escape has only the Traffic (cars) look. The Classic wooden-block skin is not built |
| 154_QUEENS (Petdoku) | Placement Mode (Double tap / Long press), Pet (Theme A/B, Random pet), Auto Fill, Colorblind mode | Long press needs new hold detection in the drag input. Pet themes need the Dog/Pig art and rules. Auto Fill and Colorblind are [?] |
| 115_NUMBERDROP | Game Mode: Blocks fall automatically | Needs a timed auto-fall mode (M). Fall speed and default are [?] |

## Gear flags (`PocketArcadeApp.SetupScreenData.cs`, Gear argument only)

| Game | Before | After | Reason |
|---|---|---|---|
| 58_SOLITAIRE | false | **true** | [F]=1 + `_SETTINGS` [D]; popup has a working option |
| 93_FREECELL | false | **true** | [F]=1 + [D]; 2 working options |
| 134_SPADES | false | **true** | [F]=1 + [D]; working option |
| 99_WATERSORT | false | **true** | Gear visible in the recording [O] (gap matrix X6 / item 6). What it opens is [?], so it falls back to the app Settings |
| 115_NUMBERDROP | true | **false** | [F]=1, but no option is implemented (auto-fall omitted) and no recording shows its gear. Lead's rule: false |
| 141_ARROWS, 59_SUDOKU, 158_SHIKAKU | true | true | [O] gear + working option → popup |
| 118_RINGSORT, 111_NUMBERSUMS, 57_DOTSBOXES, 110_UNBLOCKME, 154_QUEENS | true | true (unchanged) | Gear observed [O]. No implemented option yet → still opens the app Settings. Kept because [O] wins over hiding a recorded gear |
| 125_AMAZE, 108_FILL, 108_FILL2 | true | true (unchanged) | Gear observed [O]. Contents [?] → app Settings |
| 1_PINGPONG, 105_DARTS | false | false | Already fixed by another agent ([F]=0) |

Stale evidence strings, not edited because only the Gear argument was in scope: Water Sort says "O 4 tiers, no gear", and Spades says "original gear (Points to win) not wired yet". The lead may want to update both.

## Code changes

- NEW `Assets/Scripts/PocketArcadeApp.ReferenceGameSettings.cs`:
  - `ShowReferenceGameSettings(PlayableGame)`, `HasReferenceGameSettings(id)`, `GameSettingOn(key)` and `ShikakuDrawAllowed(...)`.
  - New keys `pref.pointers.sparkleTrail`, `pref.sudoku.helpWithNotes` and `pref.shikaku.drawOver`. They are SaveStore ints, default 1.
  - Log line: `ReferenceGameSettings open id=<id> <option>=<state>...` / `ReferenceGameSettings close id=<id>`.
- `PocketArcadeApp.ReferenceLobby.cs`: in the gear action only, `if (HasReferenceGameSettings(id)) { ShowReferenceGameSettings(game); return; }` comes before the existing `ShowSettings()` fallback.
- `PocketArcadeApp.ReferencePointers.cs` (`PointerLeave`): the sparkle loop is gated by the setting.
- `PocketArcadeApp.ReferenceSudoku.cs` (`place`): `PlaceDigit` or `SetCell`, chosen by the setting.
- `PocketArcadeApp.ReferenceShikaku.cs` (drag release): checks `ShikakuDrawAllowed` before `commit`.
- `PocketArcadeApp.SetupScreenData.cs`: the five Gear arguments in the table above. CRLF endings are kept.

No original code was copied, no assets were imported, and no saves or models changed.

## UI names for tests

- `GameSettings.Popup` (overlay root), `GameSettings.Dim`, `GameSettings.Band`, `GameSettings.GameTitle`, `GameSettings.Close`, `GameSettings.Panel`, `GameSettings.Title`, `GameSettings.Viewport` / `GameSettings.Content`.
- Toggles: `GameSettings.AutoMove`, `GameSettings.SparkleTrail`, `GameSettings.HelpWithNotes`, `GameSettings.DrawOver`. Each label is `<name>.Label`. The visual child is named `On` or `Off`, as in app Settings.
- Choices: `GameSettings.CardStyle.Modern` / `.Classic`, `GameSettings.PointsToWin.250` / `.500`. The selected one has a `<name>.Selected` outline sibling.

Required test updates (files owned by others):
- `Tests/Test-SetupWeb.cjs` / `Assets/Editor/VerifyPocketArcade.cs`: for 58, 93, 134, 141, 59 and 158, clicking `Lobby.Settings` now shows `GameSettings.Popup` instead of the Settings page. Close it with `GameSettings.Close`, or Back, which restores the lobby's Back.
- The gear now exists for Water Sort, Solitaire, Freecell and Spades. It no longer exists for Number Merge.
- The `ReferenceLobby ... gear=` log value changes for those five games.

## UI/UX checklist (ui-ux-pro-max; the original wins on looks)

- Touch targets: close 96 px; toggle hit area 268 × 134 px; style tiles 270 × 278 px; Spades pills 270 × 67 px. All are at least 44 px.
- Contrast:
  - #424952 on white: about 9.4:1.
  - #935B97 titles on white: about 5.5:1.
  - White on #394C65 / #374E66: about 9:1.
  - Dark mode: white on #232129.
- Feedback: every control uses the shared Button (press scale + tap sound). The state change shows immediately: the popup rebuilds without animation.
- Motion: 0.3 s fade in, 0.2 s fade out. No motion under `MotionInstant` or Reduce motion.
- Dismissal: close button, tap on the dim, or the Back key.

## Test notes

- `Tests/Compile-WithoutEditor.ps1`: PASS, with no warnings in the changed files.
- `Tests/check-module-inventory.cjs`: PASS.
- Unity, Test-UnityUI and builds were not run (brief). Not visually captured.
