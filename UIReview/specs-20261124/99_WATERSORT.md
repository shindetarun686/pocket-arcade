# 99_WATERSORT: Water Sort. Original recording spec

Source: `C:\Users\shind\Downloads\Screen_Recording_20261124_113945~2.mp4`. The file is 720x1612, variable frame rate (median 39.6 ms per frame, about 23.7 fps), 527 decoded frames, 0 to 22.138 s.
Method: every frame was decoded with OpenCV at its own timestamp. Measurements come from colour masks, connected components, PCA of the glass-outline mask (tube pose), per-row liquid levels and point samples. Coordinates are frame pixels, origin top-left, y down. Show-taps circles are ignored. No ad banner is visible in this recording.
Evidence: `frames/99_WATERSORT/`. `tSS.SSSs-fNNNN-*.png` files are full-resolution frames; `detail-*` files are 1:1 crops.
Only Easy Level 5 (5 tubes and 1 locked slot) is shown, plus Level 6 behind the result overlay. Other tube counts and difficulties are not evidenced.

## 1. Time ranges

| t (s) | Phase |
|---|---|
| 0.00-1.92 | Launcher; the Water Sort card is tapped at about 1.85 |
| 1.969 | Hard cut to the shared setup screen, washed out. It fades to full colour by 2.14 (about 0.17 s) |
| 2.14-4.92 | Setup screen. EASY, "PLAY / Level 5". The slider is dragged to MEDIUM (3.01-3.84) and back to EASY (4.14-4.50) |
| about 4.92 | PLAY tapped. The screen fades to white from 4.92 to 5.05 |
| 5.05-5.43 | White "OFFLINE GAMES / NO WIFI GAMES" splash (about 0.38 s) |
| 5.458 | Hard cut to gameplay. The whole board is present on the first frame. **There is no board entry animation.** |
| 5.46-18.31 | Gameplay: 6 pours (table in section 3.2) |
| 10.09, 14.01, 18.22 | Single-tube completion effects (red, yellow, blue) |
| 18.22-20.63 | Level-complete choreography: bubbles, rising stars, white dot swooshes |
| 20.635-22.14 | "CONGRATS!" overlay. Level 6 is loaded underneath it at 21.636. The recording ends while the overlay is still up |

## 2. Layout (frame f0143, t 6.089 s; f0300 for enabled controls)

### Background
- Page: flat `#281F39`, the same at every sampled point from y 30 to y 1600. No gradient or texture.

### Header
| Element | Box (x0-x1, y0-y1) | Details |
|---|---|---|
| Back | 19-115, 111-207 (97 px circle, centre 67,159) | `#FFFFFF`; pink chevron "<" `#CC89AB` |
| Restart, disabled (before the first move) | 604-701, 111-207 (centre 652,159) | Circle `#414952` with a grey restart icon |
| Restart, enabled (after the first move, from 7.35) | same | `#FFFFFF` circle; icon `#CC89AB` |
| Difficulty pill | 271-449, 118-145 (178x28, fully rounded) | `#382537` (range `#342133`-`#382537`) |
| "EASY" | 338-382, 125-138 | White, bold, cap height about 13 px (font about 18 px) |
| "Level 5" | 293-427, 156-187 | White, heavy rounded font, cap height about 32 px (font about 44 px) |

No "SKIP LEVEL", "HOW TO PLAY" or any other text appears on this screen.

### Tubes (Easy, 5 tubes plus 1 locked slot; 3 over 3)
- Column centres: x **171.5, 358.5, 545.5** (pitch **187 px**). Row 1 rim top **y 467**; row 2 rim top **y 840** (row pitch **373 px**).
- Outer body: **82 px** wide (for example x 131-212). Lip: **100 px** wide (x 122-222) at y 467-470, flaring from the body over y 470-492.
- Height: rim top 467 to the bottom of the rounded end at 770, so **304 px** in total. The bottom is a semicircle of radius 41.
- Outline: `#D4C8E4` (samples `#D0C2DA`-`#D6C9DE`), **3-4 px** stroke.
- Glass: the interior is transparent (the page shows through). A left inner highlight band **17 px** wide (x 134-151) runs the full height, `#484257` (about 15% white over the background). A faint darker inner band (x 205-208) is `#241932`.
- Lip glint: a grey pill `#9E9AA7` (x 146-176, y 475-484, 30x9) plus a dot of about 8 px at x 135, y 480.
- Drop shadow: soft, to the right and below: about 13 px to the right (`#1F1A2A` near the glass, fading to the background by x+14) and about 8 px below.
- Liquid: capacity **4 units of 61 px**. A full tube has its liquid top at y 518 and a headspace of **51 px** below the rim top. The liquid fills right to the outline (no inset) and follows the rounded bottom. Each layer shows a highlight band on the left 17 px and a darker band at x 0.84-0.95 of the width. Layer boundaries are hard and flat.

