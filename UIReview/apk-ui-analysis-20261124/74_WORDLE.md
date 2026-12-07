# 74_WORDLE — Word Guess: original in-game UI evidence

Static evidence from the packaged Unity data (`analysis-input/reference/resources/data.unity3d`), decoded read-only with UnityPy + il2cpp-generated type trees. Labels: **[D]** direct serialized object, **[F]** GameInfo flag (static), **[R]** observed in a user recording/spec, **[I]** inferred, **[?]** unknown. Text values are prefab defaults; runtime code can change them. Machine-readable detail: `per-game-ui.json` → `74_WORDLE`.

## Summary

| Aspect | Finding |
|---|---|
| Header controls | Shell TopBar: back = white circle (36.9u) top-left with 2-bar chevron; restart = white circle top-right with RestartIcon; icons tinted #CE8AAA in light mode via DarkModeToggler [D shell]; streak header; language flag dropdown (hasLanguage) [F, D shell] |
| Level label | none |
| Bottom controls | keyboard (3 rows, DEL key), wide 'Submit' button (430x80) + pink Hint PowerButton to its right [D] |
| Lives / score / timer | 6 rows of 5 tiles [D] |
| Background / theme | camera #FFECCE (cream) [D] |
| Completion | shell success [I] |
| Failure | shell 'Level Failed' with 'The correct answer is:' + letter tiles [D shell] |
| Tutorial / how-to-play | _TUTORIAL 8 steps [D] |
| Notable per-game UI | 'Invalid Word' red #E53537 [D] |
| Evidence strength | direct object |

## Source objects

- Prefab root `74_WORDLE`: `resources.assets` transform path_id 102617, GameObject path_id 77080, 197 nodes. Root components: `JungleFrog.Games.Wordle.Wordle`, `JungleFrog.MichaelShared.DarkModeToggler`.
- `74_WORDLE_TUTORIAL`: `resources.assets` transform 87092, 170 nodes.
- `74_WORDLE_SETTINGS`: not present in the bundle.
- GameInfo `74_WORDLE`: `sharedassets1.assets` path_id 246 (see `catalog-gameinfo-config.json`).
- Camera `74_WORDLE/Camera` (path_id 104859): clear colour `#FFECCEFF`, orthographic size 5.41. Camera clear colour can be covered by scene/UI backgrounds [D].

## GameInfo UI flags [F]

`gameColor=#FFBF2F`, `isLevelBased=0`, `isTwoPlayer=0`, `hasTwoPlayerScore=0`, `hasSinglePlayerScoreWithHighScore=0`, `hasStreakAsScore=1`, `hasLanguage=1`, `hasStatistics=1`, `hasMinigameSettings=0`, `hasTutorial=1`, `tutorialIsPaged=1`, `tutorialNumPages=7`, `tutorialRunsInGame=0`, `closeNeedsConfirmation=0`, `forceShowPlayAgainInGameOver=0`, `supportsProgressReset=0`, `pvpScorePosition=2`, `pvpExitPosition=0`, `disableDifficultySelect=0`, `hideScoreFromTop=0`, `forceDarkMode=0`

Shared in-game shell (level1 `Game`, see `summary.md`) supplies back/restart/settings buttons, the `Level N` label, score/streak panels, turn indicators and the generic end screens; which pieces show is decided at runtime from these flags [I].

## Prefab hierarchy (depth ≤ 3; `#` = inactive by default) [D]

```
74_WORDLE
  Camera
  Canvas
    Board
      Row
      Row
      Row
      Row
      Row
      Row
    #InvalidWord
    Keyboard
      Row1
      Row2
      Row3
    SubmitButton
      Text (TMP)
    PowerButtonHint
      Available
      #Locked
      ClickableArea
```

## Text objects (TextMeshPro) [D]

| Path | Text | Size | Colour | Active | GameObject |
|---|---|---|---|---|---|
| `Canvas/Board/Row/<>Tile/Text` | A | 72.0 | `#FFFFFFFF` | yes | 34820 |
| `Canvas/InvalidWord` | Invalid Word | 40.0 | `#E53537FF` | no | 42948 |
| `Canvas/Keyboard/Row1/Key (1)/Text (TMP)` | Q | 57.32 | `#424952FF` | yes | 59187 |
| `Canvas/Keyboard/Row1/Key (2)/Text (TMP)` | B | 57.32 | `#424952FF` | yes | 46746 |
| `Canvas/Keyboard/Row3/Key (8)/Text (TMP)` | DEL | 51.7 | `#FFFFFF00` | yes | 10084 |
| `Canvas/SubmitButton/Text (TMP)` | Submit | 37.0 | `#FFFFFFFF` | yes | 72021 |
| `Canvas/PowerButtonHint/Available/Label` | Hint | 36.0 | `#FFBF2FFF` | no | 86043 |

## Buttons and power-ups [D]

| Path | Kind | Rect (canvas units) | Icons | Labels | Active |
|---|---|---|---|---|---|
| `Canvas/SubmitButton` | Button | anchor [0.5, 0.0]-[0.5, 0.0] pos [-34.0, 257.0] size [430.0, 80.0] |  | Submit | yes |
| `Canvas/PowerButtonHint` | JButton,PowerButton | anchor [0.5, 0.0]-[0.5, 0.0] pos [250.0, 257.0] size [100.0, 100.0] scale [0.4, 0.4] | PowerButtonFrame, Hint | Hint | yes |

## Tutorial pages (_TUTORIAL prefab) [D]

- `TextStep01`: You have <color=#DF1B00>SIX</color> attempts to guess the hidden word
- `TextStep02`: For each guess, write a <color=#DF1B00>valid word</color> using the game keyboard
- `TextStep03`: Click <color=#DF1B00>SUBMIT</color> to submit your guess. The tiles will be colored to show how close your guess was to the hidden word.
- `TextStep03b`: <color=#32B744>Green</color> letters are correct and in the right position
- `TextStep03c`: <color=#FFBF2F>Yellow</color> letters are correct but in the wrong position
- `TextStep03d`: <color=#565758>Gray</color> letters are not in the word
- `TextStep04`: If you feel <color=#DF1B00>stuck</color>, you can tap <color=#DF1B00>HINT</color> for some help!
- `TextStep05`: Now it's your turn, good luck guessing!

## UI sprites referenced (name, source rect px, uses) [D]

`Alone` 256×256 ×1 (path_id 50), `BordoCircle` 278×278 ×1 (path_id 69), `Cerchio_1024` 1024×1024 ×65 (path_id 25), `Cerchio_128` 128×128 ×89 (path_id 67), `Hint` 218×218 ×3 (path_id 5893), `Mano` 302×458 ×1 (path_id 5929), `PowerButtonFrame` 216×216 ×1 (path_id 5955), `TokenValueBackground` 98×98 ×1 (path_id 6010), `TokenValueFreeBackground` 51×98 ×1 (path_id 57), `UnlockIcon` 313×378 ×1 (path_id 40), `WatchAdIcon` 358×397 ×1 (path_id 58), `loader` 500×500 ×2 (path_id 6037)

Game-specific icons: none beyond the shared set in `sprites/_shared/` (see `sprites/contact-sheet.png`).

## Limits

- Serialized declarations only: runtime layout, colours set by code, dark-mode switching and animation timing are not established by this pass.
- Canvas units depend on each prefab's CanvasScaler; convert with care (recording specs give pixel measurements).
- No original code was decompiled or copied; sprite PNGs are re-encoded decoded pixels for visual reference only, redistribution rights not established.
