# Original APK in-game UI — summary (2026-11-24)

Static, read-only decode of `analysis-input/reference/resources/data.unity3d` (UnityPy + type trees generated from the APK's il2cpp metadata). Probe scripts: `analysis-input/reference/resources/apk-ui-probes-20261124/`. Per-game sheets: `<id>.md`; machine-readable: `per-game-ui.json`; decoded UI sprites (reference only, redistribution rights not established): `sprites/`.

## Direct findings

1. **One prefab per game** in `resources.assets`, named by ID, plus `<id>_TUTORIAL` (not Petdoku/Shikaku — in-game tutorial; not Simon/Chess — `hasTutorial=0`) and some `<id>_SETTINGS`.
2. **Shared shell** (scene `level1`, root `Game`), fonts CocogooseNarrow (all text) and FigtreeExtraBold (count badges):
   - Back `TopBar/CloseButton`: white circle with 2-bar chevron tinted `#CE8AAA` (light mode).
   - Restart: white circle + `RestartIcon`; inactive twin `#424952` circle with `#707A87` icon.
   - Pause, Settings (`#9DBCD3` gear), Stats, language flag dropdown.
   - `GameLevel`: "Level N" (white) under a GameMode pill, `NewLevelEffect` sparkle; `TopBar.altLevelTextColor` `#9C5878`.
   - Difficulty pill `#46303AC8`.
   - `GameScore`: "EASY mode" + score, crowned high-score panel cycling All Time `#37E3BC` / This week `#FF879F` / Today `#FFCE1F`.
   - `GameScoreBot` (You `#FF5F57` vs Bot `#00C2F0`), `GameScorePlayers`, PvP layout, "Your turn" / "Bot thinking".
   - End screens: "Yeah, you did it" + "Play next"; "Level Failed" (+ "The correct answer is:"); extra-life video offer; "Game Over" with Today's/Week's/All-time best; "You win!" / "You lost!" / "Draw" / "BLUE WINS!" / "RED WINS!"; popups Restart / Are you sure? / Continue.
3. **Power-up button** (`PowerButton`, all games): 218² circle, `PowerButtonFrame` ring, white icon, label below. Inactive `#2E333A` circle / `#646E7B` icon. Count badge (white), watch-ad badge green `#31B743`, "Free" pill. Colours: Yellow `#FFBF2F` (default), Pink `#DE669E` (Fill, Fill2, Word Guess), Blue `#0070AE` with `#A0F0FE` labels (Sudoku). Labels visible by default only in Nuts, Water Sort, Matching Numbers, Petdoku, Shikaku, 2048, Sudoku.
4. **Level-complete transition** (`NextLevelTransition`, copied into each level game): cover `#594064C5`, glow, 122pt ScaleIn title, fireworks/confetti.

   | Variant | Glow | Title colour |
   |---|---|---|
   | Every level | `#37275ED9` | `#FFB600` |
   | Every 10th | `#4B1F54D9` | `#E92BC6` |
   | Every 100th | `#1C3C36D9` | `#2BE98F` |
   | Every 1000th | (not extracted) | "Level 1000", `#9BE92B` |

5. **Word sets** (`LocalizationData`, values only, mapping inferred): praise set A "Amazing!, Well Done!, Congrats!, Awesome!, Brilliant!, Great!, Outstanding!" (recordings tie it to level complete); near "Stage {0}": "Great Match!, Nice Catch!, Good Spot!, Nice Find!, Great spot!" (probably Matching Numbers). Pointers `EmojiToastConfig` (decoded directly): Smart Move!, Great!, Strong Move!, Nice One!, Well Played!, Party Time!, Well Spotted!, Awesome! — fallback "Keep going!", 15 s cooldown, Lottie emoji each.

## Matrix

| Game | Header | Level label | Bottom controls | Lives / score | Background (camera) | Completion | Failure | Tutorial | Notable | Evidence |
|---|---|---|---|---|---|---|---|---|---|---|
| 118 Nuts and Bolts | shell + gear | Level N + difficulty pill | Undo / Hint / Add (yellow, labelled) | — | `#282035` | transition, AWESOME!/OUTSTANDING! | — | 7 pages | token popup, colourblind setting | direct + recording |
| 99 Water Sort | shell | Level N white | Undo + Hint | — | `#282035` | transition, CONGRATS! | — | 3 pages | locked-bottle button | direct + recording |
| 141 Pointers | shell + dark top band `#222332` | Level N | grid toggle + Hint | 3 hearts + progress bar `#006EFF` on `#BFDBFF` | `#2A313A` | transition + confetti | shell fail / extra life (inferred) | 3 pages | emoji toasts, sparkle-trail setting | direct + recording |
| 125 Maze Paint | shell | Level N | Hint only | — | `#63656A` (3D) | AMAZING! | — | 3 pages | ball trail | direct + recording |
| 154 Petdoku | shell, mauve level text | Level N | Undo / X-or-Cat toggle / Hint | "0/10" cats pill + 3 hearts | `#F7F2EF` (page `#FDF0ED`) | GREAT! default | inferred | in game | rules strip, hint APPLY modal, pet themes | direct + recording |
| 158 Shikaku | shell, dark level text | Level N | Undo + Hint | — | `#F7F2EF` | Great! | — | in game | "10 × 10" size label, drag pill, Classic/Colorful style | direct + recording |
| 152 Matching Numbers | shell + mode/score + ALL TIME | **Stage N** | Undo / Shuffle / Hint / Add | score + high score | `#FFFFFF` | transition | "No more matches!" → score game over | 7 pages | framed grid | direct + recording |
| 111 Cross Sums | shell | Level N | Erase⇄Confirm toggle + Hint | 3 hearts | `#F7E6DB` | own "Level complete!" `#075887` + transition | inferred | 5 pages | row/column frames, notes counter / auto-finish settings | direct |
| 59 Sudoku | shell + streak | — | Undo / Erase / Notes (On/Off) / Hint (blue) + 1–9 pad | hearts (timer hidden) | `#1DA4EF` | inferred | "Ohh, no more lives left." + Save me! / Home | ~8 pages | notes settings | direct |
| 80 Minesweeper | shell + streak | — | Shovel/Flag toggle + Hint | mine counter | `#424952` | inferred | "Level Failed" + Save Me (recording) | 7 pages | tile sprites | direct + recording |
| 73 Number Slide | shell + score + high score | — | single Undo | score | `#C97D70`, board `#7E5460` | "2048" text | inferred | ~12 pages | — | direct |
| 49 Memory | shell 2P score + turn indicator | — | — | 2P | `#DE8F6E` | Victory / Defeat / Draw (inferred) | — | 4 pages | 30 icon cards | direct |
| 60 Sliding Puzzle | shell (close confirmation) | — | — | — | `#325873` | final-image reveal | — | 4 pages | picture + number tiles | direct |
| 4 Tic Tac Toe | shell 2P | — | — | 2P | `#424952` | win line + Victory (inferred) | Defeat / Draw | 4 pages | — | direct + recording spec |
| 44 4 in a Row | shell 2P | — | — | 2P | `#525B67` | WinnerLine + Victory (inferred) | Defeat / Draw | 6 pages | — | direct + recording spec |
| 117 Reversi | shell 2P | — | — | 2P | `#424952` | Victory (inferred) | Defeat / Draw | 7 pages | — | direct + recording spec |
| 57 Dots and Boxes | shell 2P | — | — | 2P | `#E0D4FF` | Victory (inferred) | Defeat / Draw | 5 pages | auto-complete setting | direct + recording spec |
| 74 Word Guess | shell + streak + language | — | keyboard + Submit (430×80) + pink Hint | 6×5 tiles | `#FFECCE` | inferred | "The correct answer is:" | 8 pages | "Invalid Word" red | direct |
| 76 Hangman | shell + streak (crown) + language | — | keyboard + Hint | 6-stage drawing | `#325873`, card `#935B98` | own "Word Solved" + time + Next | own "Word not Solved" + Next | 6 pages | flag sprites | direct + recording spec |
| 78 Sound Memory | shell + score + high score | — | — | "Score:" | `#325873` | — | score game over (inferred) | — | 3 pads (Easy) / 4 pads (Medium+) | direct + recording spec |
| 92 Color Connect | shell | Level N | Reshuffle (broom) + Hint | — | `#2A313A` | transition | — | 3 texts | 5×5 grid | direct + recording spec |
| 108 Block Fill / 108 Multi-Color Fill | shell | Level N | pink Hint | — | `#2A313A` | transition | — | 4 pages each | identical prefab layouts | direct |
| 110 Escape | shell | Level N | Undo + Hint | — | `#2A313A` | transition | — | block and car versions | Traffic/Classic style | direct |
| 81 Chess Puzzles | shell | Level N + streak `#04C2F0` | Reshuffle / View Solution / Hint, "next puzzle", step buttons | — | `#325873` | "Puzzle Solved!" (green), "Checkmate!" (gold) | "Wrong move. Try again!" / "Try Again!" | — | "White to play and win"; no transition | direct |

## Weak evidence

- Runtime choices are not in the bundle: which shell panel/end screen each game shows, which praise word is picked, animation timing, final pixel layout, dark-mode switching, code-set text. Flag-to-panel mapping is inferred; recordings confirm Water Sort, Nuts, Maze Paint, Petdoku, Shikaku, Matching Numbers, Hangman, Minesweeper.
- Two-player end screens and several fail screens are inferred.
- Camera clear colour is often not the visible page colour.
- Prefab text values are defaults (e.g. "next puzzle", "Level 99").
- Positions are prefab canvas units, not screen pixels.