### Locked slot (column 3, row 2)
- Upper part (y 840-1076): dashed outline only. Dashes `#382F49`, about 4 px wide and 12 px long with 12 px gaps, plus a dashed rim `#352C44`.
- Lower cup (y 1077-1144): solid outline `#D3C8DF`; interior is the background with a left highlight. Grey lock icon `#9D9BA5` (about 32x36) centred at (546,1105).
- Add-tube button below: circle at 510-585, 1154-1228 (**75 px**, centre 547,1191), gold `#FDBF2E` with a slightly darker lower rim. It holds a white "+", a small tube icon and a green video badge (rewarded ad) at about (573,1216), about 30 px.

### Bottom controls
| Element | Box | Details |
|---|---|---|
| Undo, disabled | 39-144, 1425-1530 (106 px, centre 92,1478) | `#414952` circle with a grey icon; label "Undo" barely visible (dark) |
| Undo, enabled (after the first move) | same | Gold `#FDBF2E` (`#FCBE2D`/`#FBBD2C` rim shading); white undo icon; label "Undo" `#FDBF2E` at 62-124, 1540-1559 |
| Hint | 576-679, 1426-1529 (104 px, centre 627,1478) | Gold `#FDBF2E`, white bulb icon; label "Hint" `#FDBF2E` at 604-652, 1540-1559 |
| Hint badge | about 644-684, 1417-1457 (about 40 px outer, white disc 36 px, centre 664,1437) | `#FFFFFF` with a thin grey ring and a dark "2" |

Undo, Hint and Restart **keep their enabled look during a pour**. They are not greyed while the animation runs.

## 3. Interactions and animations

### 3.1 Selection (tap source)
- The tube translates straight up by **51 px** (rim 467 to 416). There is no tilt, glow or scale.
- Timing (move 1): offsets from the start of the lift are 0 ms: 0 px, +56 ms: 8, +98: 22, +135: 33, +174: 45, +217: 49, +260: 51. That is about **0.22 s, ease-out** (decelerating). Moves 2, 4, 5 and 6 repeat this exactly (rim 467 to 415/416 over 0.19-0.24 s).
- The tube stays lifted until the second tap.

### 3.2 Pour (tap target)
Measured per pour (tube pose from outline PCA; stream and target level from colour masks). Tilt is positive when the top leans right (the body extends to the left).

| # | Source to target | Units | Lift | Travel + tilt | Stream on | Return to rest | Tilt start to end |
|---|---|---|---|---|---|---|---|
| 1 | top-mid to bottom-mid | red x2 (source 4 to 2) | 6.81-7.05 | 7.31-7.59 | 7.587-8.007 (0.42-0.45) | 8.04-8.37 | +33..43 to **+71** |
| 2 | top-left to bottom-mid | red x2 (4 to 2) | 8.56-8.76 | 9.02-9.29 | 9.29-9.756 (0.42-0.47) | 9.79-10.09 | +31..38 to **+72** |
| 3 | top-mid to bottom-left | yellow x1 (2 to 1) | 10.29-10.46 | 10.64-11.04 | 11.04-11.34 (0.30) | 11.34-11.67 | about -75 to about -85 |
| 4 | top-right to bottom-left | yellow x3 (4 to 1) | 12.00-12.22 | 12.77-13.07 | about 13.07-13.62 (0.55) | 13.64-14.00 | about -40..-47 to **-89** |
| 5 | top-right to top-left | blue x1 (1 to 0) | 15.05-15.29 | 15.56-15.84 | 15.873-16.17 (0.30) | 16.17-16.56 | -84 to **-90** |
| 6 | top-mid to top-left | blue x1 (1 to 0) | 16.93-17.17 | 17.30-17.58 | 17.584-17.89 (0.31) | 17.89-18.31 | -83 to **-90** |

