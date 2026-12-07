# 57_DOTSBOXES: Dots and Boxes. Original recording spec

Source: `C:\Users\shind\Downloads\Screen_Recording_20261124_152114.mp4` (720x1612, variable frame rate, about 23.8 fps). Dots and Boxes occupies about 81.9-99.96 s (setup to 82.75, game 82.97-99.83).
Method: every frame decoded sequentially with OpenCV at its own timestamp. Each of the 60 line slots is sampled per frame along its axis and classified red / blue / grey with colour masks (extent in px); each box interior is masked for red/blue fill; page colour, "Bot thinking" pill and "Your turn" arc are sampled per frame. Coordinates are frame pixels. Show-taps circles are ignored.
Evidence: `frames/57_DOTSBOXES/` (full frames `57_DOTSBOXES_tSSS.SSSs_fNNNNN_*.png`, strips `anim_*`, comparison `57_DOTSBOXES_compare_original-vs-ours.png`).
One vs-Bot game on MEDIUM: 9 lines drawn (player 5, bot 4), the player completes one box and gets an extra turn, then presses Back, sees an "Are you sure?" dialog and chooses YES. **No end of game, win/loss or result screen is shown.** Shares the versus system with 4 in a Row / Tic Tac Toe (`44_CONNECT4.md`, `4_TRIS.md`): same score bar, pill and arc, but **slower page blends (0.5 s)** and a lavender neutral colour.

## 1. Time ranges

| t (s) | Phase |
|---|---|
| about 81.9-82.75 | Versus setup (MEDIUM), PLAY VS. BOT |
| 82.75-82.97 | Fade to white / splash |
| 82.97-83.50 | **Neutral**: page lavender `#E1D2FD` (0.5 s) |
| 83.50-84.00 | Page blends to coral (0.5 s); "Your turn" arc grows 83.70-83.97 |
| 84.223 | Player line V23 (vertical, row 2, column 3) appears, grows 0.12 s |
| 84.59-85.09 | Page blends to blue (0.5 s); pill fades in 84.64-84.80 |
| 85.64-85.89 | Pill fades out (starts 0.08 s before the bot line) |
| 85.721 | Bot line H32 (blue); the previous red line turns grey the same frame |
| 86.14-86.64 | Page to coral (0.5 s), arc grows 86.14-86.31; arc auto-hides at 87.26 |
| 87.390 | Player H12 |
| 87.80-88.33 | Page to blue + pill |
| 88.920 | Bot H22 |
| 89.34-89.84 | Page to coral + arc; arc hides 90.47 |
| 90.585-90.626 | Player taps V22; score YOU 0 to 1 on the tap frame; red line grows |
| 90.803-90.970 | Box (2,2) fills red (grows from the centre) |
| 90.97-92.67 | **Extra turn**: page stays coral, no new arc, no pill |
| 92.672 | Player H24 |
| 93.14-93.59 | Page to blue + pill; bot V31 at 94.218 |
| 94.64-95.09 | Page to coral + arc; player H04 at 95.456 |
| 95.89-96.39 | Page to blue + pill; bot V04 at 96.968 |
| 97.39-97.59 | Page to coral, arc rising |
| 97.59-97.72 | Back pressed: quit dialog fades in (0.13 s) |
| 97.72-99.80 | "Are you sure?" dialog held |
| about 99.80 | YES tapped; 99.83-99.96 fade to white, launcher at 100.22 |

## 2. Layout (frame f2185, t 91.637 s, player's extra turn)

### Background
| State | Hex |
|---|---|
| Neutral (before the first turn) | `#E1D2FD` (lavender) |
| Bot's turn | `#61ACD4` |
| Player's turn | `#F49778` |

### Header
Same as Tic Tac Toe: white Back circle 19-115, 112-207 (`#CC89AB` chevron), **no restart**, and the translucent score bar x 161-559, y 113-203 (with the centre tab rising to y 113), fill `#6A4545` on coral (`#482E37` at about 78%). "MEDIUM" in the tab; red `#F6605B` "YOU" + score (x 163-273, y 130-188); white "VS"; blue `#08BCED` "BOT" + score (x 448-488). No title, no "?".

