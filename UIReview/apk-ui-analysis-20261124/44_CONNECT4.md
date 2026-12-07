# 44_CONNECT4 — 4 in a row: original in-game UI evidence

Static evidence from the packaged Unity data (`analysis-input/reference/resources/data.unity3d`), decoded read-only with UnityPy + il2cpp-generated type trees. Labels: **[D]** direct serialized object, **[F]** GameInfo flag (static), **[R]** observed in a user recording/spec, **[I]** inferred, **[?]** unknown. Text values are prefab defaults; runtime code can change them. Machine-readable detail: `per-game-ui.json` → `44_CONNECT4`.

## Summary

| Aspect | Finding |
|---|---|
| Header controls | Shell TopBar: back = white circle (36.9u) top-left with 2-bar chevron; restart = white circle top-right with RestartIcon; icons tinted #CE8AAA in light mode via DarkModeToggler [D shell]; 2P score [F] |
| Level label | none |
| Bottom controls | none |
| Lives / score / timer | 2P score [F] |
| Background / theme | camera #525B67; Connect4Grid #1F272E over #545C65 [D] |
| Completion | WinnerLine + shell Victory [D, I] |
| Failure | shell Defeat/Draw [I] |
| Tutorial / how-to-play | _TUTORIAL 6 steps [D] |
| Notable per-game UI | floating piece, drag-drop [D] |
| Evidence strength | direct object + recording spec |

## Source objects

- Prefab root `44_CONNECT4`: `resources.assets` transform path_id 96937, GameObject path_id 29333, 31 nodes. Root components: .
- `44_CONNECT4_TUTORIAL`: `resources.assets` transform 96936, 115 nodes.
- `44_CONNECT4_SETTINGS`: not present in the bundle.
- GameInfo `44_CONNECT4`: `sharedassets1.assets` path_id 231 (see `catalog-gameinfo-config.json`).
- Camera `44_CONNECT4/Connect4Shared/Camera` (path_id 104850): clear colour `#525B67FF`, orthographic size 8.86. Camera clear colour can be covered by scene/UI backgrounds [D].
- Runtime cross-check: recording spec `UIReview/specs-20261124/44_CONNECT4.md` [R].

## GameInfo UI flags [F]

`gameColor=#325873`, `isLevelBased=0`, `isTwoPlayer=1`, `hasTwoPlayerScore=1`, `hasSinglePlayerScoreWithHighScore=0`, `hasStreakAsScore=0`, `hasLanguage=0`, `hasStatistics=0`, `hasMinigameSettings=0`, `hasTutorial=1`, `tutorialIsPaged=1`, `tutorialNumPages=6`, `tutorialRunsInGame=0`, `closeNeedsConfirmation=0`, `forceShowPlayAgainInGameOver=0`, `supportsProgressReset=0`, `pvpScorePosition=2`, `pvpExitPosition=0`, `disableDifficultySelect=0`, `hideScoreFromTop=0`, `forceDarkMode=0`

Shared in-game shell (level1 `Game`, see `summary.md`) supplies back/restart/settings buttons, the `Level N` label, score/streak panels, turn indicators and the generic end screens; which pieces show is decided at runtime from these flags [I].

## Prefab hierarchy (depth ≤ 3; `#` = inactive by default) [D]

```
44_CONNECT4
  THIS IS THE OFFLINEGAMES PREFAB
  Connect4Shared
    Camera
    Board
      background
    Piece_Red
      HitPosition
    Piece_Blue
      HitPosition
    FloatingPiece
      Red
      Blue
    ExitBlocker
    TouchInputs
      trigger0
      trigger0 (1)
      trigger0 (2)
      trigger0 (3)
      trigger0 (4)
      trigger0 (5)
      trigger0 (6)
    WinnerLine
```

## Text objects (TextMeshPro) [D]

| Path | Text | Size | Colour | Active | GameObject |
|---|---|---|---|---|---|

## Buttons and power-ups [D]

| Path | Kind | Rect (canvas units) | Icons | Labels | Active |
|---|---|---|---|---|---|

## Tutorial pages (_TUTORIAL prefab) [D]

- `TextStep01`: Drag then release your piece to drop it into a column. Or just tap to choose the column
- `TextStep02`: You and your opponent will take turns dropping one piece each. Strategize wisely
- `TextStep03`: The aim of the game is to get 4 of your pieces in a line, before your opponent
- `TextStep04`: Make sure you block your opponent from getting 4 in a row!
- `TextStep05`: Be the first to get four of your pieces in a row horizontally, vertically, or diagonally
- `TextStep06`: Once a column is full, you cannot drop there. If the whole grid is full without 4 in a row, it's a draw!

## UI sprites referenced (name, source rect px, uses) [D]

`BordoCircle` 278×278 ×1 (path_id 69), `Cerchio_1024` 1024×1024 ×10 (path_id 25), `Cerchio_128` 128×128 ×4 (path_id 34), `Connect4Grid` 1024×955 ×2 (path_id 6057), `GradienteBiancoVerticale1` 341×170 ×1 (path_id 22), `GradienteBiancoVerticale2` 341×170 ×1 (path_id 79), `Mano` 302×458 ×1 (path_id 5929), `Quad` 16×16 ×12 (path_id 75), `Snake_Corpo` 128×128 ×46 (path_id 6005), `Square` 256×256 ×9 (path_id 6097), `Square` 256×256 ×1 (path_id 6095)

Exported reference PNGs (decoded, for viewing only): `sprites/44_CONNECT4/Connect4Grid__6057.png`, `sprites/44_CONNECT4/GradienteBiancoVerticale2__79.png`, `sprites/44_CONNECT4/Snake_Corpo__6005.png`. Shared icons are in `sprites/_shared/` (see `sprites/contact-sheet.png`).

## Limits

- Serialized declarations only: runtime layout, colours set by code, dark-mode switching and animation timing are not established by this pass.
- Canvas units depend on each prefab's CanvasScaler; convert with care (recording specs give pixel measurements).
- No original code was decompiled or copied; sprite PNGs are re-encoded decoded pixels for visual reference only, redistribution rights not established.
