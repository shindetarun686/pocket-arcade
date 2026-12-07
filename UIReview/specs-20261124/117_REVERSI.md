# 117_REVERSI: Reversi. Original recording spec

Source: `C:\Users\shind\Downloads\Screen_Recording_20261124_152114.mp4` (720x1612, variable frame rate, about 23.8 fps). Reversi occupies 129.37-143.81 s (setup 129.37-130.33, game 130.59-143.72).
Method: every frame decoded sequentially with OpenCV at its own timestamp. Each of the 64 cells is classified per frame (empty / hint / black / white / transitional) from a 69x69 patch, with the disc's visible width and height measured from non-green pixels; page colour, "Bot thinking" pill and "Your turn" arc are sampled per frame. Coordinates are frame pixels. Show-taps circles are ignored.
Evidence: `frames/117_REVERSI/` (full frames `117_REVERSI_tSSS.SSSs_fNNNNN_*.png`, strips `anim_*`, comparison `117_REVERSI_compare_original-vs-ours.png`).
One vs-Bot game on MEDIUM: the **bot plays black and moves first**, the player plays white; 5 bot and 4 player moves, then Back. **No game end, pass, win/loss or result screen is shown.** Shares the versus system with 4 in a Row / Tic Tac Toe / Dots and Boxes (score bar, pill, arc).

## 1. Time ranges

| t (s) | Phase |
|---|---|
| 129.37-130.33 | Versus setup (MEDIUM), PLAY VS. BOT |
| 130.33-130.59 | White splash |
| 130.592 | Board appears; the four start discs pop 65 to 67 px (130.625-130.675) |
| 130.59-131.04 | **Neutral**: page `#414A53` (0.45 s) |
| 131.04-131.375 | Page to blue (0.33 s); pill fades in 131.22-131.34 |
| 132.126 | Bot black disc at (4,5) pops in (0.13 s); pill fades out 132.09-132.34 |
| 132.457-132.842 | Disc (4,4) flips white to black (0.39 s) |
| 133.17-133.43 | Page to coral (0.26 s); arc grows 133.21-133.34; **hint squares** on legal moves appear 133.375 |
| 133.96-134.29 | Arc auto-fades (player has not moved) |
| 134.46 / 134.504 | Player taps (5,3): hints vanish, white disc pops in (0.13 s) |
| 134.791-135.209 | (4,3) flips black to white (0.42 s) |
| 135.51-135.79 | Page to blue; pill 135.54-135.68; bot disc (5,2) at 135.589 |
| 135.925-136.291 | (4,3) flips back to black |
| 136.59-136.87 | Page to coral, arc; hints at 136.791 |
| 137.004-137.208 | Player white at (3,5); (3,4) and (4,4) flip together 137.342-137.791 |
| 138.09-138.34 | Page to blue + pill; bot (2,3) at 138.125; (3,3), (3,4) flip 138.459-138.842 |
| 139.17-139.46 | Page to coral, arc; 8 hint squares at 139.373 |
| 140.006-140.207 | Player white at (5,5) |
| 141.04-141.34 | Page to blue + pill; bot move |
| 142.12-142.42 | Page to coral, arc |
| 143.72-143.81 | Back: fade to white, launcher at 144.09 |

## 2. Layout (frame f3190, t 133.837 s, player's turn with hints)

### Background
| State | Hex |
|---|---|
| Neutral (before the first turn) | `#414A53` |
| Bot's turn | `#61ACD4` |
| Player's turn | `#F49778` |

