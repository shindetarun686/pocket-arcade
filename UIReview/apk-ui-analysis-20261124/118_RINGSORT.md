# 118_RINGSORT — Nuts and Bolts: original in-game UI evidence

Static evidence from the packaged Unity data (`analysis-input/reference/resources/data.unity3d`), decoded read-only with UnityPy + il2cpp-generated type trees. Labels: **[D]** direct serialized object, **[F]** GameInfo flag (static), **[R]** observed in a user recording/spec, **[I]** inferred, **[?]** unknown. Text values are prefab defaults; runtime code can change them. Machine-readable detail: `per-game-ui.json` → `118_RINGSORT`.

## Summary

| Aspect | Finding |
|---|---|
| Header controls | Shell TopBar: back = white circle (36.9u) top-left with 2-bar chevron; restart = white circle top-right with RestartIcon; icons tinted #CE8AAA in light mode via DarkModeToggler [D shell]; level-based [F] |
| Level label | 'Level N' + difficulty pill; level number changes with sparkle ring during transition [D shell, R nuts recording] |
| Bottom controls | Undo (left, x-340) / Hint (x130) / Add (x340) PowerButtons at y170, scale .62, yellow #FFBF2F circle + white frame + white icon, yellow label below; alt row ButtonsNoUnlock = Undo + Hint only; Add uses 'Bolt' icon [D] |
| Lives / score / timer | none [D: no lives object] |
| Background / theme | camera clear #282035 (dark purple); GameInfo colour #483452 [D/F] |
| Completion | NextLevelTransition: purple cover #594064C5, glow 'Alone' #37275ED9, 122pt gold #FFB600 title with ScaleIn, fireworks+confetti; every 10th magenta #E92BC6, every 100th green #2BE98F, every 1000th 'Level 1000' #9BE92B. Runtime word = praise ('AWESOME!', 'OUTSTANDING!') [D prefab, R recording] |
| Failure | none in prefab (puzzle cannot fail) [I] |
| Tutorial / how-to-play | separate _TUTORIAL prefab, 7 paged steps (select/move/complete/hidden nuts/Undo/Hint/Add) [D] |
| Notable per-game UI | RewardedVideoConfirmation popup 'Use a token to get a free empty bottle' (cover #37243FF2) with No/Yes; BoltSegment power button (locked bonus bolt); settings 'Game Assistance: Colorblind mode' [D] |
| Evidence strength | direct object + recording |

## Source objects

- Prefab root `118_RINGSORT`: `resources.assets` transform path_id 88363, GameObject path_id 14408, 802 nodes. Root components: `JungleFrog.Games.RingSort.RingSortController`, `JungleFrog.MichaelShared.DarkModeToggler`.
- `118_RINGSORT_TUTORIAL`: `resources.assets` transform 88361, 819 nodes.
- `118_RINGSORT_SETTINGS`: `resources.assets` transform 230322, 18 nodes.
- GameInfo `118_RINGSORT`: `sharedassets1.assets` path_id 206 (see `catalog-gameinfo-config.json`).
- Camera `118_RINGSORT/Main Camera` (path_id 104796): clear colour `#28203500`, orthographic size 2.87. Camera clear colour can be covered by scene/UI backgrounds [D].
- Camera `118_RINGSORT_TUTORIAL/TutorialBase/GameTutorialCamera` (path_id 104839): clear colour `#314D7900`, orthographic size 25.0. Camera clear colour can be covered by scene/UI backgrounds [D].
- Runtime cross-check: `UIReview/nuts-gameplay-analysis-20261124.md (recording 20261124_115226)` [R].

## GameInfo UI flags [F]

`gameColor=#483452`, `isLevelBased=1`, `isTwoPlayer=0`, `hasTwoPlayerScore=0`, `hasSinglePlayerScoreWithHighScore=0`, `hasStreakAsScore=0`, `hasLanguage=0`, `hasStatistics=0`, `hasMinigameSettings=1`, `hasTutorial=1`, `tutorialIsPaged=1`, `tutorialNumPages=7`, `tutorialRunsInGame=0`, `closeNeedsConfirmation=0`, `forceShowPlayAgainInGameOver=0`, `supportsProgressReset=1`, `pvpScorePosition=2`, `pvpExitPosition=0`, `disableDifficultySelect=0`, `hideScoreFromTop=0`, `forceDarkMode=0`

Shared in-game shell (level1 `Game`, see `summary.md`) supplies back/restart/settings buttons, the `Level N` label, score/streak panels, turn indicators and the generic end screens; which pieces show is decided at runtime from these flags [I].

## Prefab hierarchy (depth ≤ 3; `#` = inactive by default) [D]

```
118_RINGSORT
  RingsortShared
  Main Camera
  Canvas
    #PowerButtonBoltSegment
      Available
      #Locked
      ClickableArea
    DebugInfoText
    ButtonsWithUnlock
      JustUndoButton
      HintButton
      AddButton
    #ButtonsNoUnlock
      JustUndoButton
      HintButton
    Popups
      #NextLevel
      #RewardedVideoConfirmation
```

## Text objects (TextMeshPro) [D]

| Path | Text | Size | Colour | Active | GameObject |
|---|---|---|---|---|---|
| `Canvas/PowerButtonBoltSegment/Available/Label` | Hint | 52.0 | `#FFD5E9FF` | no | 44480 |
| `anvas/ButtonsWithUnlock/JustUndoButton/PowerButtonUndo/Available/Label` | Undo | 50.0 | `#FFBF2FFF` | yes | 38898 |
| `Canvas/ButtonsWithUnlock/HintButton/PowerButtonHint/Available/Label` | Hint | 50.0 | `#FFBF2FFF` | yes | 84696 |
| `Canvas/ButtonsWithUnlock/AddButton/PowerButtonAddBolt/Available/Label` | Add | 50.0 | `#FFBF2FFF` | yes | 37505 |
| `Canvas/ButtonsNoUnlock/JustUndoButton/PowerButtonUndo/Available/Label` | Undo | 50.0 | `#FFBF2FFF` | yes | 39300 |
| `Canvas/ButtonsNoUnlock/HintButton/PowerButtonHint/Available/Label` | Hint | 50.0 | `#FFBF2FFF` | yes | 76201 |
| `Canvas/Popups/NextLevel/EveryLevel/Title` | next puzzle | 122.37 | `#FFB600FF` | yes | 68714 |
| `Canvas/Popups/NextLevel/Every10s/Title` | next puzzle | 122.37 | `#E92BC6FF` | yes | 62590 |
| `Canvas/Popups/RewardedVideoConfirmation/Title` | Use a token to get a free empty bottle | 56.85 | `#FFBF2FFF` | yes | 79292 |
| `Canvas/Popups/RewardedVideoConfirmation/NoButton/Content/Text` | No | 17.0 | `#FFFFFFFF` | yes | 9141 |
| `mation/YesButton/Content/Icon/PowerButtonBottleSegment/Available/Label` | Hint | 36.0 | `#FFD5E9FF` | no | 75302 |
| `Canvas/Popups/RewardedVideoConfirmation/YesButton/Content/Text` | Yes | 17.0 | `#FFFFFFFF` | yes | 7422 |

## Buttons and power-ups [D]

| Path | Kind | Rect (canvas units) | Icons | Labels | Active |
|---|---|---|---|---|---|
| `Canvas/PowerButtonBoltSegment` | JButton,PowerButton | anchor [0.5, 0.5]-[0.5, 0.5] pos [0.0, -299.4] size [100.0, 100.0] scale [0.45, 0.45] | PowerButtonFrame, Bolt | Hint | no |
| `Canvas/ButtonsWithUnlock/JustUndoButton/PowerButtonUndo` | JButton,PowerButton | anchor [0.5, 0.0]-[0.5, 0.0] pos [-340.0, 170.0] size [100.0, 100.0] scale [0.62, 0.62] | PowerButtonFrame, Undo | Undo | yes |
| `Canvas/ButtonsWithUnlock/HintButton/PowerButtonHint` | JButton,PowerButton | anchor [0.5, 0.0]-[0.5, 0.0] pos [130.0, 170.0] size [100.0, 100.0] scale [0.62, 0.62] | PowerButtonFrame, Hint | Hint | yes |
| `Canvas/ButtonsWithUnlock/AddButton/PowerButtonAddBolt` | JButton,PowerButton | anchor [0.5, 0.0]-[0.5, 0.0] pos [340.0, 170.0] size [100.0, 100.0] scale [0.62, 0.62] | PowerButtonFrame, Bolt | Add | yes |
| `Canvas/ButtonsNoUnlock/JustUndoButton/PowerButtonUndo` | JButton,PowerButton | anchor [0.5, 0.0]-[0.5, 0.0] pos [-340.0, 170.0] size [100.0, 100.0] scale [0.62, 0.62] | PowerButtonFrame, Undo | Undo | yes |
| `Canvas/ButtonsNoUnlock/HintButton/PowerButtonHint` | JButton,PowerButton | anchor [0.5, 0.0]-[0.5, 0.0] pos [340.0, 170.0] size [100.0, 100.0] scale [0.62, 0.62] | PowerButtonFrame, Hint | Hint | yes |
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

## Game settings panel (_SETTINGS prefab) [D]

- `MiniGameSettingsElement/Title`: “Game Assistance” (15.0, `#935B97FF`)
- (hidden) `MiniGameSettingsElement/Description`: “Colorblind mode” (14.0, `#424952FF`)
- `MiniGameSettingsElement/ToggleElement/Description`: “Colorblind mode” (13.0, `#424952FF`)

## Tutorial pages (_TUTORIAL prefab) [D]

- `TextStep01`: Tap on a bolt to select it, then tap on another bolt to move the nuts onto it.
- `TextStep02`: You can only move nuts onto other nuts of the same color, and only when there’s free space in the bolt you're moving onto.
- `TextStep03`: The level is complete when each non-empty bolt is full with just one colour!
- `TextStep04`: Some levels have hidden nuts. Release the nut from this bolt to reveal its color.
- `TextStep05`: Tap <color=#FF5F57>Undo</color> to undo your last move - you can undo as many moves as you like for free!
- `TextStep06`: Tap <color=#FF5F57>Hint</color> to get the AI to show you the next move of the solution if you feel stuck!
- `TextStep07`: Tap <color=#FF5F57>Add</color> to unlock the bonus bolt to make the level easier!

## UI sprites referenced (name, source rect px, uses) [D]

`Add` 218×218 ×1 (path_id 5866), `Alone` 256×256 ×8 (path_id 50), `BackgroundCrown` 112×74 ×1 (path_id 43), `Bolt` 218×218 ×5 (path_id 5993), `BordoCircle` 278×278 ×1 (path_id 69), `BottleFillIcon1` 83×217 ×2 (path_id 5851), `BottleFillIcon2` 83×213 ×1 (path_id 5924), `BottleFillIcon3` 83×213 ×1 (path_id 5908), `BottleFillIcon4` 93×217 ×1 (path_id 6031), `Bulb` 118×156 ×1 (path_id 5852), `Cerchio_1024` 1024×1024 ×105 (path_id 25), `Cerchio_128` 128×128 ×190 (path_id 67), `Cerchio_128` 128×128 ×2 (path_id 34), `CircleBlur` 128×128 ×35 (path_id 5865), `Hint` 218×218 ×4 (path_id 5893), `Home` 151×135 ×2 (path_id 46), `Mano` 302×458 ×1 (path_id 5929), `PowerButtonFrame` 216×216 ×7 (path_id 5955), `Ring` 492×492 ×1 (path_id 5828), `Star2` 118×118 ×5 (path_id 5898), `Stats` 111×125 ×1 (path_id 24), `TokenValueBackground` 98×98 ×7 (path_id 6010), `TokenValueFreeBackground` 51×98 ×7 (path_id 57), `Undo` 218×218 ×5 (path_id 5905), `UnlockIcon` 313×378 ×7 (path_id 40), `WatchAdIcon` 358×397 ×11 (path_id 58), `loader` 500×500 ×14 (path_id 6037)

Exported reference PNGs (decoded, for viewing only): `sprites/118_RINGSORT/Bolt__5993.png`, `sprites/118_RINGSORT/BottleFillIcon1__5851.png`, `sprites/118_RINGSORT/BottleFillIcon2__5924.png`, `sprites/118_RINGSORT/BottleFillIcon3__5908.png`, `sprites/118_RINGSORT/BottleFillIcon4__6031.png`. Shared icons are in `sprites/_shared/` (see `sprites/contact-sheet.png`).

## Limits

- Serialized declarations only: runtime layout, colours set by code, dark-mode switching and animation timing are not established by this pass.
- Canvas units depend on each prefab's CanvasScaler; convert with care (recording specs give pixel measurements).
- No original code was decompiled or copied; sprite PNGs are re-encoded decoded pixels for visual reference only, redistribution rights not established.
