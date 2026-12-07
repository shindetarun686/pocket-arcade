# 44_CONNECT4: 4 in a Row. Original recording spec

Source: `C:\Users\shind\Downloads\Screen_Recording_20261124_152114.mp4` (720x1612, variable frame rate, about 23.8 fps, 4019 frames, 168.9 s). 4 in a Row occupies 1.75-11.04 s.
Method: every frame decoded sequentially with OpenCV at its own timestamp (`CAP_PROP_POS_MSEC`). Positions come from colour masks; the falling disc is fitted per frame by matching the visible-row profile of a 38 px-radius disc seen through the board holes. Coordinates are frame pixels, origin top-left. Show-taps circles are ignored.
Evidence: `frames/44_CONNECT4/`. `44_CONNECT4_tSSS.SSSs_fNNNNN_*.png` are full-resolution frames; `anim_*` files are per-frame strips labelled with frame number and time; `*_compare_original-vs-ours.png` puts the original setup/gameplay next to our build.
Only a vs-Bot game on MEDIUM is shown: 3 bot moves and 2 player moves, then the player leaves with Back. **No win, loss, draw, line highlight or result screen is shown.**

## 1. Time ranges

| t (s) | Phase |
|---|---|
| 0.00-1.71 | Launcher (ignored) |
| 1.754 | Hard cut to the versus setup screen (fades in from about 1.75 to 1.90) |
| 1.90-3.00 | Setup: MEDIUM, "PLAY VS. BOT" / "PLAY VS. FRIEND". PLAY VS. BOT tapped at about 2.95 |
| 3.00-3.13 | Fade to white |
| 3.13-3.32 | White "OFFLINE GAMES / NO WIFI GAMES" splash |
| 3.34-3.42 | Splash cross-fades into the game (f78 shows a washed-out board) |
| 3.42-4.01 | **Neutral state**: slate background `#50596A`, empty board, no turn indicator (0.6 s) |
| 4.01-4.21 | Background blends to bot blue; "Bot thinking" pill fades in 4.10-4.25 |
| 4.387 | Bot disc 1 (blue) appears at the spawn point above column 0 and drops |
| 4.925 / 5.30 | Disc 1 impact / settled after bounce |
| 4.958 | Red preview disc appears above the centre column; pill fades out 5.00-5.12 |
| 5.12-5.335 | Background blends to coral; "Your turn" arc grows from the bottom |
| about 5.95-6.05 | Arc auto-fades 5.96-6.32; player taps column 3; red disc drops 6.10-6.63, settles about 6.97 |
| 6.87-7.05 | Background to blue; pill fades in 6.97-7.10 |
| 7.674 | Bot disc 2 (column 4); pill fades out 7.79-7.92 while the disc falls; impact 8.224 |
| 8.257 | Red preview reappears; background to coral 8.42-8.64; arc grows 8.46-8.59 |
| about 8.95 | Player taps column 3 again; disc lands on top of the first red disc (impact 9.508) |
| 9.72-9.89 | Background to blue; pill in 9.84-9.97 |
| 10.556 | Bot disc 3 (column 4) drops; pill fades out 10.67-10.79 |
| 10.92-11.04 | Player pressed Back: fade to white, then launcher |

## 2. Layout (frame f132, t 5.591 s, player's turn; f250 for bot's turn)

### Background (whole page, flat, no gradient)
| State | Hex |
|---|---|
| Neutral (before the first turn) | `#50596A` |
| Bot's turn | `#61ACD4` (range `#60ABD3`-`#62ADD5`) |
| Player's turn | `#F49778` (`#F29576`-`#F49778`) |

### Header
| Element | Box | Details |
|---|---|---|
| Back | 19-114, 112-207 (96 px circle, centre 67,159) | `#FFFFFF`; pink chevron `#CC89AB` (x 53-78, y 138-180) |
| Restart | 605-700, 112-207 (centre 652,159) | `#FFFFFF`; pink circular-arrow icon `#CC89AB` (x 621-678, y 133-185) |
| Title, score, difficulty | none | **There is no title, no score bar and no difficulty pill on the 4 in a Row screen** |

### "Bot thinking" pill (bot's turn only)
- Box x 78-641, y 225-339 (564x115), fully rounded ends (corner radius about 35 px).
- Fill `#3B6170` over the blue page (matches the board colour `#1E2730` at about 57% alpha).
- Text "Bot thinking", white `#FFFFFF`, heavy rounded sans, bbox x 182-537, y 267-326; cap height 40 px (font about 55 px). Centred at x 360, y about 295.

