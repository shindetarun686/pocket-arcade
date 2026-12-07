# 49_MEMORY — Memory: original in-game UI evidence

Static evidence from the packaged Unity data (`analysis-input/reference/resources/data.unity3d`), decoded read-only with UnityPy + il2cpp-generated type trees. Labels: **[D]** direct serialized object, **[F]** GameInfo flag (static), **[R]** observed in a user recording/spec, **[I]** inferred, **[?]** unknown. Text values are prefab defaults; runtime code can change them. Machine-readable detail: `per-game-ui.json` → `49_MEMORY`.

## Summary

| Aspect | Finding |
|---|---|
| Header controls | Shell TopBar: back = white circle (36.9u) top-left with 2-bar chevron; restart = white circle top-right with RestartIcon; icons tinted #CE8AAA in light mode via DarkModeToggler [D shell]; two-player score bar (You vs Bot / red vs blue) + turn indicator [F, D shell] |
| Level label | none [F] |
| Bottom controls | none [D] |
| Lives / score / timer | 2P scores [F] |
| Background / theme | camera #DE8F6E; table #353039D9 with rounded stroke [D] |
| Completion | shell Victory 'You win!' / Defeat 'You lost!' / Draw [D shell, I] |
| Failure | shell Defeat [I] |
| Tutorial / how-to-play | _TUTORIAL 4 steps [D] |
| Notable per-game UI | 30 cards: M_Icon_Background back + icon fronts [D] |
| Evidence strength | direct object (no recording) |

## Source objects

- Prefab root `49_MEMORY`: `resources.assets` transform path_id 91816, GameObject path_id 29036, 195 nodes. Root components: `JungleFrog.TwoPlayers.Memory.MemoryController`.
- `49_MEMORY_TUTORIAL`: `resources.assets` transform 91818, 201 nodes.
- `49_MEMORY_SETTINGS`: not present in the bundle.
- GameInfo `49_MEMORY`: `sharedassets1.assets` path_id 232 (see `catalog-gameinfo-config.json`).
- Camera `49_MEMORY/Camera` (path_id 104813): clear colour `#DE8F6EFF`, orthographic size 5.0. Camera clear colour can be covered by scene/UI backgrounds [D].

## GameInfo UI flags [F]

`gameColor=#4E343C`, `isLevelBased=0`, `isTwoPlayer=1`, `hasTwoPlayerScore=1`, `hasSinglePlayerScoreWithHighScore=0`, `hasStreakAsScore=0`, `hasLanguage=0`, `hasStatistics=0`, `hasMinigameSettings=0`, `hasTutorial=1`, `tutorialIsPaged=1`, `tutorialNumPages=4`, `tutorialRunsInGame=0`, `closeNeedsConfirmation=0`, `forceShowPlayAgainInGameOver=0`, `supportsProgressReset=0`, `pvpScorePosition=2`, `pvpExitPosition=0`, `disableDifficultySelect=0`, `hideScoreFromTop=0`, `forceDarkMode=0`

Shared in-game shell (level1 `Game`, see `summary.md`) supplies back/restart/settings buttons, the `Level N` label, score/streak panels, turn indicators and the generic end screens; which pieces show is decided at runtime from these flags [I].

## Prefab hierarchy (depth ≤ 3; `#` = inactive by default) [D]

```
49_MEMORY
  Camera
  Table
    Background
    Stroke
  Game
    Card
      Shadow
      Back
      #Front
    Card (1)
      Shadow
      Back
      #Front
    Card (2)
      Shadow
      Back
      #Front
    Card (3)
      Shadow
      Back
      #Front
    Card (4)
      Shadow
      Back
      #Front
    Card (5)
      Shadow
      Back
      #Front
    Card (6)
      Shadow
      Back
      #Front
    Card (7)
      Shadow
      Back
      #Front
    Card (8)
      Shadow
      Back
      #Front
    Card (9)
      Shadow
      Back
      #Front
    Card (10)
      Shadow
      Back
      #Front
    Card (11)
      Shadow
      Back
      #Front
    Card (12)
      Shadow
      Back
      #Front
    Card (13)
      Shadow
      Back
      #Front
    Card (14)
      Shadow
      Back
      #Front
    Card (15)
      Shadow
      Back
      #Front
…
```

## Text objects (TextMeshPro) [D]

| Path | Text | Size | Colour | Active | GameObject |
|---|---|---|---|---|---|

## Buttons and power-ups [D]

| Path | Kind | Rect (canvas units) | Icons | Labels | Active |
|---|---|---|---|---|---|

## Tutorial pages (_TUTORIAL prefab) [D]

- `TextStep01`: Tap on a card to turn it over. Then, tap another card to find its match.
- `TextStep02`: If both cards match, you get a point and an extra turn.
- `TextStep03`: If the cards don't match, your turn ends. Try to remember what your cards were.
- `TextStep04`: Whoever matches the most cards wins the game!

## UI sprites referenced (name, source rect px, uses) [D]

`BordoCircle` 278×278 ×1 (path_id 69), `BordoRounded` 256×256 ×3 (path_id 72), `Cerchio_1024` 1024×1024 ×6 (path_id 25), `Cerchio_128` 128×128 ×54 (path_id 34), `Cerchio_128` 128×128 ×2 (path_id 67), `M_Icon_01` 144×144 ×2 (path_id 6103), `M_Icon_02` 144×144 ×15 (path_id 5766), `M_Icon_05` 144×144 ×32 (path_id 6085), `M_Icon_08` 144×144 ×1 (path_id 6091), `M_Icon_10` 144×144 ×2 (path_id 6092), `M_Icon_Background` 144×144 ×52 (path_id 6093), `Mano` 302×458 ×1 (path_id 5929), `Quad` 16×16 ×7 (path_id 75)

Exported reference PNGs (decoded, for viewing only): `sprites/49_MEMORY/M_Icon_01__6103.png`, `sprites/49_MEMORY/M_Icon_02__5766.png`, `sprites/49_MEMORY/M_Icon_05__6085.png`, `sprites/49_MEMORY/M_Icon_08__6091.png`, `sprites/49_MEMORY/M_Icon_10__6092.png`, `sprites/49_MEMORY/M_Icon_Background__6093.png`. Shared icons are in `sprites/_shared/` (see `sprites/contact-sheet.png`).

## Limits

- Serialized declarations only: runtime layout, colours set by code, dark-mode switching and animation timing are not established by this pass.
- Canvas units depend on each prefab's CanvasScaler; convert with care (recording specs give pixel measurements).
- No original code was decompiled or copied; sprite PNGs are re-encoded decoded pixels for visual reference only, redistribution rights not established.
