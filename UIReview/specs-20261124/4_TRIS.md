# 4_TRIS: Tic Tac Toe. Original recording spec

Source: `C:\Users\shind\Downloads\Screen_Recording_20261124_152114.mp4` (720x1612, variable frame rate, about 23.8 fps). Tic Tac Toe occupies 12.25-26.30 s.
Method: every frame decoded sequentially with OpenCV at its own timestamp. Marks are measured per cell with colour masks (bbox, centre, pixel count); background, "Bot thinking" pill and "Your turn" arc are sampled per frame. Coordinates are frame pixels. Show-taps circles (about 42 px, visible about 0.08 s before each player mark) are ignored.
Evidence: `frames/4_TRIS/` (full frames `4_TRIS_tSSS.SSSs_fNNNNN_*.png`, strips `anim_*`, comparison `4_TRIS_compare_original-vs-ours.png`).
One vs-Bot game on MEDIUM. The player (red X) moves first. The game ends in a **draw** (board full, no line). It shares the versus system with 4 in a Row (`44_CONNECT4.md`): same page colours, pill and arc.

## 1. Time ranges

| t (s) | Phase |
|---|---|
| 12.25 | Hard cut to the versus setup screen (fades in about 0.15 s) |
| 12.4-13.04 | Setup, MEDIUM. PLAY VS. BOT tapped |
| 13.05-13.21 | Fade to white; white "OFFLINE GAMES" splash about 13.21-13.39 |
| 13.39-13.47 | Splash cross-fades into the game |
| 13.47-13.92 | **Neutral**: page `#414A53`, empty grid, score bar (0.45 s) |
| 13.92-14.42 | Page blends to coral (0.5 s); "Your turn" arc grows 13.92-14.10 |
| 14.183 | X at r2c1 (tap at about 14.10) |
| 14.50-14.81 | Page to blue, pill fades in 14.67-14.81, arc fades 14.75-15.14 |
| 15.308 | O at r1c1 (centre); pill fades out 15.47-15.51 |
| 15.60-15.98 | Page to coral, arc grows 15.64-15.81 |
| 16.045 | X at r0c2 |
| 16.39-16.64 | Page to blue + pill |
| 17.138 | O at r2c0 |
| 17.47-17.76 | Page to coral, arc 17.47-17.64 |
| 18.180 | X at r2c2 |
| 18.50-18.80 | Page to blue + pill |
| 19.220 | O at r1c2 |
| 19.55-19.89 | Page to coral, arc; arc auto-fades 20.4-20.72 (no move yet) |
| 22.253 | X at r1c0 (player waited about 2.4 s) |
| 22.55-22.84 | Page to blue + pill |
| 23.300 | O at r0c0 |
| 23.63-23.97 | Page to coral, arc; arc fades 24.5-24.79 |
| 24.790 | X at r0c1: board full, draw |
| 25.30-25.96 | All marks shrink (draw) |
| 25.81 | Back tapped during the shrink |
| 25.92-26.05 | Fade to white, splash, launcher at 26.30 |

## 2. Layout (frames f437 at 18.388 s; f325 neutral; f354 bot's turn)

### Background
Same three states as 4 in a Row, but the neutral colour differs:

| State | Hex |
|---|---|
| Neutral (before the first turn) | `#414A53` |
| Bot's turn | `#61ACD4` |
| Player's turn | `#F49778` |

### Header
| Element | Box | Details |
|---|---|---|
| Back | 18-115, 110-208 (97 px circle, centre 67,159) | `#FFFFFF`, chevron `#CC89AB` |
| Restart | **none** | There is no restart button in Tic Tac Toe |
| Score bar | x 164-555, y 124-203 (392x80), rounded corners (r about 14) | A tab rises from the centre top: x 284-435, y 113-124 (11 px), rounded top corners |
| Score bar fill | | Translucent dark plum: about `#482E37` at 78% alpha. Measured `#694547` on coral, `#4D4A57` on blue, `#46343D` on neutral |
| "MEDIUM" | x 329-390, y 125-135 | Light grey `#DBCACB` (`#C4B2B6` on coral, blend), bold, cap 11 px (font about 15 px), centred in the tab |
| "YOU" | x 230-273, y 136-152 | Red `#F6605B`, bold, cap 16 px |
| Player score "0" | x 242-262, y 164-189 | Red, heavy, cap 26 px (font about 36 px), centre x 252 |
| "VS" | x 338-380, y 160-184 | White, heavy, cap 24 px, centre x 359 |
| "BOT" | x 448-488, y 136-152 | Blue `#08BCED`, bold, cap 16 px |
| Bot score "0" | x 458-477, y 164-189 | Blue, centre x 468 |

