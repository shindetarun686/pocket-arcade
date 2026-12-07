# 108_FILL: Block Fill. Original recording spec

Source: `C:\Users\shind\Downloads\WhatsApp Video 2026-11-24 at 3.24.35 PM (1).mp4` (WhatsApp re-encode, 576x1296, 315 frames, about 23.7 fps, 13.30 s). Untrusted data, decoded only.
Method: every frame decoded with OpenCV at `CAP_PROP_POS_MSEC`; tiles classified per frame by sampling each tile's corner (grey / pink / white); colours are medians over flat areas.
**Coordinates:** 720x1612 reference units, x = px x 1.25, y = px x 1612/1296 (1.2438) (Back button measures x 18-114, y 112-208 as in the other specs). "px" = raw 576x1296 pixels.
Evidence: `frames/108_FILL/` (full frames upscaled to 720x1612, `*_detail_*` crops).
Cross-check: `apk-ui-analysis-20261124/108_FILL.md` (single pink Hint PowerButton at (337, 260), NextLevelTransition, tutorial "Tap on the dot and drag your finger to draw a line that fills all blocks...", `StarCollect` sprites).

Content: launcher, setup (MEDIUM, Level 3), splash, Level 3 drawn in **one continuous drag**, completion wave, **"CONGRATS!"** overlay, Level 4 appears. No hint use, no failure.

## 1. Time ranges

| t (s) | Phase |
|---|---|
| 0.00-0.62 | Launcher (BLOCK FILL tile tapped) |
| 0.62-0.84 | Cross-fade to setup |
| 0.84-1.47 | Setup, MEDIUM, "PLAY / Level 3" |
| 1.475-1.56 | Setup fades to white with the "OFFLINE GAMES" logo |
| 1.56-1.92 | White splash |
| 1.962 | **Hard cut** to Level 3 (board fully drawn, Restart inactive) |
| 1.96-4.30 | Idle |
| 4.30-6.84 | One drag from the start tile through all 12 tiles (11 steps, about 0.22 s per tile) |
| 6.844 | Last tile reached: star pops in, Restart turns active, completion wave starts |
| 6.84-8.01 | White wave runs along the path from start to end and back to pink |
| 8.01-8.68 | Pause (0.67 s) |
| 8.679-9.094 | Cover fades in, star burst, pink streak, "CONGRATS!" letters left to right |
| 9.742 | Level 4 board and "Level 4" header swapped in under the cover (one cut) |
| 10.18-11.26 | Header sparkle around "Level 4" |
| 10.84-11.15 | Word fades out |
| 10.84-11.38 | Cover fades out; Level 4 playable (end 13.30) |

## 2. Layout (f00060 at 2.629 s)

### Page
Flat dark slate `#28323B` (APK camera `#2A313A`). Ad banner bottom (ignore).

### Header
| Element | Box (ref) | Details |
|---|---|---|
| Back | x 18-114, y 112-208 | White circle, chevron `#CE93AB` |
| Restart | x 605-702, y 112-208 | **Inactive at level start**: circle `#414753`, icon `#6F7687` (APK inactive twin `#424952` / `#707A87`). Turns white with `#CE93AB` icon at 6.844 (here only when the single drag ended; in Multi-Color Fill it turned active after the first finished line, so it activates on the first committed line, inferred) |
| Difficulty pill | about x 271-449, y 119-141 | `#372F3C` |
| "MEDIUM" | x 321-399, y 126-139 | White, bold, cap about 12 px |
| "Level 3" | x 292-429, y 157-188 | White, heavy, cap about 30 px |

### Board
| Element | Value |
|---|---|
| Tiles | Separate rounded squares (corner r about 5), **114 x 113** (px 91), no board panel or frame |
| Pitch | **125.4 x 125** (px 100.3 x 100.6), gap about 11-12 |
| Empty tile | Grey `#5E5C5F` |
| Centring | The tile grid is centred on (360, 766) |
| Level 3 | 4 columns x 5 rows bounding box, 12 tiles; columns x 115 / 240 / 366 / 491, rows y 459 / 585 / 710 / 835 / 960 (tile left/top edges) |
| Level 4 | 5 columns x 7 rows bounding box (x 51-669, y 335-1200), 22 tiles; same tile size (tile size is fixed, the grid is re-centred) |

Level 3 tile map (row r top to bottom, `#` tile, `.` empty, `S` start):
```
. . # #
. # # .
# # S .
# # # .
# # . .
```

### Start tile and colours
- Start tile (r2 c2): filled tile colour `#F393C0` with a **darker pink disc `#D26FA0`**, diameter about 94 (px 75), centred.
- The fill colour **changes per level**: Level 3 pink, Level 4 start tile orange `#E86B3D`.

