# 60_SLIDINGPUZZLE — Sliding Puzzle: original in-game UI evidence

Static evidence from the packaged Unity data (`analysis-input/reference/resources/data.unity3d`), decoded read-only with UnityPy + il2cpp-generated type trees. Labels: **[D]** direct serialized object, **[F]** GameInfo flag (static), **[R]** observed in a user recording/spec, **[I]** inferred, **[?]** unknown. Text values are prefab defaults; runtime code can change them. Machine-readable detail: `per-game-ui.json` → `60_SLIDINGPUZZLE`.

## Summary

| Aspect | Finding |
|---|---|
| Header controls | Shell TopBar: back = white circle (36.9u) top-left with 2-bar chevron; restart = white circle top-right with RestartIcon; icons tinted #CE8AAA in light mode via DarkModeToggler [D shell]; close needs confirmation [F] |
| Level label | none [F] |
| Bottom controls | none [D] |
| Lives / score / timer | none [D] |
| Background / theme | camera #325873; frame #191A18 / bg #293133 [D] |
| Completion | FinalImage reveal (Solve) [D] + shell success [I] |
| Failure | none [I] |
| Tutorial / how-to-play | _TUTORIAL 4 steps [D] |
| Notable per-game UI | picture tiles (SlidingPuzzle_Image_1) + Numbers_0-9 digit sprites [D] |
| Evidence strength | direct object |

## Source objects

- Prefab root `60_SLIDINGPUZZLE`: `resources.assets` transform path_id 99164, GameObject path_id 62055, 17 nodes. Root components: .
- `60_SLIDINGPUZZLE_TUTORIAL`: `resources.assets` transform 99165, 304 nodes.
- `60_SLIDINGPUZZLE_SETTINGS`: not present in the bundle.
- GameInfo `60_SLIDINGPUZZLE`: `sharedassets1.assets` path_id 237 (see `catalog-gameinfo-config.json`).
- Camera `60_SLIDINGPUZZLE/SlidingPuzzleShared/Main Camera` (path_id 104849): clear colour `#32587300`, orthographic size 10.6. Camera clear colour can be covered by scene/UI backgrounds [D].

## GameInfo UI flags [F]

`gameColor=#325873`, `isLevelBased=0`, `isTwoPlayer=0`, `hasTwoPlayerScore=0`, `hasSinglePlayerScoreWithHighScore=0`, `hasStreakAsScore=0`, `hasLanguage=0`, `hasStatistics=0`, `hasMinigameSettings=0`, `hasTutorial=1`, `tutorialIsPaged=1`, `tutorialNumPages=4`, `tutorialRunsInGame=0`, `closeNeedsConfirmation=1`, `forceShowPlayAgainInGameOver=0`, `supportsProgressReset=0`, `pvpScorePosition=2`, `pvpExitPosition=0`, `disableDifficultySelect=0`, `hideScoreFromTop=0`, `forceDarkMode=0`

Shared in-game shell (level1 `Game`, see `summary.md`) supplies back/restart/settings buttons, the `Level N` label, score/streak panels, turn indicators and the generic end screens; which pieces show is decided at runtime from these flags [I].

## Prefab hierarchy (depth ≤ 3; `#` = inactive by default) [D]

```
60_SLIDINGPUZZLE
  THIS IS THE OFFLINEGAMES PREFAB
  SlidingPuzzleShared
    #Background
    Frame
    Background 
    Main Camera
    #ImageReference
    #Frame
    #FinalImage
      Solve
      Image
      Frame
      #Background
    Invisible wall
      Panel
```

## Text objects (TextMeshPro) [D]

| Path | Text | Size | Colour | Active | GameObject |
|---|---|---|---|---|---|

## Buttons and power-ups [D]

| Path | Kind | Rect (canvas units) | Icons | Labels | Active |
|---|---|---|---|---|---|

## Tutorial pages (_TUTORIAL prefab) [D]

- `TextStep01`: You can choose the difficulty level: Easy (8 tiles), Medium (15 tiles), or Hard (24 tiles)
- `TextStep02`: Each puzzle will have one empty space. Tap a tile to slide it into this gap
- `TextStep03`: Solve the puzzle by sliding tiles to rearrange them correctly
- `TextStep04`: Arrange all tiles in order to complete the puzzle in the fewest moves. The gap should end at the bottom right

## UI sprites referenced (name, source rect px, uses) [D]

`BordoCircle` 278×278 ×1 (path_id 69), `Cerchio_1024` 1024×1024 ×13 (path_id 25), `Cerchio_1024_Bucato` 1024×1024 ×49 (path_id 60), `Cerchio_128` 128×128 ×3 (path_id 34), `Cerchio_128_Bucato` 128×128 ×1 (path_id 54), `GradienteBiancoVerticale1` 341×170 ×1 (path_id 22), `Mano` 302×458 ×1 (path_id 5929), `Numbers_0` 72×90 ×3 (path_id 13), `Numbers_1` 33×86 ×22 (path_id 17), `Numbers_2` 57×88 ×11 (path_id 16), `Numbers_3` 59×90 ×6 (path_id 14), `Numbers_4` 64×87 ×6 (path_id 15), `Numbers_5` 57×88 ×5 (path_id 82), `Numbers_6` 59×88 ×4 (path_id 84), `Numbers_7` 57×86 ×4 (path_id 19), `Numbers_8` 59×87 ×4 (path_id 18), `Numbers_9` 59×90 ×3 (path_id 83), `Quad` 16×16 ×6 (path_id 75), `SlidingPuzzle_Image_1` 1200×1200 ×95 (path_id 5835), `Square` 256×256 ×1 (path_id 6097)

Exported reference PNGs (decoded, for viewing only): `sprites/60_SLIDINGPUZZLE/Numbers_0__13.png`, `sprites/60_SLIDINGPUZZLE/Numbers_1__17.png`, `sprites/60_SLIDINGPUZZLE/Numbers_2__16.png`, `sprites/60_SLIDINGPUZZLE/Numbers_3__14.png`, `sprites/60_SLIDINGPUZZLE/Numbers_4__15.png`, `sprites/60_SLIDINGPUZZLE/Numbers_5__82.png`, `sprites/60_SLIDINGPUZZLE/Numbers_6__84.png`, `sprites/60_SLIDINGPUZZLE/Numbers_7__19.png`, `sprites/60_SLIDINGPUZZLE/Numbers_8__18.png`, `sprites/60_SLIDINGPUZZLE/Numbers_9__83.png`, `sprites/60_SLIDINGPUZZLE/SlidingPuzzle_Image_1__5835.png`. Shared icons are in `sprites/_shared/` (see `sprites/contact-sheet.png`).

## Limits

- Serialized declarations only: runtime layout, colours set by code, dark-mode switching and animation timing are not established by this pass.
- Canvas units depend on each prefab's CanvasScaler; convert with care (recording specs give pixel measurements).
- No original code was decompiled or copied; sprite PNGs are re-encoded decoded pixels for visual reference only, redistribution rights not established.
