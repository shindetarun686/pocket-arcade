# Pocket Arcade — screen design brief

**Use:** source brief for generating every screen of the app in Claude Design.
**App:** Pocket Arcade (Android, Unity 6). 20 offline casual games in one app. Version 0.3.0 preview.
**Date:** 19 November 2026.

---

## 1. Product in one paragraph

Pocket Arcade is a free, fully offline collection of 20 classic casual games: number puzzles, logic puzzles, word games, sorting puzzles and two-player board games. There are no accounts, ads, purchases, currencies or network features. Progress saves on the device and every game resumes where you left off. The player opens the app, picks a game from an illustrated grid, sees a short game lobby (records, difficulty, play), plays, and gets a result pop-up with stats and a next action.

## 2. Hard rules for the design

1. **Original look.** Pocket Arcade has its own visual identity. Do not imitate any existing games app (its art, layout, icons, logo, fonts or colours). Design from the genre, not from a reference app.
2. **Keep names and rules.** The 20 game titles, their rules and the button wording below are fixed. Visual styling, layout and icons can change.
3. **Portrait phone first.** Design frame 1080 × 1920 px (360 × 640 dp at 3x). Also check a tall phone (1080 × 2400). Respect the status-bar and gesture-bar safe areas. Tablets/landscape show the same layout as a centred column.
4. **Touch targets** at least 48 dp. Text contrast 4.5:1, icon/control contrast 3:1.
5. **Buildable in Unity uGUI.** Prefer flat shapes, rounded rectangles, nine-slice panels, simple gradients, vector-style icons and soft shadows. Avoid heavy background blur, complex masks or effects that only work on the web. Game boards are drawn in code, so specify them as clear grids of shapes.
6. **Dark theme** is the app default (no light mode needed now).
7. **No fake features.** No badges like NEW/HOT, no coins, no locks on games, no login, no store, no ads.

## 3. Visual system (current tokens — keep, refine or replace)

These are the colours the 0.3.0 build uses. You may refine them, but keep the structure: one dark neutral shell + one accent colour per game.

| Token | Hex | Use |
|---|---|---|
| bg | `#12161E` | App background |
| surface | `#202734` | Cards, dialogs, rows |
| surfaceHi | `#2E384A` | Raised/secondary buttons |
| text | `#F3F5F8` | Main text |
| muted | `#A0AABC` | Captions, secondary text |
| primary | `#FFB740` (amber) | Main action button (PLAY, NEW GAME, confirm) |
| onPrimary | `#2B1C04` | Text on primary |
| accent | `#38D6B9` (teal) | Selected toggles, active tool, hints |
| danger | `#FF6270` | Errors, lost hearts, RESET RECORDS |
| success | `#54D684` | Completed lines, correct |
| gold | `#FFD666` | NEW BEST, favourites, progress pills |
| paper | `#F6F8FB` | Light game boards (Sudoku, Cross Sums, Dots and Boxes) |
| paperInk | `#1C2430` | Ink on paper boards |

**Per-game skin:** each game screen tints the shell with its accent. Page background = bg mixed 22% toward the accent. Header bar = bg mixed 55% toward the accent.

**Piece colours** (sorting games, Dots and Boxes players, region colours): red `#F04854`, blue `#4084F6`, green `#3CC86E`, yellow `#FFC430`, violet `#AA60EC`, orange `#FF8428`, cyan `#28CED2`. Each colour also carries a small symbol so colour-blind players can tell them apart.

**Typography:** one rounded, heavy display face for titles and buttons (all-caps for buttons and captions), one clean sans for body text. Suggested scale at 1080 px width: screen title 56, dialog title 48–62, button 28–34, body 31, chip caption 21 (caps), chip value 40.

**Shape:** large radii (cards ~36 px, buttons ~28 px, chips ~24 px). Buttons have a subtle bottom edge or shadow and shrink slightly when pressed.

**Icon set needed** (simple line/solid icons, one style): back arrow, settings gear, help (?), restart, star (favourite), undo, hint (bulb), plus, cross/erase, check, flag, ring/keep, arrows up/down/left/right, lock, nut, heart, clock, trophy.

**Motion (already implemented, show in specs if useful):** button press-scale, pop-in for dialogs, card flip, tile slide, disc drop, shake on invalid move, pulse on the PLAY button, number "+score" float, confetti on a win.

