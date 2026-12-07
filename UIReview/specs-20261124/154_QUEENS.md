# 154_QUEENS: Petdoku. Original recording spec

Source: `Screen_Recording_20261124_151829.mp4`. The file is 720x1612 with a variable frame rate of about 23.4 fps. It has 582 decoded frames and runs 0 to 24.80 s.
Method: every frame was decoded with OpenCV (timestamps from `CAP_PROP_POS_MSEC`). Positions and sizes come from colour masks, connected components and per-cell pixel counts. Colours are medians of flat regions in sRGB hex.
All coordinates are frame pixels: x runs right from the left edge and y runs down from the top. The Android "show taps" circles and the ad banner (y 1512-1612) are ignored, but the banner space is reserved.
Evidence frames are in `frames/154_QUEENS/`. `orig_t<sec>s_f<frame>_*.png` files are full-resolution original frames. `anim_<t0>-<t1>s_*.png` files are per-frame strips; each tile is labelled with its frame number and timestamp.

## 1. Time ranges

| t (s) | Phase |
|---|---|
| 0.00-1.79 | Launcher (out of scope); the Petdoku card is tapped |
| 1.83-1.89 | Hard cut to a white frame showing the difficulty face (shared transition) |
| 1.92-2.30 | Setup screen fades in from a whitish veil (about 0.38 s) |
| 2.30-2.84 | Setup screen, MEDIUM selected, "PLAY / Level 1" |
| 2.84 | PLAY tapped |
| 2.93-3.00 | Fade to white |
| 3.00-3.59 | White "OFFLINE GAMES / NO WIFI GAMES" splash |
| 3.595 | Hard cut to the game screen. The HUD is complete; the board is empty |
| 3.63-4.46 | Board tiles enter with a diagonal stagger |
| 4.67-17.26 | Gameplay: taps and drags mark X; one tap lands on the given cat |
| 18.67 | Hint tapped (the free hint, badge "1") |
| 18.80-20.89 | Hint modal: "You've incorrectly marked this square…" with APPLY |
| 20.89-21.01 | APPLY tapped; the modal closes and the flagged X is removed |
| 21.0-24.8 | Idle. Two taps on an empty cell at 24.10 and 24.80 produce no visible change. The recording ends unsolved |

The puzzle is not completed in the recording. Heart loss, cat placement and the level-complete sequence are not shown.

## 2. Layout (gameplay, frame f0097 at 4.631 s)

### Background
- Page background: `#FDF0ED` (very light warm pink). The status-bar area at y 0-100 is the same colour.

### Header
| Element | Box (x0-x1, y0-y1) | Details |
|---|---|---|
| Back button | 19-115, 112-207 (97 px circle, centre 67,160) | Fill `#FFFFFF`; pink chevron `#CC89AB`, 26x43 at 53-78 / 138-180 |
| Restart button | 604-700, 112-207 (97 px circle, centre 652,160) | Fill `#FFFFFF`; circular-arrow icon `#CC89AB`, 59x53 |
| Difficulty pill | 271-448, 119-145 (178x27, fully rounded) | Fill `#B1A5AA`; text "MEDIUM" `#FFFFFF`, bold, cap height about 14 px |
| Level title | "Level 1", 296-424, 155-188 | `#9A577A` (deep mauve), heavy rounded sans, cap height 30 px (font size about 42 px), centred at x 360 |

### Counters row (y 290-342)
- Pet pill: x 184-338, white, height 53, radius 26. The cat icon (58x52) sits at the left edge (x 184-241). The text "1/6" is centred near x 297, digits are about 25 px tall, and the weight is bold. "1/" is green `#14B42D`/`#1EB434` and "6" is brown `#925C5A`. The figure is placed pets / required pets.
- Hearts pill: x 408-581, white, height 53. It holds three hearts of 37x35 px, colour `#B50006`, with centres at x 446, 494 and 543 and y 313 (pitch 48.5).

