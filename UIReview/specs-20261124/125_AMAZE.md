# 125_AMAZE: Maze Paint. Original recording spec

Source: `C:\Users\shind\Downloads\Screen_Recording_20261124_151914.mp4`. The file is 720x1612, variable frame rate (median 42 ms per frame, about 23.8 fps), 588 decoded frames, 0 to 24.63 s.
Method: every frame was decoded with OpenCV at its own timestamp. The ball is tracked per frame (low-saturation mask plus a 27 px elliptical opening, then bbox and centroid). Tiles come from grout-line profiles, colours from point samples and frequency counts. Coordinates are frame pixels, origin top-left. Show-taps circles are ignored; no ad banner is visible.
Evidence: `frames/125_AMAZE/`. `tSS.SSSs-fNNNN-*.png` files are full-resolution frames; `detail-*` files are 1:1 crops.
The recording shows Medium Level 4 (solved with 14 swipes) and the start of Medium Level 5.

## 1. Time ranges

| t (s) | Phase |
|---|---|
| 0.00-1.67 | Launcher; the Maze Paint card is tapped |
| 1.725 | One white frame, then the setup screen fades in from washed out (1.77-1.92, about 0.17 s). MEDIUM, "PLAY / Level 4" |
| about 3.05 | PLAY tapped. Fade to white 3.10-3.27 |
| 3.27-3.69 | "OFFLINE GAMES / NO WIFI GAMES" splash (about 0.42 s) |
| 3.722 | Hard cut to gameplay. The board, walls and the pre-painted start tile are present; **no ball yet** |
| 3.98-4.25 | The ball pops in (scale 0 to 1) on the start tile |
| 4.99-17.42 | 14 swipes (table in section 3.2) |
| 17.42-18.70 | Board-complete effect: the ball shrinks away, ghost tile frames, rising square outlines and glints |
| 19.05-21.80 | "AMAZING!" overlay. Level 5 is swapped in underneath it at about 20.4-20.64. It fades out from 21.13 to 21.80 |
| 21.80-24.63 | Level 5 idle (cyan start tile) |

## 2. Layout (f0127, t 5.465 s; Level 5 f0560)

### Background
- Page: `#FEF9ED` (top and bottom). Flat.
- **Ground plane**: a barely visible lighter-yellow trapezoid `#FEFAE5` behind the board. Level 4: about x 13-707, y 463-1173. Level 5: top edge x 107-613 at y 470, bottom x 78-640 at y 1162. It is wider at the bottom, so it is in perspective. The contrast is only about 6 in the blue channel.

### Header (no restart button in this game)
| Element | Box | Details |
|---|---|---|
| Back | 20-115, 112-207 (96 px, centre 67,159) | `#FFFFFF` circle; chevron "<" `#CC89AB` (25x43 at 54-78, 138-180) |
| Difficulty pill | 271-448, 119-145 (178x27, fully rounded) | `#B4ABA7`; "MEDIUM" white bold, 322-397 x 127-140 (cap 13 px, font about 18 px) |
| "Level 4" | 293-429, 156-187 | `#9A5879`, heavy rounded font, cap about 32 px (font about 44 px) |

### Bottom
| Element | Box | Details |
|---|---|---|
| Hint | 576-675, 1408-1507 (100 px, centre 626,1458) | Gold `#FDBF2E` (rim `#FBBD2C`), white bulb icon. **No "Hint" label below it** |
| Hint badge | about 640-680, 1398-1438 (about 40 px outer, white disc 36 px, centre 660,1418) | `#FFFFFF` with a thin grey ring and a dark "1" |

There is no visible Undo, Restart or text button.

### Board (Level 4: 7x7 grid with an L-shaped floor, 3D perspective)
- The board is a **recessed floor drawn by a perspective 3D camera**. Rows get taller towards the bottom (closer to the camera) and vertical grid lines converge slightly upwards.
  - Row boundaries at x 200: y **559, 630, 702, 775, 851, 928, 1007, 1087**. Row heights are 71, 72, 73, 76, 77, 79, 80.
  - Column boundaries at row 0 (y 590): 173, 247, 322, 397, 471, 546, 620 (pitch about 74.5). At row 1 (y 665): 95, 170, 246, 321, 397, 473, 548, 623 (about 75.4). At row 5 (y 960): 82, 161, 240 (about 79).
  - The vertical line at x about 360-397 stays vertical. The outer left edge slants from x 98 (y 632) to x 79 (y 1087).