### Header
| Element | Box | Details |
|---|---|---|
| Back | 18-115, 110-208 | White circle, `#CC89AB` chevron |
| Score bar | x 161-559, y 113-203 (centre tab from y 113) | Same as Tic Tac Toe: translucent `#482E37` at about 78%; "MEDIUM" in the tab; red "YOU" + count; white "VS"; blue "BOT" + count. The numbers are **disc counts** (YOU 1 / BOT 4 after the bot's first move) |
| Restart | **605-700, 112-207** | White circle, `#CC89AB` circular arrow (present in Reversi, absent in Tic Tac Toe and Dots and Boxes) |

### Board (8x8)
- Square board x **32-688**, y **478-1135** (656 px) with a **21 px black `#000000` frame**, slightly rounded outer corners (about 12 px).
- Playing area x 53-667, y 499-1113 (614 px), cell pitch **77.4 px**. Cells green `#2FB748`; grid lines slate `#414B54` about 4 px.
- Four dark star points (about 12 px dots, `#414B54`) at the grid intersections between columns/rows 2|2, 2|6, 6|2 and 6|6 (x about 208 / 517, y about 654 / 963).
- Cell centre (r, c): x = 92 + 77.4 c, y = 538 + 77.4 r.
- Start position: white at (3,3) and (4,4), black at (3,4) and (4,3).

### Discs
- Diameter **66-67 px** including a dark outline about 4 px. Black face `#2D2D2D`; white face `#FCFCFC`. A soft darker-green drop shadow down-right of each disc (visible in the strips).
- **Player = white, bot = black** (*observed*; the bot moved first).

### Hints (player's turn only)
- Every legal move cell is tinted darker green `#378C49` (full cell, square). They appear when the arc starts growing and vanish on the player's tap.

### Turn indicators
Same as 4 in a Row: "Bot thinking" pill (x 78-641, y 225-339, `#3B6170`), "Your turn" arc (circle r 282 at 360,1592, top 1310, white 13 px ring, fill `#E47C5F`), auto-hiding about 0.6 s after it is full.

### Bottom controls
None.

## 3. Interactions and animations

### 3.1 Entry (`anim_130.541-130.959s_board-entry.png`)
Board drawn on the first game frame; the four start discs pop from 65 to 67 px (0.05 s). Neutral page 0.45 s, then the bot's turn.

### 3.2 Placement pop-in (`anim_132.092-132.876s_bot-place-and-flip.png`)
The new disc grows from a small dot (about 14 px) at the cell centre: width 39, 56, 64, 66 px at 132.126, 132.176, 132.208, 132.258 (**about 0.13 s**, ease-out, no overshoot). Player discs identical (134.504-134.636; 137.004-137.208).

### 3.3 Flip (`anim_137.342-137.791s_double-flip.png`)
- Starts about **0.2 s after the placed disc reaches full size** (132.258 to 132.457; 134.636 to 134.791).
- A coin flip about the vertical axis: visible width 67, 65, 54, 38, 23, **10 (edge-on, dark rim)**, 26, 49, 65, 67 px at about 0.04 s steps; the face colour switches at the edge-on frame. **Duration 0.39-0.45 s**.
- All discs flipped by one move flip **together** (137.342-137.791, two discs; 138.459-138.842, two discs).

### 3.4 Turn changes
- To bot: page blends to `#61ACD4` over **0.25-0.33 s**, pill fades in about 0.12-0.15 s. The bot's disc appears about **1.0-1.1 s after the player's disc** (134.504 to 135.589; 137.004 to 138.125); the first bot move came 1.5 s after the board appeared.
- The pill fades out (0.25 s) starting just before the bot's disc appears.
- To player: page to coral over **0.26-0.3 s**, starting about 0.7 s after the bot disc (after its flips finish); arc grows about 0.13 s; hints appear at the same time.

### 3.5 Exit
Back (about 143.6): fade to white over about 0.1 s, launcher. No confirmation dialog was shown (contrast with Dots and Boxes).

## 4. Full flow shown
Launcher, versus setup (MEDIUM), PLAY VS. BOT, splash, neutral page, bot (black) first, alternating moves with hints for the player, Back.

Setup screen (f3106, 130.208 s): the shared versus layout with a dark green board art band, title "REVERSI", description "Fill the board with more pieces of your color than the opponents to win!" (three lines), star, "?" (x 542-649, y 600-702), 3-position slider, "PLAY VS. BOT" and "PLAY VS. FRIEND" (x 128-592, y 1382-1522). No gear.

## 5. Colours

| Item | Hex |
|---|---|
| Page neutral / bot / player | `#414A53` / `#61ACD4` / `#F49778` |
| Board frame | `#000000` |
| Cell / hint | `#2FB748` / `#378C49` |
| Grid lines / star points | `#414B54` |
| Black disc / white disc | `#2D2D2D` / `#FCFCFC` |
| Score bar | `#482E37` at about 78% |
| "YOU" / "BOT" | `#F6605B` / `#08BCED` |
| Pill / arc fill | `#3B6170` / `#E47C5F` |

## 6. Key frames (`frames/117_REVERSI/`)
`t130.208s_f03106_setup-medium`, `t130.592s_f03113_board-popin`, `t130.876s_f03120_neutral-start`, `t131.375s_f03132_bot-thinking`, `t132.126s_f03149_bot-place-popin`, `t132.258s_f03152_bot-placed`, `t132.497s_f03158_flip-start`, `t132.582s_f03160_flip-mid`, `t132.670s_f03162_flip-edge-on`, `t132.748s_f03164_flip-end`, `t133.295s_f03177_arc-rising-hints`, `t133.837s_f03190_your-turn-hints`, `t134.504s_f03206_player-place-popin`, `t134.925s_f03216_flip-squash`, `t137.508s_f03278_double-flip`, `t137.591s_f03280_double-flip-colour-swap`, `t140.923s_f03360_mid-game`, `t143.422s_f03420_last-state`. Strips: `anim_130.541-130.959s_board-entry.png`, `anim_132.092-132.876s_bot-place-and-flip.png`, `anim_133.167-133.541s_turn-to-player-hints-arc.png`, `anim_137.342-137.791s_double-flip.png`.

## 7. Current build delta
Compared with `Logs/setup-web-playtest/117_REVERSI-gameplay.png` and `117_REVERSI-setup-*.png` (420x940, x1.714). Most visible first.

1. **Page colour and turns.** Ours: fixed dark teal page. Original: slate neutral, then blue (bot) / coral (player) pages blended over 0.25-0.33 s, "Bot thinking" pill and "Your turn" arc.
2. **Board.** Ours: muted teal-green `#2E8C68` panel with a rounded darker border and no frame. Original: bright green `#2FB748` cells, slate grid lines, a thick **black frame** (x 32-688, y 478-1135), four star points.
3. **Header.** Remove the title "Reversi", "VS COMPUTER · EASY", "?", the YOU/DRAWS/CPU cards and the "Your move · 2-2" pill. Use the score bar (disc counts, red YOU / blue BOT, difficulty tab) and keep Restart on the right.
4. **Bottom.** Remove VS CPU / YOU: BLACK / CPU: EASY chips, UNDO and NEW GAME.
5. **Sides and hints.** In the original the player is **white** and the bot (black) moves first; legal moves are full-cell darker-green squares `#378C49`, not small dots.
6. **Animations.** Pop-in from a dot in 0.13 s, coin-flip 0.4 s starting 0.2 s after placement, all flips simultaneous; bot replies about 1.0-1.1 s after the player.
7. **Setup.** Replace PLAY + CPU / 2 PLAYERS with "PLAY VS. BOT" / "PLAY VS. FRIEND"; no gear in the original.

## 8. Unknowns
- Game end (win/loss/draw presentation), passes when no move exists, what Restart does.
- Whether the side (white/black) or the first mover alternates between games.
- 2-player (friend) indicators. Sound and haptics; exact easing curves.
