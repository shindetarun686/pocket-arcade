# 81_CHESSPUZZLE: Chess Puzzles. Original recording spec

Source: `C:\Users\shind\Downloads\WhatsApp Video 2026-11-24 at 3.24.33 PM.mp4` (WhatsApp re-encode, 576x1296, about 23.85 fps, 936 frames, 39.25 s). Game occupies 2.47-39.25 s.
Method: every frame decoded sequentially with OpenCV; times are `CAP_PROP_POS_MSEC`. Measurements are made on frames upscaled to the 720x1612 reference (bicubic). **Coordinate convention: ref x = px x 1.25, ref y = px x 1612/1296 (1.2438)**. Verified: the back button measures x 18-114, y 112-208, matching the native 720x1612 specs. Colours are medians over flat areas; WhatsApp compression shifts them by a few units.
Evidence: `frames/81_CHESSPUZZLE/` (full frames `81_CHESSPUZZLE_tSSS.SSSs_fNNNNN_*.png`, detail crops `detail_*`).
Labels: **[O]** observed in this recording, **[A]** APK static evidence (`apk-ui-analysis-20261124/81_CHESSPUZZLE.md`), **[I]** inferred, **[?]** unknown.

One MEDIUM puzzle ("Level 2", mate in 2 as Black) with: free hint, a wrong-colour tap (tutorial toast), VIEW SOLUTION (plays the first move and the bot reply), the player's final mating move, "Puzzle Solved! / Checkmate!", post-solve buttons, NEXT PUZZLE (next puzzle is "White to move"). No failure ("Wrong move") was shown.

## 1. Time ranges

| t (s) | Phase |
|---|---|
| 0-2.43 | Launcher (CHESS / CHESS PUZZLES tiles), ignored |
| 2.467 | Cut to white with the loading face, then setup fades in 2.51-2.67 (0.16 s) |
| 2.67-3.89 | Setup, MEDIUM, "PLAY / Level 2" |
| 3.89 | PLAY tapped (touch circle on PLAY) |
| 3.93-4.01 | Setup cross-fades to the white "OFFLINE GAMES / NO WIFI GAMES" splash (about 0.12 s) |
| 4.01-4.40 | Splash |
| 4.426 | Hard cut to the game: header + **empty** board + VIEW SOLUTION + hint (no pieces, no prompt) |
| 5.041 | Pieces and "Find the mate in 2 as Black" appear in one frame (0.62 s after the board) |
| 5.04-15.85 | Idle (player thinking) |
| 15.85 | Hint tapped. Badge "1" changes to green "Free" pill at 15.976 |
| 15.98-16.68 | Hint: black queen square turns salmon, queen pulses (section 3.3) |
| 17.0-17.14 | Player taps the **white** knight |
| 17.25-17.55 | Toast "In this puzzle, you are playing as Black, so you need to move a Black piece!" fades in |
| 17.55-19.29 | Toast holds (about 1.75 s) |
| 18.67-19.17 | Second queen pulse (hint highlight still active) |
| 19.29-19.64 | Toast fades out |
| 22.30 | Queen tapped: selected square + legal-move dots (22.34) |
| 23.67 | Selection cleared (tap elsewhere); hint salmon remains |
| about 24.9 | Rook d1 selected (dots on row 1) |
| 25.05 | VIEW SOLUTION tapped |
| 25.095 | Header: streak "1" becomes "0", green "Here's one move. Now find the next." appears (instant) |
| 25.387-25.671 | Solution move: black queen d3 to d8 (check) |
| 25.89-27.30 | "Sweat drops" fly from the white king (in check) |
| 27.087-27.388 | Bot reply: white rook g8 x d8 (slides), blue from/to squares |
| 30.0-30.7 | "Here's one move..." fades out |
| 31.6 | Black rook d1 selected (dots along the d file and row 1) |
| 32.10 | Destination d8 tapped |
| 32.144 | "Puzzle Solved!" + "Checkmate!" appear (instant); rook slides 32.144-32.388 |
| 32.6-34.5 | Sweat drops from the mated white king |
| 32.80 | VIEW SOLUTION / hint / prompt replaced by step buttons + NEXT PUZZLE |
| 34.5 | NEXT PUZZLE tapped |
| 34.674 | Next puzzle appears instantly (pieces, "White to move", VIEW SOLUTION, hint with video badge) |
| 34.75-35.40 | "Puzzle Solved! / Checkmate!" fade out |
| 35.4-39.25 | Idle on the next puzzle (still "Level 2", "Current Streak: 0") |

