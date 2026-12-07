# 111_NUMBERSUMS — Cross Sums: original in-game UI evidence

Static evidence from the packaged Unity data (`analysis-input/reference/resources/data.unity3d`), decoded read-only with UnityPy + il2cpp-generated type trees. Labels: **[D]** direct serialized object, **[F]** GameInfo flag (static), **[R]** observed in a user recording/spec, **[I]** inferred, **[?]** unknown. Text values are prefab defaults; runtime code can change them. Machine-readable detail: `per-game-ui.json` → `111_NUMBERSUMS`.

## Summary

| Aspect | Finding |
|---|---|
| Header controls | Shell TopBar: back = white circle (36.9u) top-left with 2-bar chevron; restart = white circle top-right with RestartIcon; icons tinted #CE8AAA in light mode via DarkModeToggler [D shell]; level-based [F] |
| Level label | 'Level N' [F/I] |
| Bottom controls | GameToggle centre (Erase vs PencilCircle 'confirm'; handle slides) + Hint right (x337) [D] |
| Lives / score / timer | 3 hearts (LivesController, world-space Heart sprites) [D] |
| Background / theme | camera #F7E6DB (peach) [D] |
| Completion | own LevelComplete popup 'Level complete!' (119.6, #075887) on light cover #E1F2F3C5 with white glows; NextLevel also present [D] |
| Failure | hearts gone -> shell fail/extra-life [I] |
| Tutorial / how-to-play | _TUTORIAL prefab 5 steps [D] |
| Notable per-game UI | row/column highlight frames; settings: Notes counter (Count Up/Down), Auto Finish [D] |
| Evidence strength | direct object |

## Source objects

- Prefab root `111_NUMBERSUMS`: `resources.assets` transform path_id 88793, GameObject path_id 45194, 401 nodes. Root components: `JungleFrog.MichaelShared.DarkModeToggler`, `JungleFrog.Games.NumberSums.NumberSumsController`.
- `111_NUMBERSUMS_TUTORIAL`: `resources.assets` transform 88784, 206 nodes.
- `111_NUMBERSUMS_SETTINGS`: `resources.assets` transform 224396, 49 nodes.
- GameInfo `111_NUMBERSUMS`: `sharedassets1.assets` path_id 201 (see `catalog-gameinfo-config.json`).
- Camera `111_NUMBERSUMS/Camera` (path_id 104826): clear colour `#F7E6DBFF`, orthographic size 6.82. Camera clear colour can be covered by scene/UI backgrounds [D].

## GameInfo UI flags [F]

`gameColor=#02C1EF`, `isLevelBased=1`, `isTwoPlayer=0`, `hasTwoPlayerScore=0`, `hasSinglePlayerScoreWithHighScore=0`, `hasStreakAsScore=0`, `hasLanguage=0`, `hasStatistics=0`, `hasMinigameSettings=1`, `hasTutorial=1`, `tutorialIsPaged=1`, `tutorialNumPages=5`, `tutorialRunsInGame=0`, `closeNeedsConfirmation=0`, `forceShowPlayAgainInGameOver=1`, `supportsProgressReset=1`, `pvpScorePosition=2`, `pvpExitPosition=0`, `disableDifficultySelect=0`, `hideScoreFromTop=0`, `forceDarkMode=0`

Shared in-game shell (level1 `Game`, see `summary.md`) supplies back/restart/settings buttons, the `Level N` label, score/streak panels, turn indicators and the generic end screens; which pieces show is decided at runtime from these flags [I].

## Prefab hierarchy (depth ≤ 3; `#` = inactive by default) [D]

```
111_NUMBERSUMS
  Camera
  Canvas
    Popups
      #LevelComplete
    PowerButtonHint
      Available
      #Locked
      ClickableArea
    GameToggle
      Background
      Handle
      Icon1
      Icon2
    #ToggleHint
      Handle
      HandHolder
    #NextLevel
      #Old
      #EveryLevel
      #Every10s
      #Every100s
      #Every1000s
      #Wisdom
      #EndScreenButtons
  LivesController
    Hearth 0
      FullHearth 0
      #EmptyHearth 0
      #LifeLost 0
    Hearth 1
      FullHearth 1
      #EmptyHearth 1
      #LifeLost 1
    Hearth 2
      FullHearth 2
      #EmptyHearth 2
      #LifeLost 2
  NumberCellsHolder
  RowHighlighFrame
    #Stroke
  ColHighlighFrame
    #Stroke
  #DebugInfoText
```

## Text objects (TextMeshPro) [D]

| Path | Text | Size | Colour | Active | GameObject |
|---|---|---|---|---|---|
| `Canvas/Popups/LevelComplete/Title` | Level complete! | 119.6 | `#075887FF` | yes | 78977 |
| `Canvas/PowerButtonHint/Available/Label` | Hint | 36.0 | `#FFBF2FFF` | no | 11561 |
| `Canvas/NextLevel/EveryLevel/Title` | next puzzle | 122.37 | `#FFB600FF` | yes | 37787 |
| `Canvas/NextLevel/Every10s/Title` | next puzzle | 122.37 | `#E92BC6FF` | yes | 12054 |
| `DebugInfoText` | Sample text | 275.0 | `#D95A00FF` | no | 28074 |

## Buttons and power-ups [D]

| Path | Kind | Rect (canvas units) | Icons | Labels | Active |
|---|---|---|---|---|---|
| `Canvas/PowerButtonHint` | JButton,PowerButton | anchor [0.5, 0.5]-[0.5, 0.5] pos [337.0, -583.0] size [100.0, 100.0] scale [0.6, 0.6] | PowerButtonFrame, Hint | Hint | yes |
| `Canvas/NextLevel/EndScreenButtons/ButtonsBar/ButtonHome` | Bottone | anchor [0.0, 1.0]-[0.0, 1.0] pos [60.0, -26.0] size [45.0, 45.0] | Home | Play Again | yes |
| `Canvas/NextLevel/EndScreenButtons/ButtonsBar/ButtonContinue` | Bottone | anchor [0.0, 1.0]-[0.0, 1.0] pos [167.1, -26.0] size [145.3, 45.0] |  | Play Again | yes |

## Level-complete transition (NextLevelTransition / NextLevelElement) [D]

| Variant | Cover | Glow | Title default | Title colour | Size |
|---|---|---|---|---|---|
| Old | `#594064C5` | Alone `#1E172ED9` |  | `#FFBF2FFF` | 122.37 |
| EveryLevel | `#594064C5` | Alone `#37275ED9` | next puzzle | `#FFB600FF` | 122.37 |
| Every10s | `#594064C5` | Alone `#4B1F54D9` | next puzzle | `#E92BC6FF` | 122.37 |
| Every100s | `#406164C5` | Alone `#1C3C36D9` | next puzzle | `#2BE98FFF` | 122.37 |
| Every1000s | `#644046C5` | Alone `#4B2D3DFF` | Level 1000 | `#9BE92BFF` | 122.37 |

Variant selection (every level / every 10th / 100th / 1000th, `Old`, `Wisdom`) is inferred from object names; the runtime praise word replaces the default title (observed: AWESOME!, OUTSTANDING!, CONGRATS!, AMAZING!) [D names, R words, I selection].

## Game settings panel (_SETTINGS prefab) [D]

- `MiniGameSettingsElement/Title`: “Notes counter” (15.0, `#935B97FF`)
- (hidden) `MiniGameSettingsElement/Description`: “Count Up” (14.0, `#424952FF`)
- `MiniGameSettingsElement/ToggleElement/Description`: “Count Up” (13.0, `#424952FF`)
- `MiniGameSettingsElement/ToggleElement (1)/Description`: “Count Down” (13.0, `#424952FF`)
- `MiniGameSettingsElement/Title`: “Auto Finish” (15.0, `#935B97FF`)
- (hidden) `MiniGameSettingsElement/Description`: “Automatic” (14.0, `#424952FF`)
- `MiniGameSettingsElement/ToggleElement/Description`: “Automatic” (13.0, `#424952FF`)

## Tutorial pages (_TUTORIAL prefab) [D]

- `TextStep01`: Remove numbers from the grid, so the numbers left in each row and column add up to the corresponding target numbers on the top and left
- `TextStep02`: You begin in 'erase' mode, but when you are sure a number is needed to make the sum, change to 'Confirm' mode to circle it
- `TextStep03`: Only Confirm numbers you are sure of, and delete numbers that cannot fit. Leave different possible combinations for later
- `TextStep04`: Tap to swap between Erase and Confirm modes as you like
- `TextStep05`: Erase or Confirm every number on the grid to complete the puzzle. Think hard, you never need to guess

## UI sprites referenced (name, source rect px, uses) [D]

`Alone` 256×256 ×8 (path_id 50), `BackgroundCrown` 112×74 ×1 (path_id 43), `BordoCircle` 278×278 ×17 (path_id 69), `BordoRounded` 256×256 ×1 (path_id 72), `Cerchio_1024` 1024×1024 ×106 (path_id 25), `Cerchio_128` 128×128 ×87 (path_id 67), `Cerchio_128` 128×128 ×16 (path_id 34), `Cerchio_128_Bucato` 128×128 ×2 (path_id 54), `Erase` 218×218 ×5 (path_id 5900), `Heart` 155×145 ×6 (path_id 5801), `Hint` 218×218 ×2 (path_id 5893), `Home` 151×135 ×1 (path_id 46), `Mano` 302×458 ×2 (path_id 5929), `NextStep` 185×146 ×2 (path_id 47), `PencilCircle` 218×218 ×2 (path_id 5904), `PowerButtonFrame` 216×216 ×1 (path_id 5955), `Settings` 178×188 ×1 (path_id 30), `Star2` 118×118 ×3 (path_id 5898), `Stats` 111×125 ×1 (path_id 24), `TokenValueBackground` 98×98 ×1 (path_id 6010), `TokenValueFreeBackground` 51×98 ×1 (path_id 57), `UnlockIcon` 313×378 ×1 (path_id 40), `WatchAdIcon` 358×397 ×3 (path_id 58), `loader` 500×500 ×2 (path_id 6037)

Exported reference PNGs (decoded, for viewing only): `sprites/111_NUMBERSUMS/Erase__5900.png`, `sprites/111_NUMBERSUMS/PencilCircle__5904.png`. Shared icons are in `sprites/_shared/` (see `sprites/contact-sheet.png`).

## Limits

- Serialized declarations only: runtime layout, colours set by code, dark-mode switching and animation timing are not established by this pass.
- Canvas units depend on each prefab's CanvasScaler; convert with care (recording specs give pixel measurements).
- No original code was decompiled or copied; sprite PNGs are re-encoded decoded pixels for visual reference only, redistribution rights not established.