### "Bot thinking" pill and "Your turn" arc
Identical to 4 in a Row: pill x 78-641, y 225-339, `#3B6170`, white text bbox 182-537 x 267-326 (cap 40-42 px); arc circle centre (360,1592) r 282 (bbox 78-641, top 1310), white ring 13 px, fill `#E47C5F`, "Your turn" white x 154-560, y 1492-1556.

### Grid (no board plate)
- Four black `#000000` bars, **25 px** thick, square ends, drawn directly on the page.
- Vertical bars: x 267-291 and x 428-452, from y 574 to 1037.
- Horizontal bars: y 713-737 and y 874-898, from x 128 to 591.
- Overall grid square: x 128-591, y 574-1037 (464x464). Cells: x 128-266 / 292-427 / 453-591; y 574-712 / 738-873 / 899-1037. **Cell pitch 161 px**.
- Cell centres: x **198, 359.5, 520**; y **644, 805.5, 966**.

### Marks
- **X (player)**: red `#FC5F58` arms with a black outline about 9-10 px; bbox **114x114**, centred in the cell. Arms are about 26 px wide with square ends.
- **O (bot)**: rings, outer diameter **118-119 px**: black outer ring 14 px, blue `#01ADF5` ring 16 px, black inner ring 14 px, open centre about 28 px showing the page colour.

### Bottom controls
None (no undo, hint, new game).

## 3. Interactions and animations

### 3.1 Entry and first turn
- Game appears from the white splash with the grid and score bar already drawn; neutral page for 0.45 s.
- First turn (player): the page blends neutral to coral over **0.5 s** (13.92-14.42; slower than later turn changes), and the arc grows over 0.18 s (width 44, 212, 352, 524, 564 at 13.92, 13.97, 14.01, 14.06, 14.10).

### 3.2 Player mark (`anim_14.097-14.388s_x-popin.png`)
- The X appears about **0.08 s after the touch** and scales up from the cell centre with no overshoot: size 58, 72, 80, 108, 114 at 14.183, 14.225, 14.249, 14.292, 14.340. About **0.16 s**, roughly linear.
- Later X's: 78, 89, 99, 114 (16.045-16.179); 59, 81, 99, 114 (18.180-18.306).

### 3.3 Turn change to the bot
- About 0.3 s after the X appears, the page blends to blue over 0.25-0.3 s (16.39-16.64; 18.50-18.80; 22.55-22.84). The pill fades in during the second half of the blend (about 0.15 s).
- If the arc is still up it fades together with the blend (18.34-18.72: the text disappears first, then ring and fill).

### 3.4 Bot thinking and bot mark (`anim_15.264-15.472s_o-popin.png`)
- Delay from pill fully visible to the O appearing: 0.50 s (14.81 to 15.308), 0.50 s (16.64 to 17.138), 0.42 s (18.80 to 19.220), 0.46 s (22.84 to 23.300). Use **0.45-0.5 s**.
- The O scales up: 60, 75, 111, 119 at 15.308, 15.344, 15.390, 15.422 (**about 0.11-0.12 s**, no overshoot). 74, 94, 117, 118 (17.138-17.255).
- The pill fades out about 0.16-0.2 s after the O appears (over about 0.05-0.1 s), then the page blends to coral over 0.3-0.35 s while the arc grows (0.17 s, widths 88, 212, 418, 522, 564).

### 3.5 "Your turn" arc timer
The arc holds for about **0.55-0.62 s** after growing, then fades over about 0.3-0.4 s **even if the player has not moved** (19.89 full, faded 20.4-20.72, X only at 22.25). The page stays coral until the player moves.

### 3.6 Draw (`anim_24.922-26.004s_draw-shrink.png`)
- The last X finishes popping in at 24.922. About 0.38 s later (25.30) every mark starts shrinking in place, roughly linearly: O 118 to 114, 110, 105, 101, 94, 90, 85, 81, 75, 71, 66, 62, 55, 51, 47, 43, 37 between 25.30 and 25.96 (**about 0.66 s**, down to about 30%). The last X placed (r0c1) is at about half the size of the others throughout (56 at 25.30, 18 at 25.96).
- The grid lines do not change. The score bar did not change (no draw counter). No text such as "Draw" appears.
- The user pressed Back at 25.81 (touch circle over the chevron), during the shrink. The screen fades to white from 25.92 (about 0.1 s after the touch, 0.12 s fade) and the launcher appears at 26.30. What would follow the shrink without Back is not shown.

## 4. Full flow shown
Launcher, versus setup (MEDIUM), PLAY VS. BOT, white splash, neutral 0.45 s, player first (X), alternating with the bot (O), board full (draw), marks shrink, launcher.