### Board (7 columns x 6 rows)
- Board slab: dark navy `#1E2730`, **full screen width** (it runs past both screen edges), top edge y 527, bottom edge y 1215 (688 px tall).
- Outline: black `#000000`, about 8 px (top 527-535, bottom 1207-1215). Top corners are rounded with a radius of about 55 px (dark starts at x 45 on y 528, x 19 on y 540, x 0 by y 575). The bottom corners are square / off-screen.
- A thin lighter inner line `#1C232D` runs just inside the top outline (y 536-542).
- Holes: diameter **77 px** grey `#545967` (`#545766`-`#565867`), each with a **black ring about 6-8 px** (outer diameter about 89).
- Hole centres x: **57, 158, 258.5, 359, 460, 561, 661** (pitch **100.7 px**). Hole centres y: **590, 692, 794, 895.5, 997.5, 1099.5** (pitch **101.9 px**).
- Board rows 1-6 hole y extents: 554-626, 656-728, 758-830, 860-931, 962-1033, 1064-1135.

### Discs
- Red (player) `#FC5F58` (range `#FD6059`-`#FE615A`). Blue (bot) `#00BFF3` (`#00C0F1`). Diameter 76-77 px (same as the hole); placed discs show the hole's black ring around them.
- The falling disc is drawn **behind the board slab**: while it falls it is only visible through the holes (frames f111, f152 look like a disc cut into slices).
- Preview / spawn disc: centre (359.5, 496) for the centre column, red fill x 322-397 with a **black outline about 12 px** (outer bbox 444-536 vertically). Its lower part is hidden behind the board top edge (visible fill y 458-526).
- The bot's disc spawns at the same height (cy 496) above its target column.

### "Your turn" arc (player's turn only)
- A circle centred at about (360, 1592), radius 282 (bbox x 78-641, top y 1310), mostly below the screen edge.
- White ring 13 px (y 1311-1323 at x 360). Fill `#E47E62` (darker coral; `#E57D60`-`#E77F62`).
- Text "Your turn", white, heavy rounded sans, bbox x 154-560, y 1492-1556. Cap height 57 px ("Y" 1496-1553), font about 80 px. Centred x 357.
- The arc has the same width as the "Bot thinking" pill (x 78-641).

### Bottom controls
None. No undo, hint, score or mode chips.

## 3. Interactions and animations

### 3.1 Entry
Setup fades to white (0.13 s), splash 0.19 s, then a 0.08-0.1 s fade from white into the game. The board is fully present on the first game frame (no board animation). A neutral slate background with no indicator is held for **0.6 s** before the first turn starts.

### 3.2 Turn change to the bot
- Background: linear RGB blend from the current colour to `#61ACD4` over **0.17-0.20 s** (coral to blue passes through grey `#A3A3AB` at the midpoint, f165/f233).
- "Bot thinking" pill: alpha fade-in over about 0.13-0.15 s, starting about 0.1 s after the background starts (6.97-7.10, 9.84-9.97). No scale.
- The "Your turn" arc has already faded out (section 3.5).

### 3.3 Bot thinking delay
From the pill being fully visible to the bot disc appearing: 0.14 s (first move, 4.25 to 4.387), **0.57 s** (7.10 to 7.674) and **0.59 s** (9.97 to 10.556). Use about 0.55-0.6 s (the first bot move was faster).

### 3.4 Disc drop (`anim_4.387-5.375s_bot-drop-bounce-col0.png`)
The disc appears instantly at full size at cy 496 (no fade or scale) and falls under constant acceleration behind the board.

Bot disc 1, column 0, measured centre y per frame:

| t (s) | 4.387 | 4.425 | 4.457 | 4.508 | 4.541 | 4.591 | 4.624 | 4.675 | 4.708 | 4.757 | 4.792 | 4.841 | 4.875 | 4.925 |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| cy | 496 | 504 | 519 | 540 | 567 | 601 | 641 | 688 | 741 | 833 | 867 | 978 | 1019 | 1091 |

- Quadratic fit: y = 491 + 241 t + 1706 t^2, i.e. **acceleration about 3400 px/s^2** with a small initial speed (about 240-340 px/s). The impact speed is about 2080 px/s. Fall to the bottom row (604 px) takes **0.53-0.55 s** (bot 1: 0.538, player 1: 0.526, bot 2: 0.550).
- **Bounce** after impact (bottom row, slot cy 1100): 1091 at impact, rises to **1048 (about 52 px, half a cell)** at +0.15 s, falls back to 1095 at +0.30 s, 1101 at +0.34 s and rests at 1100 by +0.38 s. Sequence: 1091, 1071, 1057, 1049, 1048, 1053, 1065, 1095, 1101, 1098, 1100.
- Second-row landing (player disc 2, slot cy 997.5): impact 993 at 9.508, bounce up to about 970 (about 27 px) at +0.12 s, back to 999 at +0.25 s, rest 998. The bounce seems to scale with fall distance (shorter fall, lower bounce).
- From the player's tap to the disc starting to move: about 0.1 s.