## 4. App structure and navigation

```
Launcher (grid of 20 games)
 ├─ Settings
 └─ Game lobby (per game)
     ├─ How to play (pop-up)
     └─ Gameplay screen
         ├─ Help pop-up (auto on first open, and from the header ?)
         ├─ Confirm pop-up (restart / new game / skip)
         ├─ Choose difficulty pop-up (Sudoku, Minesweeper)
         ├─ Toast messages
         └─ Result pop-up (win or loss) → next action, or MENU → Launcher
```

Back (header arrow or Android back): gameplay → lobby → launcher. A pop-up closes first.

## 5. Shared screens and components

### 5.1 Launcher (home)
- **Header:** settings gear with "SETTINGS" label (top-left), app title "POCKET ARCADE" (centre).
- **Game grid:** 2 columns of tall rounded cards, ratio 624:800 (4 columns on short/wide screens). Each card: full-bleed illustration of that game in its accent colour, game title in bold white near the top.
- **On a card, when relevant:**
  - gold favourite badge (star) — favourites are sorted first;
  - progress pill near the bottom, e.g. `LEVEL 4`, `PUZZLE 7`, `BEST 1:23`, `BEST 2048`, `BEST 42 MOVES`, `BEST 12 TURNS`, `BEST ROUND 9`, `STREAK 3`.
- **Scrolling:** vertical scroll with a visible scrollbar (amber thumb). Footer bar: "20 GAMES" count, UP and DOWN page buttons. Returning from a game restores the scroll position.
- Whole card is the tap target.

### 5.2 Game lobby (one template, 20 variations)
- Top bar in the game's accent: back arrow, game title, favourite star (gold when on, faded when off; toast "Added to favourites" / "Removed from favourites").
- Large rounded artwork card for the game.
- One-line summary (see game table).
- Gold progress pill when the player has a record (same texts as the launcher).
- Optional option chips with a caption:
  - **DIFFICULTY:** Sudoku and Minesweeper `EASY / MEDIUM / HARD`; Water Sort and Nuts and Bolts `EASY / MEDIUM / HARD / EXPERT`.
  - **OPPONENT:** Tic Tac Toe, 4 in a row, Reversi `CPU EASY / CPU MEDIUM / CPU HARD / 2 PLAYERS`.
  - **BOARD SIZE:** Dots and Boxes `3 x 3 / 4 x 4 / 5 x 5`.
  - Selected chip uses the accent/teal; others are neutral.
- Bottom: secondary button "HOW TO PLAY", primary button "PLAY" (or "CONTINUE" when a saved game exists), with a gentle pulse.

### 5.3 Gameplay screen template
- **Header bar** (accent-tinted): back (left), game title + small caps subtitle (centre, e.g. `EASY`, `LEVEL 4 · 6 x 6`, `PUZZLE 3`, `STREAK 2`), restart and help `?` icons (right).
- **Stat chips row:** 2–3 rounded chips, caption in small caps above a big value (e.g. `MISTAKES 0 / 3`, `TIME 0:04`, `BEST –`).
- **Board area:** centred, as large as the space allows between chips and controls.
- **Control rows** anchored to the bottom: up to two rows of buttons with icon + label, plus one full-width primary action at the very bottom (NEW GAME / NEW PUZZLE / SKIP). Toggle buttons show an active state (accent fill). Limited hints show a small red count badge on the HINT button (e.g. 3).
- **Toasts:** short pill message above the controls (e.g. "Safe square opened", "No hints left for this puzzle").
- **Invalid move:** the piece/row shakes, a soft error sound plays and the phone vibrates.

### 5.4 Pop-ups (all: dim overlay 62% black, centred rounded surface card, pop-in)
- **Help:** title in amber caps (e.g. "HOW TO PLAY"), rules text (see each game), button "GOT IT".
- **Confirm:** title, one-line message, buttons "CANCEL" (neutral) and "START NEW" (primary). Used for restart, new game, skip level, change mode/size, reset records, use spare tube.
- **Choose difficulty:** title (e.g. "New Sudoku"), three options EASY / MEDIUM / HARD.
- **Result:** round badge overlapping the top edge (amber star for a win, grey cross for a loss), big title, one-line subtitle, 0–3 stat rows (label left, value right; value turns gold with "NEW BEST" when it is a record), primary button, optional secondary button, text link "MENU". Confetti on a win.

