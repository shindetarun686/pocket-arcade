# 152_MATCHINGNUMBERS — Matching Numbers: original in-game UI evidence

Static evidence from the packaged Unity data (`analysis-input/reference/resources/data.unity3d`), decoded read-only with UnityPy + il2cpp-generated type trees. Labels: **[D]** direct serialized object, **[F]** GameInfo flag (static), **[R]** observed in a user recording/spec, **[I]** inferred, **[?]** unknown. Text values are prefab defaults; runtime code can change them. Machine-readable detail: `per-game-ui.json` → `152_MATCHINGNUMBERS`.

## Summary

| Aspect | Finding |
|---|---|
| Header controls | Shell TopBar: back = white circle (36.9u) top-left with 2-bar chevron; restart = white circle top-right with RestartIcon; icons tinted #CE8AAA in light mode via DarkModeToggler [D shell]; score header (hasSinglePlayerScoreWithHighScore) = mode+score panel and crowned high-score panel [F, D shell]; recording: 'MEDIUM MODE 0 / ALL TIME 5' |
| Level label | 'Stage N' label (prefab TMP 10, #7D7D7D; recording #ABACC3) under header; not 'Level' [D, R] |
| Bottom controls | 4 PowerButtons: Undo (bottom-left), Shuffle (Reshuffle icon), Hint, Add (bottom-right) [D] |
| Lives / score / timer | none; score + high score in header [F] |
| Background / theme | camera #FFFFFF (white page) [D, R] |
| Completion | stage clear -> NextLevel transition present in prefab [D]; score gain effects |
| Failure | 'No more matches!' prompt (blue #0046FF text) then shell score Game Over [D, I] |
| Tutorial / how-to-play | _TUTORIAL prefab 7 steps [D] |
| Notable per-game UI | grid with frame border_4px #A7AEC1, top/bottom gradients; EmojiToast [D] |
| Evidence strength | direct object + recording |

## Source objects

- Prefab root `152_MATCHINGNUMBERS`: `resources.assets` transform path_id 88795, GameObject path_id 45196, 558 nodes. Root components: `JungleFrog.Games.MatchingNumbers.MatchingNumbersController`, `JungleFrog.Games.MatchingNumbers.MatchingNumbersEmojiToastController`, `JungleFrog.MichaelShared.DarkModeToggler`.
- `152_MATCHINGNUMBERS_TUTORIAL`: `resources.assets` transform 88788, 252 nodes.
- `152_MATCHINGNUMBERS_SETTINGS`: not present in the bundle.
- GameInfo `152_MATCHINGNUMBERS`: `sharedassets1.assets` path_id 221 (see `catalog-gameinfo-config.json`).
- Camera `152_MATCHINGNUMBERS/Camera` (path_id 104823): clear colour `#FFFFFF00`, orthographic size 5.0. Camera clear colour can be covered by scene/UI backgrounds [D].
- Runtime cross-check: recording spec `UIReview/specs-20261124/152_MATCHINGNUMBERS.md` [R].

## GameInfo UI flags [F]

`gameColor=#02C1EF`, `isLevelBased=0`, `isTwoPlayer=0`, `hasTwoPlayerScore=0`, `hasSinglePlayerScoreWithHighScore=1`, `hasStreakAsScore=0`, `hasLanguage=0`, `hasStatistics=0`, `hasMinigameSettings=0`, `hasTutorial=1`, `tutorialIsPaged=1`, `tutorialNumPages=7`, `tutorialRunsInGame=0`, `closeNeedsConfirmation=0`, `forceShowPlayAgainInGameOver=1`, `supportsProgressReset=1`, `pvpScorePosition=2`, `pvpExitPosition=0`, `disableDifficultySelect=0`, `hideScoreFromTop=0`, `forceDarkMode=0`

Shared in-game shell (level1 `Game`, see `summary.md`) supplies back/restart/settings buttons, the `Level N` label, score/streak panels, turn indicators and the generic end screens; which pieces show is decided at runtime from these flags [I].

## Prefab hierarchy (depth ≤ 3; `#` = inactive by default) [D]

```
152_MATCHINGNUMBERS
  Canvas
    Container
      GameHudView
      GridView
      EmojiToast
  Camera
  NextLevelCanvas
    #NextLevel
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
| `Canvas/Container/GameHudView/stageCount` | Stage 1 | 10.0 | `#7D7D7DFF` | yes | 19458 |
| `Canvas/Container/GameHudView/PowerButtonUndo/Available/Label` | Undo | 50.0 | `#FFBF2FFF` | yes | 34055 |
| `Canvas/Container/GameHudView/PowerButtonHint/Available/Label` | Hint | 50.0 | `#FFBF2FFF` | yes | 44680 |
| `Canvas/Container/GameHudView/PowerButtonAdd/Available/Label` | Add | 50.0 | `#FFBF2FFF` | yes | 34056 |
| `Canvas/Container/GameHudView/PowerButtonShuffle/Available/Label` | Shuffle | 50.0 | `#FFBF2FFF` | yes | 30136 |
| `Canvas/Container/GridView/NoMoreMatchesPrompt/MessageBackdrop/Message` | No more matches! | 17.65 | `#0046FFFF` | yes | 86280 |
| `NextLevelCanvas/NextLevel/EveryLevel/Title` | next puzzle | 122.37 | `#FFB600FF` | yes | 44378 |
| `NextLevelCanvas/NextLevel/Every10s/Title` | next puzzle | 122.37 | `#E92BC6FF` | yes | 8877 |

## Buttons and power-ups [D]

| Path | Kind | Rect (canvas units) | Icons | Labels | Active |
|---|---|---|---|---|---|
| `Canvas/Container/GameHudView/PowerButtonUndo` | JButton,PowerButton | anchor [0.0, 0.0]-[0.0, 0.0] pos [22.0, 32.0] size [128.0, 128.0] scale [0.18, 0.18] | PowerButtonFrame, Undo | Undo | yes |
| `Canvas/Container/GameHudView/PowerButtonHint` | JButton,PowerButton | anchor [1.0, 0.0]-[1.0, 0.0] pos [-84.0, 32.0] size [128.0, 128.0] scale [0.18, 0.18] | PowerButtonFrame, Hint | Hint | yes |
| `Canvas/Container/GameHudView/PowerButtonAdd` | JButton,PowerButton | anchor [1.0, 0.0]-[1.0, 0.0] pos [-22.0, 32.0] size [128.0, 128.0] scale [0.18, 0.18] | PowerButtonFrame, Add | Add | yes |
| `Canvas/Container/GameHudView/PowerButtonShuffle` | JButton,PowerButton | anchor [0.0, 0.0]-[0.0, 0.0] pos [84.0, 32.0] size [128.0, 128.0] scale [0.18, 0.18] | PowerButtonFrame, Reshuffle | Shuffle | yes |
| `LevelCanvas/NextLevel/EndScreenButtons/ButtonsBar/ButtonHome` | Bottone | anchor [0.0, 1.0]-[0.0, 1.0] pos [60.0, -26.0] size [45.0, 45.0] | Home | Play Again | yes |
| `lCanvas/NextLevel/EndScreenButtons/ButtonsBar/ButtonContinue` | Bottone | anchor [0.0, 1.0]-[0.0, 1.0] pos [167.1, -26.0] size [145.3, 45.0] |  | Play Again | yes |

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

- `TextStep01`: Match number pairs to clear them from the board. A valid pair is either 2 identical numbers, or 2 numbers that add up to 10.
- `TextStep02`: Numbers can be matched vertically, horizontally, or diagonally.
- `TextStep03`: Clear pairs to score points, and open new paths to make more matches.
- `TextStep04`: The number at the end of a line can also be matched with the first on the next row.
- `TextStep05`: Stuck? You can also add more numbers to the board, up to 5 times. Only numbers currently on the board appear.
- `TextStep06`: Clear the board and keep matching to score as many points as you can!
- `TextStep07`: If no matches are possible, and no remaining new numbers to be called, it’s game over! But you can always ask for a hint at any time!

## UI sprites referenced (name, source rect px, uses) [D]

`Add` 218×218 ×3 (path_id 5866), `Alone` 256×256 ×7 (path_id 50), `BackgroundCrown` 112×74 ×2 (path_id 43), `BordoCircle` 278×278 ×1 (path_id 69), `Cerchio_1024` 1024×1024 ×76 (path_id 25), `Cerchio_128` 128×128 ×146 (path_id 67), `Cerchio_128` 128×128 ×20 (path_id 34), `DifficultyEmoji_Horn` 256×256 ×6 (path_id 76), `DifficultyEmoji_Mouth` 87×48 ×3 (path_id 55), `GradienteBiancoVerticale1` 341×170 ×2 (path_id 22), `Hint` 218×218 ×3 (path_id 5893), `Home` 151×135 ×1 (path_id 46), `Impatto` 256×512 ×2 (path_id 5902), `Mano` 302×458 ×1 (path_id 5929), `PowerButtonFrame` 216×216 ×7 (path_id 5955), `Quad` 16×16 ×7 (path_id 75), `RatingStar_Emply` 277×265 ×1 (path_id 81), `Reshuffle` 218×218 ×2 (path_id 5968), `Square` 4×4 ×1 (path_id 5982), `Star2` 118×118 ×3 (path_id 5898), `Stats` 111×125 ×1 (path_id 24), `TokenValueBackground` 98×98 ×5 (path_id 6010), `TokenValueFreeBackground` 51×98 ×5 (path_id 57), `Trophy` 272×272 ×3 (path_id 65), `UIMask` 32×32 ×1 (path_id 5796), `Undo` 218×218 ×4 (path_id 5905), `UnlockIcon` 313×378 ×4 (path_id 40), `WatchAdIcon` 358×397 ×7 (path_id 58), `border_4px` 16×16 ×1 (path_id 5832), `loader` 500×500 ×10 (path_id 6037)

Exported reference PNGs (decoded, for viewing only): `sprites/152_MATCHINGNUMBERS/Reshuffle__5968.png`. Shared icons are in `sprites/_shared/` (see `sprites/contact-sheet.png`).

## Limits

- Serialized declarations only: runtime layout, colours set by code, dark-mode switching and animation timing are not established by this pass.
- Canvas units depend on each prefab's CanvasScaler; convert with care (recording specs give pixel measurements).
- No original code was decompiled or copied; sprite PNGs are re-encoded decoded pixels for visual reference only, redistribution rights not established.
