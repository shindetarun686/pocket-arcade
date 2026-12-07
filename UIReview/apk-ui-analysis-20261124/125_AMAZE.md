# 125_AMAZE — Maze Paint: original in-game UI evidence

Static evidence from the packaged Unity data (`analysis-input/reference/resources/data.unity3d`), decoded read-only with UnityPy + il2cpp-generated type trees. Labels: **[D]** direct serialized object, **[F]** GameInfo flag (static), **[R]** observed in a user recording/spec, **[I]** inferred, **[?]** unknown. Text values are prefab defaults; runtime code can change them. Machine-readable detail: `per-game-ui.json` → `125_AMAZE`.

## Summary

| Aspect | Finding |
|---|---|
| Header controls | Shell TopBar: back = white circle (36.9u) top-left with 2-bar chevron; restart = white circle top-right with RestartIcon; icons tinted #CE8AAA in light mode via DarkModeToggler [D shell]; level-based [F] |
| Level label | 'Level N' [R spec] |
| Bottom controls | Hint PowerButton only, bottom-right (x337,y197) [D]; no undo |
| Lives / score / timer | none [D] |
| Background / theme | 3D scene; camera #63656A perspective (CameraPivot); recording shows pale yellow ground #FEFAE5 [D, R] |
| Completion | NextLevelTransition; recording 'AMAZING!' [D, R] |
| Failure | none [I] |
| Tutorial / how-to-play | _TUTORIAL prefab 3 steps; tutorial shows 'Level Complete' text [D] |
| Notable per-game UI | ball with trail/fire effects; swipe input; #colors objects hold palettes [D] |
| Evidence strength | direct object + recording |

## Source objects

- Prefab root `125_AMAZE`: `resources.assets` transform path_id 88792, GameObject path_id 45193, 364 nodes. Root components: `JungleFrog.Games.Amaze.AmazeController`, `JungleFrog.MichaelShared.SwipeDetector`, `JungleFrog.MichaelShared.DarkModeToggler`.
- `125_AMAZE_TUTORIAL`: `resources.assets` transform 88791, 447 nodes.
- `125_AMAZE_SETTINGS`: not present in the bundle.
- GameInfo `125_AMAZE`: `sharedassets1.assets` path_id 210 (see `catalog-gameinfo-config.json`).
- Camera `125_AMAZE_TUTORIAL/TutorialAmaze/StageCamera` (path_id 104818): clear colour `#FEF9E300`, perspective. Camera clear colour can be covered by scene/UI backgrounds [D].
- Camera `125_AMAZE/CameraPivot/Camera` (path_id 104825): clear colour `#63656AFF`, perspective. Camera clear colour can be covered by scene/UI backgrounds [D].
- Camera `125_AMAZE/UICamera` (path_id 104847): clear colour `#314D7900`, orthographic size 5.0. Camera clear colour can be covered by scene/UI backgrounds [D].
- Runtime cross-check: recording spec `UIReview/specs-20261124/125_AMAZE.md` [R].

## GameInfo UI flags [F]

`gameColor=#E12F67`, `isLevelBased=1`, `isTwoPlayer=0`, `hasTwoPlayerScore=0`, `hasSinglePlayerScoreWithHighScore=0`, `hasStreakAsScore=0`, `hasLanguage=0`, `hasStatistics=0`, `hasMinigameSettings=0`, `hasTutorial=1`, `tutorialIsPaged=1`, `tutorialNumPages=3`, `tutorialRunsInGame=0`, `closeNeedsConfirmation=0`, `forceShowPlayAgainInGameOver=1`, `supportsProgressReset=1`, `pvpScorePosition=2`, `pvpExitPosition=0`, `disableDifficultySelect=0`, `hideScoreFromTop=0`, `forceDarkMode=0`

Shared in-game shell (level1 `Game`, see `summary.md`) supplies back/restart/settings buttons, the `Level N` label, score/streak panels, turn indicators and the generic end screens; which pieces show is decided at runtime from these flags [I].

