# Build spec for the proposal (reskin/Pocket-Arcade-UI-proposal.pdf)

**Status 2026-12-08: built.** The tables below describe the plan; what was actually built and what still differs is in
`REPORT.md`, "Build of the approved designs".

Nothing below has been compiled, run or seen on a device. "Built" means the change is in the code on
`reskin/ui-v1`. UI and assets only: no rules, counts, input, controls or config change. The one exception
is Settings, whose NEW items are new features (see below).

## Sources and files

| What | Where |
|---|---|
| Poster per game, 624 x 800, exactly as proposed | `reskin/design-assets/posters/<id>.png` |
| Screen drawing per game and shared screen | `reskin/design-assets/screens/` |
| SVG source of every drawing re-rendered by `build_pdf.py` | `reskin/design-assets/svg/` |
| Picture files the build ships | `reskin/design-assets/sprites/` |
| Drawing code | `reskin/mockups/*.py` (rebuild: `python build_pdf.py <scratch folder>`) |

The SVG of an unchanged poster of games 1-30 is not re-rendered; its PNG is already in
`Assets/Resources/ReferencePosters/` and is its own build asset (drawn by `first9.py`, `next10.py`,
`next30.py`, `nuts.py`).

## How things are built

- **P (poster)**: copy the PNG over `Assets/Resources/ReferencePosters/<id>.png`. Same size, so exact.
- **K (kit)**: existing `PocketArcadeApp.GrapeKit.cs` calls: page gradient and light (`GrapeSkies`,
  `GrapeBackdrop`, motif), `GrapeTray`, bevel and drop shadow (`GrapeGem`), `GrapeGlow`, cut-corner
  buttons and header plates. All generated at runtime.
- **R (recolour)**: change colour values of art the game already draws in code or from its sprites.
- **S (sprite)**: ship a picture file from `design-assets/sprites`, behind or in place of existing art,
  with raycasts off.

Limits of the drawings. Where a screen keeps art the app already has (chess pieces, tap-match tiles,
sliding digits, fruit faces, ships, snakes, difficulty faces, icons, fonts), the drawing shows a
simplified stand-in drawn from scratch, so shapes and fonts will differ from the picture. Soft shadows,
shine spots and ball shading are built as small extra overlays; their exact softness will differ.

No AFTER drawing or poster contains a picture copied from the original or from the app's resources.
The only embedded pictures in the AFTER sources are our own new posters (home and setup screens).

## Shared screens

| Screen | State | How |
|---|---|---|
| Home | Built | `BuildVideoLauncher`, `LauncherBackground`; posters P |
| Settings | Proposed (the app has the earlier recolour only) | New card layout, see "Settings" |
| Before a game (setup) | Built | `ReferenceLobby` colours, octagon knob; face picture unchanged |
| Level complete | Built | `ShowLevelPraise` colours |
| Level failed | Built | `ShowLevelFailed`, `ShellLipButton` |
| Are you sure (restart) | Proposed | R: `VersusConfirm` still uses the old plum and coral values; use #150E22, #FFCE5C, #C93B68 / #86203F, #8A4FD6 / #52288F. `DotsBoxesConfirmQuit` and other per-game dialogs need the same pass; they were not surveyed one by one |

## Settings

Source: `reskin/mockups/settings_rich.py` (approved direction); renders in
`design-assets/screens/shared-settings-light.png` and `-dark.png`.

Layout: rebuild the content of the existing `ReferenceSettings` scroll view as five cards (K: bevel, drop
shadow, gradients, glow). Rounded cards, switches, sliders and the segmented control are code-drawn;
header waves and row icons are S sprites to be exported from the SVG (not exported yet). Light and Dark
set the existing dark-mode preference. Volume, Vibration, Resolution, Max FPS, Language, Targeted Ads
(disabled, as now) and Additional settings keep their current behaviour. Music stays disabled
("Coming soon" is new wording).

Needs development, not part of a reskin (tagged NEW):
- Sound: the setting already exists as "Sound effects" under Additional settings. Moving it here is UI;
  the NEW tag in the drawing overstates it.
- Difficulty (global): no such setting; needs a rule for how it relates to each game's own choice.
- Daily reminder: needs notifications and the Android notification permission.
- Privacy policy, Terms of use: need the publisher's own pages.
- Reset progress: the code deliberately offers none until all saved keys can be cleared consistently.

Decide before building (the drawing differs from the app here):
- The footer in the drawing omits the app's disclosure ("ads and usage analytics" or "usage analytics,
  no ad tracking"). The build must keep it.
- The drawing has no live FPS readout with the bouncing ball; the app has one. Dropping it removes
  content, so it should stay unless the user says otherwise.

## Games 1-30

Posters and screens are built except those under "differs from the app".

