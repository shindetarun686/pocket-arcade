# Games gap matrix: what still does not match the original (2026-11-26)

Read-only analysis. No code was changed. Scope: the 43 games in `Assets/Scripts/PocketArcadeApp.Catalog.cs`, compared with the original app.

Labels: **[O]** observed in a recording of the original app, **[D]** serialized APK data, **[F]** GameInfo flag (`analysis-input/reference/resources/catalog-gameinfo-config.json`), **[P]** original poster only, **[I]** inferred or independently designed, **[?]** unknown.
Effort: **S** small (under half a day, local edit), **M** medium (new component or behaviour), **L** large (new mechanic or content). **Ev** = whether it can be fixed from existing evidence (yes / partly / no: needs X).

Sources used: catalog and `PocketArcadeApp.SetupScreenData.cs`; audits `UIReview/audit-20261125/*.md` (first 20 games); evidence sheets `UIReview/apk-ui-analysis-2026112{4,5,6}/*.md`; recording specs `UIReview/specs-20261124/*.md` (+ `shared-screens.md`, `ui-matrix-recordings.md`); `claude-continuation.md`; APK settings prefab dumps (scratchpad `apk-ui/trees/resources.assets__<id>_SETTINGS.json`); our captures `Logs/setup-web-playtest/<id>-gameplay.png` set against original frames `UIReview/specs-20261124/frames/<id>/` or posters `Assets/Resources/ReferencePosters/<id>.png`. The side-by-side contact sheets made for this pass are in the scratchpad (`gap/s1.png` to `gap/s14.png`, `gap/hdr.png`, `gap/hdr2.png`). They are not durable.

Notes on captures:
- Several duel-game captures (Tic Tac Toe, 4 in a row, Dots and Boxes) catch the page mid-blend. For example, Tic Tac Toe `#B97D6C` is 67 % of the way from neutral `#414A53` to coral `#F49778`. These are not colour bugs.
- Our captures are mostly EASY Level 1, while the original frames are mostly MEDIUM at a later level. Board sizes and level content therefore differ by design.

**In progress (owned by other agents right now):** Ping Pong (`1_PINGPONG`), Mancala (`67_MANCALA`) and Darts (`105_DARTS`). Their rows below only list the evidence those rebuilds need to respect.

---

## 0. Cross-game differences (shared shell; each one affects many games)

| # | Difference | Original | Ours now | Games | Effort / Ev |
|---|---|---|---|---|---|
| X1 | **Back chevron size and weight** | Bold pink chevron. The glyph is about 40 px tall in a 96 px white circle [O] (all recordings, e.g. `73_2048_t003.011s`, `99_WATERSORT t06.089s`, setup frames) | Thin chevron about half that size (`gap/hdr.png`, `hdr2.png`), on the game header and on the setup screen | all 43 (game header + setup) | S / yes |
| X2 | **Score/streak badge typography** ("MEDIUM MODE", "ALL TIME", "CURRENT STREAK") | Labels have a cap height of about 18 px, white and teal `#2EE0B5`-like, bold. The value digit is large. The crown has **two horizontal bars on either side** [O] (`73_2048`, `78_SIMON`, `59_SUDOKU`, `80_MINESWEEPER`, `152_MATCHINGNUMBERS` frames) | Labels about half size (about 9-10 px caps), "ALL TIME" dimmer and smaller, digits smaller and lower; crown without the side bars | 2048, Sound Memory, Matching Numbers, Minesweeper, Sudoku, Hangman, Word Guess, Number Merge, Number Connect, Wooden Blocks, Color Blocks, Snake, Ball Run, Tower, Solitaire, Freecell, Spider, Spiderette (any game that uses the shell badges) | S / yes |
| X3 | **Versus score-bar typography** | "YOU" / "BOT" about 18 px caps, scores about 30 px, "VS" large [O] (`4_TRIS t013.722s`, `117_REVERSI`, `44_CONNECT4`) | Same layout, but the names and scores are clearly smaller (`gap/hdr2.png`) | Tic Tac Toe, 4 in a row, Reversi, Dots and Boxes, Memory (and the incoming Ping Pong / Mancala / Darts) | S / yes |
| X4 | **Setup gear opens the wrong screen** | The gear opens the game's own **mini-game settings popup** `<id>_SETTINGS` [D] (contents in X5) | `Lobby.Settings` opens the app-wide Settings (`PocketArcadeApp.ReferenceLobby.cs` around line 215) | every game that shows a gear | M (one shared popup) / yes for layout and texts; the behaviour of some toggles is [I] |
| X5 | **Per-game settings that do not exist in ours** [D] (from the `_SETTINGS` prefabs) | Cross Sums: "Auto Finish: Automatic", "Notes counter: Count Up / Count Down"; Sudoku: "Notes settings: Help with notes, Sticky notes"; Nuts: "Game Assistance: Colorblind mode"; Pointers: "Visual Effects: Sparkle trail"; Dots and Boxes: "Choose the rule: Auto complete boxes"; Escape: "Choose your style: Traffic / Classic"; Petdoku: "Placement Mode: Double tap / Long press", "Pet: Theme A / Theme B / Random pet" (Cat/Dog/Pig sprites), "Game Assistance: Auto Fill, Colorblind mode"; Shikaku: "Choose your style: Classic / Colorful", "Game Assistance: Show size while drawing, Draw over rectangles"; Number Merge: "Game Mode: Blocks fall automatically"; Solitaire: "Choose your style: Modern / Classic"; Freecell: "Behaviour: automatically move cards to target pile" + style; Spades: "Points to win 250 / 500" | none of these toggles is reachable. `cards.style.v2`, `freecell.automove.v2` and `SetReferenceSpadesPointsToWin` exist in code with no UI | 12 games | see the per-game rows |
| X6 | **Gear presence: recordings and flags disagree** | Water Sort, Maze Paint, Block Fill and Multi-Color Fill all show a gear in the recordings [O], but have `hasMinigameSettings=0` [F] and no `_SETTINGS` prefab [D]. The recorded app is therefore newer than the decoded APK, or the gear falls back to something else | Maze Paint and both Fill games show a gear (match [O]). **Water Sort shows no gear (mismatch [O])** | Water Sort (fix), all four (what it opens [?]) | S / partly (what the popup contains: needs a recording of tapping the gear) |
| X7 | **Stats button on the setup screen** | Hangman's setup once showed an orange **Stats** button (x 12-116, y 1265-1364) left of PLAY [O] (`shared-screens.md` table). Another Hangman setup frame (t029.4 s) has none, so the button is conditional [?]. `hasStatistics=1` [F]: Sudoku, Word Guess, Hangman, Minesweeper, Freecell, Spider, Spiderette, Spades | No Stats button on any setup screen | 8 games | M / partly (condition and contents: need a recording of a stats-game setup after games were played, plus a tap on Stats) |
| X8 | Praise-word choice (NEXT LEVEL / CONGRATS! / AMAZING! / AWESOME! / OUTSTANDING!) | The word varies by game and level [O]; the rule is [?] | Per-game choices | level games | - / no: needs several consecutive level clears in one game |
| X9 | `canPlayVsHuman` is not evidence of a friend mode | It is 1 on 58 of the 60 release games, Sudoku and Water Sort included (only Spades and Dominoes have 0) [F] | - | Hearts, Color Cards (claims of "pass-and-play") | analysis note |