### 5.5 Settings
- Top bar "Settings" with back.
- Toggle rows: `SOUND: ON/OFF`, `VIBRATION: ON/OFF` (on = teal).
- `VOLUME` segmented control: LOW / MEDIUM / HIGH (selected = amber).
- `RESET RECORDS` button in danger red text → confirm "Reset records?" / "Best times, scores, levels and streaks return to zero. Saved games stay."
- Footer note: "All 20 games play fully offline. Progress saves on this device and resumes where you left off. — Pocket Arcade Offline".

## 6. The 20 games

For each game: accent colour, lobby options, header subtitle, stat chips, board, controls, results and help text. Button labels in CAPS are the exact labels.

### 1. Cross Sums — accent `#3E6CD6`
- **Summary:** Build each row and column to its target.
- **Subtitle:** `PUZZLE n`. **Chips:** LIVES `3 / 3` (show as hearts), TIME, MISTAKES.
- **Board:** square grid of number cells on a light board; a target sum outside each row (left) and column (top). Cell states: undecided, kept (ringed), erased (cleared/faded), wrong (red flash). A completed line turns green and its leftover numbers clear themselves.
- **Controls:** tool toggle KEEP (ring icon) / ERASE (cross icon); HINT, UNDO; primary NEW PUZZLE.
- **Win:** "Solved!" — "Every row and column adds up." Stats: Time, Mistakes, Best time.
- **Loss:** "Out of hearts" — "Three wrong choices. Try this puzzle again or start a fresh one." Buttons TRY AGAIN / NEW PUZZLE.
- **Help:** Every row and column shows a target sum. Some numbers belong to the answer and some don't. Choose KEEP and tap numbers that belong, or choose ERASE and tap numbers that don't. A wrong choice costs one heart, and you have three. When a line reaches its target, its leftover numbers clear automatically. Solve every line to win.

### 2. Matching Numbers — accent `#209680`
- **Summary:** Clear equal pairs or pairs that total ten.
- **Chips:** SCORE, BEST, LEFT.
- **Board:** scrollable grid of digit tiles (9 per row). States: normal, selected, hint-highlighted pair, cleared (empty). A fully cleared row disappears with a "+10" bonus float.
- **Controls:** HINT, SHUFFLE, UNDO; primary ADD (copies remaining numbers to the bottom). Prompt when stuck: "No pairs, tap ADD".
- **Win:** "Board cleared!" — "Every number found its partner." Stats: Score, Best. Button NEW GAME.
- **Help:** Tap two numbers that are equal or that add up to 10. They must sit in the same row or column with only empty cells between them. A row you clear completely disappears for a bonus. Stuck? Use HINT, SHUFFLE, or ADD to copy the remaining numbers below. Clear the whole board to win.

### 3. Memory — accent `#4E3442`
- **Summary:** Turn over cards and find matching pairs.
- **Chips:** PAIRS `n / 8`, TURNS, TIME.
- **Board:** 4 × 4 card grid. Card back (patterned), card face with a coloured symbol (8 different symbols/colours). Matched cards stay face up (dimmed or glowing).
- **Controls:** primary NEW GAME.
- **Win:** "All pairs found!" — "A sharp memory." Stats: Turns, Time, Best.
- **Help:** Turn over two cards each turn. Matching symbols stay face up; other pairs flip back. Remember where everything is and find all eight pairs in as few turns as possible.

### 4. Sliding Puzzle — accent `#196871`
- **Summary:** Slide the tiles into numerical order.
- **Chips:** MOVES, TIME, BEST.
- **Board:** 4 × 4 numbered tiles 1–15 and one gap. Tiles already in place can show a subtle "correct" tint.
- **Controls:** UNDO; primary NEW PUZZLE.
- **Win:** "In order!" — "Every tile is home." Stats: Moves, Time.
- **Help:** Put the tiles in order from 1 to 15, leaving the gap in the bottom-right corner. Tap any tile in the same row or column as the gap. Every tile between them slides along together.

