# 110_UNBLOCKME — Escape: original in-game UI evidence

Static evidence from the packaged Unity data (`analysis-input/reference/resources/data.unity3d`), decoded read-only with UnityPy + il2cpp-generated type trees. Labels: **[D]** direct serialized object, **[F]** GameInfo flag (static), **[R]** observed in a user recording/spec, **[I]** inferred, **[?]** unknown. Text values are prefab defaults; runtime code can change them. Machine-readable detail: `per-game-ui.json` → `110_UNBLOCKME`.

## Summary

| Aspect | Finding |
|---|---|
| Header controls | Shell TopBar: back = white circle (36.9u) top-left with 2-bar chevron; restart = white circle top-right with RestartIcon; icons tinted #CE8AAA in light mode via DarkModeToggler [D shell]; level-based [F] |
| Level label | 'Level N' [F/I] |
| Bottom controls | Undo left (x-337,y340) + Hint right (x337,y340) [D] |
| Lives / score / timer | none |
| Background / theme | camera #2A313A [D] |
| Completion | NextLevelTransition [D] |
| Failure | none |
| Tutorial / how-to-play | _TUTORIAL: Block and Car variants, 5 steps each [D] |
| Notable per-game UI | settings style Traffic (cars/trucks) vs Classic [D] |
| Evidence strength | direct object |

## Source objects

- Prefab root `110_UNBLOCKME`: `resources.assets` transform path_id 88794, GameObject path_id 45195, 412 nodes. Root components: `JungleFrog.Games.UnblockMe.UnblockMeController`, `JungleFrog.MichaelShared.SwipeDetector`.
- `110_UNBLOCKME_TUTORIAL`: `resources.assets` transform 88799, 156 nodes.
- `110_UNBLOCKME_SETTINGS`: `resources.assets` transform 196805, 35 nodes.
- GameInfo `110_UNBLOCKME`: `sharedassets1.assets` path_id 200 (see `catalog-gameinfo-config.json`).
- Camera `110_UNBLOCKME/Camera` (path_id 104827): clear colour `#2A313AFF`, orthographic size 6.9. Camera clear colour can be covered by scene/UI backgrounds [D].

## GameInfo UI flags [F]

`gameColor=#A95A3F`, `isLevelBased=1`, `isTwoPlayer=0`, `hasTwoPlayerScore=0`, `hasSinglePlayerScoreWithHighScore=0`, `hasStreakAsScore=0`, `hasLanguage=0`, `hasStatistics=0`, `hasMinigameSettings=1`, `hasTutorial=1`, `tutorialIsPaged=1`, `tutorialNumPages=5`, `tutorialRunsInGame=0`, `closeNeedsConfirmation=0`, `forceShowPlayAgainInGameOver=0`, `supportsProgressReset=1`, `pvpScorePosition=2`, `pvpExitPosition=0`, `disableDifficultySelect=0`, `hideScoreFromTop=0`, `forceDarkMode=0`

Shared in-game shell (level1 `Game`, see `summary.md`) supplies back/restart/settings buttons, the `Level N` label, score/streak panels, turn indicators and the generic end screens; which pieces show is decided at runtime from these flags [I].

## Prefab hierarchy (depth ≤ 3; `#` = inactive by default) [D]

```
110_UNBLOCKME
  Camera
  Canvas
    Popups
      NextLevel
    PowerButtonUndo
      Available
      #Locked
      ClickableArea
    PowerButtonHint
      Available
      #Locked
      ClickableArea
    DebugInfoText
```

## Text objects (TextMeshPro) [D]

| Path | Text | Size | Colour | Active | GameObject |
|---|---|---|---|---|---|
| `Canvas/Popups/NextLevel/EveryLevel/Title` | next puzzle | 122.37 | `#FFB600FF` | yes | 78747 |
| `Canvas/Popups/NextLevel/Every10s/Title` | next puzzle | 122.37 | `#E92BC6FF` | yes | 53308 |
| `Canvas/PowerButtonUndo/Available/Label` | Undo | 50.0 | `#FFBF2FFF` | no | 73447 |
| `Canvas/PowerButtonHint/Available/Label` | Hint | 36.0 | `#FFBF2FFF` | no | 11562 |

## Buttons and power-ups [D]