---

## 1. Setup-screen data (`SetupScreenData.cs`) that disagrees with the evidence

Compared mechanically against the GameInfo flags (`scratchpad/gap/cmp.cjs`), then checked against recording frames.

| Game | Field | Ours | Evidence | Verdict |
|---|---|---|---|---|
| 99_WATERSORT | Gear | false | Gear visible on setup [O] (`99_WATERSORT/t02.041s-f0049-setup-easy.png`); flag 0 [F] | **Fix: show gear** ([O] wins). What it opens is [?] |
| 125_AMAZE | Gear | true | Flag 0 [F]; gear visible [O] (`125_AMAZE/t02.307s`) | keep ([O] wins) |
| 108_FILL, 108_FILL2 | Gear | true | Flag 0 [F]; gear visible [O] (`108_FILL_t001.173s`, `108_FILL2_t001.344s`) | keep ([O] wins) |
| 58_SOLITAIRE | Gear | false | `hasMinigameSettings=1` [F]; `58_SOLITAIRE_SETTINGS` "Choose your style" [D] | **Fix: show gear with the style popup** |
| 93_FREECELL | Gear | false | `hasMinigameSettings=1` [F]; `93_FREECELL_SETTINGS` auto-move + style [D] | **Fix: show gear** |
| 134_SPADES | Gear | false | `hasMinigameSettings=1` [F]; "Points to win 250/500" [D] | **Fix: show gear** (hook already in `ReferenceSpades.cs`) |
| 134_SPADES | Versus | false | `isTwoPlayer=1` but `canPlayVsHuman=0` [F] | probably a single PLAY VS. BOT button or a single PLAY [?]. Needs a recording of the Spades setup |
| 64_TAPMATCH | Help "?" | true | `hasTutorial=1` but `excludeTutorialFromRelease=1` [F] | likely no "?" in the release [I]. S fix; confirm with a recording |
| 110_UNBLOCKME | Description | "Slide the cars ... red car ..." | GameInfo has "blocks" [F]; the recording shows the "cars" text [O] | keep ([O]) |
| 109_SPIDERSOLITAIRE | Description | localisation text "Our most popular form of Solitaire! ..." | GameInfo description is "Have fun" [F] | [?]: needs a recording of the Spider setup |
| 1_PINGPONG *(in progress)* | Versus / Gear / Tiers | false / true / 5 | `isTwoPlayer=1` → PLAY VS. BOT / FRIEND layout [F] (every recorded 2-player game uses it [O]); `hasMinigameSettings=0` [F]; only Easy/Medium/Hard difficulty intervals [D] (`scratchpad/apk-pingpong/pp_full.json`); all recorded versus games have a 3-stop slider [O] | **Fix: versus layout, no gear, 3 tiers** (band `#FFBF2F` is correct) |
| 67_MANCALA *(in progress)* | Band / Versus / Gear / Tiers | `#935B97` / false / true / 5 | gameColor **`#325873`** [F]; `isTwoPlayer=1`; gear 0 [F]; versus family uses 3 tiers [O] | **Fix all four** |
| 105_DARTS *(in progress)* | Band / Versus / Gear / Tiers | `#315872` / false / true / 5 | gameColor **`#6C4124`** [F]; `isTwoPlayer=1`; gear 0 [F]; Easy/Medium/Hard intervals only [D] (`scratchpad/apk-darts/comps.txt`) | **Fix all four** |
| [I]-only tier counts | Tiers | 74_WORDLE 3, 115_NUMBERDROP 3, 64_TAPMATCH 3, 79_SNAKE2 3, 132_SLOPE 3, 139_TOWER 3, 116_BLOCKBLAST 3 | Only the shared Easy/Medium/Hard intervals [D]. No setup recording | plausible; confirm with one setup recording each |