### Rule legend (y 362-465)
- Three cards, each about 214x104 with corner radius about 10 and fill `#F4E0D2`. Card x ranges: 32-246, 253-466 and 473-687 (gap 7).
- Each card holds a 3x3 mini grid with 24x24 cells at a 26.4 px pitch, starting at x+14 and y 376. Marked cells are `#B27C60` with a white X; empty cells are `#E2C2B2`. The centre cell shows a small cat head.
  - Card 1: X X _ / X cat _ / _ _ _, labelled "1 Cat per color".
  - Card 2: _ X _ / X cat X / _ X _, labelled "1 Cat per column and row".
  - Card 3: all eight neighbours X, labelled "Cats cannot touch".
- Text is regular weight, about 22 px (cap height about 16 px), colour about `#7A5049`, left-aligned at x about 129 relative to card 1, with 3 lines at a 26 px pitch.

### Board (Medium: 6x6)
- Bounds: x 36-683, y 565-1211 (648x647).
- Tiles are 101x101 px with a gap of 8-9 px (pitch 109.4). Corner radius is about 8 px. There is no board frame or plate: tiles sit directly on the page background.
- Tile x origins: 36, 146, 255, 364, 473, 583. Tile y origins: 565, 674, 783, 892, 1002, 1111.
- Region colours, all flat with no gradient or shadow:

| Region | Hex | Cells in the level-1 layout |
|---|---|---|
| Green (large) | `#709D38` | all other cells |
| Purple | `#7842B2` | r0c1, r0c2, r1c2 |
| Magenta | `#B43B8B` | r0c5, r1c5 |
| Blue | `#2358A8` | r3c0, r4c0 |
| Plum | `#823B71` | r4c4, r4c5 |
| Red | `#A83C4C` | r5c0, r5c1 |

- X mark: pure white `#FFFFFF`, two diagonal strokes with round caps, about 13 px wide, spanning 56x57 px (55% of the tile) and centred.
- Cat: a full-colour illustrated black-and-white cat head of about 108x93 px. It overflows the 101 px tile slightly (x 361-468).
- Initial level state: the cat at r2c3 is given (the counter starts at 1/6). X marks are present at r2c1, r2c2, r2c4, r3c1, r4c4 and r5c3. They may be restored progress or clues; see Unknowns.

### Bottom controls
| Element | Box | Details |
|---|---|---|
| Undo button | circle centre (92,1393), about 110 px | Face `#FDBF2E`, bottom rim `#E8AE32` about 5 px (3D); white "undo" arrow icon |
| Undo label | "Undo", x 58-125, y 1456-1479 | `#FEBD2D`, heavy rounded sans, cap height about 22 px |
| Hint button | centre (628,1393), about 110 px | Same style; white light-bulb icon with rays |
| Hint label | "Hint", x 602-655 | `#FEBD2D` |
| Hint badge | white circle centre (666,1350), diameter about 44 | Grey ring `#C3BAB2`; digit "1" `#434A53`, bold, 24 px |
| Hint badge after the free hint | green video/clapper badge centre (666,1430), diameter about 54 | Green `#2FB745` on a white disc with a grey ring. It moves to the lower-right of the button |

There is no timer, no move counter, no "new puzzle" control and no Auto-X toggle.

## 3. Interactions and animations (measured)

### 3.1 Board entry (3.595-4.46 s, `anim_3.595-4.430s_board-entry.png`)
- The HUD is already fully drawn at 3.595 s. Tiles appear in a diagonal wave from the bottom-left (r5c0) to the top-right (r0c5).
- Each tile scales up from about 30% with alpha 0→1. The X and cat content appear together with the tile.
- Time each tile is fully settled (>85% of its tile area covered):

```
row0  4.01 4.05 4.13 4.18 4.26 4.30
row1  3.93 4.01 4.05 4.13 4.18 4.26
row2  3.88 3.93 4.01 4.05 4.13 4.18
row3  3.85 3.88 3.93 4.01 4.05 4.13
row4  3.76 3.85 3.88 3.93 4.01 4.05
row5  3.68 3.76 3.85 3.88 3.93 4.01
```

  The stagger is about 0.062 s per diagonal step (10 steps). Each tile takes about 0.20-0.25 s from first pixel to settled, and the whole wave takes about 0.85 s.

