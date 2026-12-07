# 99_WATERSORT — Water Sort: original in-game UI evidence

Static evidence from the packaged Unity data (`analysis-input/reference/resources/data.unity3d`), decoded read-only with UnityPy + il2cpp-generated type trees. Labels: **[D]** direct serialized object, **[F]** GameInfo flag (static), **[R]** observed in a user recording/spec, **[I]** inferred, **[?]** unknown. Text values are prefab defaults; runtime code can change them. Machine-readable detail: `per-game-ui.json` → `99_WATERSORT`.

## Summary

| Aspect | Finding |
|---|---|
| Header controls | Shell TopBar: back = white circle (36.9u) top-left with 2-bar chevron; restart = white circle top-right with RestartIcon; icons tinted #CE8AAA in light mode via DarkModeToggler [D shell]; level-based [F] |
| Level label | 'Level N' white (recording: 'Level 5' white heavy) [D shell, R] |
| Bottom controls | Undo (x-340,y170) + Hint (x340,y170), yellow PowerButtons scale .62 with labels [D] |
| Lives / score / timer | none [D] |
| Background / theme | camera #282035 (dark purple) [D]; GameInfo #483452 |
| Completion | Same NextLevelTransition as Nuts; recording shows 'CONGRATS!' with next level loading underneath [D, R] |
| Failure | none [I] |
| Tutorial / how-to-play | _TUTORIAL prefab: 3 steps (select/pour/complete) + a stray Minesweeper text step [D] |
| Notable per-game UI | Locked-bottle PowerButtonBottleSegment (hidden by default, BottleFillIcon1-4); RewardedVideoConfirmation 'Use a token to get a free empty bottle'; no settings prefab [D] |
| Evidence strength | direct object + recording |

## Source objects

- Prefab root `99_WATERSORT`: `resources.assets` transform path_id 88362, GameObject path_id 14407, 618 nodes. Root components: `JungleFrog.Games.WaterSort.WaterSortController`.
- `99_WATERSORT_TUTORIAL`: `resources.assets` transform 101556, 54 nodes.
- `99_WATERSORT_SETTINGS`: not present in the bundle.
- GameInfo `99_WATERSORT`: `sharedassets1.assets` path_id 262 (see `catalog-gameinfo-config.json`).
- Camera `99_WATERSORT/Main Camera` (path_id 104795): clear colour `#28203500`, orthographic size 2.87. Camera clear colour can be covered by scene/UI backgrounds [D].
- Runtime cross-check: recording spec `UIReview/specs-20261124/99_WATERSORT.md` [R].
- Runtime cross-check: `UIReview/original-recording-20261120/ + specs-20261124/99_WATERSORT.md` [R].

## GameInfo UI flags [F]

`gameColor=#483452`, `isLevelBased=1`, `isTwoPlayer=0`, `hasTwoPlayerScore=0`, `hasSinglePlayerScoreWithHighScore=0`, `hasStreakAsScore=0`, `hasLanguage=0`, `hasStatistics=0`, `hasMinigameSettings=0`, `hasTutorial=1`, `tutorialIsPaged=1`, `tutorialNumPages=3`, `tutorialRunsInGame=0`, `closeNeedsConfirmation=0`, `forceShowPlayAgainInGameOver=0`, `supportsProgressReset=1`, `pvpScorePosition=2`, `pvpExitPosition=0`, `disableDifficultySelect=0`, `hideScoreFromTop=0`, `forceDarkMode=0`

Shared in-game shell (level1 `Game`, see `summary.md`) supplies back/restart/settings buttons, the `Level N` label, score/streak panels, turn indicators and the generic end screens; which pieces show is decided at runtime from these flags [I].

## Prefab hierarchy (depth ≤ 3; `#` = inactive by default) [D]

```
99_WATERSORT
  Main Camera
  LineRenderer
  Canvas
    #PowerButtonBottleSegment
      Available
      #Locked
      ClickableArea
    JustUndoButton
      PowerButtonUndo
    DebugInfoText
    HintButton
      PowerButtonHint
    Popups
      #NextLevel
      #RewardedVideoConfirmation
```

## Text objects (TextMeshPro) [D]

| Path | Text | Size | Colour | Active | GameObject |
|---|---|---|---|---|---|
| `Canvas/PowerButtonBottleSegment/Available/Label` | Hint | 36.0 | `#FFD5E9FF` | no | 24853 |
| `Canvas/JustUndoButton/PowerButtonUndo/Available/Label` | Undo | 50.0 | `#FFBF2FFF` | yes | 38897 |
| `Canvas/HintButton/PowerButtonHint/Available/Label` | Hint | 50.0 | `#FFBF2FFF` | yes | 84695 |
| `Canvas/Popups/NextLevel/EveryLevel/Title` | next puzzle | 122.37 | `#FFB600FF` | yes | 67417 |
| `Canvas/Popups/NextLevel/Every10s/Title` | next puzzle | 122.37 | `#E92BC6FF` | yes | 63754 |
| `Canvas/Popups/RewardedVideoConfirmation/Title` | Use a token to get a free empty bottle | 56.85 | `#FFBF2FFF` | yes | 79291 |
| `Canvas/Popups/RewardedVideoConfirmation/NoButton/Content/Text` | No | 17.0 | `#FFFFFFFF` | yes | 9140 |
| `mation/YesButton/Content/Icon/PowerButtonBottleSegment/Available/Label` | Hint | 36.0 | `#FFD5E9FF` | no | 75301 |
| `Canvas/Popups/RewardedVideoConfirmation/YesButton/Content/Text` | Yes | 17.0 | `#FFFFFFFF` | yes | 7421 |

