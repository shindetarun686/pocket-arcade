# 108_FILL — Block Fill: original in-game UI evidence

Static evidence from the packaged Unity data (`analysis-input/reference/resources/data.unity3d`), decoded read-only with UnityPy + il2cpp-generated type trees. Labels: **[D]** direct serialized object, **[F]** GameInfo flag (static), **[R]** observed in a user recording/spec, **[I]** inferred, **[?]** unknown. Text values are prefab defaults; runtime code can change them. Machine-readable detail: `per-game-ui.json` → `108_FILL`.

## Summary

| Aspect | Finding |
|---|---|
| Header controls | Shell TopBar: back = white circle (36.9u) top-left with 2-bar chevron; restart = white circle top-right with RestartIcon; icons tinted #CE8AAA in light mode via DarkModeToggler [D shell]; level-based [F] |
| Level label | 'Level N' [F/I] |
| Bottom controls | pink Hint PowerButton right (x337,y260) [D] |
| Lives / score / timer | none |
| Background / theme | camera #2A313A [D] |
| Completion | NextLevelTransition [D] |
| Failure | none |
| Tutorial / how-to-play | _TUTORIAL 4 steps [D] |
| Notable per-game UI | StarCollect sprites on tiles [D] |
| Evidence strength | direct object |

## Source objects

- Prefab root `108_FILL`: `resources.assets` transform path_id 88896, GameObject path_id 45388, 520 nodes. Root components: `JungleFrog.Games.Fill.FillSequencer`, `JungleFrog.Games.Fill.FillController`, `JungleFrog.MichaelShared.DarkModeToggler`.
- `108_FILL_TUTORIAL`: `resources.assets` transform 88785, 200 nodes.
- `108_FILL_SETTINGS`: not present in the bundle.
- GameInfo `108_FILL`: `sharedassets1.assets` path_id 196 (see `catalog-gameinfo-config.json`).
- Camera `108_FILL/Camera` (path_id 104830): clear colour `#2A313AFF`, orthographic size 5.41. Camera clear colour can be covered by scene/UI backgrounds [D].

## GameInfo UI flags [F]

`gameColor=#2C3337`, `isLevelBased=1`, `isTwoPlayer=0`, `hasTwoPlayerScore=0`, `hasSinglePlayerScoreWithHighScore=0`, `hasStreakAsScore=0`, `hasLanguage=0`, `hasStatistics=0`, `hasMinigameSettings=0`, `hasTutorial=1`, `tutorialIsPaged=1`, `tutorialNumPages=3`, `tutorialRunsInGame=0`, `closeNeedsConfirmation=0`, `forceShowPlayAgainInGameOver=0`, `supportsProgressReset=1`, `pvpScorePosition=2`, `pvpExitPosition=0`, `disableDifficultySelect=0`, `hideScoreFromTop=0`, `forceDarkMode=0`

Shared in-game shell (level1 `Game`, see `summary.md`) supplies back/restart/settings buttons, the `Level N` label, score/streak panels, turn indicators and the generic end screens; which pieces show is decided at runtime from these flags [I].

## Prefab hierarchy (depth ≤ 3; `#` = inactive by default) [D]

```
108_FILL
  Camera
  Oscillator Sounds
  Canvas
    Popups
      #NextLevel
    FlowGrid
      Row
      Row (1)
      Row (2)
      Row (3)
      Row (4)
    UILineRenderer
    #DebugInfoText
    PowerButtonHint
      Available
      #Locked
      ClickableArea
    #HintButton
      Text (TMP)
    #Test
      Image
    #FingerCircle
    LineRenderers
      UILineRenderer (1)
      UILineRenderer (2)
      UILineRenderer (3)
      UILineRenderer (4)
      UILineRenderer (5)
      HintLineRenderer
```

## Text objects (TextMeshPro) [D]

| Path | Text | Size | Colour | Active | GameObject |
|---|---|---|---|---|---|
| `Canvas/Popups/NextLevel/EveryLevel/Title` | next puzzle | 122.37 | `#FFB600FF` | yes | 30895 |
| `Canvas/Popups/NextLevel/Every10s/Title` | next puzzle | 122.37 | `#E92BC6FF` | yes | 24563 |
| `Canvas/PowerButtonHint/Available/Label` | Hint | 36.0 | `#FFBF2FFF` | no | 56237 |
| `Canvas/HintButton/Text (TMP)` | HINT | 28.0 | `#323232FF` | yes | 65362 |

