# 141_ARROWS — Pointers: original in-game UI evidence

Static evidence from the packaged Unity data (`analysis-input/reference/resources/data.unity3d`), decoded read-only with UnityPy + il2cpp-generated type trees. Labels: **[D]** direct serialized object, **[F]** GameInfo flag (static), **[R]** observed in a user recording/spec, **[I]** inferred, **[?]** unknown. Text values are prefab defaults; runtime code can change them. Machine-readable detail: `per-game-ui.json` → `141_ARROWS`.

## Summary

| Aspect | Finding |
|---|---|
| Header controls | Shell TopBar: back = white circle (36.9u) top-left with 2-bar chevron; restart = white circle top-right with RestartIcon; icons tinted #CE8AAA in light mode via DarkModeToggler [D shell]; level-based; plus dark CoverTop band #222332F5 (445u) with soft gradient behind header [D] |
| Level label | 'Level N' [F/I shell] |
| Bottom controls | Hint PowerButton bottom-right (x-121,y260 from right) + GridToggleButton bottom-left (x121,y260) (pale circle #C4DBD6 with 3-line grid icon #439D9F) [D] |
| Lives / score / timer | 3 hearts (Heart sprite 155x145) top-centre (y-240) with LifeLost particle; ProgressBar below (y-305, 15u, track #BFDBFF fill #006EFF) [D] |
| Background / theme | camera #2A313A (dark slate) [D]; GameInfo #17B2B7 |
| Completion | NextLevelTransition (standard variants) + ConfettiContainer [D]; tutorial prefab title default 'Brilliant!' |
| Failure | losing 3 lives -> shell 'Level Failed' / extra-life offer [I] |
| Tutorial / how-to-play | _TUTORIAL prefab, 3 steps [D] |
| Notable per-game UI | EmojiToast: white pill, blue #0046FF text, Lottie emoji; messages from EmojiToastConfig: Smart Move!, Great!, Strong Move!, Nice One!, Well Played!, Party Time!, Well Spotted!, Awesome!, fallback 'Keep going!' (cooldown 15 s) [D]; settings 'Visual Effects: Sparkle trail' [D] |
| Evidence strength | direct object + recording |

## Source objects

- Prefab root `141_ARROWS`: `resources.assets` transform path_id 100017, GameObject path_id 50389, 418 nodes. Root components: `JungleFrog.Games.Arrows.ArrowsController`, `JungleFrog.MichaelShared.DarkModeToggler`.
- `141_ARROWS_TUTORIAL`: `resources.assets` transform 99166, 289 nodes.
- `141_ARROWS_SETTINGS`: `resources.assets` transform 230641, 18 nodes.
- GameInfo `141_ARROWS`: `sharedassets1.assets` path_id 218 (see `catalog-gameinfo-config.json`).
- Camera `141_ARROWS/Camera` (path_id 104803): clear colour `#2A313AFF`, orthographic size 5.41. Camera clear colour can be covered by scene/UI backgrounds [D].
- Runtime cross-check: `UIReview/pointers-flow-review-20261124/ (recording)` [R].

## GameInfo UI flags [F]

`gameColor=#17B2B7`, `isLevelBased=1`, `isTwoPlayer=0`, `hasTwoPlayerScore=0`, `hasSinglePlayerScoreWithHighScore=0`, `hasStreakAsScore=0`, `hasLanguage=0`, `hasStatistics=0`, `hasMinigameSettings=1`, `hasTutorial=1`, `tutorialIsPaged=1`, `tutorialNumPages=3`, `tutorialRunsInGame=0`, `closeNeedsConfirmation=0`, `forceShowPlayAgainInGameOver=1`, `supportsProgressReset=1`, `pvpScorePosition=2`, `pvpExitPosition=0`, `disableDifficultySelect=0`, `hideScoreFromTop=0`, `forceDarkMode=0`

Shared in-game shell (level1 `Game`, see `summary.md`) supplies back/restart/settings buttons, the `Level N` label, score/streak panels, turn indicators and the generic end screens; which pieces show is decided at runtime from these flags [I].

## Prefab hierarchy (depth ≤ 3; `#` = inactive by default) [D]

```
141_ARROWS
  Camera
  Canvas
    GameArea
      Mask
    UI
      CoverTop
      #CoverBottom
      PowerButtonHint
      GridToggleButton
      LivesController
      ProgressBar
      #EmojiDebugTimer
      #DebugInfoText
    ScaleAdjForEmojiToast
      #EmojiToast
    NextLevel
      #Old
      #EveryLevel
      #Every10s
      #Every100s
      #Every1000s
      #Wisdom
      #EndScreenButtons
    ConfettiContainer
  AudioSource
```

## Text objects (TextMeshPro) [D]

| Path | Text | Size | Colour | Active | GameObject |
|---|---|---|---|---|---|
| `Canvas/UI/PowerButtonHint/Available/Label` | Hint | 36.0 | `#FFBF2FFF` | no | 51589 |
| `Canvas/UI/EmojiDebugTimer/Countdown` | time: 00:00:00 | 23.0 | `#000000FF` | yes | 45705 |
| `Canvas/UI/EmojiDebugTimer/Status` | status: start | 23.0 | `#000000FF` | yes | 40200 |
| `Canvas/NextLevel/EveryLevel/Title` | next puzzle | 122.37 | `#FFB600FF` | yes | 30976 |
| `Canvas/NextLevel/Every10s/Title` | next puzzle | 122.37 | `#E92BC6FF` | yes | 17385 |

## Buttons and power-ups [D]

| Path | Kind | Rect (canvas units) | Icons | Labels | Active |
|---|---|---|---|---|---|
| `Canvas/UI/PowerButtonHint` | JButton,PowerButton | anchor [1.0, 0.0]-[1.0, 0.0] pos [-121.0, 260.0] size [100.0, 100.0] scale [0.6, 0.6] | PowerButtonFrame, Hint | Hint | yes |
| `Canvas/UI/GridToggleButton` | JButton | anchor [0.0, 0.0]-[0.0, 0.0] pos [121.0, 260.0] size [100.0, 100.0] scale [0.6, 0.6] | PowerButtonFrame, TileShadow |  | yes |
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

- `MiniGameSettingsElement/Title`: “Visual Effects” (15.0, `#935B97FF`)
- `MiniGameSettingsElement/ComboEffectToggleElement/Description`: “Sparkle trail” (13.0, `#424952FF`)

## Tutorial pages (_TUTORIAL prefab) [D]

- `TextStep01`: Tap pointers to move them off the board.
- `TextStep02`: Make sure their path is clear. If they hit a blocking pointer, you lose a life.
- `TextStep03`: Choose the right order to remove pointers, and clear the level without losing your 3 lives.

## UI sprites referenced (name, source rect px, uses) [D]

`Alone` 256×256 ×7 (path_id 50), `BackgroundCrown` 112×74 ×1 (path_id 43), `BordoCircle` 278×278 ×1 (path_id 69), `Cerchio_1024` 1024×1024 ×73 (path_id 25), `Cerchio_128` 128×128 ×144 (path_id 67), `Cerchio_128` 128×128 ×5 (path_id 34), `GradienteBiancoVerticale1` 341×170 ×3 (path_id 22), `Heart` 155×145 ×12 (path_id 5801), `Hint` 218×218 ×4 (path_id 5893), `Home` 151×135 ×1 (path_id 46), `Mano` 302×458 ×1 (path_id 5929), `PowerButtonFrame` 216×216 ×4 (path_id 5955), `Quad` 16×16 ×2 (path_id 75), `Star2` 118×118 ×6 (path_id 5898), `Stats` 111×125 ×1 (path_id 24), `TileShadow` 226×65 ×2 (path_id 5825), `TokenValueBackground` 98×98 ×2 (path_id 6010), `TokenValueFreeBackground` 51×98 ×2 (path_id 57), `UnlockIcon` 313×378 ×2 (path_id 40), `WatchAdIcon` 358×397 ×4 (path_id 58), `loader` 500×500 ×4 (path_id 6037)

Exported reference PNGs (decoded, for viewing only): `sprites/141_ARROWS/TileShadow__5825.png`. Shared icons are in `sprites/_shared/` (see `sprites/contact-sheet.png`).

## Limits

- Serialized declarations only: runtime layout, colours set by code, dark-mode switching and animation timing are not established by this pass.
- Canvas units depend on each prefab's CanvasScaler; convert with care (recording specs give pixel measurements).
- No original code was decompiled or copied; sprite PNGs are re-encoded decoded pixels for visual reference only, redistribution rights not established.
