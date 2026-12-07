# 117_REVERSI — Reversi: original in-game UI evidence

Static evidence from the packaged Unity data (`analysis-input/reference/resources/data.unity3d`), decoded read-only with UnityPy + il2cpp-generated type trees. Labels: **[D]** direct serialized object, **[F]** GameInfo flag (static), **[R]** observed in a user recording/spec, **[I]** inferred, **[?]** unknown. Text values are prefab defaults; runtime code can change them. Machine-readable detail: `per-game-ui.json` → `117_REVERSI`.

## Summary

| Aspect | Finding |
|---|---|
| Header controls | Shell TopBar: back = white circle (36.9u) top-left with 2-bar chevron; restart = white circle top-right with RestartIcon; icons tinted #CE8AAA in light mode via DarkModeToggler [D shell]; 2P score [F] |
| Level label | none |
| Bottom controls | none |
| Lives / score / timer | 2P score [F] |
| Background / theme | camera #424952; board Quad #424952, black frame [D] |
| Completion | shell Victory/Defeat/Draw [I] |
| Failure | shell Defeat [I] |
| Tutorial / how-to-play | _TUTORIAL 5 steps [D] |
| Notable per-game UI | legal-move dots; Ring sprite [D] |
| Evidence strength | direct object + recording spec |

## Source objects

- Prefab root `117_REVERSI`: `resources.assets` transform path_id 102587, GameObject path_id 32408, 14 nodes. Root components: `JungleFrog.NPlayers.Reversi.ControllerReversi`.
- `117_REVERSI_TUTORIAL`: `resources.assets` transform 102588, 985 nodes.
- `117_REVERSI_SETTINGS`: not present in the bundle.
- GameInfo `117_REVERSI`: `sharedassets1.assets` path_id 205 (see `catalog-gameinfo-config.json`).
- Camera `117_REVERSI/Camera` (path_id 104848): clear colour `#424952FF`, orthographic size 2.5. Camera clear colour can be covered by scene/UI backgrounds [D].
- Runtime cross-check: recording spec `UIReview/specs-20261124/117_REVERSI.md` [R].

## GameInfo UI flags [F]

`gameColor=#325873`, `isLevelBased=0`, `isTwoPlayer=1`, `hasTwoPlayerScore=1`, `hasSinglePlayerScoreWithHighScore=0`, `hasStreakAsScore=0`, `hasLanguage=0`, `hasStatistics=0`, `hasMinigameSettings=0`, `hasTutorial=1`, `tutorialIsPaged=1`, `tutorialNumPages=4`, `tutorialRunsInGame=0`, `closeNeedsConfirmation=0`, `forceShowPlayAgainInGameOver=0`, `supportsProgressReset=0`, `pvpScorePosition=2`, `pvpExitPosition=0`, `disableDifficultySelect=0`, `hideScoreFromTop=0`, `forceDarkMode=0`

Shared in-game shell (level1 `Game`, see `summary.md`) supplies back/restart/settings buttons, the `Level N` label, score/streak panels, turn indicators and the generic end screens; which pieces show is decided at runtime from these flags [I].

## Prefab hierarchy (depth ≤ 3; `#` = inactive by default) [D]

```
117_REVERSI
  Camera
  Canvas
    BoardBackground
      Frame
      Border
    Board
    Dots
      Dot1
      Dot2
      Dot3
      Dot4
      Border
    #DebugInfoText
```

## Text objects (TextMeshPro) [D]

| Path | Text | Size | Colour | Active | GameObject |
|---|---|---|---|---|---|
| `Canvas/DebugInfoText` | Debug Info goes here... ⏎  | 24.0 | `#FFFFFFFF` | no | 65233 |

## Buttons and power-ups [D]

| Path | Kind | Rect (canvas units) | Icons | Labels | Active |
|---|---|---|---|---|---|
| `Canvas/DebugInfoText` | Button | anchor [0.0, 0.0]-[1.0, 0.0] pos [0.0, 0.0] size [0.0, 150.0] |  | Debug Info goes here... ⏎  | no |

## Tutorial pages (_TUTORIAL prefab) [D]

- `TextStep01`: The goal of Reversi is to have the most pieces of your color on the board at the end
- `TextStep02`: Place your piece to trap your opponent’s pieces in a line between two of your own to flip them
- `TextStep03a`: All pieces trapped in a line are flipped to your color after your turn
- `TextStep03b`: All trapped discs in the row, <color=#FF5F57>collum</color> or diagonal, switch to your color after each turn
- `TextStep03c`: All trapped discs in the row, collum or <color=#FF5F57>diagonal</color>, switch to your color after each turn
- `TextStep04`: If there there are no place to put a piece, the player play again
- `TextStep05`: Keep playing until no moves are left or the board is full, and win by having the most pieces of your color

## UI sprites referenced (name, source rect px, uses) [D]

`BordoCircle` 278×278 ×1 (path_id 69), `Cerchio_1024` 1024×1024 ×144 (path_id 25), `Cerchio_128` 128×128 ×211 (path_id 67), `Cerchio_128` 128×128 ×1 (path_id 34), `Cerchio_128_Bucato` 128×128 ×1 (path_id 54), `Mano` 302×458 ×1 (path_id 5929), `Quad` 16×16 ×8 (path_id 75), `Ring` 492×492 ×326 (path_id 5828)

Exported reference PNGs (decoded, for viewing only): `sprites/117_REVERSI/Ring__5828.png`. Shared icons are in `sprites/_shared/` (see `sprites/contact-sheet.png`).

## Limits

- Serialized declarations only: runtime layout, colours set by code, dark-mode switching and animation timing are not established by this pass.
- Canvas units depend on each prefab's CanvasScaler; convert with care (recording specs give pixel measurements).
- No original code was decompiled or copied; sprite PNGs are re-encoded decoded pixels for visual reference only, redistribution rights not established.
