# 81_CHESSPUZZLE — Chess Puzzles: original in-game UI evidence

Static evidence from the packaged Unity data (`analysis-input/reference/resources/data.unity3d`), decoded read-only with UnityPy + il2cpp-generated type trees. Labels: **[D]** direct serialized object, **[F]** GameInfo flag (static), **[R]** observed in a user recording/spec, **[I]** inferred, **[?]** unknown. Text values are prefab defaults; runtime code can change them. Machine-readable detail: `per-game-ui.json` → `81_CHESSPUZZLE`.

## Summary

| Aspect | Finding |
|---|---|
| Header controls | Shell TopBar: back = white circle (36.9u) top-left with 2-bar chevron; restart = white circle top-right with RestartIcon; icons tinted #CE8AAA in light mode via DarkModeToggler [D shell]; level-based [F] |
| Level label | 'Level N'; streak text (#04C2F0) [D] |
| Bottom controls | Reshuffle/Broom (left), 'View Solution' button (centre), Hint (right); after solve 'next puzzle' button; step back/forward (NextStep) [D] |
| Lives / score / timer | none |
| Background / theme | camera #325873 [D] |
| Completion | 'Puzzle Solved!' (72, green #76CA3E), 'Checkmate!' (gold) [D] |
| Failure | 'Wrong move. Try again!' (red #FF5F57); full 'Try Again!' overlay [D] |
| Tutorial / how-to-play | none (hasTutorial 0) [F] |
| Notable per-game UI | 'White to play and win' prompt; 'Correct! Now find the next move!'; no NextLevelElement [D] |
| Evidence strength | direct object |

## Source objects

- Prefab root `81_CHESSPUZZLE`: `resources.assets` transform path_id 88489, GameObject path_id 14983, 323 nodes. Root components: `JungleFrog.Games.ChessPuzzles.ChessPuzzles`, `AudioSource`.
- `81_CHESSPUZZLE_TUTORIAL`: not present in the bundle.
- `81_CHESSPUZZLE_SETTINGS`: not present in the bundle.
- GameInfo `81_CHESSPUZZLE`: `sharedassets1.assets` path_id 252 (see `catalog-gameinfo-config.json`).
- Camera `81_CHESSPUZZLE/ChessSharedCore/Camera` (path_id 104799): clear colour `#325873FF`, orthographic size 8.65. Camera clear colour can be covered by scene/UI backgrounds [D].

## GameInfo UI flags [F]

`gameColor=#315872`, `isLevelBased=1`, `isTwoPlayer=0`, `hasTwoPlayerScore=0`, `hasSinglePlayerScoreWithHighScore=0`, `hasStreakAsScore=0`, `hasLanguage=0`, `hasStatistics=0`, `hasMinigameSettings=0`, `hasTutorial=0`, `tutorialIsPaged=0`, `tutorialNumPages=0`, `tutorialRunsInGame=0`, `closeNeedsConfirmation=0`, `forceShowPlayAgainInGameOver=0`, `supportsProgressReset=0`, `pvpScorePosition=2`, `pvpExitPosition=0`, `disableDifficultySelect=0`, `hideScoreFromTop=0`, `forceDarkMode=0`

Shared in-game shell (level1 `Game`, see `summary.md`) supplies back/restart/settings buttons, the `Level N` label, score/streak panels, turn indicators and the generic end screens; which pieces show is decided at runtime from these flags [I].

## Prefab hierarchy (depth ≤ 3; `#` = inactive by default) [D]

```
81_CHESSPUZZLE
  This is the OfflineGames Prefab
  Canvas
    #WrongMoveTryAgain
    #CorrectNowNext
    #PuzzleSolved
    #Checkmate
    #GotSolutionButStillMore
    #TryAgainFullNotUsing
      Cover
      BackgroundGlow
      Value
    #GameOver
      Cover
      BackgroundGlow
      Value
      Exit
    CurrentStreakText
    SecretChessEloText
    SecretCurPuzzleInfText
    #WhoToMoveText
    #OldViewSolutionButton
      Text (TMP)
    #Button
      ButtonBackgrounds
      Content
    ViewSolutionButton
      ButtonBackgrounds
      Content
    PowerButtonHint
      Available
      #Locked
      ClickableArea
    PowerButtonReportIssue
      Available
      #Locked
      ClickableArea
    #FeedbackButton
      Text (TMP)
    #PostSolveButtons
      Background
      NextPuzzleButton
      ForwardAndBackNew
  ChessSharedCore
    Board
      Mesh
      Trigger
      Shadow
    Camera
    #HintHighlight
    #OpponentMoveHighlight1
    #OpponentMoveHighlight2
    #PlayerMoveHighlight1
    #PlayerMoveHighlight2
    PoolPieces
      Piece
    PoolValidMoves
      ValidMove
    PoolInvalidMoves
      InvalidMove
    Fitter
    Avvertimento_Scacco
  Letter Sound
```

## Text objects (TextMeshPro) [D]

| Path | Text | Size | Colour | Active | GameObject |
|---|---|---|---|---|---|
| `Canvas/WrongMoveTryAgain` | Wrong move. ⏎ Try again! | 50.0 | `#FF5F57FF` | no | 59928 |
| `Canvas/CorrectNowNext` | Correct! ⏎ Now find the next move! | 50.0 | `#76CA3EFF` | no | 67501 |
| `Canvas/PuzzleSolved` | Puzzle Solved! | 72.0 | `#76CA3EFF` | no | 81366 |
| `Canvas/Checkmate` | Checkmate! | 50.0 | `#FFBF2FFF` | no | 23285 |
| `Canvas/GotSolutionButStillMore` | Here's one move. ⏎ Now find the next. | 50.0 | `#76CA3EFF` | no | 43352 |
| `Canvas/TryAgainFullNotUsing/Value` | Try Again! | 119.9 | `#FF4747FF` | yes | 18145 |
| `Canvas/GameOver/Value` | Checkmate! | 119.9 | `#FFFFFFFF` | yes | 84232 |
| `Canvas/GameOver/Exit/Text` | Home | 75.0 | `#FFFFFFFF` | yes | 61132 |
| `Canvas/SecretChessEloText` | elo: 700 | 42.0 | `#BBBBBBFF` | yes | 28566 |
| `Canvas/WhoToMoveText` | White to play and win | 40.0 | `#FFFFFFFF` | no | 81403 |
| `Canvas/OldViewSolutionButton/Text (TMP)` | View Solution | 44.0 | `#FFFFFFFF` | yes | 70144 |
| `Canvas/ViewSolutionButton/Content/Text` | View Solution | 17.0 | `#FFFFFFFF` | yes | 83792 |
| `Canvas/PowerButtonHint/Available/Label` | Hint | 36.0 | `#FFBF2FFF` | no | 55912 |
| `Canvas/PowerButtonReportIssue/Available/Label` | Reshuffle | 36.0 | `#FFD5E9FF` | no | 73458 |
| `Canvas/FeedbackButton/Text (TMP)` | Send Feedback | 24.0 | `#323232FF` | yes | 40254 |
| `Canvas/PostSolveButtons/NextPuzzleButton/Content/Text` | next puzzle | 17.0 | `#FFFFFFFF` | yes | 21719 |
| `Canvas/PostSolveButtons/ForwardAndBackNew/ForwardButton/Content/Text` | Next Puzzle | 17.0 | `#FFFFFFFF` | no | 57875 |
| `Canvas/PostSolveButtons/ForwardAndBackNew/BackButton/Content/Text` | Next Puzzle | 17.0 | `#FFFFFFFF` | no | 51409 |

## Buttons and power-ups [D]

| Path | Kind | Rect (canvas units) | Icons | Labels | Active |
|---|---|---|---|---|---|
| `Canvas/OldViewSolutionButton` | Button | anchor [0.5, 0.5]-[0.5, 0.5] pos [0.0, -776.0] size [560.0, 140.0] scale [0.8, 0.8] |  | View Solution | no |
| `Canvas/Button` | Bottone | anchor [0.5, 0.5]-[0.5, 0.5] pos [97.3, -4.1] size [109.9, 48.1] | Home | Button | no |
| `Canvas/ViewSolutionButton` | Bottone | anchor [0.5, 0.5]-[0.5, 0.5] pos [0.0, -778.0] size [173.6, 45.0] scale [2.59, 2.59] | Home | View Solution | yes |
| `Canvas/PowerButtonHint` | JButton,PowerButton | anchor [0.5, 0.5]-[0.5, 0.5] pos [380.0, -778.8] size [100.0, 100.0] scale [0.51, 0.51] | PowerButtonFrame, Hint | Hint | yes |
| `Canvas/PowerButtonReportIssue` | JButton,PowerButton | anchor [0.5, 0.5]-[0.5, 0.5] pos [-392.0, -778.8] size [244.6, 196.3] scale [0.51, 0.51] | PowerButtonFrame, Broom | Reshuffle | yes |
| `Canvas/FeedbackButton` | Button | anchor [0.5, 0.5]-[0.5, 0.5] pos [-237.0, -930.0] size [160.0, 80.0] | UISprite | Send Feedback | no |
| `Canvas/PostSolveButtons/NextPuzzleButton` | Bottone | anchor [0.5, 0.5]-[0.5, 0.5] pos [0.0, -778.0] size [159.9, 45.0] scale [2.59, 2.59] | Home | next puzzle | yes |
| `Canvas/PostSolveButtons/ForwardAndBackNew/ForwardButton` | JButton | anchor [0.5, 0.5]-[0.5, 0.5] pos [80.0, -590.0] size [45.0, 45.0] scale [2.59, 2.59] | NextStep | Next Puzzle | yes |
| `Canvas/PostSolveButtons/ForwardAndBackNew/BackButton` | JButton | anchor [0.5, 0.5]-[0.5, 0.5] pos [-80.0, -590.0] size [45.0, 45.0] scale [2.59, 2.59] | NextStep | Next Puzzle | yes |

## UI sprites referenced (name, source rect px, uses) [D]

`Alone` 256×256 ×2 (path_id 50), `Broom` 218×218 ×1 (path_id 5836), `Cerchio_1024` 1024×1024 ×84 (path_id 25), `Cerchio_128` 128×128 ×54 (path_id 67), `Hint` 218×218 ×2 (path_id 5893), `Home` 151×135 ×3 (path_id 46), `NextStep` 185×146 ×2 (path_id 47), `PowerButtonFrame` 216×216 ×2 (path_id 5955), `Quad` 16×16 ×2 (path_id 75), `Scacchi_Re` 134×168 ×2 (path_id 5963), `Square` 4×4 ×5 (path_id 5982), `TokenValueBackground` 98×98 ×2 (path_id 6010), `TokenValueFreeBackground` 51×98 ×2 (path_id 57), `UISprite` 32×32 ×1 (path_id 5794), `UnlockIcon` 313×378 ×2 (path_id 40), `WatchAdIcon` 358×397 ×2 (path_id 58), `loader` 500×500 ×4 (path_id 6037)

Exported reference PNGs (decoded, for viewing only): `sprites/81_CHESSPUZZLE/Broom__5836.png`, `sprites/81_CHESSPUZZLE/Scacchi_Re__5963.png`. Shared icons are in `sprites/_shared/` (see `sprites/contact-sheet.png`).

## Limits

- Serialized declarations only: runtime layout, colours set by code, dark-mode switching and animation timing are not established by this pass.
- Canvas units depend on each prefab's CanvasScaler; convert with care (recording specs give pixel measurements).
- No original code was decompiled or copied; sprite PNGs are re-encoded decoded pixels for visual reference only, redistribution rights not established.