## Prefab hierarchy (depth ≤ 3; `#` = inactive by default) [D]

```
125_AMAZE
  UICamera
  CameraPivot
    Camera
  HintLineRenderer
  AmazeGrid
  AmazeBall
    Mesh
    TrailBall
    #TrailEffect
    TrailFire2 (1)
    Shadow
    #Highlight
  Canvas
    Popups
      NextLevel
    PowerButtonHint
      Available
      #Locked
      ClickableArea
    #DebugInfoText
  #colors
  #colors2
  #colors3
```

## Text objects (TextMeshPro) [D]

| Path | Text | Size | Colour | Active | GameObject |
|---|---|---|---|---|---|
| `Canvas/Popups/NextLevel/EveryLevel/Title` | next puzzle | 122.37 | `#FFB600FF` | yes | 55792 |
| `Canvas/Popups/NextLevel/Every10s/Title` | next puzzle | 122.37 | `#E92BC6FF` | yes | 81266 |
| `Canvas/PowerButtonHint/Available/Label` | Hint | 36.0 | `#FFBF2FFF` | no | 56484 |

## Buttons and power-ups [D]

| Path | Kind | Rect (canvas units) | Icons | Labels | Active |
|---|---|---|---|---|---|
| `nvas/Popups/NextLevel/EndScreenButtons/ButtonsBar/ButtonHome` | Bottone | anchor [0.0, 1.0]-[0.0, 1.0] pos [60.0, -26.0] size [45.0, 45.0] | Home | Play Again | yes |
| `/Popups/NextLevel/EndScreenButtons/ButtonsBar/ButtonContinue` | Bottone | anchor [0.0, 1.0]-[0.0, 1.0] pos [167.1, -26.0] size [145.3, 45.0] |  | Play Again | yes |
| `Canvas/PowerButtonHint` | JButton,PowerButton | anchor [0.5, 0.0]-[0.5, 0.0] pos [337.0, 197.0] size [100.0, 100.0] scale [0.6, 0.6] | PowerButtonFrame, Hint | Hint | yes |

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

- `TextStep01`: Swipe your finger to move the ball up, down, left or right.
- `TextStep02`: If you're stuck, tap the <color=#FF5F57>Hint</color> button to see the steps needed to paint the next square
- `TextStep03`: Colour every tile on the board to finish the level!

## UI sprites referenced (name, source rect px, uses) [D]

`Alone` 256×256 ×9 (path_id 50), `BackgroundCrown` 112×74 ×1 (path_id 43), `BordoCircle` 278×278 ×1 (path_id 69), `Cerchio_1024` 1024×1024 ×66 (path_id 25), `Cerchio_128` 128×128 ×29 (path_id 67), `Hint` 218×218 ×3 (path_id 5893), `Home` 151×135 ×1 (path_id 46), `Mano` 302×458 ×1 (path_id 5929), `PowerButtonFrame` 216×216 ×1 (path_id 5955), `Quad` 16×16 ×80 (path_id 75), `Star2` 118×118 ×3 (path_id 5898), `Stats` 111×125 ×1 (path_id 24), `TokenValueBackground` 98×98 ×1 (path_id 6010), `TokenValueFreeBackground` 51×98 ×1 (path_id 57), `UnlockIcon` 313×378 ×1 (path_id 40), `WatchAdIcon` 358×397 ×3 (path_id 58), `loader` 500×500 ×2 (path_id 6037)

Game-specific icons: none beyond the shared set in `sprites/_shared/` (see `sprites/contact-sheet.png`).

## Limits

- Serialized declarations only: runtime layout, colours set by code, dark-mode switching and animation timing are not established by this pass.
- Canvas units depend on each prefab's CanvasScaler; convert with care (recording specs give pixel measurements).
- No original code was decompiled or copied; sprite PNGs are re-encoded decoded pixels for visual reference only, redistribution rights not established.