## Buttons and power-ups [D]

| Path | Kind | Rect (canvas units) | Icons | Labels | Active |
|---|---|---|---|---|---|
| `Canvas/PowerButtonBottleSegment` | JButton,PowerButton | anchor [0.5, 0.5]-[0.5, 0.5] pos [0.0, -299.4] size [100.0, 100.0] scale [0.45, 0.45] | Add, PowerButtonFrame, BottleFillIcon1, BottleFillIcon2, BottleFillIcon3, BottleFillIcon4, Bulb | Hint | no |
| `Canvas/JustUndoButton/PowerButtonUndo` | JButton,PowerButton | anchor [0.5, 0.0]-[0.5, 0.0] pos [-340.0, 170.0] size [100.0, 100.0] scale [0.62, 0.62] | PowerButtonFrame, Undo | Undo | yes |
| `Canvas/HintButton/PowerButtonHint` | JButton,PowerButton | anchor [0.5, 0.0]-[0.5, 0.0] pos [340.0, 170.0] size [100.0, 100.0] scale [0.62, 0.62] | PowerButtonFrame, Hint | Hint | yes |
| `nvas/Popups/NextLevel/EndScreenButtons/ButtonsBar/ButtonHome` | Bottone | anchor [0.0, 1.0]-[0.0, 1.0] pos [60.0, -26.0] size [45.0, 45.0] | Home | Play Again | yes |
| `/Popups/NextLevel/EndScreenButtons/ButtonsBar/ButtonContinue` | Bottone | anchor [0.0, 1.0]-[0.0, 1.0] pos [167.1, -26.0] size [145.3, 45.0] |  | Play Again | yes |
| `Canvas/Popups/RewardedVideoConfirmation/NoButton` | JButton | anchor [0.5, 0.5]-[0.5, 0.5] pos [-221.0, -252.5] size [120.0, 45.0] scale [3.0, 3.0] | Home | No | yes |
| `Canvas/Popups/RewardedVideoConfirmation/YesButton` | JButton | anchor [0.5, 0.5]-[0.5, 0.5] pos [230.2, -252.5] size [120.0, 45.0] scale [3.0, 3.0] | Add, PowerButtonFrame, BottleFillIcon1, BottleFillIcon2, BottleFillIcon3, BottleFillIcon4, Bulb | Hint | yes |
| `Confirmation/YesButton/Content/Icon/PowerButtonBottleSegment` | JButton,PowerButton | anchor [0.5, 0.5]-[0.5, 0.5] pos [5.4, 0.0] size [100.0, 100.0] scale [0.16, 0.16] | Add, PowerButtonFrame, BottleFillIcon1, BottleFillIcon2, BottleFillIcon3, BottleFillIcon4, Bulb | Hint | yes |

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

- `TextStep01`: Tap on a bottle to select it, then tap on another bottle to pour the water into it
- `TextStep02`: You can only pour onto water of the same color, and only when there’s free space in the bottle you're pouring into
- `TextStep03`: The level is complete when each non-empty bottle is full with just one colour!
- `TextStep04`: Check each of the 8 sides (vertical, horizontal and diagonal) and <color=#DF1B00>add flags</color> where the mines should be

## UI sprites referenced (name, source rect px, uses) [D]

`Add` 218×218 ×2 (path_id 5866), `Alone` 256×256 ×7 (path_id 50), `BackgroundCrown` 112×74 ×1 (path_id 43), `BordoCircle` 278×278 ×1 (path_id 69), `BottleFillIcon1` 83×217 ×4 (path_id 5851), `BottleFillIcon2` 83×213 ×2 (path_id 5924), `BottleFillIcon3` 83×213 ×2 (path_id 5908), `BottleFillIcon4` 93×217 ×2 (path_id 6031), `BottleMask` 549×1278 ×5 (path_id 5840), `BottleOutline` 549×1278 ×11 (path_id 5826), `Bulb` 118×156 ×2 (path_id 5852), `Cerchio_1024` 1024×1024 ×98 (path_id 25), `Cerchio_128` 128×128 ×124 (path_id 67), `Hint` 218×218 ×2 (path_id 5893), `Home` 151×135 ×2 (path_id 46), `Mano` 302×458 ×1 (path_id 5929), `PowerButtonFrame` 216×216 ×4 (path_id 5955), `Star2` 118×118 ×5 (path_id 5898), `Stats` 111×125 ×1 (path_id 24), `TokenValueBackground` 98×98 ×4 (path_id 6010), `TokenValueFreeBackground` 51×98 ×4 (path_id 57), `Undo` 218×218 ×2 (path_id 5905), `UnlockIcon` 313×378 ×4 (path_id 40), `WatchAdIcon` 358×397 ×7 (path_id 58), `loader` 500×500 ×8 (path_id 6037)

Exported reference PNGs (decoded, for viewing only): `sprites/99_WATERSORT/BottleMask__5840.png`, `sprites/99_WATERSORT/BottleOutline__5826.png`. Shared icons are in `sprites/_shared/` (see `sprites/contact-sheet.png`).

## Limits

- Serialized declarations only: runtime layout, colours set by code, dark-mode switching and animation timing are not established by this pass.
- Canvas units depend on each prefab's CanvasScaler; convert with care (recording specs give pixel measurements).
- No original code was decompiled or copied; sprite PNGs are re-encoded decoded pixels for visual reference only, redistribution rights not established.