## 2. Layout (f160, 6.928 s; `81_CHESSPUZZLE_t006.928s_f00160_board-initial-hint-badge.png`)

### Page
Flat steel blue **`#2F5474`** (camera `#325873` [A]) over the whole screen, with a faint fine texture. No bottom ad.

### Header (no Restart, no gear)
| Element | Box | Details |
|---|---|---|
| Back | x 18-114, y 112-208 (96 px circle, centre 66,160) | White, pink chevron `#CC89AB` (shared) |
| Difficulty pill | x 272-448, y 119-146 (176x27, fully rounded) | Fill `#394865` (dark slate, translucent look); text "MEDIUM" white bold, x 322-397, y 126-138 (cap 12 px) |
| "Level 2" | x 293-427, y 157-187 | White, heavy rounded font, cap 30 px (font about 40 px), centred x 360 |
| "Current Streak: 1" | x 228-491, y 199-222 | Cyan-blue **`#13A1DE`** (APK streak `#04C2F0` [A]), bold, cap 23 px |
| Status line 1 (when shown) | y 235-261 (2-line) or 248-294 (1-line) | See section 3.6-3.8 |
| Restart | **none** | |

### Board
- Black frame band **full width** x 0-720, y **440-1171** (`#000000`).
- Squares area x **25-695**, y **473-1139** (670x666). Square pitch **83.75 x 83.3 px**. Column edges x 25, 109, 193, 277, 360, 444, 527, 612, 695; row edges y 473, 557, 640, 723, 806, 890, 973, 1056, 1139.
- a8 (top-left) is light. Light `#F4DABF`, dark `#BE9871`. Flat, no coordinates, no border bevel.
- Pieces: flat cartoon, white `#FFFFFF` or charcoal `#3A3A40` fill with a **thick black outline** (about 5 px) and a soft grey drop shadow to the lower right. Size about **72 px** (bbox 72x72 for the queen) in an 84 px square. The side to move is drawn at the bottom (black king bottom-left, white king top-left in this Black puzzle) [O]; the board is probably flipped for Black [I]. **Square names in this spec are screen-relative** (files a-h left to right, rank 8 at the top), not true chess coordinates.

### Prompt and controls
| Element | Box | Details |
|---|---|---|
| Prompt "Find the mate in 2 as Black" | x 108-613, y 1260-1290 | White bold, cap 30 px (font about 40). Next puzzle: "White to move" x 219-499, y 1260-1291 |
| VIEW SOLUTION | x 193-529, y 1347-1432 (337x86, radius about 14) | Green `#23A342` with a darker 4 px bottom lip; text "VIEW SOLUTION" white heavy, x 233-486, y 1378-1400 (cap 22) |
| Hint (PowerButton) | circle x 606-686, y 1351-1429 (**80 px**, centre 646,1390) | Yellow `#FCBD2B`, white bulb icon (rays appear while a hint is active). No label |
| Hint count badge | centre about (676,1357), diameter about 28 | White disc, grey ring, black "1" |
| Hint "Free" pill (after first use) | x 605-686, y 1411-1436 (81x25) | Green `#23A341`, white "Free" x 622-671 (cap 17), overlapping the bottom of the circle |
| Hint video badge (after VIEW SOLUTION) | x 658-691, y 1401-1434 (33 px) | Green `#2FB745` disc, white ring, white clapper/play icon, lower-right of the circle |
| Reshuffle button | **not shown** (exists in prefab [A]) | |

## 3. Interactions and animations