### 5. Tic Tac Toe — accent `#66469F`
- **Lobby:** OPPONENT. **Chips:** `X (YOU)` wins, DRAWS, `O (CPU)` wins; the active player's chip is outlined.
- **Board:** 3 × 3 grid; X and O marks; last-move marker; winning line drawn across.
- **Turn banner:** "Your move" / "Computer is thinking…" / "X to play" (2 players).
- **Controls:** VS CPU / 2 PLAYERS, YOU: X, CPU: EASY/MEDIUM/HARD, UNDO; primary NEW GAME (PLAY AGAIN after a result).
- **Result:** win / loss / draw pop-up with match totals.
- **Help:** Take turns placing X and O. X goes first. Three in a row, column or diagonal wins. A full board with no line is a draw.

### 6. 4 in a row — accent `#1D61AE`
- Same template as Tic Tac Toe.
- **Board:** 7 columns × 6 rows frame with round holes; two disc colours; discs drop with a bounce; winning four highlighted; tap anywhere in a column.
- **Help:** Tap a column to drop a disc. It falls to the lowest free space. Connect four of your discs horizontally, vertically or diagonally to win.

### 7. Reversi — accent `#256A56`
- Same template as Tic Tac Toe; chips also show current disc counts.
- **Board:** 8 × 8 green-felt-style board, black and white discs, glowing dots on legal moves, flip animation, pass notice ("White has no move: turn passes").
- **Help:** Place a disc so that it traps a straight line of your opponent's discs between it and one of yours. Every trapped disc flips to your colour. Glowing dots show legal moves. With no legal move, your turn passes. The player with the most discs at the end wins.

### 8. Sudoku — accent `#5660D2`
- **Lobby:** DIFFICULTY EASY / MEDIUM / HARD. **Subtitle:** difficulty.
- **Chips:** MISTAKES `0 / 3`, TIME, BEST.
- **Board:** 9 × 9 on a light board, thick 3 × 3 box lines. Cell states: given (bold), player digit (accent blue), selected cell, same row/column/box highlight, same-digit highlight, wrong digit (red), pencil notes (tiny 3 × 3 digits).
- **Controls:** digit pad 1–9, each with a small "remaining" count under it (hide when 0); UNDO, ERASE, NOTES (toggle, "NOTES ON"), HINT (badge 3); primary NEW GAME → choose difficulty.
- **Win:** "Solved!" — "Easy puzzle complete." Stats: Time, Mistakes, Best.
- **Loss:** "Three mistakes" — "Take another chance on this puzzle, or start fresh." (keep playing / new game).
- **Help:** Fill every row, column and 3x3 box with the digits 1 to 9, each used once. Select a cell, then tap a digit. NOTES adds small pencil marks. A wrong digit costs a mistake, and three mistakes end the game. HINT fills a cell for you.

### 9. Minesweeper — accent `#3C4D60`
- **Lobby:** DIFFICULTY EASY (9 × 9, 10 mines) / MEDIUM (12 × 12, 22) / HARD (16 × 16, 40).
- **Chips:** MINES (remaining), TIME, BEST.
- **Board:** covered tiles (raised), opened tiles (flat), numbers 1–8 each in its own colour, flags, mine, exploded mine (red), wrong flag (crossed), safe-hint highlight.
- **Controls:** DIG / FLAG tool toggle, HINT; primary NEW GAME. Long-press also flags.
- **Win:** "Board cleared!" — "Every safe square found." Stats: Time, Best.
- **Loss:** "Boom!" — "That square hid a mine." Buttons TRY AGAIN / CHANGE DIFFICULTY.
- **Help:** Uncover every square that doesn't hide a mine. Your first tap is always safe. Numbers count the mines touching that square. Press and hold, or switch to FLAG mode, to mark a mine. Tap a number whose mines are all flagged to open its neighbours.

### 10. Number Slide — accent `#8D482D`
- **Summary:** Slide and merge equal tiles toward 2048.
- **Chips:** SCORE, BEST.
- **Board:** 4 × 4 grid; tiles 2 → 2048+ with a colour ramp from light to hot; "+score" float on merges. Swipe or on-screen arrows.
- **Controls:** UNDO; primary NEW GAME.
- **2048 reached:** "2048!" — "You built the big tile. Keep going for a higher score?" Buttons KEEP GOING / NEW GAME.
- **Loss:** "No moves left" — "The board is full." Stats: Score, Best.
- **Help:** Swipe to slide every tile. Two equal tiles that touch merge into one with double the value. A new tile appears after every move. Reach 2048 to win, then keep going for a high score.

