# UX and animation pass, version 0.4.0 (2026-11-19)

## Research inputs

**`nextlevelbuilder/ui-ux-pro-max-skill`** (cloned locally): rules taken from `data/app-interface.csv` and `data/motion.csv`.
- Touch targets of 48dp or more, with 8dp gaps.
- Ease-out on entry and ease-in on exit.
- 150–300 ms micro-interactions and 200–300 ms screen transitions.
- 0.02–0.04 s stagger per item in grids.
- Respect reduced motion (critical).
- Back keeps state; no gesture-only actions.
- Visible success and error feedback.

**Web research on genre feel:**
- Feedback should arrive within about 100 ms.
- Merge and slide animations work at about 100–150 ms, with the spawn or pop sequenced after the slide.
- Haptics belong only on meaningful events.
- Teach by doing.
- Invalid sort moves should fail gently.
- Wordle-style reveals flip one tile at a time, staggered about 100 ms apart.

## Architecture: animate, then redraw

`PocketArcadeApp.Motion.cs` adds `Sequence()`. A move updates the model immediately, the current objects play the move's choreography, and then the screen is rebuilt in its final state. Taps are ignored while an animation plays. With Reduce Motion on, or under automated tests, it runs instantly.

`UiMotion` gained Bounce, GrowX/GrowY, Wobble and the `Reduced` switch.

## Shared UX

- Screens slide in from the direction of travel; the launcher cards enter in a 0.03 s stagger.
- On a win, a wave sweeps across the board before the result card appears.
- Haptics are now short Android vibrations instead of the old 400 ms buzz:
  - 8 ms place, 14 ms merge, 22 ms success
  - 45 ms error, 60 ms loss, 70 ms win
- Settings has a REDUCE MOTION toggle.
- Action rows are 120 units tall (about 48dp) with 14-unit gaps.
- The lobby artwork scales to fill the screen.

## Per-game choreography

| Game | Motion |
|---|---|
| Cross Sums | Correct choice pops; wrong choice shakes and the heart count shakes; completed lines sweep; auto-filled cells pop |
| Matching Numbers | Matched pair swells then shrinks away; +score floats up; invalid pair shakes |
| Memory | Card shrinks to its edge, then the face expands (true flip); mismatches shake before flipping back; matches pulse |
| Sliding Puzzle | Tiles glide along the row or column |
| Tic Tac Toe | Mark pops; winning line draws across |
| 4 in a Row | Disc drops with a bounce; winning line draws across |
| Reversi | Placed disc pops; captured discs flip in a ripple by distance |
| Sudoku | Digit pops; wrong digit shakes; a completed row, column or box sweeps outward |
| Minesweeper | Cascading reveal by distance; flag drops in; on a loss mines appear outward from the fatal square and the board shakes |
| Number Slide | Tiles slide to their destinations (110 ms), then merges pulse and the new tile pops |
| Water Sort | Tube flies to the target, tilts about its mouth and pours; new layers fall in; tube returns home |
| Nuts and Bolts | Top nut lifts, arcs to the target bolt and lands with a bounce |
| Dots and Boxes | New line draws from dot to dot; claimed box pops; computer moves are paced |
| Word Guess | Typing pops; invalid word shakes the row; tiles flip one by one; a win makes the row jump |
| Hangman | Revealed letters pop; drawing parts pop; the word bounces on a win |
| Sound Memory | Pressed pad pulses and emits a ripple ring |
| Pointers | Removed arrow flies off in its direction; blocked arrow shakes and its blocker pulses |
| Maze Paint | Ball rolls; painted tiles pop along the path |
| Petdoku | Pet pops; automatic X marks cascade out from the pet |
| Shikaku | Placed rectangle pops in a wave; invalid rectangle shakes the board |

## Not changed

- The copied-look "video review" code added by another tool (`PocketArcadeApp.VideoReview.cs`, `ReferenceTubeGraphic.cs`) only runs through its own separate build, so it is not part of this APK.