### 3.1 Entry
Board, header and buttons appear by hard cut at 4.426 with an empty board; all pieces + prompt appear together at 5.041 (no per-piece animation, no fade). [O]

### 3.2 Selection and legal moves (f532, 22.42 s; f754, 31.67 s)
- Tapping an own piece colours its square **`#F3986C`** (light square) immediately (next frame) and shows **legal-move dots**: filled circles about **64 px** diameter (77% of the square), centred, translucent tan: `#E8C08F` on light squares, `#D1A771` on dark squares. Occupied capture targets are not marked differently in the frames seen.
- No piece lift/scale on selection.
- Tapping elsewhere clears the selection instantly (23.67).

### 3.3 Hint (15.85-16.68; `t016.174s_f00382_hint-queen-pulse-max`, `t016.591s_f00392_hint-queen-settled-salmon`)
- Touch at 15.85; at 15.976 the count badge "1" is replaced by the green **Free** pill and the bulb gains rays (active state).
- The square of the piece to move turns salmon **`#FEB58D`** (light square) and stays until a move is made.
- The piece pulses: width 72 (15.93), 86 (16.016), 98 (16.093), 103-105 (16.17-16.42 hold), 66 (16.507, undershoot), 66 (16.59), 71 (16.68), 72. So: grow to **1.43x over 0.16 s**, hold 0.25 s, snap to 0.92x, settle to 1.0 over 0.17 s.
- A second identical pulse at 18.67-19.17 (probably a repeating reminder every about 2.7 s; only two pulses were seen) [I].

### 3.4 Wrong-colour tap toast (`t018.419s_f00436_toast-playing-as-black`)
- Trigger: tapping a white piece (17.0-17.14) [O]. No square colour change on the tapped piece.
- Bar: full width x 0-720, y **717-894** (178 px), rounded right/left corners about 30 px, fill black at about **82% alpha** (`#2F2B26` over a light square, `#1F2427` over the blue square).
- Text (white, bold, centred, 3 lines, cap about 30 px, line pitch 48): "In this puzzle, you are playing / as Black, so you need to move / a Black piece!" bbox x 59-660, y 739-873.
- Bulb badge: dark grey circle `#434855` x 0-79, y 687-759 (centre about 32,720) overlapping the top-left corner of the bar, with a yellow outlined bulb icon.
- Timing: fade in **17.25-17.55 (0.3 s)**, hold 1.75 s, fade out **19.29-19.64 (0.35 s)**. Board stays interactive underneath [I].

### 3.5 Move animation
- Player/solution moves slide in a straight line at constant-ish speed: queen d3 to d8 (5 squares, 417 px) in **0.28 s** (25.387-25.671); rook d1 to d8 (7 squares) in **0.25 s** (32.144-32.388). Treat as about 0.25-0.3 s regardless of distance, ease-out [I].
- Black move highlight: from and to squares **`#E7B18F`** (light) / **`#C5845E`** (dark). The to-square turns salmon at the start of the move.
- Captured piece is removed about 0.1 s before the mover arrives (32.248) with **no capture effect**.
- Bot (White) reply starts **1.42 s** after the player's piece lands (25.671 to 27.087) and slides in about 0.3 s (27.087-27.388). White move highlight: **`#9EBCC1`** (light) / **`#85939A`** (dark) on from and to squares (also visible at game start on the previous white move e4-f2).

### 3.6 Check "sweat drops" (`detail_t025.92-33.05s_check-sweat-drops.png`)
While a king is in check (25.89-27.30) and after mate (32.6-34.5), teardrop particles (about 25-35 px, black outline, pale blue-white fill) spawn at the attacked king, fly outward/upward in arcs and fade over about 0.4 s, about 3-4 per second. They stop when the check ends. [O]

### 3.7 VIEW SOLUTION (25.05)
- Header changes instantly (25.095): "Current Streak: 0"; green **`#72B051`** two-line text "Here's one move. / Now find the next." x 181-530, y 235-299 (cap about 24).
- The first solution move plays 0.29 s later (25.387), then the bot reply (section 3.5). The player must still find the final move.
- The hint badge switches from "Free" to the green **video badge** at 25.42.
- The text fades out at 30.0-30.7 (about 5 s after appearing).