### 11. Water Sort — accent `#58416C`
- **Lobby:** DIFFICULTY EASY / MEDIUM / HARD / EXPERT. **Subtitle:** `LEVEL n` + difficulty.
- **Chips:** MOVES, SORTED `n / colours`.
- **Board:** row(s) of glass tubes, 4 liquid layers each, 3–7 colours with symbols. Selected tube lifts up. Completed tube gets a check/cap. A locked spare tube with a lock icon (tap → confirm "Use the spare tube?").
- **Controls:** UNDO, HINT (badge 3, highlights from/to tubes); primary SKIP.
- **Win:** "Level n complete!" — "Every colour has its own tube." Button NEXT LEVEL.
- **Help:** Tap a tube, then tap where to pour. Liquid can only go onto the same colour or into an empty tube, and as much as fits pours at once. Sort each colour into its own tube. Each level adds harder mixes. Use the extra tube when you're stuck.

### 12. Nuts and Bolts — accent `#2A203A`
- Same as Water Sort, but bolts (vertical rods on a base) holding stacked hex nuts; only the top nut moves; spare locked bolt.
- **Help:** Tap a bolt, then tap another bolt to move its top nut. A nut can only go onto the same colour or onto an empty bolt. Gather each colour onto its own bolt. Each level adds more colours.

### 13. Dots and Boxes — accent `#375282`
- **Lobby:** BOARD SIZE 3 x 3 / 4 x 4 / 5 x 5.
- **Chips:** player 1 score, player 2 score (CPU or Player 2); active player outlined in their colour (red / blue).
- **Board:** dot grid on a light board; drawn lines in the drawing player's colour; last line pulses; claimed boxes filled with the owner's tint.
- **Controls:** VS CPU / 2 PLAYERS, SIZE 4x4, UNDO; primary NEW GAME.
- **Result:** winner pop-up with "Boxes 9 – 7".
- **Help:** Take turns drawing one line between two neighbouring dots. Complete the fourth side of a box to claim it and take another turn. When every line is drawn, the player with the most boxes wins.

### 14. Word Guess — accent `#286649`
- **Summary:** Find the five-letter word in six attempts. **Subtitle:** `STREAK n`.
- **Board:** 6 rows × 5 letter tiles. Tile states: empty, typed, green (right spot), amber (wrong spot), grey (absent). Tiles flip to reveal; the row shakes on an invalid word.
- **Keyboard:** on-screen QWERTY whose keys take the same colours.
- **Controls:** DELETE, HINT (badge 2), ENTER (primary, enabled at 5 letters).
- **Result:** "Got it!" / "Out of tries" with the word; stats such as streak, win rate, games played.
- **Help:** Guess the hidden five-letter word in six tries. Green: right letter in the right spot. Amber: the letter is in the word but in another spot. Gray: not in the word. HINT reveals one letter.

### 15. Hangman — accent `#573B74`
- **Subtitle:** `STREAK n`. **Chips:** LIVES `6 / 6`, LETTERS.
- **Board:** a friendly line drawing that gains one part per wrong letter (6 parts); word as blank slots; A–Z letter keyboard with used/correct/wrong states.
- **Controls:** HINT (badge 2); primary NEW WORD.
- **Result:** "You saved him!" / "Out of lives" — "The word was …".
- **Help:** Guess letters to reveal the hidden word. Every wrong letter adds a part to the drawing. Six wrong letters and the round is lost. HINT reveals one letter.

### 16. Sound Memory — accent `#21293F`
- **Chips:** ROUND, BEST.
- **Board:** 4 large coloured pads (2 × 2 or quarter-circle ring) that light up during playback and flash on press; status "Watch…" / "Your turn".
- **Controls:** REPLAY; primary NEW GAME. Toast if sound is off.
- **Loss:** "Pattern missed" — "You repeated n rounds."
- **Help:** Watch the pads light up, then repeat the pattern in the same order. Each round adds one more step and plays a little faster. One wrong pad ends the game.