Setup screen (f301, 12.67 s): the shared versus layout described in `44_CONNECT4.md` section 4. Differences: the art band is bright teal (`#0B80A1`, darker `#175264` near the bottom) with a large faint grid, X and O; the title is "TIC TAC TOE"; the description is two separate centred lines "Red is cross, blue is circle!" and "Get three in a row to win!".

## 5. Colours

| Item | Hex |
|---|---|
| Page neutral / bot / player | `#414A53` / `#61ACD4` / `#F49778` |
| Grid bars | `#000000` |
| X fill / outline | `#FC5F58` / `#000000` |
| O ring / outline | `#01ADF5` / `#000000` |
| Score bar | `#482E37` at about 78% (e.g. `#694547` on coral) |
| "YOU" + score | `#F6605B` |
| "BOT" + score | `#08BCED` |
| "VS" | `#FFFFFF` |
| "MEDIUM" | `#DBCACB` |
| Pill | `#3B6170` |
| Arc fill / ring | `#E47C5F` / `#FFFFFF` |

## 6. Key frames (`frames/4_TRIS/`)
`t012.722s_f00301_setup-medium`, `t013.722s_f00325_neutral-start`, `t014.183s_f00336_first-x-turn-coral`, `t014.588s_f00346_bg-to-blue-pill-fadein`, `t014.921s_f00354_bot-thinking`, `t015.344s_f00364_o-popin`, `t015.669s_f00372_arc-rising`, `t015.805s_f00375_arc-full`, `t016.045s_f00381_x-popin`, `t016.472s_f00391_bg-transition-mid`, `t017.172s_f00408_o-popin-2`, `t018.388s_f00437_arc-fading`, `t024.922s_f00594_board-full-draw`, `t025.302s_f00603_draw-last-mark-50pct`, `t025.584s_f00610_draw-shrink`, `t025.883s_f00617_draw-shrink-late`. Strips: `anim_13.838-14.421s_first-turn-arc.png`, `anim_14.097-14.388s_x-popin.png`, `anim_15.264-15.472s_o-popin.png`, `anim_24.922-26.004s_draw-shrink.png`.

## 7. Current build delta
Compared with `Logs/setup-web-playtest/4_TRIS-gameplay.png` and `4_TRIS-setup-*.png` (420x940, x1.714). Most visible first.

1. **Board.** Ours is a white rounded panel (about x 26-693, y 457-1100 at 720 scale) with nine raised light-grey tiles. The original has **no panel or tiles**: four black 25 px bars on the page (grid x 128-591, y 574-1037, cell pitch 161).
2. **Page colour.** Ours is a dark purple/navy page (`#1A192A`-`#25233C`) with a purple header strip `#403065`. Target: `#414A53` neutral, then coral `#F49778` (player) / blue `#61ACD4` (bot), blended on every turn change.
3. **Header.** Remove the title "Tic Tac Toe", "VS COMPUTER · EASY", Restart and "?" buttons, the YOU/DRAWS/CPU cards and the "Your move" pill. Add the single translucent score bar (x 164-555, y 124-203, centre tab with "MEDIUM", red "YOU 0", white "VS", blue "BOT 0"). There is no draws counter.
4. **Bottom chips and buttons.** Remove VS CPU / YOU: X / CPU: EASY, UNDO and NEW GAME.
5. **Turn indicators.** Add the shared "Bot thinking" pill and the "Your turn" arc with its 0.6 s auto-hide (sections 3.3-3.5).
6. **Marks.** X: red `#FC5F58` with a 9-10 px black outline, 114 px; O: black/blue/black rings, 118 px, with an open centre. They pop in by scaling (X 0.16 s, O 0.11 s) with no overshoot.
7. **Timing.** Bot delay 0.45-0.5 s after the pill appears; turn-change blend 0.25-0.35 s; first-turn blend 0.5 s after a 0.45 s neutral pause.
8. **Draw ending.** All marks shrink to about 30% over 0.66 s, starting 0.38 s after the last mark. No "Draw" text and no score change was shown.
9. **Setup.** Same as 4 in a Row: replace PLAY + CPU/2 PLAYERS toggles with "PLAY VS. BOT" (orange) and "PLAY VS. FRIEND" (purple). The original description is "Red is cross, blue is circle!" / "Get three in a row to win!". The original art band is bright teal `#0B80A1`; ours is dark navy.

## 8. Unknowns
- Win and loss presentation (winning line, score increment, praise), and what follows the draw shrink (probably a new round; the user pressed Back at 25.81 before it finished).
- Why the last X is drawn at half size during the shrink (possibly it starts shrinking first).
- Who starts the next round, and the 2-player (friend) indicators.
- Sound and haptics; exact easing curves.
