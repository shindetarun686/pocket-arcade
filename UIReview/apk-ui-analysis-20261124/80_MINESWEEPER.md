# 80_MINESWEEPER — Minesweeper: original in-game UI evidence

Static evidence from the packaged Unity data (`analysis-input/reference/resources/data.unity3d`), decoded read-only with UnityPy + il2cpp-generated type trees. Labels: **[D]** direct serialized object, **[F]** GameInfo flag (static), **[R]** observed in a user recording/spec, **[I]** inferred, **[?]** unknown. Text values are prefab defaults; runtime code can change them. Machine-readable detail: `per-game-ui.json` → `80_MINESWEEPER`.

## Summary

| Aspect | Finding |
|---|---|
| Header controls | Shell TopBar: back = white circle (36.9u) top-left with 2-bar chevron; restart = white circle top-right with RestartIcon; icons tinted #CE8AAA in light mode via DarkModeToggler [D shell]; streak score header [F] |
| Level label | no level label [F] |
| Bottom controls | Mode toggle Shovel/Flag (centre-bottom) + Hint PowerButton (x230) [D] |
| Lives / score / timer | mine counter badge ('22', dark #292B2E text) [D] |
| Background / theme | camera #424952 [D] |
| Completion | shell success [I] |
| Failure | shell 'Level Failed' + Save Me modal, then 'LEVEL FAILED' overlay [R] |
| Tutorial / how-to-play | _TUTORIAL prefab 7 steps [D] |
| Notable per-game UI | tile sprites TileUnknown/Empty/1-3/Flag/Mine [D] |
| Evidence strength | direct object + recording |

## Source objects

- Prefab root `80_MINESWEEPER`: `resources.assets` transform path_id 102618, GameObject path_id 77081, 92 nodes. Root components: `JungleFrog.MichaelShared.DarkModeToggler`.
- `80_MINESWEEPER_TUTORIAL`: `resources.assets` transform 99054, 300 nodes.
- `80_MINESWEEPER_SETTINGS`: not present in the bundle.
- GameInfo `80_MINESWEEPER`: `sharedassets1.assets` path_id 251 (see `catalog-gameinfo-config.json`).
- Camera `80_MINESWEEPER/Camera` (path_id 104860): clear colour `#424952FF`, orthographic size 5.41. Camera clear colour can be covered by scene/UI backgrounds [D].
- Runtime cross-check: recording spec `UIReview/specs-20261124/80_MINESWEEPER.md` [R].

## GameInfo UI flags [F]

`gameColor=#424952`, `isLevelBased=0`, `isTwoPlayer=0`, `hasTwoPlayerScore=0`, `hasSinglePlayerScoreWithHighScore=0`, `hasStreakAsScore=1`, `hasLanguage=0`, `hasStatistics=1`, `hasMinigameSettings=0`, `hasTutorial=1`, `tutorialIsPaged=1`, `tutorialNumPages=7`, `tutorialRunsInGame=0`, `closeNeedsConfirmation=0`, `forceShowPlayAgainInGameOver=0`, `supportsProgressReset=0`, `pvpScorePosition=2`, `pvpExitPosition=0`, `disableDifficultySelect=0`, `hideScoreFromTop=0`, `forceDarkMode=0`

Shared in-game shell (level1 `Game`, see `summary.md`) supplies back/restart/settings buttons, the `Level N` label, score/streak panels, turn indicators and the generic end screens; which pieces show is decided at runtime from these flags [I].

## Prefab hierarchy (depth ≤ 3; `#` = inactive by default) [D]

```
80_MINESWEEPER
  Camera
  Minesweeper
    Canvas
      Tilemap
      Popups
      Mode
      MineCount
      PowerButtonHint
    NumberSound
```

## Text objects (TextMeshPro) [D]

| Path | Text | Size | Colour | Active | GameObject |
|---|---|---|---|---|---|
| `Minesweeper/Canvas/MineCount/Value` | 22 | 43.1 | `#292B2EFF` | yes | 75374 |
| `Minesweeper/Canvas/PowerButtonHint/Available/Label` | Hint | 36.0 | `#FFBF2FFF` | no | 37259 |

## Buttons and power-ups [D]

| Path | Kind | Rect (canvas units) | Icons | Labels | Active |
|---|---|---|---|---|---|
| `Minesweeper/Canvas/Mode/ShovelButton` | Bottone,Button | anchor [0.5, 0.5]-[0.5, 0.5] pos [-68.5, 0.0] size [100.0, 100.0] | Quad, Shovel |  | yes |
| `Minesweeper/Canvas/Mode/FlagButton` | Bottone,Button | anchor [0.5, 0.5]-[0.5, 0.5] pos [68.5, 0.0] size [100.0, 100.0] | Quad, Flag, TileFlag |  | yes |
| `Minesweeper/Canvas/PowerButtonHint` | JButton,PowerButton | anchor [0.5, 0.5]-[0.5, 0.5] pos [230.0, -570.3] size [100.0, 100.0] scale [0.4, 0.4] | PowerButtonFrame, Hint | Hint | yes |

## Tutorial pages (_TUTORIAL prefab) [D]

- `TextStep01`: The goal is to uncover the map without clicking on any mines
- `TextStep02`: Start by clicking on a random field <color=#DF1B00>with the shovel</color> to uncover some space
- `TextStep03`: The uncovered <color=#DF1B00>numbers indicate</color> how many mines are adjacent
- `TextStep04`: Check each of the 8 sides (vertical, horizontal and diagonal) and <color=#DF1B00>add flags</color> where the mines should be
- `TextStep05`: Now clear the squares which can't be a mine
- `TextStep06`: Feel Stuck? Use <color=#DF1B00>HINTS</color> to help you with your next move!  ⏎ These show you the logical next move based on what you can see
- `TextStep07`: Remember! All levels can be solved with logic ⏎   ⏎ Good Luck!!

## UI sprites referenced (name, source rect px, uses) [D]

`Alone` 256×256 ×2 (path_id 50), `BordoCircle` 278×278 ×2 (path_id 69), `Cerchio_1024` 1024×1024 ×2 (path_id 25), `Cerchio_128` 128×128 ×50 (path_id 67), `Cerchio_128_Bucato` 128×128 ×2 (path_id 54), `Flag` 67×74 ×2 (path_id 5869), `Hint` 218×218 ×3 (path_id 5893), `Mano` 302×458 ×1 (path_id 5929), `PowerButtonFrame` 216×216 ×1 (path_id 5955), `Quad` 16×16 ×4 (path_id 75), `Shovel` 45×111 ×2 (path_id 5909), `Star2` 118×118 ×24 (path_id 5898), `Tile1` 90×90 ×3 (path_id 5807), `Tile2` 90×90 ×8 (path_id 5860), `Tile3` 90×90 ×1 (path_id 5876), `TileEmpty` 90×90 ×8 (path_id 5884), `TileFlag` 90×90 ×9 (path_id 5958), `TileMine` 90×90 ×8 (path_id 5837), `TileUnknown` 90×90 ×80 (path_id 5992), `TokenValueBackground` 98×98 ×1 (path_id 6010), `TokenValueFreeBackground` 51×98 ×1 (path_id 57), `UnlockIcon` 313×378 ×1 (path_id 40), `WatchAdIcon` 358×397 ×1 (path_id 58), `loader` 500×500 ×2 (path_id 6037)

Exported reference PNGs (decoded, for viewing only): `sprites/80_MINESWEEPER/Flag__5869.png`, `sprites/80_MINESWEEPER/Shovel__5909.png`, `sprites/80_MINESWEEPER/Tile1__5807.png`, `sprites/80_MINESWEEPER/Tile2__5860.png`, `sprites/80_MINESWEEPER/Tile3__5876.png`, `sprites/80_MINESWEEPER/TileEmpty__5884.png`, `sprites/80_MINESWEEPER/TileFlag__5958.png`, `sprites/80_MINESWEEPER/TileMine__5837.png`, `sprites/80_MINESWEEPER/TileUnknown__5992.png`. Shared icons are in `sprites/_shared/` (see `sprites/contact-sheet.png`).

## Limits

- Serialized declarations only: runtime layout, colours set by code, dark-mode switching and animation timing are not established by this pass.
- Canvas units depend on each prefab's CanvasScaler; convert with care (recording specs give pixel measurements).
- No original code was decompiled or copied; sprite PNGs are re-encoded decoded pixels for visual reference only, redistribution rights not established.