Rules derived from these measurements:
- **Pivot / stream origin**: during the pour, the lowest lip corner of the tilted tube sits fixed at **(target centre x + 1, target rim top - 150)**. Bottom-row targets put it at y 690; top-row targets at y 318. The tilted tube therefore rises above the top row (to about y 220) when pouring into a top-row tube, overlapping the header area.
- **Tilt side**: the body extends to the **right** when the target is in the left column (moves 3-6), and to the **left** when the target is in the middle column (moves 1-2, even with source = same column). Right-column targets were not observed. Safe rule: the body goes towards the screen centre, and to the left for a centre-column target.
- **Tilt angle follows the liquid**, not a constant. The stream starts when the source surface reaches the lip and the tube keeps rotating until the remaining liquid is at the lip. Measured angle versus units left in the source: 4: about 38-45 deg, 2: about 71-75 deg, 1: about 84-89 deg, 0: about 90 deg (horizontal). Interpolate about 58 deg for 3.
- **Travel**: about **0.28-0.31 s** (0.40 on the longest diagonal, move 3). The path is a straight line from the lifted position to the pour pose. The angle ramps together with the travel. Speed is ease-in-out; mid-travel steps are 40-65 px per frame.
- **Pour duration** scales with the amount: 1 unit about 0.30 s, 2 units about 0.42-0.45 s, 3 units about 0.55 s, so about **0.18 + 0.12 x units s**. Rotation continues linearly through the pour; the lip stays fixed.
- **Stream**: a vertical bar **7-8 px** wide in the liquid colour, at x = target centre + 1. It appears at **full length in the first frame** (no growth from the lip), runs from the lip to the rising surface and **vanishes in a single frame** at the end (no tail).
- **Target fill**: the level rises linearly (move 1: liquid top y 1128 to 1014 for 2 units). A splash "crown" (3-lobed blob about 24 px wide and 15-20 px tall, liquid colour) rides on the surface where the stream hits. It overshoots about 8 px above the final level, then settles flat in about 0.05 s after the stream stops (1014 to 1022).
- **Source drain**: the liquid surfaces inside the tilted source stay horizontal (gravity-aligned). The poured colour drains in sync with the fill.
- **Draw order**: the moving tube draws above all other tubes. The stream draws above the target rim.
- **Return**: about **0.33-0.41 s**, a straight line back to the **rest** position (rim y 467, not the lifted y 416). The angle returns to 0 during the return. Ease-in-out.
- **Total**, from target tap to rest: about 1.0-1.25 s. The next selection only happened after the return; whether input is accepted mid-pour is not evidenced.

### 3.3 Invalid move, deselect, hint, undo, restart, add tube
Not performed in this recording (see section 7).

### 3.4 Single-tube completion (tube becomes 4 units of one colour)
It starts when the pour's source has returned (t0). Red example: t0 = 10.088 (`t10.214s`, `t10.508s`, `t10.718s` frames).
- t0 to t0+0.5: the liquid brightens, with warm highlights appearing (red: `#FD2E37`/`#FD1538` patches over `#EB002D`), and white soft bubbles (10-20 px, about 40% white) rise inside the tube.
- t0+0.05 to t0+0.35: a warm glow halo around the tube, extending about 60 px beyond the glass. It peaks at t0+0.09: the background beside the tube goes from `#271E38` to `#3D2C36` (orange-gold additive).
- t0+0.05 to t0+0.55: small coloured balls leave the liquid top, exit the mouth and gather into a cluster of 3-5 overlapping discs (20-40 px). The cluster grows to 139x96 and rises from y 880 to a centre of about (383,776), about 64 px above the rim. Colour is a bright variant of the liquid: red `#FD1D97` (hot pink), yellow `#FEED38`, blue a light-blue faceted "gem" `#27A0FE`.
- t0+0.55: the cluster collapses to a single disc of about 76 px. From t0+0.58 to t0+0.87 it bursts into 8-14 white dots (8-16 px) that scatter sideways over about 170 px. Everything has gone by about **t0+0.95**.
- For the yellow tube (t0 = 14.007), the cluster drifted further up and to the left (about 150 px up, over the top-left tube) before bursting at about t0+0.8.