## Buttons and power-ups [D]

| Path | Kind | Rect (canvas units) | Icons | Labels | Active |
|---|---|---|---|---|---|
| `nvas/Popups/NextLevel/EndScreenButtons/ButtonsBar/ButtonHome` | Bottone | anchor [0.0, 1.0]-[0.0, 1.0] pos [60.0, -26.0] size [45.0, 45.0] | Home | Play Again | yes |
| `/Popups/NextLevel/EndScreenButtons/ButtonsBar/ButtonContinue` | Bottone | anchor [0.0, 1.0]-[0.0, 1.0] pos [167.1, -26.0] size [145.3, 45.0] |  | Play Again | yes |
| `Canvas/PowerButtonHint` | JButton,PowerButton | anchor [0.5, 0.0]-[0.5, 0.0] pos [337.0, 260.0] size [100.0, 100.0] scale [0.6, 0.6] | PowerButtonFrame, Hint | Hint | yes |
| `Canvas/HintButton` | Button | anchor [1.0, 0.0]-[1.0, 0.0] pos [-100.0, 50.0] size [160.0, 50.0] | UISprite | HINT | no |

## Level-complete transition (NextLevelTransition / NextLevelElement) [D]

| Variant | Cover | Glow | Title default | Title colour | Size |
|---|---|---|---|---|---|
| Old | `#594064C5` | Alone `#1E172ED9` |  | `#FFBF2FFF` | 122.37 |
| EveryLevel | `#594064C5` | Alone `#37275ED9` | next puzzle | `#FFB600FF` | 122.37 |
| Every10s | `#594064C5` | Alone `#4B1F54D9` | next puzzle | `#E92BC6FF` | 122.37 |
| Every100s | `#406164C5` | Alone `#1C3C36D9` | next puzzle | `#2BE98FFF` | 122.37 |
| Every1000s | `#644046C5` | Alone `#4B2D3DFF` | Level 1000 | `#9BE92BFF` | 122.37 |

Variant selection (every level / every 10th / 100th / 1000th, `Old`, `Wisdom`) is inferred from object names; the runtime praise word replaces the default title (observed: AWESOME!, OUTSTANDING!, CONGRATS!, AMAZING!) [D names, R words, I selection].

## Tutorial pages (_TUTORIAL prefab) [D]

- `TextStep01`: Tap on the dot and drag your finger to draw a line that fills all blocks of the puzzle, without going over previously filled blocks.
- `TextStep02`: You can tap the Hint button for a suggestion on the next move
- `TextStep03`: If you want to start over, tap the start square to clear the grid and restart the level
- `TextStep04`: Fill all the squares to complete the level

## UI sprites referenced (name, source rect px, uses) [D]

`Alone` 256×256 ×7 (path_id 50), `BackgroundCrown` 112×74 ×1 (path_id 43), `BordoCircle` 278×278 ×1 (path_id 69), `Cerchio_1024` 1024×1024 ×303 (path_id 25), `Cerchio_128` 128×128 ×38 (path_id 67), `Hint` 218×218 ×3 (path_id 5893), `Home` 151×135 ×1 (path_id 46), `Mano` 302×458 ×1 (path_id 5929), `PowerButtonFrame` 216×216 ×1 (path_id 5955), `Star2` 118×118 ×3 (path_id 5898), `StarCollect` 113×108 ×25 (path_id 5820), `StarRotation` 234×223 ×35 (path_id 26), `Stats` 111×125 ×1 (path_id 24), `TokenValueBackground` 98×98 ×1 (path_id 6010), `TokenValueFreeBackground` 51×98 ×1 (path_id 57), `UISprite` 32×32 ×1 (path_id 5794), `UnlockIcon` 313×378 ×1 (path_id 40), `WatchAdIcon` 358×397 ×3 (path_id 58), `loader` 500×500 ×2 (path_id 6037)

Exported reference PNGs (decoded, for viewing only): `sprites/108_FILL/StarCollect__5820.png`, `sprites/108_FILL/StarRotation__26.png`. Shared icons are in `sprites/_shared/` (see `sprites/contact-sheet.png`).

## Limits

- Serialized declarations only: runtime layout, colours set by code, dark-mode switching and animation timing are not established by this pass.
- Canvas units depend on each prefab's CanvasScaler; convert with care (recording specs give pixel measurements).
- No original code was decompiled or copied; sprite PNGs are re-encoded decoded pixels for visual reference only, redistribution rights not established.
