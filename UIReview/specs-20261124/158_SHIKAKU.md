# 158_SHIKAKU: Shikaku. Original recording spec

Source: `Screen_Recording_20261124_151941.mp4`. The file is 720x1612 with a variable frame rate of about 23.9 fps. It has 510 decoded frames and runs 0 to 21.26 s.
Method: every frame was decoded with OpenCV. Measurements come from per-frame colour masks, per-cell coverage and row profiles. Coordinates are frame pixels. Show-taps circles and the ad banner (y 1512-1612) are ignored.
Evidence frames are in `frames/158_SHIKAKU/`. `orig_*` files are full-resolution frames; `anim_*` files are per-frame strips labelled with frame number and timestamp.

## 1. Time ranges

| t (s) | Phase |
|---|---|
| 0.00-0.92 | Launcher scroll; the Shikaku card is tapped |
| 1.007 | Hard cut to a white frame with the difficulty face |
| 1.06-1.42 | Setup screen fades in (about 0.36 s) |
| 1.42-1.84 | Setup screen, MEDIUM, "PLAY / Level 1" |
| about 1.80 | PLAY tapped |
| 1.89-2.00 | Fade to white |
| 2.00-2.37 | "OFFLINE GAMES" splash |
| 2.374 | Hard cut to the game screen (HUD only) |
| 2.42-3.22 | Board cells pop in with a diagonal stagger |
| 3.68-13.35 | Single taps and short drags; each shows a transient pale preview that disappears |
| 13.88-14.42 | Drag from clue "3" down 3 cells: valid rectangle committed (brown). The pre-existing yellow band is removed |
| 16.30-16.72 | Drag from clue "10" left 3 cells: invalid rectangle stays pale pink |
| 17.51-17.96 | Drag from r5c0 up to clue "6": valid purple 1x6 committed |
| 18.93-19.43 | Drag in column 2 (6 cells, no clue): pale yellow invalid rectangle; it replaces the pink one |
| 19.72-20.09 | Drag in column 3 rows 0-4 (contains "10", 5 cells): pale blue invalid rectangle |
| 20.5, 21.2 | Taps inside the blue rectangle: no change. The recording ends unsolved |

The puzzle is not completed. Win, celebration and next-level behaviour are not shown.

## 2. Layout (frames f0082 at 3.457 s and f0500 at 20.88 s)

### Background
- Page background: `#F5E0D3` (warm peach), sampled at several points (`#F4E4D5` near the top). It is flat with no texture.

### Header
| Element | Box | Details |
|---|---|---|
| Back button | 18-115, 111-208 (98 px circle, centre 67,159) | `#FFFFFF` with a pink chevron `#CC89AB` (same as Petdoku) |
| Restart button | 604-701, 111-208 (centre 652,159) | `#FFFFFF` with a pink restart icon `#CC89AB` |
| Difficulty pill | 271-448, 119-145 (178x27) | `#B39E9A`; "MEDIUM" white, bold, cap about 14 px |
| Level title | "Level 1", 296-424, 158-188 | `#3A3740` (near-black, not the mauve used in Petdoku); heavy rounded sans, cap 30 px |
| Grid-size subtitle | "4 × 6", 325-393, 228-253 | `#66655D`; heavy, cap about 25 px (font about 32 px); centred at x 360 |

There are no hearts, counters or rule legend.

### Board (Medium: 4 columns x 6 rows)
- Bounds: x 42-678, y 312-1271 (636x959). There is no board plate.
- Cells are 153-154 px square with gaps of 7-8 px (pitch about 161). Corner radius is about 20-22 px.
- Cell x origins: 42, 203, 364, 525. Cell y origins: 312, 474, 635, 796, 957, 1118.
- Empty cell fill: `#FCFCFC` (near-white). There is no stroke and no visible shadow.
- Clue numbers:
  - On an empty or pale cell: `#595959`, medium-weight geometric sans, cap height 46-47 px (font about 64 px), centred in the cell.
  - On a committed solid rectangle: darker `#393541` (`#34323C` darkest). They stay at the cell's original centre, shifted up 10 px with the lifted face.
- Level-1 Medium clues: "6" at r0c0, "3" at r0c1, "10" at r3c3, "5" at r5c1.
- Initial state at entry: a pale-yellow 4x1 invalid rectangle already occupies row 2 (r2c0-r2c3, `#FBE7B9`). It was probably restored progress; see Unknowns.

