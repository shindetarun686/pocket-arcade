# Reskin report: batch one, "Grape" (variant B)

Date: 2026-12-07. Branch `reskin/ui-v1`, not pushed. UI and assets only.

**Nothing has been compiled or run, and no screen has been viewed.** This PC has no Unity editor, .NET SDK or
Android emulator. Treat every screen as unchecked.

## Changed
- **Colours:** new `Grape` palette class in `Art.cs`, used by the launcher, settings, additional and game settings,
  confirm popup, help, level praise, level failed, result card and shared kit (`Ui`) colours. Day and night.
- **Shapes:** rounded corners are now chamfered, and circle buttons and knobs are octagons.
- **Launcher background:** hills and crowns replaced by a faint octagon tile field.
- **Fonts:** new static instances of Bitter and Sofia Sans Semi Condensed (SIL OFL) written over the old files under
  the same names, with the old vertical metrics. `.meta` family names and `OFL-SDFTraceFonts.txt` updated.
  Rebuild: `python reskin/make_fonts.py`.
- **Icons:** 11 sprites in `Assets/Resources/ReferenceUI` redrawn at the same size (Home, Settings, Hint, Undo,
  RestartIcon, PowerButtonFrame, HeartPower, NextStep, StarCollect, NewBadge, PopularBadge). Sources in `reskin/svg`.
- **Style guide and board** updated to Grape.

## Asset check
`check_assets.py`: 0 errors, 0 warnings. 340 INFO entries are assets not reskinned yet.

## Not done
- The 60 posters in `ReferencePosters` are still the old art, and launcher title colours are still tuned to them.
- Setup/lobby screen, individual game boards, yellow/pink/blue game HUD buttons, game piece colours.
- Sounds, app icon, remaining `ReferenceUI` sprites and card art.
- Some code comments next to colour values still quote the old hex codes.

## Risks to look at
- Chamfers, octagons and the `Ui` palette are shared, so they also change game screens. `Ui.Primary` went from amber
  to light violet and `Ui.Danger` to light pink: look for white text on a light fill inside games.
- Text boxes are laid out by hand. Widths were matched to the old fonts but not seen in Unity.
- `Tests/check-reference-assets.cjs` holds hashes of `ReferenceMenu.otf`, `Undo`, `Hint`, `RestartIcon` and
  `PowerButtonFrame`, so it is expected to fail now. It was not edited. It also needs an external evidence folder.
- The old commercial fonts are gone from the working tree but remain in git history. The other-app origin of posters,
  remaining sprites, levels and strings (see `app-analysis.md`) is not resolved by this batch.

## Test steps
1. Open the project in Unity 6000.3.28f1. Let it reimport and confirm the Console has no compile errors
   (or run `Tests/Compile-WithoutEditor.ps1`).
2. Check that headings and numbers show the new slab font, not a system fallback.
3. Launcher in light and dark: background, header, cards, favourite badge, NEW/POPULAR badges, scrolling.
4. Settings: toggles, language picker, additional settings, game settings, footer.
5. Popups: confirm, help, level complete, level failed (both stages), result card.
6. Play at least five games with Undo/Hint/Restart: button icons, text contrast, clipped corners.
7. Switch to German, Russian, Japanese, Chinese and Korean: truncation and missing glyphs.
8. Repeat on a notched phone and a small phone.

---

# Batch two: first 10 games (2026-12-07)

**Still nothing compiled, run or viewed in the app.** Posters and sprites were rendered to PNG and looked at as
images. Everything below marked "done" means the code and art are changed, not that the screen was checked.

"First 10" is the launcher's default order for a new player (`LauncherOriginalOrder`).

| # | Game | Poster, title colour, setup band | Board, pieces, HUD | Day / night board | Popups | Status |
|---|---|---|---|---|---|---|
| 1 | Nuts and Bolts | done | nuts, page, Add icon | deep grape in both, darker at night | shared | partly: bolt metal shading and praise effects unchanged |
| 2 | Petdoku | done | page, cards, pet colour | both | hint modal | partly: region colours and pet shape unchanged |
| 3 | Pointers | done | page, paths, hearts, board mat | both | shared | done in code |
| 4 | Maze Paint | done | page, slab, paints | both | shared | done in code |
| 5 | Shikaku | done | page, header, hint card | page only; cells stay white | hint card | partly: rectangle fill colours unchanged |
| 6 | Matching Numbers | done | grid, pills, effects | both | continue dialog, "no more matches" | done in code |
| 7 | Color Blocks | done | board, 8 block colours, bevel sprite | deep in both, darker at night | shared | partly: combo word colours unchanged |
| 8 | Escape | done | board, vehicle sprites and tints, crystals | deep in both, darker at night | shared | done in code |
| 9 | Ball Run | done | all scene materials, amber ball | night scene in both | shared | partly: particle colours unchanged |
| 10 | Backgammon | done | board, checkers, dice | frame colours same; page darker at night | shared | done in code |

