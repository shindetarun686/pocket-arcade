# 92_FLOW — Color Connect: original in-game UI evidence

Static evidence from the packaged Unity data (`analysis-input/reference/resources/data.unity3d`), decoded read-only with UnityPy + il2cpp-generated type trees. Labels: **[D]** direct serialized object, **[F]** GameInfo flag (static), **[R]** observed in a user recording/spec, **[I]** inferred, **[?]** unknown. Text values are prefab defaults; runtime code can change them. Machine-readable detail: `per-game-ui.json` → `92_FLOW`.

## Summary

| Aspect | Finding |
|---|---|
| Header controls | Shell TopBar: back = white circle (36.9u) top-left with 2-bar chevron; restart = white circle top-right with RestartIcon; icons tinted #CE8AAA in light mode via DarkModeToggler [D shell]; level-based [F] |
| Level label | 'Level N' [F/I] |
| Bottom controls | Reshuffle/Broom PowerButton left (x-337,y260) + Hint right (x337,y260) [D] |
| Lives / score / timer | none |
| Background / theme | camera #2A313A [D] |
| Completion | NextLevelTransition [D] |
| Failure | none [I] |
| Tutorial / how-to-play | _TUTORIAL (not paged) 3 texts [D] |
| Notable per-game UI | 5x5 FlowGrid, UILineRenderer paths [D] |
| Evidence strength | direct object |

## Source objects

- Prefab root `92_FLOW`: `resources.assets` transform path_id 88781, GameObject path_id 45182, 519 nodes. Root components: `JungleFrog.Games.Flow.FlowSequencer`, `JungleFrog.Games.Flow.Flow`.
- `92_FLOW_TUTORIAL`: `resources.assets` transform 98778, 113 nodes.
- `92_FLOW_SETTINGS`: not present in the bundle.
- GameInfo `92_FLOW`: `sharedassets1.assets` path_id 258 (see `catalog-gameinfo-config.json`).
- Camera `92_FLOW/Camera` (path_id 104824): clear colour `#2A313AFF`, orthographic size 5.41. Camera clear colour can be covered by scene/UI backgrounds [D].
- Runtime cross-check: recording spec `UIReview/specs-20261124/92_FLOW.md` [R].

## GameInfo UI flags [F]

`gameColor=#594064`, `isLevelBased=1`, `isTwoPlayer=0`, `hasTwoPlayerScore=0`, `hasSinglePlayerScoreWithHighScore=0`, `hasStreakAsScore=0`, `hasLanguage=0`, `hasStatistics=0`, `hasMinigameSettings=0`, `hasTutorial=1`, `tutorialIsPaged=0`, `tutorialNumPages=0`, `tutorialRunsInGame=0`, `closeNeedsConfirmation=0`, `forceShowPlayAgainInGameOver=0`, `supportsProgressReset=1`, `pvpScorePosition=2`, `pvpExitPosition=0`, `disableDifficultySelect=0`, `hideScoreFromTop=0`, `forceDarkMode=0`

Shared in-game shell (level1 `Game`, see `summary.md`) supplies back/restart/settings buttons, the `Level N` label, score/streak panels, turn indicators and the generic end screens; which pieces show is decided at runtime from these flags [I].

## Prefab hierarchy (depth ≤ 3; `#` = inactive by default) [D]

```
92_FLOW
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
    PowerButtonReportIssue
      Available
      #Locked
      ClickableArea
    #Test
      Image
    #FingerCircle
    LineRenderers
      UILineRenderer (1)
      UILineRenderer (2)
      UILineRenderer (3)
      UILineRenderer (4)
      UILineRenderer (5)
      UILineRenderer (6)
      UILineRenderer (7)
      UILineRenderer (8)
      UILineRenderer (9)
      UILineRenderer (10)
      UILineRenderer (11)
      UILineRenderer (12)
      UILineRenderer (13)
      UILineRenderer (14)
      UILineRenderer (15)
      UILineRenderer (16)
      UILineRenderer (17)
      TemporaryClosingLineRenderer
```