| # | Game | Poster | Screen |
|---|---|---|---|
| 1 | Nuts and Bolts | differs: P (art drawn smaller, clear of the edge) | built |
| 2 | Petdoku | built | built |
| 3 | Pointers | built | built |
| 4 | Maze Paint | differs: P (larger, simpler maze) | differs: K tray and gems, R dark page, gold ball, `GrapeGlow` |
| 5 | Shikaku | built | built |
| 6 | Matching Numbers | built | built |
| 7 | Color Blocks | differs: P (new, large blocks) | built |
| 8 | Escape | built | built |
| 9 | Ball Run | differs: P (large ball, sunset) | differs: S `ballrun_sky.png` behind the road; R road, rail, obstacle and ball colours (shaders) |
| 10 | Backgammon | built | built |
| 11 | Multi-Color Fill | differs: P (larger) | built |
| 12-19 | Tower, Water Sort, Domino, Block Fill, Spades, Spiderette, Spider, Yatzy | built | built |
| 20 | Darts | built | differs: S `darts_wall.png` as page, S `darts_board_surround.png` centred behind the board; R sliders and dart |
| 21 | Number Drop | differs: P (larger) | built |
| 22 | Number Sums | built | built |
| 23 | 2248 | differs: P (larger) | built |
| 24 | Card Party | built | built |
| 25 | Flow | differs: P (larger) | built |
| 26-30 | FreeCell, Ludo, Solitaire, Sudoku, Hearts | built | built |

Differs from the app (11 games): posters 1, 4, 7, 9, 11, 21, 23, 25; screens 4, 9, 20. Also Settings.

Smaller gaps between built screens and their drawings: see "How games 1-30 still differ from the
mock-ups" in `REPORT.md`. The screen drawings of 1-20 were made before the last matching commits, so
the app has a few extras they do not show (for example the Nuts shelf and some glows).

## Games 31-60 (all proposed)

Every poster: P. Every screen: K for page, header, buttons and board frame, plus:

| # | Game | Screen |
|---|---|---|
| 31 | Reversi | R board and discs |
| 32 | Tap Match | K tray and tile lip. The 35 tile pictures are still the original sprites: new ones must be drawn (only the three fruits on the poster are drawn, `newart.fruit_icon`) |
| 33 | 2048 | R tile colours, K gems |
| 34 | 4 in a Row | R frame and discs (drawn in code) |
| 35 | Tic Tac Toe | R grid lines, X and O colours |
| 36 | Word Guess | K gems on letter tiles and keys |
| 37 | Minesweeper | R tile sprites tint |
| 38 | Hangman | R strokes and keys |
| 39 | Sound Memory | R pads, K bevel |
| 40 | Snake | R snake, food and board |
| 41 | Chess | R board squares and piece colours (`ChessPieceGraphic`) |
| 42 | Chess Puzzles | R as 41; no level plate over the streak line unless it clears it |
| 43 | Checkers | R board and pieces |
| 44 | Pool | R felt, rails and ball textures |
| 45 | Memory | S `memory_card_back.png`; new face pictures needed for all 16 (only the moon and leaf shown are drawn, `newart.memory_icon`) |
| 46 | Sliding Puzzle | K tray and a rim on each tile; S `sliding_picture_1.png`; 8 more new pictures needed; digits drawn with the app font on a dot instead of the `Numbers_*` sprites |
| 47 | Ping Pong | R table and bats (tint `Racchetta`) |
| 48 | Wooden Blocks | R wood colours, K gems on blocks |
| 49 | Dots and Boxes | R lines, dots and boxes |
| 50 | Mancala | R board and stones, K tray |
| 51 | Soccer | R grass stripes, goals and discs |
| 52 | Archery | R sky gradient, grass, trees, target stand; `GrapeGlow` for the sunset |
| 53 | Word Finder | teal page; K tray behind the crossword and gems on its cells; wheel plate and letter buttons use the existing eight-sided sprite (`Grape.Octagon`). Same letter positions and drag input |
| 54 | Fruit Merge | R jar and page; fruit art unchanged |
| 55 | Flappy Dunk | R sky gradient, hills, hoops; `GrapeGlow` at the horizon |
| 56 | Sea Battle | R grids and ship fill (`SeaBattleShipGraphic`) |
| 57 | Sand Blocks | R stage, rim and buttons; sand colours unchanged apart from tint |
| 58 | Animal Tower | R sky and platform; new animal look in `StackDrawAnimal`: same outlines as the physics shapes, new colours, violet outline, two-tone fill, bigger eyes and cheeks (`newart.animal` has all 15) |
| 59 | Snake Arena | R background hexes and glow |
| 60 | Guess the Person | K card gems, R name bands and buttons; new faces for the same 30 names and traits (`newart.face`), replacing `GuessPersonFaceGraphic` with the 30 sprites in `design-assets/sprites/people` |

## Original art still used by the app (needs new art before release)

The drawings avoid it, but the app still loads these from `Assets/Resources`, and approving the drawings
does not replace them: `ReferenceUI` (tap-match tiles `B2_TapTile*`, memory faces `M_Icon_*`, sliding
pictures `SlidingPuzzle_Image_*`, digits `Numbers_*`, hearts, tool and button icons, difficulty face
parts, badges, flags, vehicle and tile sprites), `ReferenceModels`, `PingPong/Racchetta.png` and the
fonts under `Fonts`. Whether each may be used has not been confirmed; this list was made from folder
names and the code that loads them, not from a rights check.

## Open points before building

- The 30 face sprites for 60 are in `design-assets/sprites/people` (transparent background).
- Poster ids differ from the file order in places; use the ids in `design-assets/posters`.