### 3.2 Tap to mark X (cell r4c2, `anim_4.596-5.090s_x-mark-cell-r4c2.png`)
| t (s) | White X pixels | Visual |
|---|---|---|
| 4.671 | 0 | Touch down |
| 4.751 | 231 | Stroke 1 (top-left to bottom-right) starts growing from the top-left end |
| 4.790 | 731 | Stroke 1 at about 50% |
| 4.846 | 1300 | Stroke 1 complete. A translucent white rounded square (about cell size, alpha about 0.35) flashes over the tile |
| 4.886 | (flash peak) | Flash at its strongest |
| 4.925 | 1416 | Flash gone; stroke 2 (top-right to bottom-left) starts |
| 4.963-5.048 | 1512→1667 | Stroke 2 grows to complete |

- Total time is about 0.30 s from the first stroke pixel and about 0.38 s from touch. Stroke 1 takes about 0.10 s and stroke 2 about 0.12 s, with an ease-out draw.
- The tile colour does not change. There is no scale bounce on the tile.

### 3.3 Drag to mark multiple cells
- Dragging across empty tiles marks each tile as the finger enters it. Each tile plays its own 0.30 s X stroke animation, so successive tiles overlap in time.
- Example: the row-0 drag from 6.93 to 7.80 s marks c3, c1 and c0 about 0.2-0.3 s apart.
- Example: the column-0 drag from 12.22 to 14.09 s marks r4c3, r5c1, r5c0, r4c0, r3c0, r2c0, r1c0 and r1c1.
- Drags never removed an existing X. In the per-cell state table, no X was ever cleared by the user.

### 3.4 Tap on the given cat (16.35 and 17.01 s, `anim_16.260-17.262s_tap-given-cat-no-change.png`)
- Nothing changes: no animation and no state change. The given cat is locked.

### 3.5 Hint: incorrect-mark modal (`anim_18.667-19.676s_hint-modal.png`, `orig_t20.176s_f0470_hint-modal-highlight.png`)
| t (s) | Event |
|---|---|
| 18.667 | Hint tapped. The button press is visible at 18.75 |
| 18.800 | The modal panel and APPLY button appear in one frame, with no scale animation |
| 18.80-19.01 | A dim overlay fades in to its final value in about 0.21 s. The page goes `#FDF0EB`→`#58575A`, a ×0.35 multiplier, roughly black at 65% |
| 19.13-19.26 | The flagged tile (r1c5) pops in above the dim in about 0.13 s (pink area 13→2131→5983 px) |
| 20.887 | APPLY tapped |
| 21.007 | The modal, dim and highlight vanish in one frame. The X on r1c5 is already shrinking |
| 21.044→21.094 | The X disappears (1926→54 white px, about 0.09 s). The tile shows plain magenta `#B43B8B` |

- Panel: about x 43-677, y 211-505, corner radius about 30. It is translucent white over the dim; the rendered colour is `#CEC9CB` (white at about 70%), and the HUD shows through faintly.
- Message: "You've incorrectly marked / this square. / The highlighted X should / be removed." Colour `#332539`, heavy rounded sans, centred at x 360. Line boxes are at y 264-304, 312-350, 359-398 and 409-439 (pitch about 48 px; font about 40 px). Text spans x 95-622.
- Close button: a white circle centred at (666,210) with diameter about 70, overlapping the panel's top-right corner. It holds a pink X `#CC89AB`.
- Highlighted tile: it is drawn above the dim at full brightness. Fill `#D160A9` with a white border of about 4 px. The X is drawn as an outline (white outline with pink fill) rather than the solid white X.
- APPLY button: x 92-628, y 1338-1471 (536x133), radius about 20. Fill `#4F9B40`, bottom lip `#4B9042`. White heavy text "APPLY", cap height about 30.
- A green "Free" tag is partly visible at the lower-right of the hint button under the dim. After the hint is used, the hint badge becomes the green video badge described in section 2.
- Hearts are unchanged: hint use costs no heart.