### 3.5 Level-complete choreography (after the last tube completes, 18.22)
1. 18.22-18.97: the blue single-tube effect (section 3.4) plays.
2. 19.06-19.21: every completed tube fills with white sparkle bubbles.
3. 19.21-19.80: one 5-point star per completed tube, in that tube's liquid colour (`#FCCD00`, `#EB002E`, `#007DCA` measured), rises from its mouth about 90-110 px, trailing translucent purple bubbles. The star grows from about 24 px to 40 px and pops at about 19.8.
4. 19.85-20.60: trains of 10-15 white dots (8-12 px) sweep horizontally across the board along shallow elliptical arcs (y about 650-900), left to right, then disperse.
5. **20.635**: the result overlay starts. That is **2.33 s after the final pour returned** (18.306).

### 3.6 "CONGRATS!" overlay
- Dim: from 20.635 to about 21.34 (**0.70 s**, ease-out). Final page colour `#503558` (from `#281F39`); the white back button becomes `#836C8B`. This fits **`#5C3C61` at alpha 0.77**, which also fits Maze Paint, so it is one shared overlay. A darker magenta horizontal band sits behind the text: y about 700-930, about `#3A1845`-`#531C54` at x 360, soft edges.
- Text entry: at 20.72 a bright pink horizontal light streak crosses the full width at the text line. At 20.80 the text appears at about **1.13x** and semi-transparent (bbox 42-637, 604-843). It settles to 1.0x by about 21.05. The fill colour ramps from `#CC51B8` to **`#F466DA`** by about 21.8 (opacity fade of about 1 s).
- Final text: "CONGRATS!" bbox **x 96-620, y 770-840** (525x71, centre 358,805). Heavy rounded display font, cap height about 70 px, so about 96-100 px font. It has a light top edge highlight `#FCADFA` and a dark plum outline/drop edge about 3 px `#3A1947` (darkest `#301338`).
- Particles: from 20.72 to 21.3, 4- and 5-point stars (pink `#F466DA`, purple `#B81BD1`, gold `#EBB133`; 10-25 px) burst radially from the text centre out to about 330 px. From 21.39 to 21.55, small ring outlines (about 20 px). From 21.6, small white and gold twinkles drift.
- **Next level**: the header changes to "Level 6" and the new tubes are drawn **under** the still-visible overlay at 21.636 (+1.0 s). The recording ends at 22.138 with the overlay still visible (held at least 1.5 s). How the overlay is dismissed is not shown.
- There is no card, button or score.

### 3.7 Setup-mode animation (shared screen, recorded here)
- Slider knob centre at y 1010: EASY x **122.5**, MEDIUM x **280.0** (157.5 px per tier).
- Easy to Medium (3.01-3.84) is a finger drag. Knob x per frame: 122.5, 138.5, 153, 165, 183, 192.5, 208.5, 214.5, 219.5, 222.5, 224.5, 225, 236.5, 249, 259, 265.5, 272.5, 275.5, 277.5, 278.5, 279.5, 280.
- Medium to Easy (4.14-4.50) snaps: 274, 221.5, 180, 156, 146, 136, 132.5, 127, 125.5, 124.5, 124 to 122.5 (about 0.33 s, ease-out).
- Colours interpolate continuously with knob position. Knob: `#289139` to `#CC8806`. PLAY button: `#2EB740` to `#FEA806`. Face: black/green to `#FDA707`. Title: green to `#FCB331`.
- During the change, the outgoing title ("EASY") cross-fades and moves up while the incoming title ("MEDIUM") appears below it. PLAY's level label changes ("Level 5" to "Level 1").
- PLAY then shows a 0.13 s fade to white, a 0.38 s splash, then a hard cut into the game.

## 4. Colours

| Item | Hex |
|---|---|
| Page background | `#281F39` |
| Glass outline | `#D4C8E4` |
| Glass left highlight band (over background) | `#484257` |
| Lip glint pill | `#9E9AA7` |
| Tube drop shadow | `#1F1A2A` |
| Red: body / left highlight / right shade | `#EB002D` / `#EC254F` / `#DE0031` |
| Blue: body / highlight / shade | `#007DC9` / `#2893D3` / `#0078C3` |
| Yellow: body / highlight / shade | `#FBCD00` / `#FDD528` / `#F0BD00` |
| Difficulty pill | `#382537` |
| Header and button pink icon | `#CC89AB` |
| Disabled control | `#414952` |
| Gold controls / labels | `#FDBF2E` |
| Locked dashes / cup outline / lock icon | `#382F49` / `#D3C8DF` / `#9D9BA5` |
| Completion particles: red / yellow / blue | `#FD1D97` / `#FEED38` / `#27A0FE` |
| CONGRATS stars: pink / purple / gold | `#F466DA` / `#B81BD1` / `#EBB133` |
| Overlay (shared) | `#5C3C61` at alpha 0.77 (gives `#503558` over this page) |
| CONGRATS fill / highlight / outline | `#F466DA` / `#FCADFA` / `#3A1947` |

