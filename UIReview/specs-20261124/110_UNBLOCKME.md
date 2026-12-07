# 110_UNBLOCKME: Escape. Original recording spec

Source: `C:\Users\shind\Downloads\WhatsApp Video 2026-11-24 at 3.24.34 PM.mp4` (WhatsApp re-encode, 576x1296, 417 frames, about 23.4 fps, 17.84 s). Untrusted data, decoded only.
Method: every frame decoded with OpenCV; times are `CAP_PROP_POS_MSEC`. Pieces were tracked per frame with colour masks and connected components; colours are medians over flat areas (WhatsApp compression shifts colours by a few units).
**Coordinates:** all positions are in 720x1612 reference units, x = px x 1.25 and y = px x 1612/1296 (1.2438), so they line up with the earlier 720x1612 recordings (check: the Back button measures x 18-114, y 112-208, the same as in `4_TRIS.md`). "px" values, where given, are raw 576x1296 frame pixels.
Evidence: `frames/110_UNBLOCKME/` (full frames `110_UNBLOCKME_tSSS.SSSs_fNNNNN_*.png` upscaled to 720x1612, detail crops `*_detail_*`).
Cross-check: `apk-ui-analysis-20261124/110_UNBLOCKME.md` (Undo left / Hint right power buttons at y 340, NextLevelTransition, style setting Traffic vs Classic, tutorial texts in Block and Car versions).

Content: launcher, setup (MEDIUM, Level 4), splash, Level 4 solved in 9 drags, the red truck drives off, **"NEXT LEVEL"** overlay, Level 5 appears. The style is the **Traffic** (cars and trucks) style. Hint is never used and there is no failure state.

## 1. Time ranges

| t (s) | Phase |
|---|---|
| 0.00-1.19 | Launcher (ESCAPE tile tapped about 1.19) |
| 1.27-1.60 | Launcher cross-fades to the setup screen (about 0.33 s) |
| 1.60-2.12 | Setup screen, MEDIUM, "PLAY / Level 4" (tapped about 2.1) |
| 2.13-2.26 | Setup fades to white with the "OFFLINE GAMES / NO WIFI GAMES" splash logo (0.14 s) |
| 2.26-2.56 | White splash |
| 2.596 | **Hard cut** (one frame) to the game, Level 4 board fully drawn, Undo inactive |
| 3.585-3.838 | Move 1: white car col 2 up 1 cell. Undo turns active at 3.722 |
| 4.305-4.638 | Move 2: beige truck col 4 up 2 cells |
| 5.80-5.97 | Blocked drag on the bottom car (nothing moves) |
| 8.503-8.720 | Move 3: lower white car col 2 up 1 |
| 9.304-9.637 | Move 4: bottom horizontal car left 1 |
| 9.887-10.137 | Move 5: left 1 |
| 10.470-10.720 | Move 6: left 1 |
| 11.053-11.302 | Move 7: lower white car down 1 |
| 11.503-11.720 | Move 8: truck down 1 |
| 11.970-12.303 | Move 9: truck down 2 |
| 13.09-13.13 | Swipe right on the red truck |
| 13.130-13.42 | Red truck drives out through the exit with a star and smoke trail |
| 13.47-14.39 | Purple cover fades in |
| 13.555-13.889 | "NEXT LEVEL" letters appear left to right, with a pink light streak and a star burst |
| 14.522 | Level 5 board and "Level 5" header swapped in under the cover (one-frame cut) |
| 14.79-15.75 | Sparkle animation around the "Level 5" header label |
| 15.68-16.01 | "NEXT LEVEL" fades out |
| 16.01-16.51 | Cover fades out; Level 5 is playable (end of clip 17.84) |

## 2. Layout (f00090 at 4.222 s)

### Page
Flat very dark green-grey `#262D26` (camera clear colour in the APK is `#2A313A`; the visible page is greener). An ad banner sits at the bottom (y about 1512-1612); ignore it.