### Rectangle styles (measured in f0500)
| State | Rendering |
|---|---|
| Committed, valid (cell count equals the clue, exactly one clue) | A single merged rounded block covering the union of cells, including the gaps. The face is a solid colour. The block is lifted: its face top is 10 px above the grid (top 302 vs 312). A darker bottom lip of 17-18 px (×0.72 of the face colour) extends 8 px below the grid. Example: purple 6 in column 0 has face `#CA89CE`, face y 302-1261, lip `#94649B` at y 1262-1279, x 41-195. Brown 3 has face `#BDA58B`, face y 302-777, lip `#837366` at y 778-795 |
| Committed, invalid (wrong size or no clue) | Not merged. Each cell is drawn as its own pale tile (rounded, same size as the empty cells) over a slightly darker connecting backing that shows through the gaps. Examples: yellow cells `#FBE7B9` with backing `#F8D39E`; pink `#F3B8C1` with backing `#ECA9A9`/`#F3ABAD`; blue-grey `#CCDCDC` with backing `#CBCAC1`. No lift and no lip |
| Drag preview | Pale translucent tiles in the new rectangle's pale colour, drawn over whatever is underneath. Over an existing pink cell the overlap blended to orange. The preview follows the finger continuously, not snapped (section 3.3) |

- The pale colours are the solid colour blended about 50-55% toward white. Brown `#BDA58B` gives pale `#E1D5C9`; purple `#CA89CE` gives pale `#E5CAEC`.
- Pale palette observed across new rectangles (one random colour per new rectangle): taupe `#E1D5C9`, green `#D2E9BE`, blue-grey `#CCDCDC`, peach `#FDD0CD`, pink `#FDC8D7`, rose `#F3BAC3`/`#F3B8C1`, sky `#AED4EE`, yellow `#FBE7B9`, lilac `#E5CAEC`.

### Bottom controls
| Element | Box | Details |
|---|---|---|
| Undo | circle x 31-135, y 1350-1453 (centre 83,1402, about 104 px) | `#FDBE2E` with a darker rim; white undo icon; label "Undo" `#FDBF30` at y 1463-1483 |
| Hint | circle about x 585-689 (centre about 636,1402) | Same style; light-bulb icon. Already shows the green video badge at its lower-right, centre about (672,1437) |

## 3. Interactions and animations

### 3.1 Board entry (`anim_2.374-2.972s_board-entry.png`)
- Cells pop in from the top-left along diagonals (r+c). Each cell scales from small to slightly over 100% and settles. The existing yellow rectangle pops in with its cells.
- Measured first-visible / ≥85%-covered times (s):

```
r0  2.42/2.51 2.51/2.56 2.59/2.64 2.64/2.72
r1  2.51/2.56 2.59/2.64 2.64/2.72 2.72/2.80
r2  2.59/2.64 2.64/2.72 2.67/2.72 2.72/2.76
r3  2.64/2.72 2.72/2.80 2.80/2.84 2.89/2.92
r4  2.72/2.80 2.80/2.84 2.89/2.92 2.92/3.01
r5  2.80/2.84 2.89/2.92 2.92/3.01 3.01/3.09
```

  The step is about 0.075 s per diagonal and each cell takes about 0.08-0.10 s to fill. Clue digits appear with their cell, scaling from small. Small motion persists to 3.22 s, which is the overshoot settle.

### 3.2 Tap on a cell (`anim_3.639-4.215s_tap-preview-fade.png`)
| t (s) | Cell r1c2 colour |
|---|---|
| 3.683 | Touch down, `#FCFCFC` |
| 3.750 | `#E1D5C9`: the whole cell fills with the pale preview colour |
| 3.794 | Held |
| 3.837 | `#E8DFD9` |
| 3.886 | `#F3EAEB` |
| 3.933 | `#FBF8FC` |
| 4.009 | `#FDFDFD`: back to empty |

- A 1x1 preview appears about 0.07 s after touch and fades out over about 0.2 s after release. No rectangle is created.
- Taps produced a different pale colour each time: `#E1D5C9`, `#D2E9BE`, `#CCDCDC`, `#FDD0CD`, `#FDC8D7`, `#F3BAC3`, `#AED4EE` and others.

### 3.3 Drag to create a rectangle
Example: purple, `anim_17.470-18.011s_drag-and-commit-purple.png`. Touch at r5c0 at 17.51; drag up to r0c0.