All other bands, level lines, help flags and descriptions agree with [F], or with [O] where [O] overrides [F].

---

## 2. Per-game matrix

Format: **(a)** confirmed matching · **(b)** remaining known differences · **(c)** unknown or inferred items that more evidence could settle · **(d)** original features we lack (effort / Ev).

### Level and puzzle games (first 20, audited 2026-11-25)

#### 111_NUMBERSUMS: Cross Sums
- (a) Page, header, hearts, targets/grid, erase/mistake effects, Erase/Confirm toggle, hint badge and logical-hint tips, failure flow, How to play (5 pages), 4 setup tiers [O]. The capture matches the original board layout (`gap/s5.png`).
- (b) Gear opens global Settings (X4).
- (c) The `ToggleHint` animator (hand + eraser/mark icons) exists [D]; its trigger is [?]. Needs a recording of a first game or of an idle player.
- (d) Settings "Auto Finish: Automatic" and "Notes counter: Count Up / Count Down" [D]: S-M / partly (the meaning of "Notes counter" is [?]).

#### 152_MATCHINGNUMBERS: Matching Numbers
- (a) Page, header, ruled board, Continue dialog, select/match/+1 flight, hint, power buttons (Hint 1, Add 5), stage clear, How to play (7), 3-stop slider, no gear [O/F].
- (b) Shared badge typography (X2).
- (c) "Well Spotted!" toast: 10 emoji animations [D], but the trigger and the message list are [?] (needs a longer recording); header Restart behaviour [?].
- (d) none known.

#### 49_MEMORY: Memory
- (a) 14/22/30 cards, all 16 original `M_Icon_*` faces (imported on 2026-11-25), tilt ±8°, deal/flip/mismatch/bot timings, match flight directions, Your-turn arc, round-end screens, How to play (4) [O/D].
- (b) Versus-bar typography (X3).
- (c) Bot memory meaning of `difficultyInterval` [?]; who starts the next game [?]. **Friend-mode visuals** (PvP HUD, BLUE arc at the top, pairs leaving towards the owner) are built from [D] + [I] and have never been recorded. Needs a recording of PLAY VS. FRIEND.
- (d) none beyond verifying the friend mode.

#### 60_SLIDINGPUZZLE: Sliding Puzzle
- (a) Page, Back-only header, frame/well/tile pitch, per-tier sizes and images, scramble, slide, quit dialog (`closeNeedsConfirmation=1`), win, How to play (4) [O/D].
- (b) The invalid-tap `InvalidMove` sound is missing (no matching clip) [D]. S / partly (no audio asset imported).
- (c) Failure / game-over flows are [?] (none in the recordings).
- (d) none.

#### 4_TRIS: Tic Tac Toe
- (a) Page colours/blends, grid, marks, pop-in, Bot-thinking pill, Your-turn arc, draw → new round, end screens, friend layout, How to play (4) [O/D].
- (b) Versus-bar typography (X3).
- (c) Win-line look and timing (`RigaBianca_0..7` [D]) [?]; who starts the next round [?]; EXIT long-press (`onLongPress` + `BackgroundFill` [D]) behaviour [?]; bot-strength mapping [?]. A recording of a won game and of friend mode would settle most of these.
- (d) Friend-mode EXIT long-press (if it is a hold-to-exit): S / no (needs a recording).

#### 44_CONNECT4: 4 in a row
- (a) Page colours, slab, discs, drop bounce, preview disc, Your-turn arc, end screens, draw, friend layout, How to play (6) [O/D]. The capture matches the original slab and arc (`gap/s7.png`).
- (b) Versus-bar typography (X3).
- (c) Who starts [?]; `WinnerLine` look/timing [?] (needs a recording of a win); minimax levels 4/5/7 [D] are not mapped to our bot.
- (d) none.

#### 117_REVERSI: Reversi
- (a) Page blends, score bar with tab, pill, arc, board, hints, pop-in/flips, bot timing, restart dialog, game end, friend mode [O/D].
- (b) Versus-bar typography (X3). How to play: we show TextStep 01, 02, 04, 05; the prefab also has 03a/03b/03c (flip examples) [D]. Which 4 of these are the pages is [?].
- (c) Pass notice on screen [?]; bot strength [?]. Needs a recording of a pass and a look at How to play.
- (d) none.