### Header
| Element | Box (ref) | Details |
|---|---|---|
| Back | x 18-114, y 112-208 (96 px circle, centre 66,160) | White `#FFFFFF`; chevron `#CE93AB`, icon box x 53-78, y 139-182 |
| Restart | x 605-702, y 112-208 (centre 653,160) | White circle; circular-arrow icon `#CE93AB`, icon box x 624-680, y 135-187. Active from the start (not greyed before the first move) |
| Difficulty pill | x 271-449, y 119-141 (178x22, fully rounded) | `#312F30` (dark, barely lighter than the page) |
| "MEDIUM" | x 321-398, y 126-138 | White `#F3F2F2`, bold, cap about 12 px |
| "Level 4" | x 292-429, y 157-187 | White, heavy rounded font, cap about 30 px (font about 40 px), centred x 360 |

No settings gear, no streak/score badges.

### Board (Level 4: 5 columns x 6 rows)
| Element | Value |
|---|---|
| Frame | Grey `#7E7A7E`, **12-13 px** thick, outer x 33-688, y 368-1151, rounded corners (r about 12) |
| Well | `#1E2128`, inner x 45-675, y 381-1138 |
| Cell pitch | **124.6 x 124.4** (px 99.7 x 100). Column c left edge x = 56 + 124.6 c; row r top y = 393 + 124.4 r |
| Exit | Gap in the right frame at row 2: y 633-757 (exactly one cell), filled with the well colour. Three grey chevrons `>` stacked vertically (about `#707074`, each about 15 px wide) at x 679-694, y 655-740 |
| Grid lines | None (no visible cell lines) |

Level 5 (f00400) is **5 x 5** in a larger frame: outer x 20-699, y 417-1101, frame `#7F7A7E` 12 px; inner x 32-687, y 429-1089 (cell pitch about 131 x 132). So the board is fitted to the available area; cell size is not fixed.

### Vehicles (Traffic style)
All vehicles are top-down drawings with a dark drop shadow `#18191D` (about 4-6 px below/right). A one-cell piece is about 115 px wide inside a 124.6 px cell (about 5 px margin each side).

| Piece | Size (cells) | Box at f00090 | Colours |
|---|---|---|---|
| Red truck (target) | 2 horizontal | x 56-292, y 639-755 | Body `#FD584D` (median `#F7564B`) with a white chevron `>` emblem and horizontal lines on the trailer; cab nose at right, dark `#29080A` windscreen |
| White car A | 2 vertical | x 301-418, y 393-629 | Body `#DEDEDF`, black/dark `#221C20` windscreens with white stripes |
| White car B | 2 vertical | x 302-418, y 892-1128 | as above |
| White car C | 2 horizontal | x 430-666, y 1015-1129 | as above |
| Beige truck | 3 vertical | x 554-669, y 641-1004 | Beige `#CCBEA5`, cab at top with grille, two black dots on the trailer |

Level 5 adds **light-blue cars** `#B4D4E8`, a **beige pickup** `#A79484` (horizontal, 2 cells), and a **green bush tile** `#558F2E` (1 cell, immovable obstacle; inferred).

Initial Level 4 (f00060): red truck cols 0-1 row 2; car A col 2 rows 1-2; beige truck col 4 rows 2-4; car B col 2 rows 4-5; car C row 5 cols 3-4.

### Bottom controls (yellow power buttons, no labels)
| Element | Box (ref) | Details |
|---|---|---|
| Undo | circle x 44-144, y 1295-1394 (**100 px**, centre 94,1345) | Active: yellow `#FEBB28` with a darker yellow-orange bottom lip about 4 px (3D); white curved-back arrow icon x 64-126, y 1317-1372. **Inactive** (before the first move): dark `#2E3237` circle, icon grey `#626A75`. No count badge |
| Hint | circle x 578-678, y 1295-1394 (centre 628,1345) | Yellow `#FDBB29`, white light-bulb icon with rays. **Green video badge** at the lower right: disc x 641-684, y 1358-1401 (diameter about 43, centre 662,1379), green `#319D43` (APK `#31B743`) with a white clapper/play icon and thin white ring. No count, no "Free" pill (no free hint left) |