### 3.8 Solve (32.144; `t032.166s_f00766_final-move-solved-text`, `t033.919s_f00808_post-solve-next-puzzle`)
- At the start of the mating move (32.144): "**Puzzle Solved!**" green **`#72B441`** (APK `#76CA3E` [A]) x 159-561, y 248-294 (cap about 40, font about 56) and "**Checkmate!**" gold **`#E4B74A`** (APK `#FFBF2F` [A]) x 246-475, y about 300-329 (cap about 22). Instant, no scale/glow. No "NEXT LEVEL"/praise overlay, no confetti (APK: no NextLevel transition [A]).
- At 32.80 the prompt, VIEW SOLUTION and hint are replaced (instant) by:
  - Step panel: black rounded rect x 233-487, y 1181-1312 (about 254x131, radius about 20). Inside: **purple** "back to start" button `#97619E` x 256-342, y 1206-1290 (86 px, radius 12, white "|<-" icon); **grey** "forward to end" button `#506169` x 381-459 (about 78 px), icon `->|` grey (disabled look).
  - **NEXT PUZZLE**: salmon/coral `#DC715D` x 206-515, y 1347-1432 (310x86, radius about 14, darker bottom lip), white heavy text x 252-468, y 1378-1400.
- Streak did not increase (VIEW SOLUTION was used).

### 3.9 Next puzzle (34.674)
- NEXT PUZZLE tap: new position, "White to move", VIEW SOLUTION and hint (video badge) appear in one frame (no transition). Previous white-move highlight shown (blue a-file square). "Puzzle Solved! / Checkmate!" fade out over 0.65 s (34.75-35.40).
- Header still "Level 2" and "Current Streak: 0" [O] (level did not advance after a View-Solution solve [I]).

## 4. Failure
Not shown. APK has "Wrong move. Try again!" red `#FF5F57` (50pt) and a full "Try Again!" overlay [A]; behaviour unknown.

## 5. Setup screen (f80, 3.473 s; `t003.473s_f00080_setup-medium`)
Shared setup layout (see shared-screens.md) with these specifics:
- Art band y 0-595: dark desaturated chess illustration (knight, arrows, pawns) under a navy gradient (`#234257` at top right).
- Title "CHESS PUZZLES" white heavy x 133-586, y 142-184 next to the back button. **No gear and no "?" button** (hasTutorial 0 [A]). Star (favourite) button white circle at about (654,525).
- Description "Find the best move in each chess / position!" white bold, 2 lines, x 60-660, y 245-324.
- Face icon: orange angry-ish face in a black ring (ring bbox x 266-512... outer white disc about 245-475), centre (360,655).
- "MEDIUM" orange `#FDA703`, x 185-534, y 831-894 (cap 63).
- Slider: white track x 145-576, y 950-1069; orange fill x 166-391, knob darker orange `#D28600` centred x 360; grey right part `#676966` to x 554. Three positions (knob centred for MEDIUM) [I].
- PLAY button orange `#FFA800` x 175-545, y 1246-1383; "PLAY" white heavy + "Level 2" below.
- Cream page `#FEF2E6`, peach ground strip `#FDD9B9` at the bottom.

## 6. Colours

| Item | Hex |
|---|---|
| Page | `#2F5474` |
| Board frame | `#000000` |
| Light / dark squares | `#F4DABF` / `#BE9871` |
| Hint square (light) | `#FEB58D` |
| Selected square (light) | `#F3986C` |
| Legal dot on light / dark | `#E8C08F` / `#D1A771` |
| Black move from/to light / dark | `#E7B18F` / `#C5845E` |
| White move from/to light / dark | `#9EBCC1` / `#85939A` |
| Difficulty pill | `#394865` |
| Streak text | `#13A1DE` |
| "Here's one move" / "Puzzle Solved!" | `#72B051` / `#72B441` |
| "Checkmate!" | `#E4B74A` |
| VIEW SOLUTION | `#23A342` |
| NEXT PUZZLE | `#DC715D` |
| Step back (active) / forward (inactive) | `#97619E` / `#506169` |
| Hint circle / Free pill | `#FCBD2B` / `#23A341` |
| Toast | black about 82% alpha; bulb disc `#434855` |