| t (s) | Purple region y (top-bottom) | Fill |
|---|---|---|
| 17.603 | 1120-1271 (1 cell) | Pale `#E6CAEC` |
| 17.668 | 1022-1271 | Pale |
| 17.716 | 886-1271 | Pale |
| 17.764 | 682-1271 | Pale |
| 17.791 | 614-1271 | Pale |
| 17.837 | 446-1269 | Pale→solid transition (`#D6ADDA`) |
| 17.883 | 312-1277 | Solid `#C48BCC`, snapped to the full column |
| 17.929 | 288-1279 | Overshoot: top 16 px above its final position, lip visible |
| 17.961 | 304-1279 | Settled `#CA89CE` with lip |

- The preview edge tracks the finger smoothly and lags it by about 0.1 s. Its edges are not cell-aligned during the drag (for example top = 1022, 886, 682). It is drawn as per-cell pale tiles, with partial cells clipped.
- On release, the rectangle snaps to whole cells. If valid, it becomes solid within about 0.05 s, lifts 10 px, gains its lip, and does a scale overshoot of about +2-3% (16 px on a 960 px block) over about 0.08 s, then settles. The whole commit takes about 0.13 s.
- Brown "3" example (`anim_14.129-14.514s_valid-commit-brown.png`): the preview grows 14.21→14.26 s. On commit, the block bottom goes 787→805→809→796 at 14.30, 14.34, 14.38 and 14.42 s (an overshoot of 13 px), and the top goes 307→304→303→302.
- Invalid commit (pink `anim_16.297-16.752s_invalid-pink.png`, blue `anim_19.723-20.210s_invalid-blue.png`): no solidify, no lift and no overshoot. The pale per-cell tiles simply remain, and the preview finishes growing about 0.1 s after the finger stops.
- Overlap or replace: a new rectangle that overlaps an existing one deletes the old one entirely, including its non-overlapping cells. The old cells fade to empty in about 0.18 s, starting about 0.1-0.15 s after commit. Measured on the yellow row: `#FBE7B9` at 14.42 → `#FDF1D6` 14.48 → `#FEF5ED` 14.51 → `#FDF9F6` 14.55 → `#FCFCFC` 14.60. The pink rectangle went the same way at 19.35-19.51 s.
- No completion check or confetti was observed for a single valid rectangle. There is no sound indicator and no haptic evidence.

## 4. Full flow shown
1. Launcher → Shikaku.
2. Shared setup screen (MEDIUM, Level 1).
3. PLAY → white splash (0.37 s).
4. Game screen; cells pop in.
5. Several taps and short drags that leave nothing.
6. Valid 3 (brown, lifted).
7. Invalid pink 3-cell rectangle from 10.
8. Valid 6 (purple).
9. Yellow invalid column replaces the pink one.
10. Blue invalid 5-cell rectangle containing 10.
11. End.

Setup screen (`orig_t01.671s_f0040_setup-medium.png`): shared design.
- Art band: y 0-593, a warm brown tint (`#94887C` at the band edge) over the Shikaku poster art (red and brown blocks with numbers 4, 3, 5).
- Title: "SHIKAKU", white.
- Description: "Divide the grid into rectangles, each containing exactly one number. That number tells you how many squares the rectangle should cover." 5 centred lines.
- Body `#FDF1E5`. The slider is identical to Petdoku's (x 54-666, orange → grey → blue → magenta). PLAY is at 176-544 / 1246-1383 with "Level 1".

## 5. Colour table
| Use | Hex |
|---|---|
| Page | `#F5E0D3` |
| Empty cell | `#FCFCFC` |
| Clue on empty / on solid | `#595959` / `#393541` |
| Difficulty pill | `#B39E9A` (white text) |
| Level title | `#3A3740` |
| Subtitle "4 × 6" | `#66655D` |
| Header buttons | `#FFFFFF`, icon `#CC89AB` |
| Valid solid / lip | purple `#CA89CE` / `#94649B`; brown `#BDA58B` / `#837366` (lip ≈ ×0.72) |
| Invalid pale / backing | yellow `#FBE7B9` / `#F8D39E`; pink `#F3B8C1` / `#ECA9A9`; blue-grey `#CCDCDC` / `#CBCAC1` |
| Preview pale palette | `#E1D5C9`, `#D2E9BE`, `#CCDCDC`, `#FDD0CD`, `#FDC8D7`, `#F3BAC3`, `#AED4EE`, `#FBE7B9`, `#E5CAEC` |
| Undo/Hint | `#FDBE2E`, label `#FDBF30` |