#### 59_SUDOKU: Sudoku
- (a) Page, header with streak badges and hearts, board, highlight rules, tool row, notes, digit pad, completions, win, mistakes, Save me, hint count, 5 tiers, gear [O/D].
- (b) Badge typography (X2); gear opens global Settings (X4).
- (c) Hint behaviour (`HintRoutine` [D names]) [?]: the original was never seen placing a digit, so all interaction behaviour is unobserved. Needs a recording of a played Sudoku game.
- (d) Settings "Help with notes" and "Sticky notes" [D]: S-M / partly (the exact behaviour is [I]). Stats button (X7).

#### 80_MINESWEEPER: Minesweeper
- (a) Page, header, board look/sizes, first-tap safety, flood reveal, explosion → Save Me → LEVEL FAILED, dig/flag toggle, long-press flag, chording, hint, mine counter, How to play (7) [O/D].
- (b) Badge typography (X2).
- (c) The win screen (shell success) is [?]: we use Hangman's "YEAH, YOU DID IT" overlay. Needs a recording of a cleared board.
- (d) Stats button (X7).

#### 73_2048: Number Slide
- (a) Page, header pills, board, tile colours, goals 1024/2048/2048, Undo 2/1/0 and its states, slide/merge/spawn timing, tutorial toast, 2048 success [O/D].
- (b) Badge typography (X2).
- (c) Game over (board full) screen [?]; Restart dialog owner [?]. Needs a recording of a lost game.
- (d) none.

#### 99_WATERSORT: Water Sort
- (a) Page/header, Restart/Undo disabled until the first move, hint pool and video badge, liquid colours, lift, pour, tube complete, CONGRATS!, locked slot + Add bottle, tutorial hand, How to play (3) [O/D]. The capture matches the original board closely (`gap/s2.png`).
- (b) **Setup gear missing** [O] (X6).
- (c) Hint presentation, unlock effect, undo visual, invalid-move visual [?]. Needs a recording using Hint, Undo and Add.
- (d) Whatever the gear opens: S / no (needs a recording of the gear tap).

#### 118_RINGSORT: Nuts and Bolts
- (a) Header, Restart disabled at start, pill, bottom controls (Undo / Hint 2 / Add with Bolt icon), nut colours and symbols, lift and move timing, bolt complete, AWESOME!, tutorial hand, How to play (7), 5 tiers, gear [O/D].
- (b) Gear opens global Settings (X4).
- (c) Hint presentation, invalid-move visual, undo effect, Add after use [?]. Hint-pool refill rule (`extraHintEvery*` [D]) is not reproduced. Needs a recording with hints and undo.
- (d) **Hidden nuts** ("Some levels have hidden nuts", `nutHiddenPrefab` [D]): M-L / partly (which levels are hidden is [?]). Colorblind-mode toggle [D]: S / partly (the recordings already show symbols, so what the toggle changes is [?]).

#### 57_DOTSBOXES: Dots and Boxes
- (a) 5x5 board, bot %, delays, colours, page blends, header (no restart), pill, arc, line/box animation, game end, quit dialog, friend mode [O/D].
- (b) Versus-bar typography (X3); gear opens global Settings (X4). How to play: 4 pages vs 5 prefab texts (TextStep05 "The player who drew the most boxes wins the game!"). Which 4 are pages is [?].
- (c) The meaning of `_doAutocomplete` [?].
- (d) Setting "Choose the rule: Auto complete boxes" [D] (`DotsBoxesAutoplay 0.2 s`): M / partly (behaviour [I]).

#### 74_WORDLE: Word Guess
- (a) Page `#FFECCE`, streak pills, flag, key layout, invalid word, hint, 6 rows, original colours, SUBMIT states, win overlay, How to play [O/D].
- (b) Badge typography (X2). How to play has 8 pages but the flag says 7 [F]. Low priority; which page is merged is [?].
- (c) Hint effect detail, win particles [?]; tier count 3 is [I] (no setup recording).
- (d) Language list (`hasLanguage=1` [F]): not fixable offline (English only). Stats button (X7).

#### 76_HANGMAN: Hangman
- (a) Page/card/hills, header, hint pool and start letter, wrong/correct letter effects, win sequence with "YEAH, YOU DID IT", loss → Level Failed → LEVEL FAILED (2.2 s), quit confirm, How to play (5) [O/D].
- (b) Badge typography (X2). **Setup Stats button** [O] (X7).
- (c) What follows NO THANKS beyond 2 s [?]; overlay Stats content [?]; original word list and difficulty rule [?]; idle key pulse [?].
- (d) Language list with 6 flags [D]: not fixable offline. Stats screen: M / partly.

#### 78_SIMON: Sound Memory
- (a) Page, Back only, pills, wheel and pads (3 on EASY, 4 on MEDIUM/HARD), pad light, timings, Hard double pads, speed-up, Save Me, no "?" [O/D].
- (b) Badge typography (X2).
- (c) Final score screen [?] (we use the shared one); best score per tier [?]; `dualTapTimeThreshold 0.5` meaning [?]. Needs a recording of a game over.
- (d) none.

