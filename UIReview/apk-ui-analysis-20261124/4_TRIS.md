# 4_TRIS — Tic Tac Toe: original in-game UI evidence

Static evidence from the packaged Unity data (`analysis-input/reference/resources/data.unity3d`), decoded read-only with UnityPy + il2cpp-generated type trees. Labels: **[D]** direct serialized object, **[F]** GameInfo flag (static), **[R]** observed in a user recording/spec, **[I]** inferred, **[?]** unknown. Text values are prefab defaults; runtime code can change them. Machine-readable detail: `per-game-ui.json` → `4_TRIS`.

## Summary

| Aspect | Finding |
|---|---|
| Header controls | Shell TopBar: back = white circle (36.9u) top-left with 2-bar chevron; restart = white circle top-right with RestartIcon; icons tinted #CE8AAA in light mode via DarkModeToggler [D shell]; PvP layout positions (pvpScore/Exit=1) [F] |
| Level label | none |
| Bottom controls | none |
| Lives / score / timer | 2P score bar [F] |
| Background / theme | camera #424952 [D] |
| Completion | white winning line (RigaBianca) + shell Victory/BLUE/RED WINS [D, I] |
| Failure | shell Defeat/Draw [I] |
| Tutorial / how-to-play | _TUTORIAL 4 steps [D] |
| Notable per-game UI | Tris_X / Tris_O sprites (O tinted #00ACF7) [D] |
| Evidence strength | direct object + recording spec |

## Source objects

- Prefab root `4_TRIS`: `resources.assets` transform path_id 91817, GameObject path_id 29037, 29 nodes. Root components: `JungleFrog.NPlayers.Tris.ControllerTris`.
- `4_TRIS_TUTORIAL`: `resources.assets` transform 91815, 79 nodes.
- `4_TRIS_SETTINGS`: not present in the bundle.
- GameInfo `4_TRIS`: `sharedassets1.assets` path_id 233 (see `catalog-gameinfo-config.json`).
- Camera `4_TRIS/Camera` (path_id 104814): clear colour `#424952FF`, orthographic size 5.0. Camera clear colour can be covered by scene/UI backgrounds [D].
- Runtime cross-check: recording spec `UIReview/specs-20261124/4_TRIS.md` [R].

## GameInfo UI flags [F]

`gameColor=#10A8CF`, `isLevelBased=0`, `isTwoPlayer=1`, `hasTwoPlayerScore=1`, `hasSinglePlayerScoreWithHighScore=0`, `hasStreakAsScore=0`, `hasLanguage=0`, `hasStatistics=0`, `hasMinigameSettings=0`, `hasTutorial=1`, `tutorialIsPaged=1`, `tutorialNumPages=4`, `tutorialRunsInGame=0`, `closeNeedsConfirmation=0`, `forceShowPlayAgainInGameOver=0`, `supportsProgressReset=0`, `pvpScorePosition=1`, `pvpExitPosition=1`, `disableDifficultySelect=0`, `hideScoreFromTop=0`, `forceDarkMode=0`

Shared in-game shell (level1 `Game`, see `summary.md`) supplies back/restart/settings buttons, the `Level N` label, score/streak panels, turn indicators and the generic end screens; which pieces show is decided at runtime from these flags [I].

## Prefab hierarchy (depth ≤ 3; `#` = inactive by default) [D]

```
4_TRIS
  Camera
  Sfondo
    PoolO
      Cerchio
    PoolX
      Croce
    Barre
    Barre
    Barre
    Barre
    Trigger_0
    Trigger_1
    Trigger_2
    Trigger_3
    Trigger_4
    Trigger_5
    Trigger_6
    Trigger_7
    Trigger_8
    ContainerSegni
    #RigaBianca_0
    #RigaBianca_1
    #RigaBianca_2
    #RigaBianca_3
    #RigaBianca_4
    #RigaBianca_5
    #RigaBianca_6
    #RigaBianca_7
```

## Text objects (TextMeshPro) [D]

| Path | Text | Size | Colour | Active | GameObject |
|---|---|---|---|---|---|

## Buttons and power-ups [D]

| Path | Kind | Rect (canvas units) | Icons | Labels | Active |
|---|---|---|---|---|---|

## Tutorial pages (_TUTORIAL prefab) [D]

- `TextStep01`: Tap on an empty space to place your symbol
- `TextStep02`: Your goal is to get 3 in a row, horizontally, vertically, or diagonally, before your opponent
- `TextStep03`: If all spaces are filled without a winner, the game is a draw
- `TextStep04`: Whoever gets 3 in a row first, wins. Good luck!

## UI sprites referenced (name, source rect px, uses) [D]

`BordoCircle` 278×278 ×1 (path_id 69), `Cerchio_1024` 1024×1024 ×10 (path_id 25), `Cerchio_128` 128×128 ×4 (path_id 34), `GradienteBiancoVerticale2` 341×170 ×1 (path_id 79), `Mano` 302×458 ×1 (path_id 5929), `Quad` 16×16 ×24 (path_id 75), `Tris_O` 256×256 ×7 (path_id 5875), `Tris_X` 256×256 ×13 (path_id 6018)

Exported reference PNGs (decoded, for viewing only): `sprites/4_TRIS/Tris_O__5875.png`, `sprites/4_TRIS/Tris_X__6018.png`. Shared icons are in `sprites/_shared/` (see `sprites/contact-sheet.png`).

## Limits

- Serialized declarations only: runtime layout, colours set by code, dark-mode switching and animation timing are not established by this pass.
- Canvas units depend on each prefab's CanvasScaler; convert with care (recording specs give pixel measurements).
- No original code was decompiled or copied; sprite PNGs are re-encoded decoded pixels for visual reference only, redistribution rights not established.