## Layout changes to check
1. **Setup screen (all games):** single-player games now group the difficulty face, word and slider in a card.
2. **Setup screen:** PLAY widened from 368 to 440 reference units (x 140-580); the help button is 20 units to its right.
3. **Setup screen:** difficulty slider rail is lilac by day so it shows on the white card; knob is an octagon.
4. **Setup screen:** hills and crowns replaced by stepped tiles and small octagons.
5. **Pointers:** a decorative mat sits behind the board. It takes no input; board cells are unchanged.

No controls, flows or board geometry were changed.

## Shared changes (also affect games outside the 10)
- Power buttons (Undo, Hint and so on) are now violet with a white icon instead of amber.
- `ShellYellow`, `ShellPink`, `ShellBlue` and the level header colours changed.
- Dice kit colours changed (also Ludo and Yatzy). Setup difficulty colours changed for every game.

## Checks
- `check_assets.py`: 0 errors, 0 warnings.
- Launcher title colours against each poster background: 4.68:1 to 13.35:1.
- "Colorblind mode" only affects Water Sort, which is not in these 10, so it was not changed. Piece colours here
  were kept separated by hue; they have not been tested with a colour-blindness simulator.
- White-on-light: reward-yellow power buttons fixed; other kit buttons pick their text colour automatically.
- C# reviewed by reading the diff, checking bracket balance, duplicate `case` labels and static initialisers.
  One duplicate `case` was found and fixed. Per-game commits before the final one do not compile on their own
  (that duplicate was in the Nuts and Bolts commit), so build the branch tip only.

## Art licences
New posters and sprites are drawn by `reskin/make_posters.py` (SVG sources in `reskin/svg`). Number outlines come
from Bitter (SIL OFL). The other 50 posters are still the old art.

## Test steps for these 10
1. Build the branch tip and fix any compile error first.
2. Launcher, light and dark: first ten cards, title readability, NEW/POPULAR badges over the new posters.
3. For each game open the setup screen (day and night): card, slider drag, PLAY, help, versus buttons (Backgammon).
4. Play each game in day and night: text readability, selected/hint states, power buttons, win and lose popups.
5. Specifically: Pointers mat edges, Maze background around the slab, Matching scroll edge at night, Petdoku counter,
   Escape vehicle tints and exit arrow, Ball Run death blocks against the floor.
6. Repeat on a small phone and a notched phone.

---

# 3D posters