- Tile area centre: (359, 823) for Level 4 and (360, 819) for Level 5. **The board is centred at about (360, 820)**; it is not top-anchored. Level 5 (4 columns x 6 rows) has tiles about 83-87 px (rows 575, 651, 731, 814, 897, 983, 1063). Scale appears to fit max(rows, cols) into about 500-530 px.
- **Tiles**: one continuous slab. Tile face `#505A6A` (range `#4D5767`-`#505A6A`; the far top row is slightly darker, `#404A5E` at the top-right). **Grout lines** `#3F4A5A` are **4-5 px** wide. There are no gaps showing the background, no per-tile bevels and no per-tile drop shadows.
- **Wall faces** (inner faces of the pit, visible according to the camera):
  - North-facing walls (the far side of the top row and of the step at upper left) show a beige face above the tiles. Top wall y 536-559 (**23 px**) `#CCC7B8` (`#C9C4B8`-`#D1C7BB`). Step wall y 608-629 (**21 px**) `#BAB7AA`/`#C3BCAA`.
  - The west wall (left outer edge) shows a taupe face **about 20-22 px** wide (x 76-98 at y 800), `#827971` (Level 4). On Level 5 it is `#585750` (x 178-186).
  - The east wall (right edge of the top-right block) shows a taupe face about 12-14 px (x 627-640) `#7D776E`. On Level 5 it is x 534-541 `#585750`.
  - South-facing walls and walls facing away from the camera are not visible (no strip under the bottom row or along the inner notch).
- Painted tiles: Level 4 **`#FE73DE`** with grout `#FD66D9`; the wall faces keep their colour. Level 5 paint is **cyan `#2CD6CF`/`#35DEDA`**, so **the paint colour changes per level**.
- **Ball**: a shaded white sphere, about **0.8 x tile pitch**. Level 4 bottom row (pitch 80): **61x66 px** at rest; Level 5 (pitch 86): **69x73 px**. It is centred on the tile. Light comes from the front-left: core `#E8E6E7`/`#E6E6E6`, mid `#D9D8DB`, right rim `#96969E`, top rim `#848792`. A soft darker contact shadow sits on the floor to the lower right (`#B46AA8` over paint).
- The start tile is pre-painted when the level appears.

## 3. Interactions and animations

### 3.1 Input
- Swipe anywhere (show-taps traces move about 100-150 px over about 0.25 s). The ball starts moving about 0.04-0.08 s after the trace ends.
- A probable blocked swipe or tap at 13.34-13.43 (upwards near the top of the board, where the ball is blocked) produced **no visible feedback**: no shake, flash or ball nudge. This is weak evidence.

### 3.2 Roll (all moves)
| # | Dir | Tiles | Motion (s) | Path (centre) |
|---|---|---|---|---|
| 1 | right | 2 | 4.99-5.05 | (110,1048) to (276,1048) |
| 2 | up | 6 | 6.10-6.25 | to (282,569) |
| 3 | right | 4 | 6.65-6.81 | to (588,570) |
| 4 | down | 2 | 7.38-7.47 | to (594,730) |
| 5 | left | 6 | 8.55-8.755 | to (122,730) |
| 6 | down | 4 | 9.34-9.47 | to (110,1048) |
| 7 | up | 5 | 10.75-10.92 | to (127,643) |
| 8 | right | 6 | 11.14-11.337 | to (591,655) |
| 9 | left | 6 | 12.575-12.762 | to (127,643) |
| 10 | down | 5 | 14.143-14.302 | to (110,1048) |
| 11 | right | 2 | about 15.00-15.05 | to (276,1048) |
| 12 | up | 6 | 16.167-16.386 | to (282,568) |
| 13 | left | 1 | 16.75-16.80 | to (206,570) |
| 14 | down | 6 | 17.25-17.42 | to (193,1050); level solved |

- **Speed**: the ball moves at an almost **constant 2,500-2,900 px/s**, about **35 tiles/s, or 28-32 ms per tile**. There is no perceptible ease-in and no per-tile pauses.
  - Move 5 (left): x 594, 505, 372, 282, 189, 122 at t 8.541, 8.588, 8.640, 8.679, 8.719, 8.755. Mid speeds were 2,560 / 2,310 / 2,330 px/s.
  - Move 12 (up): y 1048, 908, 819, 690, 606, 569 at t 16.165, 16.220, 16.252, 16.304, 16.335, 16.386. Mid speeds 2,780 / 2,480 / 2,710.
  - Move 9: 2,590 / 2,640 / 2,590.
  - Total time is about 0.035 s + distance / 2,700 px/s. A 6-tile run takes about **0.19-0.21 s**, 2 tiles about 0.06-0.08 s.