## 7. Key frames (`frames/81_CHESSPUZZLE/`)
`t003.473s_f00080_setup-medium`, `t004.426s_f00100_board-empty-before-pieces`, `t005.041s_f00115_pieces-appear`, `t006.928s_f00160_board-initial-hint-badge`, `t016.174s_f00382_hint-queen-pulse-max`, `t016.591s_f00392_hint-queen-settled-salmon`, `t017.097s_f00404_tap-white-knight`, `t018.419s_f00436_toast-playing-as-black`, `t022.423s_f00532_queen-selected-legal-moves`, `t025.422s_f00604_heres-one-move-hint`, `t025.588s_f00608_solution-queen-moving`, `t026.290s_f00625_check-sweat-drops`, `t027.255s_f00648_white-reply-rook-sliding`, `t031.671s_f00754_rook-selected-legal-dots`, `t032.166s_f00766_final-move-solved-text`, `t032.420s_f00772_puzzle-solved-checkmate`, `t033.054s_f00787_checkmate-sweat-drops`, `t033.919s_f00808_post-solve-next-puzzle`, `t034.674s_f00826_next-puzzle-instant`, `t035.552s_f00847_next-puzzle-settled`, `t036.920s_f00880_next-puzzle-white-to-move`. Details: `detail_t035.9s_header-and-hint-states_badge1-free-video.png`, `detail_t033.919s_post-solve-step-buttons-next-puzzle.png`, `detail_t025.92-33.05s_check-sweat-drops.png`.

## 8. Current build delta (vs `Logs/setup-web-playtest/81_CHESSPUZZLE-gameplay.png`, 420x940, x1.714)
1. **Page/board colours.** Ours: near-black navy page with green/cream squares and letter pieces ("K", "Q", "k"). Target: `#2F5474` page, full-width black band y 440-1171, tan squares `#F4DABF`/`#BE9871`, outlined cartoon piece sprites with shadow.
2. **Header.** Remove title "Chess Puzzles", "EASY Mate in 1", Restart, "?", GOAL/MISTAKES cards. Add the MEDIUM pill, "Level N" and cyan "Current Streak: N", plus the status line area (Here's one move / Puzzle Solved! / Checkmate!).
3. **Bottom.** Replace HINT/RESET bars with prompt text ("Find the mate in N as Black/White", "White to move"), green VIEW SOLUTION (193-529 x 1347-1432) and an 80 px yellow hint circle at (646,1390) with badge 1, then Free pill, then video badge.
4. **Feedback.** Add legal-move dots, selected/hint/move-highlight colours, slide animation 0.25-0.3 s, bot reply 1.4 s after landing, sweat drops during check, colour toast for wrong-side taps.
5. **Solve flow.** Add instant "Puzzle Solved!/Checkmate!" text, step panel and coral NEXT PUZZLE; next puzzle loads instantly; streak resets after View Solution.
6. **Setup.** Ours shows a gear, a "?" button, EASY green and a 5-tier gradient slider, description "White moves first. Select the white queen...". Original MEDIUM shows no gear, no "?", description "Find the best move in each chess position!", orange PLAY "Level 2".

## 9. Unknowns
- Wrong-move feedback ("Wrong move. Try again!", "Try Again!" overlay), "Correct! Now find the next move!" after a correct first move (APK text only).
- What the step buttons do (replay), Reshuffle button visibility rules.
- Whether the hint pulse repeats indefinitely; whether "Free" means the next hint is free or the current one was free.
- Whether the level counter advances after a clean solve; streak increment animation.
- Piece sprites exact shapes (use independently drawn pieces); sounds/haptics.
