# 76_HANGMAN — Hangman: original in-game UI evidence

Static evidence from the packaged Unity data (`analysis-input/reference/resources/data.unity3d`), decoded read-only with UnityPy + il2cpp-generated type trees. Labels: **[D]** direct serialized object, **[F]** GameInfo flag (static), **[R]** observed in a user recording/spec, **[I]** inferred, **[?]** unknown. Text values are prefab defaults; runtime code can change them. Machine-readable detail: `per-game-ui.json` → `76_HANGMAN`.

## Summary

| Aspect | Finding |
|---|---|
| Header controls | Shell TopBar: back = white circle (36.9u) top-left with 2-bar chevron; restart = white circle top-right with RestartIcon; icons tinted #CE8AAA in light mode via DarkModeToggler [D shell]; streak header (recording: CURRENT STREAK / ALL TIME with crown); language flag button [F, R] |
| Level label | none |
| Bottom controls | keyboard 3 rows + Hint PowerButton centred below (y-568, yellow variant, label hidden) [D] |
| Lives / score / timer | hangman drawing Stage1-6 on purple card #935B98 [D] |
| Background / theme | camera #325873 [D] |
| Completion | own Win popup 'Word Solved' + time 'in 1:02:43' + Next [D] |
| Failure | own Lose popup 'Word not Solved' (glow #FF5F577B, word bg #B03C3C) + Next [D] |
| Tutorial / how-to-play | _TUTORIAL 6 steps [D] |
| Notable per-game UI | flag sprites UK/France/Germany/Italy/Spain/Portugal [D] |
| Evidence strength | direct object + recording spec |

## Source objects

- Prefab root `76_HANGMAN`: `resources.assets` transform path_id 102615, GameObject path_id 77078, 391 nodes. Root components: `JungleFrog.Games.Hangman.Hangman`, `JungleFrog.MichaelShared.DarkModeToggler`.
- `76_HANGMAN_TUTORIAL`: `resources.assets` transform 102619, 231 nodes.
- `76_HANGMAN_SETTINGS`: not present in the bundle.
- GameInfo `76_HANGMAN`: `sharedassets1.assets` path_id 248 (see `catalog-gameinfo-config.json`).
- Camera `76_HANGMAN/Camera` (path_id 104857): clear colour `#325873FF`, orthographic size 4.32. Camera clear colour can be covered by scene/UI backgrounds [D].
- Runtime cross-check: recording spec `UIReview/specs-20261124/76_HANGMAN.md` [R].

## GameInfo UI flags [F]

`gameColor=#E1310D`, `isLevelBased=0`, `isTwoPlayer=0`, `hasTwoPlayerScore=0`, `hasSinglePlayerScoreWithHighScore=0`, `hasStreakAsScore=1`, `hasLanguage=1`, `hasStatistics=1`, `hasMinigameSettings=0`, `hasTutorial=1`, `tutorialIsPaged=1`, `tutorialNumPages=5`, `tutorialRunsInGame=0`, `closeNeedsConfirmation=1`, `forceShowPlayAgainInGameOver=0`, `supportsProgressReset=0`, `pvpScorePosition=2`, `pvpExitPosition=0`, `disableDifficultySelect=0`, `hideScoreFromTop=0`, `forceDarkMode=0`

Shared in-game shell (level1 `Game`, see `summary.md`) supplies back/restart/settings buttons, the `Level N` label, score/streak panels, turn indicators and the generic end screens; which pieces show is decided at runtime from these flags [I].

## Prefab hierarchy (depth ≤ 3; `#` = inactive by default) [D]

```
76_HANGMAN
  Camera
  Canvas
    Board
      BoardShadow
      Board
      Paper1Shadow
      Paper1
      Paper2Shadow
      Paper2
      Background
      Ring
      Ring2
    Hangman
      Base
      Stage1
      Stage2
      Stage3
      Stage4
      Stage5
      Stage6
    Row
      Tile (5)
      Tile (6)
      Tile (7)
      Tile (8)
      Tile (9)
      Tile (10)
      Tile (11)
      Tile (12)
      Tile (13)
    Keyboard
      Row1
      Row2
      Row3
    PowerButtonHint
      Available
      #Locked
      ClickableArea
    Popups
      #Lose
      #Win
```

## Text objects (TextMeshPro) [D]

| Path | Text | Size | Colour | Active | GameObject |
|---|---|---|---|---|---|
| `Canvas/Row/Tile (5)/Text` | # | 72.0 | `#000000FF` | yes | 52801 |
| `Canvas/Keyboard/Row1/Key (1)/Text (TMP)` | B | 56.5 | `#424952FF` | yes | 49199 |
| `Canvas/PowerButtonHint/Available/Label` | Hint | 36.0 | `#FFBF2FFF` | no | 83391 |
| `Canvas/Popups/Lose/Title` | Word not Solved | 85.61 | `#FFFFFFFF` | yes | 53972 |
| `Canvas/Popups/Lose/Row/Tile (5)/Text` | # | 72.0 | `#FF8B86FF` | yes | 55402 |
| `Canvas/Popups/Lose/Button/Content/Text` | Next | 17.0 | `#FFFFFFFF` | yes | 46751 |
| `Canvas/Popups/Win/Title` | Word Solved | 85.61 | `#FFFFFFFF` | yes | 56782 |
| `Canvas/Popups/Win/Row/Tile (5)/Text` | # | 72.0 | `#74CA3DFF` | yes | 12732 |
| `Canvas/Popups/Win/Value ` | in 1:02:43 | 34.28 | `#FFFFFFFF` | yes | 68502 |
| `Canvas/Popups/Win/Button/Content/Text` | Next | 17.0 | `#FFFFFFFF` | yes | 21194 |

## Buttons and power-ups [D]

| Path | Kind | Rect (canvas units) | Icons | Labels | Active |
|---|---|---|---|---|---|
| `Canvas/PowerButtonHint` | JButton,PowerButton | anchor [0.5, 0.5]-[0.5, 0.5] pos [0.0, -568.0] size [196.4, 196.4] scale [0.5, 0.5] | PowerButtonFrame, Hint | Hint | yes |
| `Canvas/Popups/Lose/Button` | Bottone | anchor [0.5, 0.5]-[0.5, 0.5] pos [0.0, -288.0] size [120.0, 45.0] scale [3.0, 3.0] | Home | Next | yes |
| `Canvas/Popups/Win/Button` | Bottone | anchor [0.5, 0.5]-[0.5, 0.5] pos [0.0, -288.0] size [120.0, 45.0] scale [3.0, 3.0] | Home | Next | yes |

## Tutorial pages (_TUTORIAL prefab) [D]

- `TextStep01`: The objective is to guess the hidden word
- `TextStep02`: Tap on letters to complete the hidden word. Correct guesses fill in the blanks
- `TextStep04`: Guessing a wrong letter will draw a piece of the hangman
- `TextStep05`: Complete the hidden word before the last leg of the hangman is drawn
- `TextStep06`: Use <color=#DF1B00>HINT</color> to fill a correct letter
- `TextStep07`: You can also try hidden words in different languages!

## UI sprites referenced (name, source rect px, uses) [D]

`Alone` 256×256 ×3 (path_id 50), `BackgroundCrown` 112×74 ×5 (path_id 43), `BordoCircle` 278×278 ×3 (path_id 69), `BordoRounded` 256×256 ×1 (path_id 72), `Cerchio_1024` 1024×1024 ×73 (path_id 25), `Cerchio_128` 128×128 ×220 (path_id 67), `Flag_France` 200×135 ×1 (path_id 68), `Flag_Germany` 200×135 ×1 (path_id 20), `Flag_Italy` 200×135 ×1 (path_id 61), `Flag_Portugal` 200×135 ×1 (path_id 66), `Flag_Spain` 200×135 ×1 (path_id 63), `Flag_UK` 200×135 ×2 (path_id 27), `Hint` 218×218 ×3 (path_id 5893), `Home` 151×135 ×2 (path_id 46), `Mano` 302×458 ×1 (path_id 5929), `PowerButtonFrame` 216×216 ×1 (path_id 5955), `TokenValueBackground` 98×98 ×1 (path_id 6010), `TokenValueFreeBackground` 51×98 ×1 (path_id 57), `UnlockIcon` 313×378 ×1 (path_id 40), `WatchAdIcon` 358×397 ×1 (path_id 58), `loader` 500×500 ×2 (path_id 6037)

Exported reference PNGs (decoded, for viewing only): `sprites/76_HANGMAN/Flag_France__68.png`, `sprites/76_HANGMAN/Flag_Germany__20.png`, `sprites/76_HANGMAN/Flag_Italy__61.png`, `sprites/76_HANGMAN/Flag_Portugal__66.png`, `sprites/76_HANGMAN/Flag_Spain__63.png`, `sprites/76_HANGMAN/Flag_UK__27.png`. Shared icons are in `sprites/_shared/` (see `sprites/contact-sheet.png`).

## Limits

- Serialized declarations only: runtime layout, colours set by code, dark-mode switching and animation timing are not established by this pass.
- Canvas units depend on each prefab's CanvasScaler; convert with care (recording specs give pixel measurements).
- No original code was decompiled or copied; sprite PNGs are re-encoded decoded pixels for visual reference only, redistribution rights not established.