- **Paint**: each tile switches to the paint colour **instantly** when the ball reaches it. There is no fade; tiles behind the ball are already fully painted on the next frame.
- **Trail**: a white additive comet behind the ball. It is about **48 px** thick (about 0.75 x ball) and tapers to a point. Its length grows to about **200-280 px (about 3-3.5 tiles)**. Peak brightening near the ball takes the paint from `#FE73DE` to about `#FFAEF1`, fading to the base colour at the tail. The trail fades out within **about 0.08 s** after the ball stops.
- **Sparkles**: small soft dots (6-12 px; measured `#FF8DDF` pink and `#FFA1CF`/`#FD93B2` peach over the paint) are left along the path. They drift slightly and fade over about 0.3-0.5 s.
- **Impact squash (jelly)**: on hitting the wall the ball oscillates and damps out in **about 0.22-0.25 s**. Horizontal hit (move 11, impact about 15.03), bbox w x h per frame: 44x82 (squash along the motion axis, about 0.72/1.24), 73x55 (rebound wide), 70x58, 60x67, 56x71, 61x66, 64x63, 61x66 (rest). Move 1 shows the same: 56x82, 77x54, 68x63, 62x67, then 61x66 by +0.25 s. Up hit (moves 7, 12): flattened wide for 3-4 frames. Down hit (move 10, 14.302): tall 47x80 then wide 66x62, settling by +0.16 s. In short, a damped oscillation with period about 0.10-0.12 s and first amplitude about +/-25%.
- No camera shake or board shake was seen on impact.

### 3.3 Ball spawn (level start)
- Level 4: the board appears at 3.722 without the ball. The ball bbox grows 28x31 (4.053), 39x42 (4.088), 50x52 (4.137), 54x59 (4.168), 61x63 (4.220), 61x66 (4.253). That is a scale-in of **about 0.27 s** from 0, mild ease-out, no overshoot, starting about 0.26 s after the cut.
- Level 5: the ball completes its scale-in while the overlay fades out (about 21.45-21.80).

### 3.4 Board-complete effect (after the last tile is painted at 17.42)
1. **Ball exit**: the ball shrinks to nothing over about **0.15-0.18 s** (bbox 53x66 at 17.418, 37x49 at 17.468, gone by 17.597).
2. **Ghost frames** (17.468-17.93): every floor tile gets a translucent grey hollow-square "cube frame" (about tile size, rim about 12 px, about 35% opacity, light top faces). These are drawn raised about 50 px above the tile and project beyond the board edges. They appear at once and fade/sink out over **about 0.45 s**.
3. **Rising squares** (17.96-18.70): small square outlines (start about 12 px, grow to about 25-35 px, 3-4 px stroke, light grey/white about 60%) appear at each tile centre, raised about 40 px, so the top row's squares sit above the board. They appear in a scatter from 17.96 to 18.13. With them come bright white glints (short streak sparkles with soft halos) on the tiles. Everything fades by about 18.7.
4. 18.70-19.05: a clean, fully painted board (about 0.35 s).
5. **19.05**: the overlay starts, **1.63 s after the last paint**.

### 3.5 "AMAZING!" overlay
- Dim fade-in from 19.05 to about **20.00 (0.95 s, ease-out)**. Final page colour `#806A82` (from `#FEF9ED`); the white back button becomes `#836C8B`. This is the same shared overlay as Water Sort: **`#5C3C61` at alpha about 0.77**. A dark purple radial glow sits behind the text and board centre: about `#3F2D5F`-`#412F61` at (240-420, 700), `#2F2249` just under the text, an ellipse about 600x520 centred near (360, 800), fading to the plain overlay by y about 420 and 1100.
- Text entry: at 19.13 a bright horizontal light streak (pink/white) with a ring burst of 4-point stars. The text opens from a thin horizontal sliver (19.13-19.30), then expands, settling by **19.63**. Fill ramps from `#EBB44F` to **`#FCCF48`** by about 20.08.
- Final text: "AMAZING!" bbox **x 120-594, y 770-839** (475x70, centre 357,805). Heavy rounded display font, cap about 70 px (font about 96-100 px). Gold fill `#FCCF48` with a darker lower half / outline (darkest `#452200`) and a thin dark-purple outline.
- Particles: from 19.13 to 19.40, a ring of stars (gold, magenta, purple; 14-24 px) expanding from about 150 to 230 px radius. From 19.63 to 20.40, small twinkles (white, pink, yellow, 6-14 px) on an ellipse of about 360x300 around the text, slowly fading.
- **Next level under the overlay**: the header changes to "Level 5" at about 20.39 (a mid-change frame shows "L   5"). The Level 5 board and cyan start tile are visible under the overlay at 20.64.
- **Fade-out**: 21.13 to **21.80** (0.67 s). The text fades with the dim. Total overlay 2.75 s. There is no card or button; it advances automatically.