## 6. Key frames
- `orig_t01.671s_f0040_setup-medium.png`: setup.
- `orig_t02.084s_f0050_splash.png`: splash.
- `orig_t02.639s_f0062_board-entry-stagger.png`: mid-entry.
- `orig_t03.457s_f0082_initial-board.png`: reference layout with the yellow band.
- `orig_t03.750s_f0089_tap-preview-1x1.png` and `orig_t04.258s_f0101_tap-preview-green.png`: tap previews.
- `orig_t14.262s_f0341_drag-preview-brown.png`, `orig_t14.382s_f0344_commit-overshoot-brown.png` and `orig_t14.631s_f0350_commit-settled-brown.png`: brown commit.
- `orig_t17.137s_f0410_invalid-pink.png`: invalid pink.
- `orig_t17.764s_f0425_drag-preview-purple.png` and `orig_t17.929s_f0429_commit-overshoot-purple.png`: purple commit.
- `orig_t19.139s_f0458_preview-over-existing.png` and `orig_t19.460s_f0466_override-fade.png`: replacing an existing rectangle.
- `orig_t21.258s_f0509_final.png`: last frame.
- Animation strips: `anim_*.png`.

## 7. Current build delta
Compared with `Logs/setup-web-playtest/158_SHIKAKU-gameplay.png` and `158_SHIKAKU-setup-*.png` (420x940; ×1.714).

Visual:
1. Theme: the build uses a dark teal/navy page with a header bar and dark stat cards ("TIME 0:01", "SELECTION –"). The original uses a peach `#F5E0D3` page, floating white circular back/restart buttons, the "MEDIUM" pill, a "Level 1" near-black title and the "4 × 6" subtitle. The original has no timer or selection readout. The build title "Shikaku / PUZZLE 1" and the "?" button are not in the original gameplay screen.
2. Board: the build Medium screenshot is 6x6, dense with 1/2/3 clues, drawn as a single white plate with thin grid lines inside a dark frame. The original Medium is 4 columns x 6 rows (153 px cells, 8 px gaps, radius about 21 px), with separate white rounded tiles directly on peach. The original has sparse large clues (6, 3, 10, 5; about 64 px font, `#595959`).
3. Clue font: the build uses a heavy black condensed digit. The original uses a medium-weight geometric sans in grey `#595959`, darker on solid rectangles.
4. Selection: the build shows a light-blue single cell. The original uses a random pale colour per new rectangle; the drag preview is per-cell pale tiles.
5. Committed rectangles: not visible in the capture. The original requires a lifted solid merged block with a darker 17 px lip for valid rectangles, and pale separate tiles with a darker backing for invalid ones.
6. Bottom controls: the build has four bars ("CLEAR SELECTION", "HINT", "UNDO", "NEW PUZZLE"). The original has only an Undo yellow circle (bottom-left) and a Hint yellow circle (bottom-right) with labels and a video badge on Hint. Remove the clear-selection and new-puzzle bars.
7. Setup: the layout matches the shared design. The description copy differs ("Each rectangle holds exactly one number, and that number equals its area." vs the original text in section 4).

Flow/animation:
1. Add the white splash (about 0.4 s) and the diagonal cell pop-in (0.075 s per diagonal, 0.1 s per cell with overshoot).
2. Drag behaviour: the preview stretches continuously, lagging the finger by about 0.1 s. On release it snaps. Valid rectangles solidify, lift 10 px with a lip and overshoot about 3% over about 0.08 s. Invalid rectangles stay pale per-cell.
3. A tap without a drag shows a 1x1 pale flash for about 0.1 s and fades over 0.2 s; it creates nothing.
4. Overlapping a rectangle deletes the old one with a 0.18 s fade.
5. Random pale colour per new rectangle from the palette above.

## 8. Unknowns
- Win detection, completion celebration and next-level transition (not reached).
- How a valid rectangle's final colour is chosen (random from palette?). Only purple and brown solids were seen.
- Why some short drags (around 8.1-8.6 s, 2-cell spans) left nothing, while a 6-cell clueless drag persisted. Possibly a minimum hold time or a minimum size; not established.
- Whether the initial yellow row band was restored progress (likely) or part of the level.
- Undo and Hint behaviour and animations (never used). Hint already showed a video badge, so no free hint was left.
- Board sizes and clue density for other tiers; only Medium 4x6 was observed.
- How to delete a rectangle without drawing over it (tapping inside one did nothing).