### Board panel
- Full-width translucent white band, x 0-719, **y 389-1223** (835 px), square corners. Colour is white at about 88% over the page: `#FCEFE9` on coral, `#FAF8FB` on lavender, `#EDF0FC` on blue.
- **6x6 dots / 5x5 boxes.** Black `#000000` dots, **41 px diameter**. Dot centres x **37, 166, 295, 424, 553, 682**; y **483, 612, 741, 869, 998, 1127** (pitch **129 px**). The outer dots are only 17 px from the screen edges.
- Empty line slots: white `#FFFFFF` bars about **21 px** thick on the dot axes (e.g. y 474-495 for row 0), drawn between all neighbouring dots.
- Drawn lines: **20 px** thick, filling the slot between the dots (85 px long between dot edges). The **most recent** line is in the mover's colour (player `#FE7271`, bot `#0ECEFC`); every older line is dark grey `#434142`.
- Completed box: fill `#FC5F58` (player) covering the whole cell between the lines. Bot box colour not observed (*inferred* blue `#0FCEFC`-ish).

### Turn indicators
Same as 4 in a Row: "Bot thinking" pill x 78-641, y 225-339 `#3B6170`, white text; "Your turn" arc (circle r 282 centred 360,1592, top y 1310, white 13 px ring, fill `#E47C5F`, white text y 1492-1556). Here the arc overlaps nothing (the panel ends at y 1223).

### Bottom controls
None.

## 3. Interactions and animations

### 3.1 Line draw (`anim_84.180-84.372s_line-grow.png`)
- The line appears about 0.04 s after the tap and **grows from its midpoint outwards**: length 37, 72, 80, 85 px at 84.223, 84.265, 84.289, 84.339 (**about 0.12 s, ease-out**). Bot lines identical (H32: 28, 55, 80, 85 px over 85.721-85.838).
- When a new line is placed, the previous coloured line switches to grey `#434142` **instantly** on the same frame (85.721, 87.390, 90.585).

### 3.2 Box completion (`anim_90.585-91.010s_box-complete.png`)
- The score digit changes **on the tap frame** (90.585), before the line has even drawn.
- The line grows as usual (90.626-90.717). About 0.09 s later a red square appears at the box centre (90.803, about 12 px) and scales up: 12, 40, 66, 92, 100% of the cell at 90.803, 90.835, 90.887, 90.919, 90.970 (**about 0.17 s, ease-out**; a thin white margin is visible at 90.919 before it fills the cell). No particles, no text.
- The completing player keeps the turn: the page stays coral and no new arc or pill appears.

### 3.3 Turn changes (slower than 4 in a Row)
- First turn: 0.5 s neutral, then lavender to coral over **0.5 s** with the arc growing (0.27 s).
- To bot: the page blends coral to blue over **0.5 s**, starting about 0.37 s after the player's line (84.223 to 84.59); the pill fades in during 84.64-84.80 (0.16 s).
- Bot delay: pill fully visible 84.80 (or 85.09 when the page finishes) to bot line 85.721: **0.63-0.9 s**; similar on later turns (88.33 to 88.920; 93.59 to 94.218; 96.39 to 96.968, i.e. about 0.6 s after the page finishes).
- The pill starts fading **before** the bot line appears (85.64-85.89; 88.80-89.05).
- To player: page blue to coral over **0.5 s** starting about 0.42 s after the bot line (85.721 to 86.14); arc grows 0.17 s from the start. The arc auto-hides about 0.62 s after it is full (86.64 to 87.26; 89.84 to 90.47) even if the player has not moved.

### 3.4 Quit dialog (`anim_97.591-97.884s_quit-dialog-in.png`)
- Back during a game **with progress** opens a modal (in 4 in a Row and Tic Tac Toe Back exits directly).
- Fade-in about 0.13 s (97.59-97.72), no scale.
- Overlay: dark plum over the whole screen, `#3F2E40`-`#433145` (about 80% of `#2D1C2E` over the page; the game remains faintly visible).
- Title "Are you sure?" `#FCBE2F`, heavy, x 65-653, y 401-484 (cap about 60 px).
- Body (white, bold, centred, three lines): "If you quit this game now, then next time you play you will start a new game." x 40-676, y 771-924.
- Buttons: **NO** `#D46860` x 84-343, y 1068-1189; **YES** `#91589B` x 377-635, y 1069-1188; white heavy labels; rounded corners about 16 px.
- YES: fade to white 0.13 s, then launcher. (*Inferred*: the game is saved for resume unless the player quits through this dialog.)

## 4. Full flow shown
Launcher, versus setup (MEDIUM), PLAY VS. BOT, splash, neutral lavender 0.5 s, **player first** (unlike 4 in a Row where the bot started), alternating turns, box completed and extra turn, Back, "Are you sure?" dialog, YES, launcher.