### 3.6 Setup-mode animation (shared screen)
MEDIUM is shown statically (knob at x about 280, PLAY and face `#FEA806`/`#FDA705`, title crimson header area `#AB244F`). The tier transition is documented in `99_WATERSORT.md` section 3.7. Entry is a one-frame white, then a 0.17 s fade-in. Exit is a 0.17 s fade to white, then a 0.42 s splash.

## 4. Colours

| Item | Hex |
|---|---|
| Page | `#FEF9ED` |
| Ground plane | `#FEFAE5` |
| Tile face | `#505A6A` |
| Grout | `#3F4A5A` |
| North wall face (top / step) | `#CCC7B8` / `#BAB7AA` |
| West/east wall face | `#827971` (L4), `#585750` (L5) |
| Paint L4 / grout | `#FE73DE` / `#FD66D9` |
| Paint L5 | `#2CD6CF` (`#35DEDA`) |
| Ball core / mid / rim | `#E8E6E7` / `#D9D8DB` / `#96969E`-`#848792` |
| Trail peak over paint | about `#FFAEF1` |
| Pill / Level text / chevron | `#B4ABA7` / `#9A5879` / `#CC89AB` |
| Hint gold | `#FDBF2E` |
| Overlay (shared) | `#5C3C61` at about 0.77 (gives `#806A82` here) |
| Overlay centre glow | `#3F2D5F` to `#2F2249` |
| AMAZING fill / darkest edge | `#FCCF48` / `#452200` |

## 5. Key frames (`frames/125_AMAZE/`)
`t02.307s-f0055-setup-medium`, `t03.336s-f0080-splash`, `t03.722s-f0085-board-initial-noball`, `t04.137s-f0095-ball-spawn`, `t05.499s-f0128-board-rest`, `t08.640s-f0203-roll-left-trail`, `t08.755s-f0206-impact-squash-left`, `t10.846s-f0256-roll-up-trail`, `t15.049s-f0357-impact-squash-right`, `t15.090s-f0358-rebound-wide`, `t17.468s-f0415-complete-ghost-frames`, `t17.748s-f0422-complete-ghost-fading`, `t18.181s-f0432-complete-squares-sparkles`, `t19.166s-f0456-amazing-flash`, `t19.332s-f0460-amazing-starburst`, `t20.216s-f0481-amazing-hold`, `t20.666s-f0492-amazing-nextlevel-behind`, `t21.465s-f0511-amazing-fadeout`, `t22.166s-f0528-level5-start`. Detail crops: `detail-t05.181s-ball-crop`, `detail-t05.465s-board-walls-crop`, `detail-t20.384s-amazing-text-crop`, `detail-t23.500s-level5-board-cyan`.

## 6. Current implementation delta
Compared with `ShowReferenceMazePaint` / `AnimateReferenceMazeMove` (`PocketArcadeApp.ReferenceMazePaint.cs`), `ShowReferenceCelebration`, and the screenshots `125_AMAZE-gameplay.png` and `maze-paint-after-move.png` (420x940; x1.714). Most visible first.