### 17. Pointers — accent `#7E4031`
- **Summary:** Remove pointers in an unblocked order. **Subtitle:** `LEVEL n · 6 x 6`.
- **Chips:** LIVES `3 / 3`, LEFT.
- **Board:** square grid (4 × 4 up to 8 × 8) of arrow tiles pointing up/down/left/right. A tapped free arrow flies off the board; a blocked arrow shakes and the arrow blocking it is highlighted; hint highlights a free arrow.
- **Controls:** UNDO, HINT; primary SKIP.
- **Win:** "Level n clear!" — "Every pointer found its way out." **Loss:** "Out of lives" — "Three blocked pointers. Give this level another go." Buttons TRY AGAIN / SKIP LEVEL.
- **Help:** Each arrow can only leave the board in the direction it points. Tap an arrow whose path to the edge is clear. A blocked arrow costs a heart, and you have three. Clear every arrow to finish the level.

### 18. Maze Paint — accent `#187298`
- **Subtitle:** `LEVEL n`. **Chips:** PAINTED `n / total`, MOVES.
- **Board:** 7 × 7 maze of walls and floor; a ball that rolls until it hits a wall leaving a paint trail; painted vs unpainted floor clearly different.
- **Controls:** 4 direction buttons (hinted direction highlighted) plus swipe; UNDO, HINT; primary SKIP.
- **Win:** "Maze painted!" — "Level n complete." Stat: Moves. Button NEXT LEVEL.
- **Help:** Swipe to roll the ball. It keeps rolling until it hits a wall, painting every floor tile it crosses. Paint the whole maze to finish the level.

### 19. Petdoku — accent `#524687`
- **Summary:** Place non-touching pets across colored regions. **Subtitle:** `PUZZLE n`.
- **Chips:** PETS `n / 5`, TIME.
- **Board:** 5 × 5 grid split into 5 coloured regions with clear borders. Cell states: empty, X marker, pet (cute original animal face icons — design your own), conflict (red).
- **Controls:** AUTO X: ON/OFF toggle, HINT (badge 3), UNDO; primary NEW PUZZLE.
- **Win:** "All pets placed!" — "Puzzle n solved." Stats: Time, Best.
- **Help:** Place exactly one pet in every row, every column and every coloured region. Pets can't touch each other, not even diagonally. Tap once for a pet, twice for an X marker, three times to clear. With AUTO X on, a placed pet crosses out every square it rules out.

### 20. Shikaku — accent `#356975`
- **Summary:** Cover the grid with clue-sized rectangles. **Subtitle:** `PUZZLE n`.
- **Chips:** TIME, SELECTION (live "2 x 3 = 6" readout while dragging).
- **Board:** 6 × 6 grid with number clues; player rectangles in soft distinct colours; the drag preview turns green when the area matches its clue and red when it doesn't.
- **Controls:** CLEAR SELECTION, HINT, UNDO; primary NEW PUZZLE.
- **Win:** "Grid divided!" — "Puzzle n solved." Stats: Time, Best.
- **Help:** Divide the grid into rectangles. Each rectangle holds exactly one number, and that number equals its area. Drag from corner to corner to draw a rectangle. Tap a rectangle to remove it.

## 7. Screens to generate

**Shell (6):**
1. Launcher — top of list
2. Launcher — scrolled, with a favourite badge and progress pills
3. Settings
4. Game lobby — Sudoku (difficulty chips, CONTINUE)
5. Game lobby — Tic Tac Toe (opponent chips)
6. App icon + launcher card illustration style sheet (all 20 card illustrations in one consistent style)

**Pop-ups (5):** Help, Confirm, Choose difficulty, Result win (with NEW BEST + confetti), Result loss.

**Gameplay (20):** one main in-play frame per game from section 6, mid-game, showing its key states (selection, hint, error, completed line, etc.).

**Extra states worth showing (optional):** Minesweeper loss board; Word Guess with coloured keyboard; Water Sort with lifted tube and locked spare; Reversi with legal-move dots and pass notice; Number Slide 2048 pop-up; toast example.

**Components page:** buttons (primary, secondary, toggle on/off, disabled, pressed, with hint badge), stat chip, header bar, option chips, toast, progress pill, favourite badge, dialog card, icon set.

## 8. Current build for reference only

Screenshots of the current 0.3.0 build are in `PocketArcadeOffline/UIReview/screenshots-0.3.0-preview/` (launcher, all 20 games, settings, result, help). Use them to understand content and layout density, not as a style to keep. The new design may improve on them freely within section 2.