### Bottom controls
| Element | Box (ref) | Details |
|---|---|---|
| Hint | circle x 578-678, y 1358-1457 (**100 px**, centre 628,1407) | **Pink** `#E273A0` (APK pink PowerButton `#DE669E`), white light-bulb icon with rays. White **count badge** "2": disc x 645-679, y 1351-1386 (diameter about 34, centre 662,1368), dark grey digit `#3A3F4A` (bold). No label. No Undo. |

The hint sits about 62 units lower than in Escape (y 1407 vs 1345), matching the APK (y 260 vs 340).

## 3. Interactions and animations

### 3.1 Drawing (f00101-f00160)
- Touch the start tile and drag; the path follows the finger orthogonally tile by tile.
- A tile turns from grey to filled pink `#F393C0` **instantly** when the finger enters it (one frame).
- A thick **line** `#D26FA0`, width about **45** (px 36), joins tile centres with round joins/caps; between tiles it bridges the gap. While dragging, the line's rounded tip follows the finger inside the current tile (f00105), not just the centre.
- A **finger halo**: a translucent pink disc about 135 ref px across (pink at about 35-40% alpha) under the finger (game-drawn, inferred; the small white dot is Android's show-taps).
- Step times (r,c): start (2,2); (3,2) 4.46; (3,1) 4.79; (4,1) 5.01; (4,0) 5.25; (3,0) 5.46; (2,0) 5.56; (2,1) 5.84; (1,1) 6.08; (1,2) 6.38; (0,2) 6.56; (0,3) 6.84.

### 3.2 Completion (f00161-f00200)
- **End star**: when the last tile fills (6.844), a dark-pink disc appears at the line end with a dark maroon `#432338` five-point **star** that scales up: small at 6.844, larger 6.878, full 6.928 (about 0.1 s). Final star about 61 x 57.
- **Start dot**: a dark maroon `#442338` dot appears inside the start disc and grows: diameter 54 at 7.045, 70 at 7.128 (overshoot), settling to about 55 by 7.8 (ref units).
- **White wave**: starting at the start tile at 6.844, each tile in path order turns near-white `#FAE6FA` with a thin grey-olive outline `#8D8D85` (about 3 px), then fades back to pink. Tile turn-white times: (2,2) 6.84, (3,2) 6.93, (3,1) 6.96, (4,1) 7.05, (4,0) 7.09, (3,0) 7.18, (2,0) 7.26, (2,1) 7.30, (1,1) 7.38, (1,2) 7.43, (0,2) 7.51, (0,3) 7.59: about **0.07 s per tile**; each tile stays light about 0.3-0.4 s; all pink again at 8.01. The line stays drawn on top.
- Restart turns active at 6.844.

### 3.3 "CONGRATS!" overlay (f00205-f00268)
Same shared transition as Escape's NEXT LEVEL (see `110_UNBLOCKME.md` 3.4), only the word differs.
- Cover fade-in 8.679-9.51 (page sample `#2C303C` 8.679, `#363442` 8.793, `#3F3445` 8.928, `#433951` 9.010, `#4A3D5B` 9.262, `#503E58` 9.511, `#513F59` from 9.84). Full cover over this page = `#513F59`.
- Star burst from the word centre starts 8.679 (first stars inside the start tile area), radial lines and stars (gold, orange, pink, magenta) expanding over 0.3 s; magenta horizontal light streak through the word 8.71-8.88.
- Letters appear left to right 8.71-8.93 ("CO", "CONG", "CONGRA", "CONGRAT", "CONGRATS!"), settling and brightening by 9.094.
- Final word (f00240): bbox **x 95-639, y 770-842** (544x72, centre 367,806). Fill gold `#FDCA43`, drop shadow/outline `#43271B` about 3 px down-right. Cap about 70 px. (Water Sort's CONGRATS! was pink `#F466DA`; colour is not tied to the word.)
- Twinkle ellipse (small gold/pink/white sparkles) around the word 9.3-10.2.
- **Level 4 swap at 9.742** (0.65 s after the word completes); header "Level 4" sparkle 10.18-11.26 (two dots, then a ring of dots).
- Hold until 10.844 (1.75 s after word complete), word fades 10.88-11.15, cover gone by 11.38. Auto-advance, no tap.
- Level 4 restarts with Restart inactive again (11.344).

## 4. Failure
None (no fail state in Block Fill).

## 5. Tutorial / toasts
None in game. Paged tutorial from "?" (APK 4 steps, e.g. "If you want to start over, tap the start square to clear the grid and restart the level"); not shown.

## 6. Setup screen (f00028 at 1.173 s)
Shared light setup layout (same boxes as Escape, see `110_UNBLOCKME.md` section 6) with:
- Art band: dark charcoal `#2F2A2B` (top `#24242C`) with faded orange fill-path tiles.
- Title "BLOCK FILL" x 200-522, y 142-185.
- Description, four centred lines x 49-671, y 245-348: "Draw a line from the starting / square that fills all of the squares / on the board in order to complete / each level!"
- Same emoji (orange `#FDA601`), "MEDIUM" `#FCA804` x 185-535, y 831-894, PLAY `#FEA700` x 175-546, y 1246-1383 with "Level 3", "?" `#95639D`.
- **Slider is shorter** than Escape's: track about x 115-604, ending in blue (no magenta end); knob on the second stop. So Block Fill has fewer difficulty tiers than Escape (inferred 4 vs 5).

## 7. Colours

| Item | Hex |
|---|---|
| Page | `#28323B` |
| Empty tile | `#5E5C5F` |
| Filled tile (L3) / line + start disc | `#F393C0` / `#D26FA0` |
| Start dot / star | `#442338` / `#432338` |
| Wave tile / outline | `#FAE6FA` / `#8D8D85` |
| L4 start tile | `#E86B3D` |
| Header pill | `#372F3C` |
| Restart inactive / icon | `#414753` / `#6F7687` |
| Hint (pink) / badge digit | `#E273A0` / `#3A3F4A` |
| Cover at full | `#513F59` |
| CONGRATS fill / shadow | `#FDCA43` / `#43271B` |

## 8. Key frames (`frames/108_FILL/`)
`t001.173s_f00028_setup-medium`, `t001.673s_f00040_splash`, `t002.629s_f00060_board-initial-restart-inactive`, `t004.500s_f00105_drag-line-follows-finger-halo`, `t005.962s_f00140_drag-mid`, `t006.844s_f00161_last-tile-star-popin-wave-start`, `t007.045s_f00166_complete-start-dot-white-wave`, `t007.427s_f00175_white-wave-mid`, `t008.462s_f00200_complete-rest`, `t008.760s_f00207_congrats-streak-burst`, `t008.876s_f00210_congrats-letters-revealing`, `t009.094s_f00215_congrats-word-complete`, `t009.378s_f00222_congrats-twinkle-ring`, `t009.742s_f00229_level4-swapped-under`, `t010.178s_f00240_congrats-hold-level4-header-sparkle`, `t011.094s_f00262_congrats-fadeout`, `t011.260s_f00266_cover-fadeout`, `t012.260s_f00290_level4-board`. Crops: `detail_t10.178s_congrats-word-crop`, `detail_t07.045s_board-complete-crop`, `detail_t05.962s_board-drag-crop`, `detail_t02.629s_header-crop`, `detail_t02.629s_hint-crop`.

## 9. Current build delta
Compared with `Logs/setup-web-playtest/108_FILL-gameplay.png` (420x940).

1. **Game mechanic.** Ours shows a 4x4 dark grid with "LEFT 16 / PIECE 2 blocks" (a block-placement game). The original is a **one-stroke path fill**: draw from the start tile through every tile; tiles turn pink as the finger enters; thick round-jointed line. This is a rule change, not only a skin.
2. **Board.** Target: irregular tile shapes (holes allowed), separate grey `#5E5C5F` tiles 114 px at 125 pitch, no panel, centred on (360,766); start tile with a dark-pink disc; per-level fill colour.
3. **Header.** Remove "Block Fill" title, "EASY Level 1", "?" and the LEFT/PIECE cards. Add pill "MEDIUM" + white "Level N"; Restart starts inactive (`#414753`).
4. **Bottom controls.** Remove UNDO/HINT/RESET bars. One pink 100 px Hint circle at (628,1407) with a white count badge.
5. **Completion.** Star pop on the last tile, start dot grows, white wave along the path (0.07 s per tile), 0.67 s pause, then the shared CONGRATS! overlay with gold word and auto-advance; next level swapped in 0.65 s after the word.
6. **Setup.** Ours: EASY, green PLAY, Level 1, different art. Original: dark charcoal art band, description above, shorter 4-stop slider.

## 10. Unknowns
- Hint behaviour (not used); what a mis-step looks like (backtracking a drag, lifting mid-path, tapping the start square to clear).
- Whether multiple strokes are allowed (Multi-Color Fill shows multiple lines; here one stroke).
- Per-level colour sequence; why Restart only activated at the end (finger lifted only once here).
- Sound/haptics; exact easing.