1. **Board rendering model.** The build draws separate rounded 77 px tiles on an 80 px pitch with 3 px cream gaps, per-tile drop shadows (+4,+8, 18% black), and top/bottom bevel strips. The original is **one continuous recessed slab** in a 3D perspective view: flat `#505A6A` faces, **4-5 px `#3F4A5A` grout**, beige north wall faces (21-23 px), taupe side wall faces (12-22 px), row heights growing from 71 to 80 px down the screen, and a faint ground-plane trapezoid. A real 3D camera (or a trapezoid mesh with the measured row and column lines) is needed; flat UI squares cannot match it.
2. **Roll timing.** The build takes **85 ms per tile with SmoothStep per tile**, so the ball stops and starts at every tile. The original is continuous at about **2,700 px/s (28-32 ms per tile)**: a 6-tile run is about 0.2 s. Use one linear tween over the whole path, about 0.035 s + distance / 2,700, and paint each tile instantly as the ball centre crosses it. The current colour lerp per tile and the `SparkleAt` burst every 2 tiles should both go.
3. **No trail, impact squash, spawn or exit.** Add the white additive comet trail (about 48 px thick, up to 3-3.5 tiles long, fades about 0.08 s after stop) and small lingering pink dots. Add the damped squash on impact (about +/-25%, period 0.10-0.12 s, settles in 0.22-0.25 s). Add the ball scale-in at level start (0.27 s) and the shrink-out on solve (0.15-0.18 s).
4. **Paint colour.** The build uses a fixed `#F44BC2` with `#FF89DD` and `#C32A95` bevels. The original is flat **`#FE73DE`** with grout `#FD66D9` on Level 4 and **cyan `#2CD6CF`** on Level 5, so the colour is per level. The full palette sequence is unknown; at least alternate per level.
5. **Board placement and scale.** The build anchors the top of the board at y 535 with a fixed 80 px cell. The original **centres the tile area at about (360, 820)** and scales the tiles (about 75 px for a 7-row board, 81-86 px for a 6-row board).
6. **Ball look and size.** The build uses a flat `#E6E8EA` 70 px disc with a top-left white shine (and a hard 28% black shadow offset +5,+7). The original is a shaded sphere about **0.8 x tile** (61x66 on Level 4, 69x73 on Level 5): front-left lit core `#E8E6E7`, rims `#96969E`/`#848792`, and a soft contact shadow to the lower right.
7. **Completion choreography.** The build waits 0.32 s, then fades the overlay in 0.18 s, holds 1.65 s and rebuilds. The original runs: ball shrinks, ghost frames (0.45 s), rising squares with glints (about 0.75 s), a clean pause (0.35 s), then the overlay at **+1.63 s**. The overlay fades in over **0.95 s**, the next level swaps underneath at about +1.35 to +1.6 s, and it **fades out over 0.67 s** (total 2.75 s). The current implementation removes the overlay instantly by rebuilding the page.
8. **Overlay colour and glow.** The build uses (44,20,54) at 0.58, which gives about `#847483` over cream. That is close in the corners, but the target is **`#5C3C61` at 0.77** (`#806A82`) plus a **dark purple radial glow** (`#3F2D5F`-`#2F2249`) centred on the text.
9. **AMAZING text.** The build uses font 65 (cap about 46 px), box centre y 773, `#FFD92A`, and a pop. The target is cap **70 px** (font about 96-100), bbox 120-594 x 770-839 (centre y **805**), `#FCCF48` with a dark outline. The entry is a thin-sliver light streak that opens to full height (19.13-19.63) with a star ring and then an elliptical twinkle ring.
10. **Header and hint.** The pill colour `#97918B` should be **`#B4ABA7`**. The "Level N" colour `#B7548B` should be **`#9A5879`**; font 38 should be about 44 (cap 32 px, box 293-429 x 156-187). Remove the **"Hint" caption** under the bulb (the original has none). Hint is 100 px at (576,1408); the build has 104 at (578,1402). Badge about 40 px centred at (660,1418). Gold `#FFC528` should be **`#FDBF2E`**. The back icon renders as "<-" in the screenshot; the original is the "<" chevron `#CC89AB`.
11. **Blocked swipe.** The build shakes the gesture area and plays the Bad sound. The original showed no visible reaction (weak evidence, section 3.1). Consider removing the shake.
12. **Page background** `#FFFAE6` should be **`#FEF9ED`**, with the ground plane `#FEFAE5` behind the board.

## 7. Unknowns
- The exact 3D camera parameters (FOV, pitch, height) and wall depth. The values above are 2D projections measured on two boards only.
- The per-level paint colour sequence beyond magenta (Level 4) and cyan (Level 5). Whether the side-face colour (`#827971` versus `#585750`) varies by level, palette or lighting.
- The board scale rule for other grid sizes and difficulties.
- Blocked-swipe feedback, swipe distance and velocity thresholds, and whether input queues during a roll.
- Hint presentation (count 1 never used), any Undo or Restart in this game, and the rewarded-hint flow.
- Exact particle counts and blend modes for the trail, sparkles, ghost frames and star ring. The font files. Sub-frame easing (24 fps variable frame rate).
- Sound effects are not analysed.