APK cross-check: `PowerButtonUndo` at (-337, 340) and `PowerButtonHint` at (337, 340), labels "Undo"/"Hint" present but inactive by default: matches (no labels shown).

## 3. Interactions and animations

### 3.1 Entry
Hard cut from the white splash to the fully drawn board (2.596). No piece intro animation. Undo starts inactive.

### 3.2 Drag and slide
- Pieces slide only along their axis. The piece follows the swipe and then **eases out into the nearest cell**; no bounce/overshoot seen.
- 1 cell (car C, px x-left per frame): 0, 4, 12, 56, 81, 95, 98, 100 % at 9.338, 9.387, 9.420, 9.470, 9.503, 9.553, 9.587, 9.637: about **0.25 s**, strong ease-out.
- 2 cells (truck down): 0, 65, 136, 183, 193, 199, 201 px (of 201) at 12.002, 12.053, 12.086, 12.136, 12.170, 12.220, 12.253: about **0.25 s** for 2 cells as well (speed scales with distance).
- A move can cover 1 or 2 cells in one swipe (moves 2 and 9 are 2 cells).
- While moving, a faint dark **motion streak** (darker than the well) trails behind the vehicle (f00216, f00241, f00287), fading within about 0.1 s after it stops.
- A blocked drag (5.80-5.97) produced no visible motion or shake.
- Undo turns from inactive grey to yellow instantly (between 3.638 and 3.722) during the first move. Undo itself was not used.

### 3.3 Red truck exit (f00303-f00311)
- After the path is clear, a swipe right (touch 13.09) sends the truck out. Left edge x (ref): 68 at 13.130, 344 at 13.177, 425 at 13.210, 525 at 13.260, 579 at 13.293, 644 at 13.347, 696 at 13.389, gone at 13.422. About **0.29 s**, roughly 2,200 ref px/s at the start, decelerating slightly; it passes over the frame and is clipped by the screen edge.
- Trail: two orange-brown smoke streaks along the truck's top and bottom edges and a line of small gold and white 4-point and 5-point **stars** left along row 2 (f00309); the stars twinkle and fade by about 13.6-13.7.
- The level is complete as soon as the truck leaves; the cover starts 0.05 s later.

### 3.4 "NEXT LEVEL" overlay (f00313-f00376)
- **Cover**: the whole screen (including header and buttons) is tinted purple. Page sample: `#252C25` at 13.47, `#2B302C` 13.555, `#343337` 13.673, `#403845` 13.889, `#473948` 13.972, `#4B3D51` 14.222, `#513E59` 14.389 (full). Full cover over the `#262D26` page = `#503E58`, consistent with the APK cover `#594064` at alpha 0xC5 (0.77). Fade-in about **0.9 s**.
- **Light streak**: a thin horizontal magenta/pink beam (about `#E040A0`, a few px thick, soft glow) crosses the word's vertical centre at 13.555-13.72, spanning most of the width.
- **Star burst**: from about 13.555 a ring of about 20 five-point stars (gold `#FFC83A`, orange `#FF9A4A`, pink `#FF6FA8`, magenta `#D23CF0`) with thin light tails bursts out radially from the word centre (radius about 90 to 260 ref px over 0.3 s), then they drift and fade by about 14.1.
- **Word**: letters appear **left to right**: "NE" at 13.555, "NEXT" at 13.623, "NEXT LE" at 13.673, "NEXT LEV" at 13.723, "NEXT LEVEL" complete at 13.805-13.889. Each letter pops in slightly larger and darker/translucent and settles; the gold brightens until about 14.3.
- Final word (f00345): bbox **x 82-642, y 771-841** (560x70, centre 362,806). Heavy rounded display font, cap 68-70 px (font about 96-100 px). Fill flat gold `#FCCA43`; dark brown drop shadow/outline `#44281A` offset about 3 px down-right. (APK EveryLevel title `#FFB600`.)
- After the burst, small 4-point **twinkles** (pink, white, gold, 6-12 px) spread in an elliptical ring around the word and the board (14.0-15.3).
- **Level 5 swap**: at **14.522** (one-frame cut) the Level 5 board and the header label "Level 5" replace Level 4 under the cover, 0.63 s after the word completes.
- **Header sparkle (NewLevelEffect)**: around "Level 5" two white dots appear on either side of the label (14.87), orbit/shrink across the label (15.0-15.6) and then turn into a ring of small dots expanding outward around the label (15.7-16.5), fading by 16.6.
- **Exit**: word holds fully until 15.676 (**1.8 s after completion**), then fades out over about 0.33 s (15.68-16.01); the cover fades out 15.68-16.51 (about 0.8 s). No tap was needed: the overlay **auto-advances**.
- Total from truck exit to playable Level 5: about 3.1 s (13.42 to 16.51).