## 4. Full flow shown

1. Launcher → Petdoku card.
2. Shared setup screen (MEDIUM, "PLAY / Level 1").
3. PLAY → white splash for about 0.65 s.
4. Game screen with the HUD; board tiles stagger in.
5. Marking.
6. Hint → modal → APPLY removes the wrong X.
7. Two further taps on the last empty cell (r3c5) produce no visible response. The end of the puzzle is not shown.

Setup screen (shared design, `orig_t02.512s_f0050_setup-medium.png`):
- Top art band: y 0-593. It shows the Petdoku poster art under a dark warm tint (`#4E3234`→`#8D7475` at the band edge).
- Title: "PETDOKU", white, heavy, centred at y 160.
- Description: "Solve the puzzle by working out how to place one pet per column and row, and one pet per color, without any pets touching." White, heavy, 4 lines centred at y 262-392.
- Buttons: white back circle at (67,160), white gear circle at (652,160), white star circle at (652,525).
- Body: `#FFF0E5`, with an orange face medallion and "MEDIUM" in `#FEA806`.
- Difficulty slider: outer x 54-666, y 964-1056. The track gradient runs orange `#FCA808` → grey `#696969` → blue `#5559BC` → magenta `#B43592`. The knob is `#C88704` in a white ring.
- PLAY button: x 176-544, y 1246-1383, `#FDA705`, with the subtitle "Level 1". The purple "?" button is at the right.

## 5. Colour table
| Use | Hex |
|---|---|
| Page background | `#FDF0ED` |
| Header button fill / icon | `#FFFFFF` / `#CC89AB` |
| Difficulty pill / text | `#B1A5AA` / `#FFFFFF` |
| Level title | `#9A577A` |
| Counter pills | `#FFFFFF` |
| Placed-count green / total brown | `#14B42D` / `#925C5A` |
| Heart | `#B50006` |
| Rule card / marked mini cell / empty mini cell / text | `#F4E0D2` / `#B27C60` / `#E2C2B2` / `#7A5049` |
| Regions | green `#709D38`, purple `#7842B2`, magenta `#B43B8B`, blue `#2358A8`, plum `#823B71`, red `#A83C4C` |
| X mark | `#FFFFFF` |
| Mark flash | white at about 35% alpha |
| Dim overlay | black at about 65% (multiplier ×0.35) |
| Modal panel | white at about 70% (renders `#CEC9CB`) |
| Modal text | `#332539` |
| Hint highlight tile | `#D160A9` with a white border |
| APPLY button / lip | `#4F9B40` / `#4B9042` |
| Undo/Hint face / rim / label | `#FDBF2E` / `#E8AE32` / `#FEBD2D` |
| Badge ring / digit | `#C3BAB2` / `#434A53` |
| Video badge | `#2FB745` |

## 6. Key frames
- `orig_t02.512s_f0050_setup-medium.png`: setup screen.
- `orig_t03.174s_f0066_splash.png`: white splash.
- `orig_t03.930s_f0080_board-entry-stagger.png`: mid-entry.
- `orig_t04.631s_f0097_gameplay-initial.png`: reference layout.
- `orig_t04.846s_f0102_x-stroke1-flash.png` and `orig_t05.013s_f0106_x-stroke2.png`: X draw.
- `orig_t07.424s_f0164_drag-mark-row0.png` and `orig_t14.173s_f0326_after-drag-column0.png`: drag marking.
- `orig_t18.883s_f0439_hint-dim-fadein.png` and `orig_t20.176s_f0470_hint-modal-highlight.png`: hint modal.
- `orig_t21.007s_f0490_after-apply-x-removed.png` and `orig_t21.427s_f0500_hint-video-badge.png`: after APPLY.
- `orig_t24.801s_f0581_final.png`: last frame.
- Animation strips: `anim_*.png` (board entry, X mark, cat tap, hint modal, APPLY removal, final taps).