Only red, blue and yellow appear. Other liquid colours are not evidenced.

## 5. Key frames (`frames/99_WATERSORT/`)
`t02.041s-f0049-setup-easy`, `t03.835s-f0092-setup-medium`, `t05.253s-f0126-splash`, `t06.089s-f0143-board-initial`, `t07.052s-f0166-select-lifted`, `t07.463s-f0176-travel-tilting`, `t07.634s-f0180-pour-start`, `t07.801s-f0184-pour-mid`, `t08.007s-f0189-pour-end-maxtilt`, `t08.260s-f0195-return`, `t10.214s-f0242-tube-complete-glow`, `t10.508s-f0249-tube-complete-particles`, `t10.718s-f0254-tube-complete-whiteburst`, `t11.225s-f0266-pour-into-leftcol`, `t13.540s-f0322-pour-near-horizontal`, `t14.171s-f0337-yellow-complete`, `t15.924s-f0379-pour-above-toprow`, `t18.707s-f0446-blue-complete-gems`, `t19.388s-f0462-level-stars-rising`, `t20.123s-f0480-level-white-swoosh`, `t20.802s-f0496-congrats-entry`, `t21.222s-f0506-congrats-settled`, `t21.805s-f0520-congrats-nextlevel-behind`. Detail crops: `detail-t06.089s-tube-glass-liquid-crop`, `detail-t06.089s-locked-slot-add-button-crop`, `detail-t07.884s-pour-splash-crop`, `detail-t21.805s-congrats-text-crop`.

## 6. Current implementation delta
Compared with `ShowVideoWaterSort` (`PocketArcadeApp.VideoReview.cs`), `ReferencePourMotion.cs`, `ReferenceTubeGraphic.cs` and `ShowReferenceCelebration` (`PocketArcadeApp.ReferenceResults.cs`), plus `Logs/setup-web-playtest/water-*.png` and `99_WATERSORT-gameplay.png` (420x940; x1.714 to convert to 720-wide). Most visible first.