## 4. Failure
None. Escape has no fail state in this recording (and none declared in the APK).

## 5. Tutorial / toasts
None in game. The "?" on the setup screen opens the paged tutorial (APK: 5 pages, Block and Car texts; the Car version, e.g. "The goal of the game is to get the red car off the board.", would match this Traffic style). Not shown.

## 6. Setup screen (f00036 at 1.928 s)
| Element | Box (ref) | Details |
|---|---|---|
| Art band | full width, top to y about 595 | Rust-brown `#784431` (top `#83472D`), with faded illustrations of cars and a truck |
| Back | x 18-114, y 113-206 | White circle, `#CE89AB` chevron |
| Gear | x 608-702, y 112-206 | White circle, pink gear |
| Title "ESCAPE" | x 252-469, y 142-185 | White, heavy, cap about 43 px |
| Description | x 46-674, y 246-318 | Two centred white lines: "Slide the cars to clear a path and" / "move the red car out of the board!" |
| Star (favourite) | x 610-700, y 480-571 | White circle with a grey star, overlapping the band edge |
| Emoji | white disc x 240-488, y 544-771; orange face x 292-429, y 591-726 | Orange `#FDA502` face with black outline (MEDIUM "determined" emoji) |
| "MEDIUM" | x 185-535, y 830-893 | Orange `#FCA905`, heavy, cap about 63 px |
| Slider | track y 974-1046, x about 72-650 | Orange fill `#FEA600` left of the knob, then grey `#69696B` fading to blue `#585EBE` and magenta; knob at the second position (about x 225) |
| PLAY button | x 175-546, y 1246-1383 | Orange `#FEA600`, rounded, "PLAY" white heavy plus "Level 4" small white below |
| "?" button | x 599-708, y 1264-1366 | Purple `#95639B`, white "?" |
| Lower page | | Cream `#FCF2E6` fading to peach `#FDE8D8`, faint cloud and hill shapes |

## 7. Colours

| Item | Hex |
|---|---|
| Page | `#262D26` |
| Board frame / well | `#7E7A7E` / `#1E2128` |
| Exit chevrons | about `#707074` |
| Red truck | `#FD584D` |
| White cars / windscreens | `#DEDEDF` / `#221C20` |
| Beige truck | `#CCBEA5` |
| Level 5: blue car / pickup / bush | `#B4D4E8` / `#A79484` / `#558F2E` |
| Vehicle shadow | `#18191D` |
| Header pill / text | `#312F30` / `#F3F2F2` |
| Back/Restart icon | `#CE93AB` |
| Power button active / inactive / inactive icon | `#FEBB28` / `#2E3237` / `#626A75` |
| Video badge | `#319D43` |
| Cover at full (over page) | `#503E58` (APK `#594064C5`) |
| NEXT LEVEL fill / shadow | `#FCCA43` / `#44281A` |
| Light streak | about `#E040A0` |

