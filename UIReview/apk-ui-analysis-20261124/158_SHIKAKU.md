# 158_SHIKAKU — Shikaku: original in-game UI evidence

Static evidence from the packaged Unity data (`analysis-input/reference/resources/data.unity3d`), decoded read-only with UnityPy + il2cpp-generated type trees. Labels: **[D]** direct serialized object, **[F]** GameInfo flag (static), **[R]** observed in a user recording/spec, **[I]** inferred, **[?]** unknown. Text values are prefab defaults; runtime code can change them. Machine-readable detail: `per-game-ui.json` → `158_SHIKAKU`.

## Summary

| Aspect | Finding |
|---|---|
| Header controls | Shell TopBar: back = white circle (36.9u) top-left with 2-bar chevron; restart = white circle top-right with RestartIcon; icons tinted #CE8AAA in light mode via DarkModeToggler [D shell]; level-based; level text near-black (recording #3A3740) [R] |
| Level label | 'Level N' [R] |
| Bottom controls | Undo (bottom-left) + Hint (bottom-right) PowerButtons with labels [D] |
| Lives / score / timer | none [D, R] |
| Background / theme | camera #F7F2EF; recording page #F5E0D3 / #FDF1E5 [D, R] |
| Completion | NextLevelTransition; EveryLevel default title 'Great!' [D] |
| Failure | none [I] |
| Tutorial / how-to-play | runs in game (ShikakuLocalization2) [F, D] |
| Notable per-game UI | Board-size label '10 × 10' (#6B6661) above board; live drag-size pill '1 × 1'; ShikakuHintOverlayView; EmojiToast; settings: Show size while drawing, Draw over rectangles, style Classic/Colorful [D] |
| Evidence strength | direct object + recording |

## Source objects

- Prefab root `158_SHIKAKU`: `resources.assets` transform path_id 86459, GameObject path_id 6132, 432 nodes. Root components: `JungleFrog.Games.Shikaku.ShikakuController`, `JungleFrog.Games.Shikaku.ShikakuView`, `JungleFrog.Games.Shikaku.ShikakuEmojiToastController`.
- `158_SHIKAKU_TUTORIAL`: not present in the bundle.
- `158_SHIKAKU_SETTINGS`: `resources.assets` transform 230321, 77 nodes.
- GameInfo `158_SHIKAKU`: `sharedassets1.assets` path_id 223 (see `catalog-gameinfo-config.json`).
- Camera `158_SHIKAKU/Camera` (path_id 104864): clear colour `#F7F2EFFF`, orthographic size 5.0. Camera clear colour can be covered by scene/UI backgrounds [D].
- Runtime cross-check: recording spec `UIReview/specs-20261124/158_SHIKAKU.md` [R].

## GameInfo UI flags [F]

`gameColor=#876B52`, `isLevelBased=1`, `isTwoPlayer=0`, `hasTwoPlayerScore=0`, `hasSinglePlayerScoreWithHighScore=0`, `hasStreakAsScore=0`, `hasLanguage=0`, `hasStatistics=0`, `hasMinigameSettings=1`, `hasTutorial=1`, `tutorialIsPaged=0`, `tutorialNumPages=0`, `tutorialRunsInGame=1`, `closeNeedsConfirmation=0`, `forceShowPlayAgainInGameOver=0`, `supportsProgressReset=1`, `pvpScorePosition=2`, `pvpExitPosition=0`, `disableDifficultySelect=0`, `hideScoreFromTop=0`, `forceDarkMode=0`

Shared in-game shell (level1 `Game`, see `summary.md`) supplies back/restart/settings buttons, the `Level N` label, score/streak panels, turn indicators and the generic end screens; which pieces show is decided at runtime from these flags [I].

## Prefab hierarchy (depth ≤ 3; `#` = inactive by default) [D]

```
158_SHIKAKU
  Canvas
    Container
      Shikaku Board
      Hud
      EmojiToast
  Camera
  NextLevelCanvas
    NextLevel
      #Old
      #EveryLevel
      #Every10s
      #Every100s
      #Every1000s
      #Wisdom
      #EndScreenButtons
```

## Text objects (TextMeshPro) [D]

| Path | Text | Size | Colour | Active | GameObject |
|---|---|---|---|---|---|
| `Canvas/Container/Shikaku Board/Level Dimensions Text` | 10 × 10 | 12.0 | `#6B6661FF` | yes | 19777 |
| `Canvas/Container/Shikaku Board/Drag Dimensions Pill/Text` | 1 × 1 | 10.0 | `#FFFFFFFF` | yes | 19779 |
| `Canvas/Container/Hud/PowerButtonHint/Available/Label` | Hint | 50.0 | `#FFBF2FFF` | yes | 78035 |
| `Canvas/Container/Hud/PowerButtonUndo/Available/Label` | Undo | 50.0 | `#FFBF2FFF` | yes | 78037 |
| `Canvas/Container/Hud/DebugInfoText` | Shikaku debug info | 8.0 | `#000000FF` | no | 19776 |
| `NextLevelCanvas/NextLevel/EveryLevel/Title` | Great! | 122.37 | `#FFB600FF` | yes | 69970 |
| `NextLevelCanvas/NextLevel/Every10s/Title` | next puzzle | 122.37 | `#E92BC6FF` | yes | 66426 |

## Buttons and power-ups [D]

| Path | Kind | Rect (canvas units) | Icons | Labels | Active |
|---|---|---|---|---|---|
| `Canvas/Container/Hud/PowerButtonHint` | JButton,PowerButton | anchor [1.0, 0.0]-[1.0, 0.0] pos [-22.0, 32.0] size [100.0, 100.0] scale [0.18, 0.18] | PowerButtonFrame, Hint | Hint | yes |
| `Canvas/Container/Hud/PowerButtonUndo` | JButton,PowerButton | anchor [0.0, 0.0]-[0.0, 0.0] pos [22.0, 32.0] size [100.0, 100.0] scale [0.18, 0.18] | PowerButtonFrame, Undo | Undo | yes |
| `LevelCanvas/NextLevel/EndScreenButtons/ButtonsBar/ButtonHome` | Bottone | anchor [0.0, 1.0]-[0.0, 1.0] pos [60.0, -26.0] size [45.0, 45.0] | Home | Play Again | yes |
| `lCanvas/NextLevel/EndScreenButtons/ButtonsBar/ButtonContinue` | Bottone | anchor [0.0, 1.0]-[0.0, 1.0] pos [167.1, -26.0] size [145.3, 45.0] |  | Play Again | yes |

## Level-complete transition (NextLevelTransition / NextLevelElement) [D]

| Variant | Cover | Glow | Title default | Title colour | Size |
|---|---|---|---|---|---|
| Old | `#594064C5` | Alone `#1E172ED9` |  | `#FFBF2FFF` | 122.37 |
| EveryLevel | `#594064C5` | Alone `#37275ED9` | Great! | `#FFB600FF` | 122.37 |
| Every10s | `#594064C5` | Alone `#4B1F54D9` | next puzzle | `#E92BC6FF` | 122.37 |
| Every100s | `#406164C5` | Alone `#1C3C36D9` | next puzzle | `#2BE98FFF` | 122.37 |
| Every1000s | `#644046C5` | Alone `#4B2D3DFF` | Level 1000 | `#9BE92BFF` | 122.37 |

Variant selection (every level / every 10th / 100th / 1000th, `Old`, `Wisdom`) is inferred from object names; the runtime praise word replaces the default title (observed: AWESOME!, OUTSTANDING!, CONGRATS!, AMAZING!) [D names, R words, I selection].

## Game settings panel (_SETTINGS prefab) [D]

- `LiveDragSizeSettingsElement/Title`: “Game Assistance” (15.0, `#935B97FF`)
- (hidden) `LiveDragSizeSettingsElement/Description`: “Show size while drawing” (14.0, `#424952FF`)
- `ragSizeSettingsElement/LiveDragSizeToggleElement/Description`: “Show size while drawing” (13.0, `#424952FF`)
- `lement/ReplaceOverlappingRectanglesToggleElement/Description`: “Draw over rectangles” (13.0, `#424952FF`)
- `MiniGameSettingsElement/Title`: “Choose your style” (15.0, `#935B97FF`)
- `iniGameSettingsElement/MiniGameSettingsOptions/Option1/Title`: “Classic” (11.1, `#FFFFFFFF`)
- `iniGameSettingsElement/MiniGameSettingsOptions/Option2/Title`: “Colorful” (10.45, `#FFFFFFFF`)

## UI sprites referenced (name, source rect px, uses) [D]

`Alone` 256×256 ×6 (path_id 50), `BackgroundCrown` 112×74 ×1 (path_id 43), `BordoCircle` 278×278 ×4 (path_id 69), `Cerchio_1024` 1024×1024 ×86 (path_id 25), `Cerchio_128` 128×128 ×68 (path_id 67), `Cerchio_128` 128×128 ×4 (path_id 34), `Cerchio_128_Bucato` 128×128 ×5 (path_id 54), `Hint` 218×218 ×2 (path_id 5893), `Home` 151×135 ×1 (path_id 46), `PowerButtonFrame` 216×216 ×2 (path_id 5955), `Star2` 118×118 ×3 (path_id 5898), `Stats` 111×125 ×1 (path_id 24), `TokenValueBackground` 98×98 ×2 (path_id 6010), `TokenValueFreeBackground` 51×98 ×2 (path_id 57), `Undo` 218×218 ×2 (path_id 5905), `UnlockIcon` 313×378 ×2 (path_id 40), `WatchAdIcon` 358×397 ×4 (path_id 58), `loader` 500×500 ×4 (path_id 6037)

Game-specific icons: none beyond the shared set in `sprites/_shared/` (see `sprites/contact-sheet.png`).

## Limits

- Serialized declarations only: runtime layout, colours set by code, dark-mode switching and animation timing are not established by this pass.
- Canvas units depend on each prefab's CanvasScaler; convert with care (recording specs give pixel measurements).
- No original code was decompiled or copied; sprite PNGs are re-encoded decoded pixels for visual reference only, redistribution rights not established.