#### 141_ARROWS: Pointers
- (a) Page, header, pill, level, 3 hearts, heart loss, progress bar, hint, tap feedback, level complete, failure, tutorial hand, How to play (3), 4 tiers, gear [O/D].
- (b) Gear opens global Settings (X4).
- (c) Hint presentation [?]; emoji toasts ("Smart Move!", "Great!" [D]) trigger [?]; `ArrowsPanZoom` start zoom-in 0.75 s and pinch [D], but the recorded board was static [O]. Needs a longer recording on a large level.
- (d) Setting "Visual Effects: Sparkle trail" [D]: S / yes (a toggle for our existing sparkles). Pan/zoom on large boards: M / partly.

#### 125_AMAZE: Maze Paint
- (a) Page/ground plane, header (no Restart), Hint only, hint pool 2 + video badge, paint colours per level, tile/wall/ball colours, roll, squash, AMAZING!, tutorial hand, How to play (3), 4 tiers, gear [O/D].
- (b) None visible in the capture comparison (`gap/s4.png`).
- (c) Dark-mode colour sets [D] not used (dark mode was not recorded); wall-hit sounds `Tum_1/2` not compared; what the setup gear opens [?] (X6).
- (d) none.

#### 154_QUEENS: Petdoku
- (a) Page/header, pet counter and hearts, 3 rule cards, board look/entry, X marks, drag-cross, given cat, wrong-X hint modal, hint/undo, double-tap placement, 5 tiers, gear [O/D].
- (b) Gear opens global Settings (X4). How to play uses our fallback text (the original has no `_TUTORIAL` prefab; it teaches in-game).
- (c) Heart-loss animation [I]; emoji toasts (8 strings [D]) trigger [?]; board sizes for tiers other than MEDIUM 6x6 [?].
- (d) **In-game tutorial** (`tutorialRunsInGame=1` [F], steps TutorialFirstRule … TutorialFindLast + hand pointer [D]): L / no (only the texts exist; the tutorial boards and step conditions need a recording of a fresh install's first Petdoku game). **Settings**: Placement Mode (Double tap / Long press), Pet theme A/B / Random (Cat/Dog/Pig), Auto Fill, Colorblind [D]: M-L / partly.

#### 158_SHIKAKU: Shikaku
- (a) Page/header, size subtitle, board/clues/entry, drag preview/commit/replace, undo, hint card (+1 hint), live size pill, 5 tiers, gear [O/D].
- (b) Gear opens global Settings (X4). How to play uses fallback text (no `_TUTORIAL` prefab [D]).
- (c) Emoji toasts trigger [?]; tiers other than MEDIUM 4x6 [?].
- (d) **In-game tutorial** (`tutorialRunsInGame=1`, texts "Each number needs a rectangle…" [D]): L / no (needs a recording of the first-run tutorial). **Settings**: Classic / Colorful style, Show size while drawing, Draw over rectangles [D]: M / partly (the Colorful palette is not decoded [?]).

### Batch 1 (recorded once each; rebuilt 2026-11-24; no post-rebuild audit)

#### 92_FLOW: Color Connect
- (a) Page `#2A2E39`, header (tiny difficulty pill + Level, Restart), cells on the page, flat dots in 6 colours, hint bulb bottom-right with badge 2, no gear, 4 tiers [O] (`gap/s1.png`).
- (b) **How to play** falls back to our own text. The original tutorial (not paged) has 3 texts: "Connect matching colored dots to create a continuous flow of lines." / "All dots need to be connected" / "There must be no overlapping paths" [D]. S / yes.
- (c) Level-complete screen and timing, path-cut rule, hint presentation, what Restart does, board sizes per tier [?]. Needs a recording of a full level and a hint.
- (d) none known.

#### 108_FILL: Block Fill
- (a) One-stroke path fill, page, header, pink start tile, hint bulb (pink) with badge, white wave, CONGRATS!, 4 tiers, gear [O] (`gap/s1.png`).
- (b) none visible.
- (c) Hint behaviour, mis-step/backtrack look, tap-start-to-clear, per-level colour sequence, praise-word rule [?]; what the gear opens (X6). Needs a recording with a hint and a backtrack.
- (d) none known.

#### 108_FILL2: Multi-Color Fill
- (a) Multi-line path fill, two/three start colours, wave on all lines, AMAZING!, header, 4 tiers, gear [O].
- (b) none visible.
- (c) Hint behaviour, line restart by tapping the start, crossing attempts, praise rule [?].
- (d) none known.

#### 110_UNBLOCKME: Escape
- (a) Dark well in a grey frame, top-down cars/trucks with shadows, exit gap with chevrons, swipe/drag sliding, Undo + hint power buttons, NEXT LEVEL, 5 tiers, gear, recorded "cars" description [O] (`gap/s2.png`).
- (b) **How to play** falls back to our own text. The original has 5 pages (Car variant: "The goal of the game is to get the red car off the board." … "Use a hint if you are stuck.") [D]: S / yes. Gear opens global Settings (X4).
- (c) Hint and Undo visuals, fling behaviour, free-hint badge for new players [?].
- (d) **Classic (block) style** via "Choose your style: Traffic / Classic" [D] (block sprites appear in the tutorial's Block variant [D]): M / partly.

#### 81_CHESSPUZZLE: Chess Puzzles
- (a) `#2F5474` page, black board band, tan squares, outlined pieces, header with streak line, prompt + green VIEW SOLUTION + hint bulb, legal-move dots, selection colours, toast for wrong-colour taps, no gear, no "?", 3 tiers [O] (`gap/s2.png`).
- (b) Puzzle content is independently generated ([I]), so positions are much sparser than the original's real puzzles (the original MEDIUM L2 position is full-board). Our mate-in-1 prompt "White to move" uses the original format "{0} to move" [D]. "Find the mate in 1 as {0}" also exists [D], so which one is used is [?].
- (c) Wrong-move feedback ("Wrong move. Try again!", "Try Again!" overlay [D]), "Correct! Now find the next move!", step buttons, hint pulse repeat, streak animation [?]. Needs a recording with a wrong move.
- (d) Original puzzle set: L / no (puzzle data not decoded; would need extraction from the APK, and redistribution rights are unclear).

### Batch 2 (APK evidence only; no recordings)

#### 115_NUMBERDROP: NUMBER MERGE
- (a) Page/column/frame colours, palette, hovering block + drop, merges, warning, Game Over [D] (APK sheet).
- (b) Tiles look flat; the poster shows bevelled tiles with a lighter bottom lip [P]. Gear opens global Settings (X4). Badge typography (X2).
- (c) Merge/score formulas, fall speed, row count, warning timing, undo allowance, phone-size Game Over layout [?]. Needs a recording.
- (d) **"Game Mode: Blocks fall automatically"** (auto-fall mode) [D]: M / partly (fall speed and default [?]).

#### 83_2248: NUMBER CONNECT
- (a) 24-colour palette, text colours, connection rule, preview, undo [D].
- (b) Tiles look flat; the poster shows tiles with a darker 3D lip and a yellow connector [P]. The board renders small in the capture (5 columns with a lot of empty page around it). Badge typography (X2).
- (c) Merge value / score formulas, spawn distribution, elimination rule, tips, undo allowance, phone layout [?].
- (d) none known.

#### 62_BLOCKPUZZLE: Wooden Blocks
- (a) 9x9 board with 3x3 boxes, colours, tray of 3, no rotation, streak/combo texts, NEW DAILY BEST / results panel, Hard blocked centre [D]. The capture matches the poster's palette (`gap/s9.png`).
- (b) How to play has 5 pages vs `tutorialNumPages=4` [F] (prefab TextStep01-06 without 03). Which text is not a page is [?]. Badge typography (X2).
- (c) Header (shell pills vs own score text) [I]; score formulas, animation curves, tiers 3-4 [?].
- (d) none known.

#### 116_BLOCKBLAST: Color Blocks
- (a) Tray-of-3 placement rules, 8 colours, combo texts and colours, board clear, intro fake grid [D].
- (b) Blocks look flat; the poster shows strongly bevelled blocks with light top facets [P]. Badge typography (X2).
- (c) End screen (revive vs results), score formulas, default fourth button, particle looks [?].
- (d) **Hammer power** (`Hammer1x1`, `Hammer3x3`, "Select the Square you want to remove", tutorial page 6) [D]: M / yes (behaviour clear from the tutorial).

#### 64_TAPMATCH: Tap Match
- (a) 521 original layouts, original tile sprites, covered tint, 7-slot tray, chapter backgrounds, power icons and badges, "Ohh, the stack is full", level-1 tutorial [D].
- (b) "?" on setup although `excludeTutorialFromRelease=1` [F] (S). The level-1 board renders very small in the middle of the page (`gap/s10.png`). Whether the original scales small boards up is [?].
- (c) Dealing algorithm, animations, FTUE words, power unlock levels, difficulty pill [?]. Needs a recording.
- (d) none known.

### Arcade batch (APK evidence only)

#### 79_SNAKE2: Snake
- (a) Page/walls/arena/stripe colours, snake head/body/tail shapes, food, swipe control, no "?" [D/F].
- (b) Badge typography (X2).
- (c) Grid formula, scoring, start-on-first-swipe, smoothing formula, particle colours, game-over timing [?]. Needs a recording.
- (d) none known.

#### 132_SLOPE: Ball Run
- (a) Real 3D course: slope, floors, gaps, grid colours, ball gradient, tutorial overlay, How to play (4) [D].
- (b) Badge typography (X2).
- (c) Speed units/boost, Rigidbody behaviour, curve meshes, tower heights, rolling sound, game-over layout [?].
- (d) none known.

#### 139_TOWER: Tower
- (a) Real 3D stack, base/increment speed, fog, palettes, sky gradient, earth arcs, How to play (6) [D].
- (b) Badge typography (X2).
- (c) Speed curve, perfect window, growth, bonus points, piano pitch, camera formula, revive text [?].
- (d) none known.

### Card batch (APK evidence only; rebuilt 2026-11-26)

#### 58_SOLITAIRE: Solitaire
- (a) Colours, pile positions/spacing, card faces/backs (49 original sprites), draw 1/2/3 per tier, recycle ring, score values, Undo power + video badge, refusal toasts, move curve, 2.0 s win delay [D].
- (b) **No setup gear** (F=1). **"Choose your style: Modern / Classic"** is unreachable, although `CardKitClassic` is implemented: S / yes. Badge typography (X2).
- (c) Exact undo count, hint/auto-complete, recycling limit [?]. The original deals from rated level data (not decoded); ours uses solver-proven seeds [I].
- (d) Style setting (above).

#### 93_FREECELL: Freecell
- (a) Colours, 4/5/6-cell layouts, suit-fixed targets, locked bonus cell, unlimited Undo, auto-finish, refusal toasts, pile-size rule on EXTRA HARD, streak header, 1.1 s win delay [D].
- (b) **No setup gear** (F=1). The auto-move toggle (`freecell.automove.v2`) and the style toggle have no UI: S / yes. Badge typography (X2).
- (c) Original level list content [?].
- (d) Settings popup (above). Stats button (X7).

#### 109_SPIDERSOLITAIRE: Spider Solitaire
- (a) Colours, column/stock/foundation geometry, backs, Undo/Redo/Add Column, toasts, 2-suit EXTRA HARD, completed runs fly top-left, streak header [D].
- (b) Badge typography (X2). The table is green `#00743A` (camera colour [D]); the poster shows a dark spider-web backdrop [P]. Which one is the runtime look is [?].
- (c) Deals are not solver-proven, while the original guarantees solvable seeds [?]. Description "Have fun" [F] vs the localisation text [?].
- (d) Stats button (X7).

#### 109_SPIDERETTE: Spiderette
- (a) One deck, 7 + 1 unlockable columns, colours, backs, powers, toasts [D].
- (b) Badge typography (X2).
- (c) Deal shape [I]; solvability [?].
- (d) Stats button (X7).

#### 102_CARDPARTY: Color Cards
- (a) Band `#934A32`, 3 tiers, user + 3 CPUs with original NPC names, 108-card deck, suit colours, card art from original sprites, Skip/Reverse/+1/+4/Wild, last-card declare/challenge, timings [D].
- (b) None confirmed (no runtime evidence beyond the poster).
- (c) Scoring [?]; per-tier AI weights [?]; whether a friend / pass-and-play mode exists. `isFourPlayer=1` and `isTwoPlayer=0` suggest the single-PLAY layout [I], and see X9.
- (d) none confirmed.

#### 98_HEARTS: HEARTS
- (a) Band `#FE5F57`, 3 tiers, target 100, moon rule, passing popups, Hearts-broken notice, table layout, NPC names, timings, How to play (6) [D].
- (b) **In-game Statistics popup** (`HeartsPopup_Statistics` with Previous Total) [D] is not present in ours: M / yes.
- (c) **Pass-and-play is unproven.** The only basis is `canPlayVsHuman=1`, which is set on 58/60 games (X9). Needs a recording of the Hearts setup. Turn highlight, page background, AI [?].
- (d) Statistics popup (above).

#### 134_SPADES: Spades
- (a) Band `#317A3B`, 3 tiers, bids nil/1-13, bags, nil ±50, score bar with Goal 250, bid popup, round/game popups, intro US vs THEM, NPC names, timings, How to play (8) [D].
- (b) **Gear missing; "Points to win 250 / 500" unreachable** (hook `SetReferenceSpadesPointsToWin` exists): S / yes.
- (c) Nil-bidder tricks and partner bags, dealer rotation, tie at target, `extendedPointsMode`, bot strategy, setup layout with `canPlayVsHuman=0` [?].
- (d) Points-to-win setting (above). Stats button (X7; `hasCustomStatistics=1` with "Best Round Score", "Player's Nil Bets" etc. [D]): M / partly.

### Being rebuilt now (other agents): evidence they must respect

#### 1_PINGPONG: Ping Pong *(in progress)*
- Current capture is the generic Codex screen (`gap/s14.png`): wrong style throughout (poster: yellow page, green table, round paddles [P]).
- Setup: versus layout, **no gear**, **3 tiers**, band `#FFBF2F` (correct) [F/D/O]. How to play: 3 pages [F] (none in `HowToPlayPages.cs`).

#### 67_MANCALA: Mancala *(in progress)*
- Generic screen; poster shows a cream board with a cyan store/pits for one side and coral for the other, on blue `#325873` [P].
- Setup: **band `#325873`**, versus layout, **no gear**, 3 tiers [F/O]. How to play: 6 pages [F].

#### 105_DARTS: Darts *(in progress)*
- Generic screen; poster shows a red/green/cream board on a peach page [P].
- Setup: **band `#6C4124`**, versus layout, **no gear**, 3 tiers [F/D/O]. How to play: 5 pages [F]. The description already matches GameInfo.

---

## 3. Top 25 fixable items (highest visual or workflow impact first)

| # | Item | Games | Evidence | Effort | Ev |
|---|---|---|---|---|---|
| 1 | Back chevron: bold, about twice the current glyph size, on game headers and setup | all 43 | [O] | S | yes |
| 2 | Score/streak badge typography: double the label size, teal ALL TIME, larger digits; add the crown's side bars | about 20 score games | [O] | S | yes |
| 3 | Versus score bar: larger YOU/BOT, scores and VS | 5 duel games (+3 in progress) | [O] | S | yes |
| 4 | Setup gear opens a **per-game settings popup** (shared component from the `_SETTINGS` prefabs) instead of the app Settings | 12 gear games | [D] | M | yes (layout/texts) |
| 5 | Ping Pong / Mancala / Darts setup rows: versus layout, no gear, 3 tiers; Mancala band `#325873`, Darts band `#6C4124` (hand to the rebuild agents) | 3 | [F]/[D]/[O] | S | yes |
| 6 | Water Sort: show the setup gear | 1 | [O] | S | yes (popup content [?]) |
| 7 | Solitaire + Freecell: gear with "Choose your style: Modern / Classic" (wire `CardKitClassic`) | 2 | [D]/[F] | S | yes |
| 8 | Freecell: "Automatically move cards to target pile" toggle (wire `freecell.automove.v2`) | 1 | [D] | S | yes |
| 9 | Spades: gear with "Points to win 250 / 500" (wire `SetReferenceSpadesPointsToWin`) | 1 | [D] | S | yes |
| 10 | Escape How to play: 5 original Car-variant pages | 1 | [D] | S | yes |
| 11 | Color Connect How to play: 3 original texts | 1 | [D] | S | yes |
| 12 | Pointers setting "Sparkle trail" (toggle our existing sparkles) | 1 | [D] | S | yes |
| 13 | Sudoku settings "Help with notes" / "Sticky notes" | 1 | [D] (+[I] behaviour) | S-M | partly |
| 14 | Cross Sums settings "Auto Finish: Automatic" / "Notes counter: Count Up / Count Down" | 1 | [D] | S-M | partly |
| 15 | Nuts and Bolts setting "Colorblind mode" | 1 | [D] | S | partly |
| 16 | Color Blocks **Hammer** power (1x1 / 3x3) | 1 | [D] tutorial page 6 | M | yes |
| 17 | Number Merge "Blocks fall automatically" mode | 1 | [D] | M | partly |
| 18 | Shikaku settings: Show size while drawing, Draw over rectangles, Classic / Colorful style | 1 | [D] | M | partly |
| 19 | Escape "Classic" block style | 1 | [D] (Block tutorial sprites) | M | partly |
| 20 | Petdoku settings: Placement Mode (Double tap / Long press), Pet theme (Cat/Dog/Pig, random), Auto Fill, Colorblind | 1 | [D] | M-L | partly |
| 21 | Dots and Boxes "Auto complete boxes" rule | 1 | [D] (+[I]) | M | partly |
| 22 | Hearts in-game Statistics popup (Previous Total) | 1 | [D] | M | yes |
| 23 | Tap Match: hide "?" on setup (`excludeTutorialFromRelease=1`) | 1 | [F] | S | yes ([I] meaning) |
| 24 | How-to-play page counts to match the flags: Wooden Blocks 5→4, Word Guess 8→7 (choose with evidence) | 2 | [F]/[D] | S | partly |
| 25 | Nuts and Bolts hidden nuts (`nutHiddenPrefab`, tutorial step 4) | 1 | [D] | M-L | partly (which levels [?]) |

Not in the top 25 because they need new evidence first (recordings to request): Petdoku and Shikaku in-game tutorials (first-run recording); setup Stats button condition and screen (stats-game setup after play); what the Water Sort / Maze / Fill gear opens; Memory friend mode; Spades and Hearts setup layout (versus vs single PLAY); Hearts pass-and-play; Chess wrong-move feedback; win/lose screens of Minesweeper, 2048, Sound Memory and Sliding; bevelled tile looks of Number Merge, Number Connect and Color Blocks (poster-only; check whether the tile sprites can be exported from the APK first).

---

## 4. Original release games not in our app at all

The catalog has 60 `includeInRelease=1` declarations; our app has 43, all of them release games. The remaining **17**:

| id | Title | Type [F] |
|---|---|---|
| 3_POOL | Pool | 2-player, gear, 7 tutorial pages |
| 23_DAMA | Checkers | 2-player, gear |
| 66_CHESS2 | Chess | 2-player, 12 pages |
| 70_LUDO | Ludo | 2-player, gear |
| 71_YAZY | Yatzy | 2-player + solo mode, gear |
| 72_FLAPPYDUNK | Flappy jump | single |
| 75_WORDFINDER | Word Finder | single, level-based |
| 82_SOCCERSTARS | Soccer Pool | 2-player |
| 84_BATTLESHIP | SEA BATTLE | 2-player (tutorial excluded from release) |
| 87_BACKGAMMON | BACKGAMMON | 2-player, 11 pages |
| 95_WATERMELON | Fruit merge | single |
| 107_DOMINO | Dominoes | 2-player, `canPlayVsHuman=0` |
| 112_ARCHERY2 | Archery | 2-player |
| 121_SANDFALL | SAND FALL | single |
| 128_ANIMALTOWER | Animal Stack | 2-player + solo mode |
| 136_SNAKES | Snakes | single, gear, forced dark mode (different from 79_SNAKE2) |
| 145_GUESS_THE_PERSON | Guess The Person | 2-player, gear |

(11 more declarations have `includeInRelease=0`, e.g. 90_MILL, 101_MAHJONG, 119_HEXASORT, 124_BUBBLES, 140_CONQUER, 142_NONOGRAMS, 159_JUMP, 160_CARPARK, 168_REMOVEBLOCKS, 170_CROSSING and 128_ANIMALTOWER_BRAINROT. They are not release games.)