## 8. Key frames (`frames/110_UNBLOCKME/`)
`t001.928s_f00036_setup-medium`, `t002.425s_f00048_splash`, `t002.962s_f00060_board-initial-undo-inactive`, `t004.222s_f00090_board-after-first-move`, `t009.470s_f00216_slide-left-motion-streak`, `t012.086s_f00279_truck-slide-2cells`, `t013.177s_f00305_red-exit-start`, `t013.347s_f00309_red-exit-star-trail`, `t013.555s_f00314_nextlevel-streak-burst`, `t013.723s_f00318_nextlevel-letters-revealing`, `t013.889s_f00322_nextlevel-word-complete`, `t014.389s_f00334_nextlevel-cover-full`, `t014.522s_f00337_level5-swapped-under`, `t015.042s_f00350_level5-header-sparkle`, `t015.873s_f00370_nextlevel-fadeout`, `t016.127s_f00376_cover-fadeout`, `t017.125s_f00400_level5-board`. Detail crops: `detail_t14.841s_nextlevel-word-crop`, `detail_t04.222s_board-crop`, `detail_t04.222s_header-crop`, `detail_t04.222s_buttons-crop`, `detail_t02.962s_undo-inactive-crop`.

## 9. Current build delta
Compared with `Logs/setup-web-playtest/110_UNBLOCKME-gameplay.png` and `110_UNBLOCKME-setup-selected.png` (420x940, x1.714). Most visible first.

1. **Board and pieces.** Ours is a beige 6x6 grid panel with flat coloured numbered blocks ("5", "EXIT", "2", "3", "4", "6") and visible cell lines. Target: dark well `#1E2128` in a 12 px grey `#7E7A7E` frame, no grid lines, top-down **car and truck drawings** (red target truck, white cars, beige trucks) with drop shadows, and an exit gap with three chevrons on the right frame. Board size per level (5x6 at Level 4, 5x5 at Level 5).
2. **Page.** Ours is dark navy with a teal header strip; target flat `#262D26`, no header strip.
3. **Header.** Remove the "Escape" title, "EASY Level 1" subtitle, "?" button and the MOVES/GOAL cards. Add the dark pill (`#312F30`, "MEDIUM") over a large white "Level 4", white circular Back and Restart.
4. **Bottom controls.** Replace MOVE-/MOVE+/UNDO bars with two 100 px yellow circles: Undo bottom-left (inactive `#2E3237` until the first move) and Hint bottom-right with a green video badge (or a count badge while free hints remain). No labels.
5. **Input.** Ours uses select + MOVE buttons. Target: direct swipe/drag along the axis, ease-out snap about 0.25 s, motion streak.
6. **Completion.** Add the truck drive-off (0.29 s, star and smoke trail), then the shared NEXT LEVEL overlay (cover 0.9 s, streak + star burst, letter-by-letter word, 1.8 s hold, auto-advance, next level swapped in under the cover at +0.63 s, header sparkle).
7. **Setup.** Ours shows "EASY", a green PLAY and a different description ("Select a block, then move it forward or backward..."). Original description: "Slide the cars to clear a path and move the red car out of the board!"; rust-brown art band `#784431`.

## 10. Unknowns
- Hint behaviour and visuals (not used); Undo animation (not used).
- Whether a free hint count badge exists at level start for new players (here the video badge was already showing).
- Classic (block) style visuals (setting not shown).
- Exact easing curves; whether a drag can pass several cells by flinging; sound/haptics.
- What the "star" button on the setup screen does (favourite; inferred).
- Whether the praise word for Escape is always "NEXT LEVEL" or rotates (other games show CONGRATS!/AMAZING!/AWESOME!).