| Path | Kind | Rect (canvas units) | Icons | Labels | Active |
|---|---|---|---|---|---|
| `nvas/Popups/NextLevel/EndScreenButtons/ButtonsBar/ButtonHome` | Bottone | anchor [0.0, 1.0]-[0.0, 1.0] pos [60.0, -26.0] size [45.0, 45.0] | Home | Play Again | yes |
| `/Popups/NextLevel/EndScreenButtons/ButtonsBar/ButtonContinue` | Bottone | anchor [0.0, 1.0]-[0.0, 1.0] pos [167.1, -26.0] size [145.3, 45.0] |  | Play Again | yes |
| `Canvas/PowerButtonUndo` | JButton,PowerButton | anchor [0.5, 0.0]-[0.5, 0.0] pos [-337.0, 340.0] size [100.0, 100.0] scale [0.6, 0.6] | PowerButtonFrame, Undo | Undo | yes |
| `Canvas/PowerButtonHint` | JButton,PowerButton | anchor [0.5, 0.0]-[0.5, 0.0] pos [337.0, 340.0] size [100.0, 100.0] scale [0.6, 0.6] | PowerButtonFrame, Hint | Hint | yes |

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

- `MiniGameSettingsElement/Title`: “Choose your style” (15.0, `#935B97FF`)
- `MiniGameSettingsElement/Options/Option1/Title`: “Traffic” (11.1, `#FFFFFFFF`)
- `MiniGameSettingsElement/Options/Option2/Title`: “Classic” (11.1, `#FFFFFFFF`)

## Tutorial pages (_TUTORIAL prefab) [D]

- `TextStep01Block`: The goal of the game is to get the red block off the board.
- `TextStep02Block`: Horizontal blocks can only move in the horizontal direction.
- `TextStep03Block`: Vertical blocks can only move in the vertical direction.
- `TextStep04Block`: Move all the necessary blocks to unlock the path for the red block.
- `TextStep05Block`: Use a hint if you are stuck.
- `TextStep01Car`: The goal of the game is to get the red car off the board.
- `TextStep02Car`: Horizontal cars can only move in the horizontal direction.
- `TextStep03Car`: Vertical cars can only move in the vertical direction.
- `TextStep04Car`: Move all the necessary cars to unlock the path for the red car.
- `TextStep05Car`: Use a hint if you are stuck.

## UI sprites referenced (name, source rect px, uses) [D]

`Alone` 256×256 ×7 (path_id 50), `BUS_01` 256×768 ×4 (path_id 5867), `BackgroundCrown` 112×74 ×1 (path_id 43), `BordoCircle` 278×278 ×4 (path_id 69), `BordoRounded` 256×256 ×2 (path_id 72), `CAR_01` 256×512 ×4 (path_id 5859), `CAR_02` 256×512 ×6 (path_id 5943), `Cerchio_1024` 1024×1024 ×111 (path_id 25), `Cerchio_1024_Bucato` 1024×1024 ×1 (path_id 60), `Cerchio_128` 128×128 ×62 (path_id 67), `DirectionArrow` 170×105 ×21 (path_id 6025), `Hint` 218×218 ×3 (path_id 5893), `Home` 151×135 ×1 (path_id 46), `Mano` 302×458 ×1 (path_id 5929), `NextStep` 185×146 ×4 (path_id 47), `PowerButtonFrame` 216×216 ×2 (path_id 5955), `Star2` 118×118 ×3 (path_id 5898), `Stats` 111×125 ×1 (path_id 24), `TRUCK_04` 256×512 ×4 (path_id 5845), `TRUCK_06` 256×768 ×4 (path_id 5964), `TokenValueBackground` 98×98 ×2 (path_id 6010), `TokenValueFreeBackground` 51×98 ×2 (path_id 57), `Undo` 218×218 ×2 (path_id 5905), `UnlockIcon` 313×378 ×2 (path_id 40), `WatchAdIcon` 358×397 ×4 (path_id 58), `loader` 500×500 ×4 (path_id 6037)

Exported reference PNGs (decoded, for viewing only): `sprites/110_UNBLOCKME/BUS_01__5867.png`, `sprites/110_UNBLOCKME/CAR_01__5859.png`, `sprites/110_UNBLOCKME/CAR_02__5943.png`, `sprites/110_UNBLOCKME/DirectionArrow__6025.png`, `sprites/110_UNBLOCKME/TRUCK_04__5845.png`, `sprites/110_UNBLOCKME/TRUCK_06__5964.png`. Shared icons are in `sprites/_shared/` (see `sprites/contact-sheet.png`).

## Limits

- Serialized declarations only: runtime layout, colours set by code, dark-mode switching and animation timing are not established by this pass.
- Canvas units depend on each prefab's CanvasScaler; convert with care (recording specs give pixel measurements).
- No original code was decompiled or copied; sprite PNGs are re-encoded decoded pixels for visual reference only, redistribution rights not established.