1. **Tube spacing and width.** The code uses `step = min(160, 660/3)` = 160 px pitch and centres at x 200/360/521 (screenshot). The original pitch is **187** with centres **171.5/358.5/545.5**. Rect width 102 gives body 0.72 x 102 = 73 px and lip 91 px; the target is **body 82, lip 100**. Row gap is height + 72 = 378; the target is **373** (row 2 rim at y 840, not 845.5).
2. **Pour tilt is a fixed 45 deg.** The original tilts with the liquid: about 40 deg (4 units left) to 72 (2) to 85-89 (1) to 90 (empty), and keeps rotating through the pour (section 3.2). Pours into an empty source end nearly horizontal.
3. **Tilt side for centre-column targets.** `direction` is chosen by target x < parent centre, so the centre column (358.5 < 360) gets body-right. The original puts the body **left** for the centre column and right for the left column.
4. **Selected lift is 20 px; the target is 51 px**, with a 0.22 s ease-out rise (`selectionLift` 20 and `firstY + row*rowGap - 20`).
5. **Extra UI not in the original.** "SKIP LEVEL" (y about 259) and "HOW TO PLAY" (y about 1538) labels should be removed from the visible layout; keep them reachable elsewhere if needed. The back icon renders as an arrow "<-" in the screenshot; the original is a "<" chevron `#CC89AB`.
6. **Controls grey out during the pour** (`interactable = false` on Undo, Hint and Restart shows a grey Undo/Hint/Restart in `water-moving.png`). The original keeps them visually enabled during animation. Block input without changing the look. Restart should start disabled (`#414952` circle, grey icon) until the first move, as Undo does; it currently starts white.
7. **Completed-tube treatment.** The code draws a green check glyph above the tube. The original has no check: it shows the glow, inner bubbles, a rising coloured ball cluster and a white dot burst (about 0.95 s, section 3.4).
8. **Celebration timing and choreography.** The code waits 0.32 s, then fades the overlay in 0.18 s, holds 1.45 s and rebuilds. The original runs: last tube effect, then bubbles, rising stars and white swooshes (2.33 s), then the overlay fading in over 0.70 s. The next level loads **behind** the overlay at +1.0 s, and the overlay stays up at least 1.5 s.
9. **Overlay colour.** The code uses (44,20,54) at 0.58, which gives about `#2A1937` over the page (darker). The target is **`#5C3C61` at 0.77**, giving `#503558` (lighter, pinkish), plus a magenta band behind the text (y 700-930).
10. **CONGRATS text.** The code uses font 65 (cap about 46 px), box y 717-829 (centre 773), colour `#FF57C5`, and a pop. The target is cap **70 px** (font about 96-100), bbox 96-620 x 770-840 (centre y **805**), `#F466DA` fill with `#3A1947` outline and `#FCADFA` top highlight. Entry: a light streak, then scale 1.13 to 1.0 over about 0.25 s, then an opacity ramp of about 1 s. Particles: radial star burst, then rings, then twinkles (not `Art.Sparkle` dots).
11. **Pour timing details.** Travel `clamp(.24 + d/3500, .27, .39)` is close (target 0.28-0.31). Pour `.22 + .055 x amount` should be **0.18 + 0.12 x amount** (0.30/0.42/0.55 s). The pre-travel lift `.045 x height` (14 px) should be dropped because the tube is already lifted 51 px. Return 0.32 s should be 0.33-0.40.
12. **Stream and splash.** The stream grows from the lip (`visibility = min(1, progress x 12)`); the original appears at full length in the first frame and cuts instantly. Replace the flat ripple ellipse with a 3-lobed splash crown about 24 px wide that rides the surface, with about 8 px overshoot that settles in 0.05 s. Stream width 0.068 x 102 = 7 px is correct.
13. **Glass details.** Contour `#CEC1DB` should be **`#D4C8E4`**. The left highlight band should be 17 px wide (x 0.04-0.25 of the width) at about 15% white, full height; the current 0.155-0.245 band at 8.5% is too thin and faint. Add the soft right/bottom drop shadow `#1F1A2A` (about 13 px). The glass interior fill should be transparent (the current 3.5% white wash slightly lifts the interior).
14. **Liquid palette.** `#EF0035` to **`#EB002D`**; `#008CD3` to **`#007DC9`**; `#FFCD00` to **`#FBCD00`**. Other palette entries (green, magenta, orange, violet) are unverified.
15. **Locked slot and add button.** The code draws a fully dashed faint tube with a lock glyph and a plain "+" disc of 64 px. The original has a dashed upper section (`#382F49`), a **solid cup** (y 1077-1144, `#D3C8DF`) with a lock `#9D9BA5`, and a **75 px** gold button with "+", a tube icon and a green video badge.
16. **Gold** `#FFC528` should be **`#FDBF2E`**. Hint badge 35 px should be **about 40 px** (white 36 px plus a thin grey ring) centred at (664,1437). Undo/Hint should be 104-106 px at y 1425-1530; `ReviewHeight - 188` = 1424 is fine.
17. **Hint count** shows 3 in the build; the original shows 2 at Easy Level 5. This may be data rather than visual; confirm the rule before changing it.

## 7. Unknowns
- Invalid-target feedback (shake, bounce, sound), deselect by tapping the selected tube again, and tap on an empty or completed source: none occur in the recording. Whether input is accepted during a pour is also unknown.
- Hint presentation, Undo animation, Restart confirmation, and the add-tube (rewarded) flow are not exercised.
- Layouts for 4, 6, 7 or more tubes and for Medium/Hard/Ultra Hard; the right-column pour direction; liquid colours other than red, blue and yellow.
- Pour angles for a 3-unit source (interpolated). The pour angle in move 3 was partly occluded (about -75 to -85).
- How CONGRATS is dismissed and its exact hold time (at least 1.5 s); Level 6 entry under the overlay is only partly visible.
- Exact shader/blend modes for the glow, bubbles and stars; the font files; the precise easing curves (sampled at 24-30 fps, variable frame rate).
- Sound effects are not analysed.