### 3.5 Turn change to the player
- The red preview disc appears **instantly** above the centre column (cy 496) about 0.03 s after the bot disc's impact (4.958, 8.257), before the bounce finishes.
- The pill fades out over about 0.12-0.15 s. On move 1 this happened after the impact (5.00-5.12); on moves 2 and 3 it happened about 0.12 s after the bot disc spawned (7.79-7.92 and 10.67-10.79), while the disc was still falling.
- Background: linear blend to `#F49778` over **0.17-0.22 s** (5.12-5.335; 8.42-8.64).
- "Your turn" arc (`anim_5.124-5.375s_your-turn-arc-grow.png`): it **grows** from a small circle at the bottom centre. Visible width per frame: 146 (5.175), 352 (5.222), 476 (5.263), 552 (5.303), 565 (5.335). That is about **0.2 s, ease-out**, scaling about the bottom-centre point. The fill colour fades in with it.
- The arc **auto-hides**: it stays fully visible for about **0.62 s** after it finishes growing, then fades out without scaling over about **0.35-0.4 s** (5.96-6.32; 9.22-9.60). The "Your turn" text disappears first, then the fill passes through a lighter tint (`#EFA48F`) before disappearing. Tic Tac Toe confirms this is a timer, not a reaction to the tap (the arc faded at 20.4-20.7 there with no tap until 22.2). The background stays coral until the player moves. The preview disc is the disc that drops.
- The preview disc did not move horizontally in this recording (the player tapped column 3, the centre column, both times). Whether it tracks the finger or jumps to the tapped column is not evidenced.

### 3.6 Exit
Back touched at 10.83 (touch circle over the chevron), while the bot disc was still falling; about 0.1 s later the screen fades to white over about 0.12 s, then the launcher. No confirmation dialog in 4 in a Row (Dots and Boxes does show one; see `57_DOTSBOXES.md`).

## 4. Full flow shown
1. Launcher, 4 in a Row card.
2. Versus setup screen (MEDIUM). PLAY VS. BOT.
3. White splash, game fades in, neutral slate state for 0.6 s.
4. Bot's turn (blue, pill) and the bot moves first. Then alternating turns: player red, bot blue.
5. Back to the launcher mid-game.

### Setup screen (shared versus layout, f60 at 2.593 s; same for Tic Tac Toe, Dots and Boxes, Reversi)
| Element | Box | Details |
|---|---|---|
| Art band | y 0-593 | Game poster art (dark teal board with discs) under a dark tint |
| Back | 20-114, 112-206 | White circle, pink chevron |
| Title "4 IN A ROW" | x 199-521, y 142-183 | White, heavy, cap 42 px |
| Description | y about 215-290 | "Connect 4 of the same colored discs in a row to win." white, 2 lines |
| Star button | 608-697, 480-570 | White circle, grey star |
| Face disc | 246-474, 492-721 (228 px) | White circle; orange face `#FDA805` (292-427, 539-674) for MEDIUM |
| "?" button | 542-649, 600-702 | `#905999` rounded square, white "?" |
| Difficulty word "MEDIUM" | x 204-515, y 802-856 | `#FDA706`, cap 55 px |
| Slider | track x 147-572, y 935-1068 (white rounded) | Orange fill `#FEA805` x 167-300, knob at centre, grey right part `#676968` (418-553). **3 positions** in the original |
| PLAY VS. BOT | 128-592, 1180-1322 (464x142) | `#FEA805`, robot icon, "PLAY VS." small + "BOT" large, white |
| PLAY VS. FRIEND | 127-592, 1381-1522 | `#915999`, person icon, "PLAY VS." + "FRIEND", white |
| Card / page | | Card `#FDDECA`, page `#FDF1E5` |

## 5. Colours

| Item | Hex |
|---|---|
| Page, neutral | `#50596A` |
| Page, bot's turn | `#61ACD4` |
| Page, player's turn | `#F49778` |
| Board slab | `#1E2730` |
| Board outline, hole ring, disc outline | `#000000` |
| Empty hole | `#545967` |
| Player disc (red) | `#FC5F58` |
| Bot disc (blue) | `#00BFF3` |
| "Bot thinking" pill | `#3B6170` (= `#1E2730` at about 57% over blue) |
| "Your turn" arc fill / ring | `#E47E62` / `#FFFFFF` |
| Header buttons / icons | `#FFFFFF` / `#CC89AB` |

