# 78_SIMON — Sound Memory: original in-game UI evidence

Static evidence from the packaged Unity data (`analysis-input/reference/resources/data.unity3d`), decoded read-only with UnityPy + il2cpp-generated type trees. Labels: **[D]** direct serialized object, **[F]** GameInfo flag (static), **[R]** observed in a user recording/spec, **[I]** inferred, **[?]** unknown. Text values are prefab defaults; runtime code can change them. Machine-readable detail: `per-game-ui.json` → `78_SIMON`.

## Summary

| Aspect | Finding |
|---|---|
| Header controls | Shell TopBar: back = white circle (36.9u) top-left with 2-bar chevron; restart = white circle top-right with RestartIcon; icons tinted #CE8AAA in light mode via DarkModeToggler [D shell]; single-player score + high score [F] |
| Level label | none |
| Bottom controls | none |
| Lives / score / timer | in-prefab 'Score:' + value (white) [D] |
| Background / theme | camera #325873; dark ring backdrop #191B1A/#24272A [D] |
| Completion | n/a (endless) [I] |
| Failure | shell score Game Over [I] |
| Tutorial / how-to-play | none (hasTutorial 0) [F] |
| Notable per-game UI | Easy = 3 pads (Circle3p), Medium/Hard = 4 pads (Circle3b) + RingHighlight sprites [D] |
| Evidence strength | direct object + recording spec |

## Source objects

- Prefab root `78_SIMON`: `resources.assets` transform path_id 92415, GameObject path_id 25932, 40 nodes. Root components: `JungleFrog.Games.Simon.Simon`, `JungleFrog.MichaelShared.DarkModeToggler`.
- `78_SIMON_TUTORIAL`: not present in the bundle.
- `78_SIMON_SETTINGS`: not present in the bundle.
- GameInfo `78_SIMON`: `sharedassets1.assets` path_id 249 (see `catalog-gameinfo-config.json`).
- Camera `78_SIMON/Camera` (path_id 104794): clear colour `#32587300`, orthographic size 6.26. Camera clear colour can be covered by scene/UI backgrounds [D].
- Runtime cross-check: recording spec `UIReview/specs-20261124/78_SIMON.md` [R].

## GameInfo UI flags [F]

`gameColor=#325873`, `isLevelBased=0`, `isTwoPlayer=0`, `hasTwoPlayerScore=0`, `hasSinglePlayerScoreWithHighScore=1`, `hasStreakAsScore=0`, `hasLanguage=0`, `hasStatistics=0`, `hasMinigameSettings=0`, `hasTutorial=0`, `tutorialIsPaged=0`, `tutorialNumPages=0`, `tutorialRunsInGame=0`, `closeNeedsConfirmation=0`, `forceShowPlayAgainInGameOver=0`, `supportsProgressReset=0`, `pvpScorePosition=2`, `pvpExitPosition=0`, `disableDifficultySelect=0`, `hideScoreFromTop=0`, `forceDarkMode=0`

Shared in-game shell (level1 `Game`, see `summary.md`) supplies back/restart/settings buttons, the `Level N` label, score/streak panels, turn indicators and the generic end screens; which pieces show is decided at runtime from these flags [I].

## Prefab hierarchy (depth ≤ 3; `#` = inactive by default) [D]

```
78_SIMON
  Camera
  Canvas
    Easy
      BackgroundCircleShadow
      BackgroundCircle1
      BackgroundCircle2
      BlueShadow
      Blue
      GreenShadow
      Green
      RedShadow
      Red
      CenterBlack
    #MediumHard
      BackgroundCircleShadow
      BackgroundCircle1
      BackgroundCircle2
      BlueShadow
      YellowShadow
      RedShadow
      GreenShadow
      Vertical Layout
      CnterBack
    ScoreHeadingText
    ScoreText
  Audio Source
```

## Text objects (TextMeshPro) [D]

| Path | Text | Size | Colour | Active | GameObject |
|---|---|---|---|---|---|
| `Canvas/ScoreHeadingText` | Score: | 40.35 | `#FFFFFFFF` | yes | 32912 |
| `Canvas/ScoreText` | 0 | 52.15 | `#FFFFFFFF` | yes | 56346 |

## Buttons and power-ups [D]

| Path | Kind | Rect (canvas units) | Icons | Labels | Active |
|---|---|---|---|---|---|
| `Canvas/Easy/Blue` | JButton | anchor [0.5, 0.5]-[0.5, 0.5] pos [-150.7, 93.3] size [290.0, 411.0] | Circle3p, RingHighlightLarge |  | yes |
| `Canvas/Easy/Green` | JButton | anchor [0.5, 0.5]-[0.5, 0.5] pos [156.3, 83.8] size [290.0, 411.0] | Circle3p, RingHighlightSmall |  | yes |
| `Canvas/Easy/Red` | JButton | anchor [0.5, 0.5]-[0.5, 0.5] pos [-5.4, -176.9] size [290.0, 411.0] | Circle3p, RingHighlightSmall |  | yes |
| `Canvas/MediumHard/Vertical Layout/Top Row/Blue` | JButton | anchor [0.0, 1.0]-[0.0, 1.0] pos [150.0, -150.0] size [300.0, 300.0] | Circle3b, RingHighlightLarge |  | yes |
| `Canvas/MediumHard/Vertical Layout/Top Row/Green` | JButton | anchor [0.0, 1.0]-[0.0, 1.0] pos [450.0, -150.0] size [300.0, 300.0] | Circle3b |  | yes |
| `Canvas/MediumHard/Vertical Layout/Bottom Row/Yellow` | JButton | anchor [0.0, 1.0]-[0.0, 1.0] pos [150.0, -150.0] size [300.0, 300.0] | Circle3b |  | yes |
| `Canvas/MediumHard/Vertical Layout/Bottom Row/Red` | JButton | anchor [0.0, 1.0]-[0.0, 1.0] pos [450.0, -150.0] size [300.0, 300.0] | Circle3b, RingHighlightSmall |  | yes |

## UI sprites referenced (name, source rect px, uses) [D]

`Cerchio_1024` 1024×1024 ×8 (path_id 25), `Cerchio_128` 128×128 ×2 (path_id 67), `Circle3b` 640×640 ×8 (path_id 6000), `Circle3p` 579×875 ×6 (path_id 5891), `RingHighlightLarge` 395×408 ×2 (path_id 5894), `RingHighlightSmall` 265×251 ×3 (path_id 6028)

Exported reference PNGs (decoded, for viewing only): `sprites/78_SIMON/Circle3b__6000.png`, `sprites/78_SIMON/Circle3p__5891.png`, `sprites/78_SIMON/RingHighlightLarge__5894.png`, `sprites/78_SIMON/RingHighlightSmall__6028.png`. Shared icons are in `sprites/_shared/` (see `sprites/contact-sheet.png`).

## Limits

- Serialized declarations only: runtime layout, colours set by code, dark-mode switching and animation timing are not established by this pass.
- Canvas units depend on each prefab's CanvasScaler; convert with care (recording specs give pixel measurements).
- No original code was decompiled or copied; sprite PNGs are re-encoded decoded pixels for visual reference only, redistribution rights not established.