## Text objects (TextMeshPro) [D]

| Path | Text | Size | Colour | Active | GameObject |
|---|---|---|---|---|---|
| `Canvas/Popups/NextLevel/EveryLevel/Title` | next puzzle | 122.37 | `#FFB600FF` | yes | 78462 |
| `Canvas/Popups/NextLevel/Every10s/Title` | next puzzle | 122.37 | `#E92BC6FF` | yes | 53058 |
| `Canvas/PowerButtonHint/Available/Label` | Hint | 36.0 | `#FFBF2FFF` | no | 56483 |
| `Canvas/HintButton/Text (TMP)` | HINT | 28.0 | `#323232FF` | yes | 65578 |
| `Canvas/PowerButtonReportIssue/Available/Label` | Reshuffle | 36.0 | `#FFD5E9FF` | no | 73141 |

## Buttons and power-ups [D]

| Path | Kind | Rect (canvas units) | Icons | Labels | Active |
|---|---|---|---|---|---|
| `nvas/Popups/NextLevel/EndScreenButtons/ButtonsBar/ButtonHome` | Bottone | anchor [0.0, 1.0]-[0.0, 1.0] pos [60.0, -26.0] size [45.0, 45.0] | Home | Play Again | yes |
| `/Popups/NextLevel/EndScreenButtons/ButtonsBar/ButtonContinue` | Bottone | anchor [0.0, 1.0]-[0.0, 1.0] pos [167.1, -26.0] size [145.3, 45.0] |  | Play Again | yes |
| `Canvas/PowerButtonHint` | JButton,PowerButton | anchor [0.5, 0.0]-[0.5, 0.0] pos [337.0, 260.0] size [100.0, 100.0] scale [0.6, 0.6] | PowerButtonFrame, Hint | Hint | yes |
| `Canvas/HintButton` | Button | anchor [1.0, 0.0]-[1.0, 0.0] pos [-100.0, 50.0] size [160.0, 50.0] | UISprite | HINT | no |
| `Canvas/PowerButtonReportIssue` | JButton,PowerButton | anchor [0.5, 0.0]-[0.5, 0.0] pos [-337.0, 260.0] size [100.0, 100.0] scale [0.6, 0.6] | PowerButtonFrame, Broom | Reshuffle | yes |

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

- `Text`: Connect matching colored dots to create a continuous flow of lines.
- `Text`: All dots need to be connected
- `Text`: There must be no overlapping paths

## UI sprites referenced (name, source rect px, uses) [D]

`Alone` 256×256 ×6 (path_id 50), `BackgroundCrown` 112×74 ×1 (path_id 43), `Broom` 218×218 ×1 (path_id 5836), `Cerchio_1024` 1024×1024 ×143 (path_id 25), `Cerchio_128` 128×128 ×129 (path_id 67), `Hint` 218×218 ×2 (path_id 5893), `Home` 151×135 ×1 (path_id 46), `Mano` 302×458 ×6 (path_id 5929), `PowerButtonFrame` 216×216 ×2 (path_id 5955), `Star2` 118×118 ×3 (path_id 5898), `Stats` 111×125 ×1 (path_id 24), `TokenValueBackground` 98×98 ×2 (path_id 6010), `TokenValueFreeBackground` 51×98 ×2 (path_id 57), `Tris_X` 256×256 ×1 (path_id 6018), `UISprite` 32×32 ×1 (path_id 5794), `UnlockIcon` 313×378 ×2 (path_id 40), `WatchAdIcon` 358×397 ×4 (path_id 58), `loader` 500×500 ×4 (path_id 6037)

Game-specific icons: none beyond the shared set in `sprites/_shared/` (see `sprites/contact-sheet.png`).

## Limits

- Serialized declarations only: runtime layout, colours set by code, dark-mode switching and animation timing are not established by this pass.
- Canvas units depend on each prefab's CanvasScaler; convert with care (recording specs give pixel measurements).
- No original code was decompiled or copied; sprite PNGs are re-encoded decoded pixels for visual reference only, redistribution rights not established.