## 7. Current build delta
Compared with `Logs/setup-web-playtest/154_QUEENS-gameplay.png` and `154_QUEENS-setup-*.png` (420x940 captures; multiply by 1.714 to compare with 720 px).

Visual:
1. Theme: the build uses a dark navy page and dark header bar. The original is a light `#FDF0ED` page with no header bar: floating white circular back/restart buttons, a difficulty pill and a "Level N" title.
2. Title: the build shows "Petdoku / PUZZLE 1". The original shows the difficulty pill "MEDIUM" over "Level 1" in `#9A577A`. The build also has a "?" button, which the original gameplay screen does not.
3. Stats: the build shows "PETS 3/5" and "TIME 0:01" stat cards. The original has a white pet pill (cat icon + "1/6") and a white hearts pill with 3 red hearts. The original has no timer.
4. Rule legend: missing in the build. The original has three rule cards with mini 3x3 diagrams (section 2).
5. Board size: the build Medium (screenshot tier) is 5x5. The original Medium is 6x6, with N cats for an NxN board.
6. Board rendering: the build draws merged pastel region blobs inside a dark framed plate, with thin dark borders. The original draws separate 101 px rounded tiles with 8 px gaps, saturated flat region colours and no plate or frame.
7. Pets: the build shows dark cat silhouettes with lock icons. The original uses an illustrated colour cat head (about 108 px, overflowing the tile slightly) and no lock icon; the given cat is simply inert.
8. X marks: build style not visible in the capture. The original uses a large white 13 px round-cap X at 55% of the tile.
9. Bottom controls: the build has four wide bars ("AUTO X: ON", "HINT" with badge 3, "UNDO", "NEW PUZZLE"). The original has only two yellow 3D circles (Undo bottom-left at (92,1393), Hint bottom-right at (628,1393)) with labels below and a white count badge (1 free hint). Remove Auto-X, New Puzzle and the dark bars from this screen.
10. Setup screen: the layout already matches the shared design. The description text differs from the original string quoted in section 4. The screenshot tier shows EASY (green); the recording shows MEDIUM (orange), which is expected.

Flow/animation:
1. Add the 0.65 s white splash between PLAY and the game screen (if the shared setup flow does not already do this).
2. Add the diagonal tile entry (bottom-left to top-right, 0.062 s per diagonal, 0.2-0.25 s per tile scale and fade).
3. Add the X draw: two sequential strokes, 0.10 s and 0.12 s, with a 35% white tile flash between them.
4. Support drag-to-mark across cells.
5. Keep the given cat inert on tap.
6. Hint behaviour: when a wrong X exists, show the dim (0.21 s fade), the translucent modal with the exact copy, the pink highlighted tile drawn above the dim, and APPLY. APPLY closes instantly and removes the X in about 0.09 s. After the free hint is used, the badge becomes a video badge.
7. Hearts (3) must exist in the HUD. Their loss behaviour was not observed.

## 8. Unknowns
- Cat placement gesture: none was observed. Taps on an empty cell normally produced X. The final two taps on r3c5 at 24.10 and 24.80 produced nothing; this could be a double-tap or long-press gesture, input lock, or a missed tap. The tap/X/cat cycle is not established.
- Heart loss: what costs a heart (a wrong cat placement?) and how it animates.
- Whether there is any auto-X around placed cats; none was observed.
- Whether the initial X marks at 4.63 s were saved progress or level clues.
- What hint does when no wrong X exists.
- Level-complete and celebration sequence, and the next-level transition.
- Undo animation (never used).
- Board size and colour sets for the other difficulty tiers (only Medium 6x6 was observed).
- The exact font families. Header and labels use a heavy rounded display sans; legend text uses a regular grotesque.