## 6. Key frames (`frames/44_CONNECT4/`)
`t002.424s_f00056_setup-medium`, `t003.623s_f00085_neutral-start`, `t004.143s_f00097_bot-thinking-fadein`, `t004.303s_f00101_bot-turn-pill`, `t004.387s_f00103_bot-disc-spawn`, `t004.708s_f00111_disc-falling`, `t004.925s_f00116_disc-impact`, `t005.092s_f00120_bounce-peak`, `t005.175s_f00122_arc-rising`, `t005.335s_f00126_settled-bg-coral`, `t005.591s_f00132_your-turn-full`, `t006.165s_f00146_arc-fading`, `t006.424s_f00152_player-disc-falling`, `t006.971s_f00165_bg-transition-mid`, `t007.958s_f00189_bot-drop-2`, `t010.507s_f00250_last-state`. Strips: `anim_4.009-4.336s_bot-turn-bg-pill.png`, `anim_4.387-5.375s_bot-drop-bounce-col0.png`, `anim_5.124-5.375s_your-turn-arc-grow.png`. Comparison: `44_CONNECT4_compare_original-vs-ours.png`.

## 7. Current build delta
Compared with `Logs/setup-web-playtest/44_CONNECT4-gameplay.png` and `44_CONNECT4-setup-*.png` (420x940; x1.714 to 720 wide). Most visible first.

1. **Page colour and turn signalling.** Ours is a fixed dark navy page (`#111C2C`-`#183F6D` gradient). The original has **no fixed page colour**: slate `#50596A` before the first turn, blue `#61ACD4` on the bot's turn, coral `#F49778` on the player's turn, blended over 0.17-0.2 s on every turn change.
2. **Board.** Ours is a blue `#2850B4` rounded panel inset at x 26-693, y 465-1023 with darker blue holes `#1D3A82` and no outlines. Target: a dark `#1E2730` slab running past both screen edges, y 527-1215, rounded top corners (r about 55) with an 8 px black outline, grey holes `#545967` 77 px with black rings, hole pitch 100.7 x 101.9, first hole centre (57,590).
3. **HUD to remove.** Title "4 in a row", "VS COMPUTER · EASY", the YOU/DRAWS/CPU score cards, the "Your move" pill, the bottom chips (VS CPU / YOU: RED / CPU: EASY), UNDO and NEW GAME, and the "?" button are all absent in the original. Keep only the white Back (19-114, 112-207) and Restart (605-700) circles with `#CC89AB` icons.
4. **Turn indicators.** Add the "Bot thinking" pill (x 78-641, y 225-339, `#3B6170`, white 55 px text) on the bot's turn and the "Your turn" bottom arc (circle r 282 centred at 360,1592, fill `#E47E62`, 13 px white ring, white 80 px text at y 1492-1556) on the player's turn, with the timings in sections 3.2-3.5 (grow 0.2 s, hold 0.62 s, fade 0.35-0.4 s even if the player has not moved).
5. **Bot colour.** Ours uses yellow for the CPU. The original bot disc is cyan-blue `#00BFF3`; the player is red `#FC5F58`.
6. **Disc drop.** Spawn at cy 496 above the column (partly behind the board top), fall **behind** the board (visible through holes only), acceleration about 3400 px/s^2 (0.53-0.55 s for 6 rows), then a bounce of about half a cell (52 px for the bottom row) settling in 0.38 s.
7. **Preview disc.** On the player's turn a red preview disc with a 12 px black outline sits above the centre column (cy 496), appearing instantly when the bot disc lands.
8. **Neutral start.** Hold an empty board on the slate page for 0.6 s before the first turn; bot thinking time about 0.55-0.6 s.
9. **Setup screen.** Ours shows a single green PLAY with CPU / 2 PLAYERS toggles and a gear. The original has two large buttons, orange "PLAY VS. BOT" (128-592, 1180-1322, `#FEA805`) and purple "PLAY VS. FRIEND" (127-592, 1381-1522, `#915999`), a "?" button at 542-649, 600-702, and a star button. Our tier titles/colours follow the approved four-tier scheme; keep them, but use the two play buttons.
10. **Who starts.** In this recording the bot moved first after the neutral pause (the player selected PLAY VS. BOT). Ours starts with "Your move". Confirm the rule before changing it (it may alternate per game).

## 8. Unknowns
- Win/loss/draw presentation (line highlight, result screen, score), and what Restart does: none is shown.
- Whether the preview disc follows the finger or snaps to the tapped column; whether input is accepted during a drop.
- PLAY VS. FRIEND colours and indicators (two-player turn labels).
- Who starts each game (bot started here) and whether the bot's first move delay is shorter by design (0.14 s vs 0.57 s).
- Sound and haptics. Exact easing curves (sampled at about 24 fps).