- **In the app:** the approved 3D Nuts and Bolts poster (`reskin/mockups/nuts.py`). Title colour is unchanged
  (#FFC23D): median 8.9:1 over the title area, but about 1% of that area is sparkles and trail dots where it drops
  to about 1.5:1. Check "NUTS AND BOLTS" on a device. Its layout (three stacks and a flying nut) is close to the
  original poster's.
- **Mock-ups only, not in the app:** posters for the other nine in `reskin/mockups/` (`first9.py`), compared in
  `first10-compare.png`. The app still has the flat versions for those nine. They are illustrations: their boards
  do not reproduce a level's grid size or piece count.

## Audit: no functionality or content changes
Compared all script changes since the reskin started. No level data, model or rules file, grid size, count or
on-screen wording was changed. Layout items that touch interaction:
- Setup screen PLAY button is wider (368 to 440), so its tap area is larger. Same action.
- The setup card and Pointers mat are decoration with input turned off.
- Removed decorative launcher and setup scenery (hills, clouds), which had no function.

---

# Final posters applied (replaces the poster notes above)
All 10 proposals in `reskin/mockups/first10-new.png` are now in `Assets/Resources/ReferencePosters` (same names,
624 x 800). Rich 2D: Petdoku, Pointers, Shikaku, Matching Numbers. 3D: Nuts and Bolts (new single-bolt layout),
Maze Paint, Color Blocks, Escape, Ball Run, Backgammon. Sources: `mockups/round2.py` and `mockups/first9.py`
(SVGs copied to `reskin/svg`). `make_posters.py` now draws sprites only.

Title colour changes: Petdoku and Shikaku to white. Contrast of each title colour over the two-line title area
(median / lowest): Nuts 8.7/7.6, Petdoku 9.6/6.5, Pointers 7.4/4.7, Maze 11.2/8.9, Shikaku 5.1/3.8,
Matching 8.6/6.4, Color Blocks 9.9/8.9, Escape 12.4/10.2, Ball Run 12.1/10.8, Backgammon 9.2/7.4.
Shikaku is below 4.5:1 at its lightest point (the title is large text, where 3:1 is the usual floor). Measured on
the poster images, not on a device.

The posters are illustrations; their boards do not reproduce a level's grid or piece count. Nothing in the game
changed. Setup screen band colours were left as they were and now tint these posters; check them on a device.

---

# Games 11-20 (2026-12-08)

**Nothing compiled, run or viewed in the app** (no Unity editor, .NET SDK or emulator here). The posters were
rendered and looked at as images with the titles drawn over them. Game screens were only seen as hand-drawn
mock-ups (`mockups/next10-screens.png`), which are not screenshots. "Done" means changed in code.

| # | Game | Poster (title now white) | In-game change | Status |
|---|---|---|---|---|
| 11 | Multi-Color Fill | done, 3D | page, empty tiles, tile lip and radius, start-disc rim, hint button yellow | done in code; no glow on start discs |
| 12 | Tower | done, 3D | 4 palette colour sets, pills, planet tint | done in code; no special colour for the moving slab |
| 13 | Water Sort | done, 2D | page, buttons, pills, lock, stand under each bottle | done in code; glass and liquid colours unchanged |
| 14 | Domino | done, 3D | table, tiles, face-down backs, score plates, GOAL box | done in code |
| 15 | Block Fill | done, 2D | same code as game 11 | done in code |
| 16 | Spades | done, 2D | table, score bar, bid panels and bubbles, popups, name pills | partly: card backs keep existing artwork |
| 17 | Spiderette | done, 2D | table, card colours, back colours, header pill | partly: card back artwork unchanged |
| 18 | Spider Solitaire | done, 2D | as above | partly: card back artwork unchanged |
| 19 | Yatzy | done, 3D | page, score sheet, category tiles, PLAY button | done in code; ROLL keeps the player colour |
| 20 | Darts | done, 2D | wall, floor, board colours and rim, knob, red dart, magnifier | partly: magnifier ring colour and geometry unchanged |

The app is flatter than the mock-ups (no new gradients, glows or card-back art). Most of these screens have one look
for day and night; the two Spider tables differ slightly. No rules, counts, grid sizes, levels, input or wording
changed. Tower still picks palettes the same way; only the colour values differ. Added decorations (tile lips,
bottle stands, board rim, domino back diamond) take no input.

## Shared changes
- Card kit: modern card red, black, border and back colour change in **every card game**. Classic style unchanged.
- Versus score bar colour changes in every versus game.

## Checks
- `check_assets.py`: 0 errors, 0 warnings, 310 INFO (not reskinned yet).
- White title over the title area of each poster, median / near-worst contrast: Multi-Color Fill 11.5/8.9,
  Tower 5.5/3.3, Water Sort 10.8/7.7, Domino 6.9/4.8, Block Fill 5.6/3.7, Spades 11.5/4.2, Spiderette 9.4/3.2,
  Spider Solitaire 12.6/7.0, Yatzy 7.8/1.1, Darts 14.2/2.9. The low values are sparkles or art in part of the area.
  Water Sort was measured before its tube was moved lower. Spiderette's hanging thread passes close to the end of
  its title, and Spider Solitaire's underline nearly reaches the top card.
- C# checked by reading the diff and counting duplicate `case` labels (none). Not compiled.
- Comments beside some colour constants still quote the old values.

## Test steps for games 11-20
1. Build the branch tip in Unity 6000.3.28f1 and confirm there are no compile errors.
2. Launcher, light and dark: the ten cards, title readability, badges.
3. Setup screen of each, then play, win and lose, day and night.
4. Fill games: tile lips against neighbouring tiles on the largest grid; path and start discs.
5. Tower: play several runs so all four palettes appear.
6. Water Sort: stands on the most crowded level, locked bottle, hint arrow, spare bottle button, colorblind mode.
7. Domino: face-down tiles (opponent hand and draw pile), scores, GOAL.
8. Spades: bidding, bid bubbles, popups, score screen.
9. Spider, Spiderette and **every other card game**: card faces and backs, modern and classic styles.
10. Yatzy: category tiles in all languages, PLAY enabled and disabled.
11. Darts: board rim alignment, slider knob, magnifier.
12. Any versus game outside these ten: score bar text contrast.

# Games 21-30 and the richer inside style for 1-30 (2026-12-08)

Nothing below has been compiled, run or viewed in the app (no Unity, .NET or emulator on this PC). Every screen is unchecked. The sheets in `mockups/` are drawings made from the code's colours and shapes, not screenshots. Not pushed.

Commits: `3cce9ae` (games 21-30), `f9153d1` (games 1-20), then the redrawn sheets and these notes.

## How the style is built
- `Assets/Scripts/PocketArcadeApp.GrapeKit.cs` (new): patterned backdrop, bevel/gloss overlay, drop shadow, framed board tray, gold trim, level plate. All sprites are generated at runtime. Decorations take no input.
- Posters for 21-30 are drawn by `mockups/next30.py` (own artwork, generated by script, no third-party assets). Their titles are white; 2048 keeps its gold.

## Per game, 21-30
Number Drop, Number Sums, 2248, Card Party, Flow, FreeCell, Ludo, Solitaire, Sudoku, Hearts: new poster, backdrop, palette, shared buttons and header. Boards and pieces gained frames, trays, bevel or trim as in the code.

## Per game, 1-20
- Board or piece changes: Petdoku, Pointers, Shikaku, Water Sort, Block Fill, Multi-Color Fill, Color Blocks, Escape, Backgammon, Domino, Spades, Yatzy. Matching: header pills only.
- Backdrop and shared buttons/header only: Nuts and Bolts, Maze Paint, Spider, Spiderette.
- Shared buttons/header only: Tower, Ball Run, Darts.

## Where the app is simpler than the mock-ups
- Backgrounds are a translucent pattern, glow and shade over one page colour, not the drawn gradients.
- One generic bevel overlay is used everywhere, so volume is flatter than drawn.
- Ludo: pawns, centre orb and die tray unchanged.
- Card Party: name pills and field glow rings not done.
- Hearts: the dotted table border is a solid line.
- Number Drop: falling beam and lane lines not done. 2248: preview box and link glow not done. Both keep a teal ALL TIME value.
- Number Sums: slider knob not bevelled. Flow: path highlight stripe not done.
- Sudoku: cells are flat (no per-cell bevel or box checkering).
- FreeCell: the shaded top band appears only with 4 cells or fewer.

## Shared changes that also affect games 31-60
- Round and power buttons (gloss, shadow, gold ring), mode header, versus bar, dice button.
- Card faces, backs, slots and the default card table colour.
- The new framed level plate also appears in Chess, Tap Match and Word Finder. It may overlap content there; not viewed.

## Checks
- `check_assets.py`: ERROR 0, WARN 0, INFO 300 (INFO are files "not reskinned yet").
- C#: read through for types, static/instance calls and names, plus a bracket-balance script. Not a compile.
- White title contrast on the new posters (median / near-worst): Number Drop 12.8/10.3, Number Sums 9.1/6.7, 2248 7.1/5.0, Card Party 9.0/6.6, Flow 15.0/12.6, FreeCell 10.1/7.6, Ludo 11.4/8.8, Solitaire 8.2/5.9, Sudoku 12.1/9.5, Hearts 10.2/7.4.
- `Tests/check-reference-assets.cjs` is still expected to fail (see the earlier batch).

## Test steps (developer)
1. Open in Unity 6000.3.28f1 or run `Tests/Compile-WithoutEditor.ps1`; fix any compile error first.
2. Open games 1-30 and Chess, Tap Match, Word Finder. Check that nothing is covered by the level plate, trays or frames, and that the top and bottom stay clear of the status bar, notch and navigation bar.
3. In each, play a few moves: tap targets, drag, undo and hint must behave as before. Check hidden or faded tiles do not leave a visible gloss.
4. Light and dark mode: Petdoku, Pointers, Shikaku, Matching, Maze Paint.
5. FreeCell with an added cell; Hearts and Spades on a short and a tall screen.

## Still old
30 posters (games 31-60), their inside screens, sounds and the app icon. The repo's notes say art, levels and strings came from another app (com.JindoBlu.OfflineGames); permission is unconfirmed.

# Matching the app to the mock-ups, games 1-30 (2026-12-08)

The user approved the proposed screens and asked for the app to match them. Nothing has been compiled, run or viewed: every screen is unchecked, and "done" below means written in code. Not pushed.

## Shared
- Page gradients from the mock-ups on 18 screens.
- Fix: on Ludo, Yatzy and Backgammon the per-turn page colour was drawn over the pattern and light added earlier, so they would not have shown. They now sit above it.
- Level plate check: Chess would have had the plate over its "Current Streak" line, so Chess has no plate. Tap Match's board starts below it. Word Finder: at 720 x 1612 the tallest grid starts 8 units below it; on 16:9 screens a full-height grid already ran into the level title before the reskin (reported, not changed).

## Still differs from the mock-up, per game
| Game | Added now | Still differs |
|---|---|---|
| 1 Nuts and Bolts | shelf, violet bases, lifted-nut glow | Header and bottom buttons keep the app's layout (mock-up shows a white level plate and Undo / Hint / Restart in a row); nut shading and thread are the app's own; no per-bolt floor shadow beyond the existing one |
| 2 Petdoku, 3 Pointers, 5 Shikaku, 7 Color Blocks, 8 Escape, 10 Backgammon | (earlier tray and frames) | Generic bevel instead of drawn shading |
| 4 Maze Paint | framed board | No mock-up beyond the earlier drawing; frame follows the maze's bounding box, not its shape |
| 6 Matching Numbers | framed paper | Cells stay flat |
| 9 Ball Run | horizon light | The 3D scene is otherwise unchanged |
| 11, 15 Fill games | start-dot glow | Earlier tray kept although the mock-up has none |
| 12 Tower | gold moving slab, horizon light | Slab shading is the app's 3D lighting; stars and hill are the existing ones |
| 13 Water Sort, 14 Domino, 16 Spades, 19 Yatzy | gradient or earlier work | Generic bevel; Yatzy page keeps its flat colour so the turn colour can show |
| 17, 18 Spiderette, Spider | gradient, band behind top row | The band is extra to the mock-up |
| 20 Darts | light behind the board | Board ring and meters as in the earlier batch |
| 21 Number Drop | lane lines, gold best score | The falling beam is the app's existing lane light, narrower in the mock-up |
| 22 Number Sums | gold octagon knob | Cell bevel is generic |
| 23 2248 | preview box, link glow, gold best score | Glow follows straight segments only, no round ends |
| 24 Card Party | name pills, table light | Light is one soft glow, not separate rings |
| 25 Flow | path highlight | Highlight is a flat offset stripe |
| 26 FreeCell, 28 Solitaire | gradient | Top band as before (FreeCell: 4 cells or fewer) |
| 27 Ludo | tapered pawns, centre orb, die trays | Pawns are built from discs and triangles, less smooth; tray colour differs |
| 29 Sudoku | alternate box shading, cell lip, raised selection | No gradient inside cells |
| 30 Hearts | dotted border | Table gradient is a glow over one colour |

## Developer checks to add
Compile first. Then: Tower (the moving slab must turn into the stack colour when it lands), 2248 (preview box appears only while linking), Ludo (die moves between the four trays; taps unchanged), Nuts (shelf stays between header and buttons for every bolt count), dark mode on Maze, Matching and card games.

Checks: `check_assets.py` ERROR 0, WARN 0; bracket balance of changed C# files: no mismatch. Not a compile.

## Games 31-40
Mock-ups only: `mockups/next-31-40-posters.png`, `before-after-posters-31-40.png`, `before-after-screens-31-40.png`. No Assets changed. BEFORE posters are read from commit 26c5d9f.

## Proposal PDF
Design drawings only: `Pocket-Arcade-UI-proposal.pdf`, with `build-spec.md`. Games 41-60 and the new Settings design are proposed, not built. Posters 1, 4, 7, 9, 11, 21, 23, 25 and screens 4, 9, 20 differ from the app.

# Build of the approved designs (2026-12-08)

**Nothing has been compiled against Unity, run or viewed in the app. Every screen is unchecked.** There is no Unity
editor, .NET SDK or emulator here. The only check was a parse comparison with the old .NET Framework `csc.exe`
(C# 5): 256 errors before the work and 256 after, all from newer syntax it cannot read. It does not check types, and
those errors can hide others. The C# diff was also read through by eye. Not pushed.

`Tests/check-android-config.cjs` stops here on a CRLF working copy, and with line endings normalised stops at a
missing `google-services.xml`; the Settings disclosure assertion before that point passes.
`Tests/check-reference-assets.cjs` cannot run (external folder missing) and is expected to fail on replaced art.

## Settings and dialogs
| Screen | Match | Notes |
|---|---|---|
| Settings, light and dark | most | Existing options only. Not built: Sound switch, Difficulty, Daily reminder, Privacy policy, Terms, Reset progress, and so no Gameplay card. The live FPS readout and the ads/analytics footer are kept. "Sound effects" stays under Additional settings (it already existed, so the drawing's NEW tag on it is inaccurate). New words (Sound & Feedback, Appearance, Display, General, Light, Dark, Coming soon, Additional settings) have no translations and show in English |
| Quit and restart dialogs | colours and buttons | Versus, Dots and Boxes, Sliding, Hangman and the shared confirm |

## Games 1-30 (the 11 items that differed)
| Item | Match | Notes |
|---|---|---|
| Posters 1, 4, 7, 9, 11, 21, 23, 25 | exact file | |
| Screen 4 Maze Paint | close | Generic shading |
| Screen 9 Ball Run | part | Sky placement is estimated; check it against the road |
| Screen 20 Darts | close | Wall and surround pictures; check alignment with the board |

## Games 31-60
All 30 posters are the proposed files. "Colours" means page, backdrop and the game's own colour values only.

| # | Game | Screen match | Still differs from the drawing |
|---|---|---|---|
| 31 | Reversi | close | |
| 32 | Tap Match | close | 35 new tile pictures (drawn in `ship_pictures.py`, not those in the drawing) |
| 33 | 2048 | close | |
| 34 | 4 in a Row | close | |
| 35 | Tic Tac Toe | close | |
| 36 | Word Guess | close | |
| 37 | Minesweeper | colours | No board tray |
| 38 | Hangman | colours | Keys have no bevel |
| 39 | Sound Memory | colours | No gold ring or bevel on pads |
| 40 | Snake | close | |
| 41, 42 | Chess, Chess Puzzles | part | Piece colours unchanged |
| 43 | Checkers | part | Colours only, simple pieces |
| 44 | Pool | colours | No tray; ball textures unchanged |
| 45 | Memory | close | 16 new faces and back |
| 46 | Sliding Puzzle | part | 9 new pictures and new digits; no tray or tile rim, no dot behind digits |
| 47 | Ping Pong | close | |
| 48 | Wooden Blocks | colours | No bevel on blocks |
| 49 | Dots and Boxes | colours | No tray or box bevel |
| 50 | Mancala | colours | No tray; stone colours unchanged |
| 51 | Soccer | colours | No tray |
| 52 | Archery | colours | No trees or new target stand |
| 53 | Word Finder | part | Eight-sided wheel; no tray or bevel on the crossword |
| 54 | Fruit Merge | colours | No tray |
| 55 | Flappy Dunk | close | |
| 56 | Sea Battle | colours | No grid tray |
| 57 | Sand Blocks | colours | |
| 58 | Animal Tower | close | New animal look on the same outlines |
| 59 | Snake Arena | part | Check that the background change is visible behind the game world |
| 60 | Guess the Person | close | 30 new portraits with the same traits (lashes and lip colour added so women/men stays readable, so they differ slightly from the poster and drawing); no bevel on cards |

## New pictures
Tap tiles, memory faces and back, sliding pictures and digits were written over the old files at the same names and
sizes with `.meta` unchanged. Digits use the app's Lilita One font. Portraits are in `Resources/Reskin/People`;
if one is missing the old code-drawn face is used. Counts, rules, input and physics shapes were not changed.
`B2_TapTileShadow` is unchanged. The app still loads other original art (icons, models, bat, hearts, flags and so
on); permission for it is unconfirmed.

## Developer checks
1. Compile first (`Tests/Compile-WithoutEditor.ps1`) and run `Assets/Editor/VerifyPocketArcade.cs`.
2. Settings: scroll, notch and navigation bar, language picker position, additional settings, short and tall screens.
3. Tap Match, Memory, Sliding: every picture distinct and readable at game size.
4. Guess the Person: portraits inside the cards, every question still answerable by looking.
5. Animal Tower: belly and eye stay inside each animal.
6. Trays and frames on 2048, Tap Match, Tic Tac Toe, Ping Pong, Reversi, Chess, Snake: nothing covered.
