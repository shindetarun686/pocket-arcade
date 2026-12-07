# 57_DOTSBOXES — Dots and Boxes: original in-game UI evidence

Static evidence from the packaged Unity data (`analysis-input/reference/resources/data.unity3d`), decoded read-only with UnityPy + il2cpp-generated type trees. Labels: **[D]** direct serialized object, **[F]** GameInfo flag (static), **[R]** observed in a user recording/spec, **[I]** inferred, **[?]** unknown. Text values are prefab defaults; runtime code can change them. Machine-readable detail: `per-game-ui.json` → `57_DOTSBOXES`.

## Summary

| Aspect | Finding |
|---|---|
| Header controls | Shell TopBar: back = white circle (36.9u) top-left with 2-bar chevron; restart = white circle top-right with RestartIcon; icons tinted #CE8AAA in light mode via DarkModeToggler [D shell]; 2P score; close needs confirmation [F] |
| Level label | none |
| Bottom controls | none |
| Lives / score / timer | 2P score [F] |
| Background / theme | camera #E0D4FF; board #E0D4FF / white static board [D] |
| Completion | shell Victory [I] |
| Failure | shell Defeat/Draw [I] |
| Tutorial / how-to-play | _TUTORIAL 5 steps [D] |
| Notable per-game UI | settings 'Choose the rule: Auto complete boxes' (gear on setup) [D, R] |
| Evidence strength | direct object + recording spec |

## Source objects

- Prefab root `57_DOTSBOXES`: `resources.assets` transform path_id 95117, GameObject path_id 35813, 293 nodes. Root components: .
- `57_DOTSBOXES_TUTORIAL`: `resources.assets` transform 95118, 1108 nodes.
- `57_DOTSBOXES_SETTINGS`: `resources.assets` transform 193130, 18 nodes.
- GameInfo `57_DOTSBOXES`: `sharedassets1.assets` path_id 234 (see `catalog-gameinfo-config.json`).
- Camera `57_DOTSBOXES/DotsBoxesShared/Camera` (path_id 104812): clear colour `#E0D4FFFF`, orthographic size 5.0. Camera clear colour can be covered by scene/UI backgrounds [D].
- Runtime cross-check: recording spec `UIReview/specs-20261124/57_DOTSBOXES.md` [R].

## GameInfo UI flags [F]

`gameColor=#935B97`, `isLevelBased=0`, `isTwoPlayer=1`, `hasTwoPlayerScore=1`, `hasSinglePlayerScoreWithHighScore=0`, `hasStreakAsScore=0`, `hasLanguage=0`, `hasStatistics=0`, `hasMinigameSettings=1`, `hasTutorial=1`, `tutorialIsPaged=1`, `tutorialNumPages=4`, `tutorialRunsInGame=0`, `closeNeedsConfirmation=1`, `forceShowPlayAgainInGameOver=0`, `supportsProgressReset=0`, `pvpScorePosition=2`, `pvpExitPosition=0`, `disableDifficultySelect=0`, `hideScoreFromTop=0`, `forceDarkMode=0`

Shared in-game shell (level1 `Game`, see `summary.md`) supplies back/restart/settings buttons, the `Level N` label, score/streak panels, turn indicators and the generic end screens; which pieces show is decided at runtime from these flags [I].

## Prefab hierarchy (depth ≤ 3; `#` = inactive by default) [D]

```
57_DOTSBOXES
  THIS IS THE OFFLINEGAMES PREFAB
  DotsBoxesShared
    Camera
    Audios
      LineCompletedSFX
      BoxCompletedSFX
    Board
      #Background
      DotsContainer
      LinesRowContainer
      LinesColumnContainer
      BoxesContainer
    BoardStatic
      BackgroundStatic
      LineVerticalStatic1
      LineVerticalStatic2
      LineVerticalStatic3
      LineVerticalStatic4
      LineVerticalStatic5
      LineVerticalStatic6
      LineHorizontalStatic1
      LineHorizontalStatic2
      LineHorizontalStatic3
      LineHorizontalStatic4
      LineHorizontalStatic5
      LineHorizontalStatic6
```

## Text objects (TextMeshPro) [D]

| Path | Text | Size | Colour | Active | GameObject |
|---|---|---|---|---|---|

## Buttons and power-ups [D]

| Path | Kind | Rect (canvas units) | Icons | Labels | Active |
|---|---|---|---|---|---|

## Game settings panel (_SETTINGS prefab) [D]

- `MiniGameSettingsElement/Title`: “Choose the rule” (15.0, `#935B97FF`)
- (hidden) `MiniGameSettingsElement/Description`: “Auto complete boxes” (14.0, `#424952FF`)
- `MiniGameSettingsElement/ToggleElement/Description`: “Auto complete boxes” (13.0, `#424952FF`)

## Tutorial pages (_TUTORIAL prefab) [D]

- `TextStep01`: The objective is to complete boxes by drawing lines
- `TextStep02`: On each turn, players draw a line between two adjacent dots, horizontally or vertically
- `TextStep03`: The player that completes the fourth side of a box claims that box and earns an extra turn
- `TextStep04`: The game ends when no more lines can be drawn on the board
- `TextStep05`: The player who drew the most boxes wins the game!

## UI sprites referenced (name, source rect px, uses) [D]

`BordoCircle` 278×278 ×1 (path_id 69), `Cerchio_1024` 1024×1024 ×215 (path_id 25), `Cerchio_128` 128×128 ×41 (path_id 67), `Cerchio_128` 128×128 ×3 (path_id 34), `Mano` 302×458 ×1 (path_id 5929), `Quad` 16×16 ×103 (path_id 75)

Game-specific icons: none beyond the shared set in `sprites/_shared/` (see `sprites/contact-sheet.png`).

## Limits

- Serialized declarations only: runtime layout, colours set by code, dark-mode switching and animation timing are not established by this pass.
- Canvas units depend on each prefab's CanvasScaler; convert with care (recording specs give pixel measurements).
- No original code was decompiled or copied; sprite PNGs are re-encoded decoded pixels for visual reference only, redistribution rights not established.