Setup screen (f1964, 82.420 s): the shared versus layout (`44_CONNECT4.md` section 4) with a purple art band (dots/lines art), title "DOTS AND BOXES", **a white gear button at top right (settings)**, five-line description "Take turns tapping horizontal or vertical lines to connect the boxes. The last line that completes a box turns it into the line color. Own the most boxes to win.", "?" button `#905999` x 542-649, y 600-702, 3-position slider, "PLAY VS. BOT" (x 128-592, y 1181-1322, `#FEA805`) and "PLAY VS. FRIEND" (x 128-592, y 1382-1522, `#915999`) on a peach card.

## 5. Colours

| Item | Hex |
|---|---|
| Page neutral / bot / player | `#E1D2FD` / `#61ACD4` / `#F49778` |
| Board band | white at about 88% (`#FCEFE9` on coral) |
| Empty slot | `#FFFFFF` |
| Dots | `#000000` |
| Last line, player / bot | `#FE7271` / `#0ECEFC` |
| Older lines | `#434142` |
| Player box fill | `#FC5F58` |
| Score bar | `#482E37` at about 78% (`#6A4545` on coral) |
| Dialog overlay / title | `#403546` / `#FCBE2F` |
| Dialog NO / YES | `#D46860` / `#91589B` |

## 6. Key frames (`frames/57_DOTSBOXES/`)
`t082.420s_f01964_setup-medium`, `t083.304s_f01985_neutral-lavender`, `t083.705s_f01995_bg-to-coral`, `t084.046s_f02003_your-turn`, `t084.223s_f02007_edge-draw-start`, `t084.289s_f02009_edge-draw-end`, `t084.970s_f02025_bot-thinking`, `t085.754s_f02044_bot-edge-draw`, `t086.420s_f02060_arc-and-grey-edge`, `t090.717s_f02163_box-completing-edge`, `t090.835s_f02166_box-fill-start`, `t090.887s_f02167_box-fill-mid`, `t090.970s_f02169_box-fill-full`, `t091.637s_f02185_extra-turn-state`, `t097.677s_f02330_quit-dialog-fadein`, `t098.501s_f02350_are-you-sure`. Strips: `anim_84.180-84.372s_line-grow.png`, `anim_84.588-85.138s_turn-to-bot.png`, `anim_90.585-91.010s_box-complete.png`, `anim_97.591-97.884s_quit-dialog-in.png`.

## 7. Current build delta
Compared with `Logs/setup-web-playtest/57_DOTSBOXES-gameplay.png` and `57_DOTSBOXES-setup-*.png` (420x940, x1.714). Most visible first.

1. **Grid size and board.** Ours: a 3x3-box (4x4-dot) grid on a white rounded card (x about 33-703, y 365-1020) with bevelled grey line slots. Original (MEDIUM): **5x5 boxes / 6x6 dots** on a full-width translucent white band y 389-1223, black 41 px dots at a 129 px pitch, flat white 21 px slots.
2. **Page colour and turns.** Ours: fixed dark navy page with a small "Your turn" text. Original: lavender neutral, coral player / blue bot pages blended over 0.5 s, with the "Bot thinking" pill and the "Your turn" arc (auto-hide after 0.62 s).
3. **Header.** Remove the title, "EASY · VS COMPUTER · 3x3", Restart, "?" and the YOU/CPU cards; add the single score bar (tab with difficulty, red YOU, white VS, blue BOT).
4. **Bottom.** Remove VS CPU / EASY chips, UNDO and NEW GAME.
5. **Line colours.** Latest line in the mover's colour (red / blue), older lines grey `#434142`; lines grow from the middle in 0.12 s; boxes fill in the owner's colour, growing from the centre in 0.17 s.
6. **Quit dialog.** Add the "Are you sure?" modal on Back when a game is in progress (NO / YES).
7. **Setup.** Use "PLAY VS. BOT" / "PLAY VS. FRIEND" instead of PLAY + "Level 1"; the gear on the setup screen is present in the original for this game. Description text differs.

## 8. Unknowns
- Grid size on other difficulties (MEDIUM is 5x5 boxes; ours is 3x3 on EASY).
- Bot box colour, end of game, winner presentation, draws, score bar animation on a point.
- Whether lines can be cancelled (no undo seen); 2-player colours.
- What NO does (presumably closes the dialog); whether the saved game resumes on the next launch.
- Sound and haptics; exact easing curves.
