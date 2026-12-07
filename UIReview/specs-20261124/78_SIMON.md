# 78_SIMON: Sound Memory. Original recording spec

Source: `C:\Users\shind\Downloads\Screen_Recording_20261124_152114.mp4` (720x1612, variable frame rate, about 23.8 fps). Sound Memory occupies 56.18-76.96 s (setup 56.18-59.63, game 59.84-76.87).
Method: every frame decoded sequentially with OpenCV at its own timestamp (`CAP_PROP_POS_MSEC`). Each pad is sampled per frame at a 13x13 patch (cyan 200,640; green 530,650; yellow 190,960; red 530,960) and classified as lit/unlit; the score digit colour and the "ALL TIME" badge are tracked per frame with colour masks. Coordinates are frame pixels. Show-taps circles (about 42 px, visible about 0.08 s before each press) are used only to tell player presses from playback.
Evidence: `frames/78_SIMON/` (full frames `78_SIMON_tSSS.SSSs_fNNNNN_*.png`, per-frame strips `anim_*`, comparison `78_SIMON_compare_original-vs-ours.png`).
One MEDIUM game is shown: rounds 1-4 completed (score 4), the round-5 playback is interrupted by Back. **No mistake, game-over or result screen is shown.** Labels: everything below is *observed* unless marked *inferred*.

## 1. Time ranges

| t (s) | Phase |
|---|---|
| 56.18-59.63 | Setup screen (MEDIUM), PLAY tapped about 59.4 |
| 59.63-59.84 | Fade to white / white splash (short) |
| 59.84-59.93 | Splash cross-fades into the game (f1424 washed out) |
| 59.93-60.54 | Score digit "0" flashes yellow and back to white (start cue) |
| 60.843-61.176 | Playback round 1: yellow |
| 61.67 | Player touch on yellow (show-taps) |
| 61.754-62.044 | Yellow lit by the press; score 0 to 1 on the same frame, digit flashes yellow |
| 62.09-63.46 | Ripple pulses on the ALL TIME value (only after the first point) |
| 62.760, 63.376 | Playback round 2: yellow, yellow |
| 64.261 (+ second tap about 64.45) | Player presses yellow twice; score 2 at 64.468 |
| 65.457, 66.093, 66.710 | Playback round 3: yellow, yellow, cyan |
| 67.925, 68.301, 68.891 | Player round 3; score 3 at 68.891 |
| 69.875, 70.508, 71.174, 71.791 | Playback round 4: Y, Y, C, G |
| 72.638, 73.207, 73.672, 74.132 | Player round 4; score 4 at 74.132 |
| 75.124, 75.757, 76.340 | Playback round 5 (Y, Y, C), interrupted |
| 76.83-76.96 | Back: fade to white (0.13 s), launcher at 77.22 |

The sequence is cumulative (each round repeats the previous one and adds one pad), as in classic Simon (*observed* for rounds 1-5).

## 2. Layout (frame f1443, t 60.627 s, idle)

### Background
Flat steel blue `#375874` (samples `#325772`-`#375975`), no turn colours. The page does not change colour during the game.

### Header
| Element | Box | Details |
|---|---|---|
| Back | 19-115, 112-207 (96 px circle, centre 67,159) | `#FFFFFF`, chevron `#CC89AB` |
| Restart / settings / "?" | **none** | Only Back is present |
| "MEDIUM MODE" badge | x 162-343, y 124-202 (182x79), rounded (r about 12) | Fill `#121F2C`. Label "MEDIUM MODE" white, bold, x 178-327, y 136-151 (cap 15 px, font about 21 px). Value (current score) white, heavy, y 150-189 (digit cap about 30 px), centred x 252 |
| "ALL TIME" badge | x 376-558, y 124-202 | Same fill. A dark crown with two side bars sits on the top edge (x 384-551, y 94-125; crown points about x 440-490). Label "ALL TIME" teal `#40D8B8`, x 417-517, y 136-151. Value teal `#3DDDB9`, y 150-189 |

The first badge's label is the difficulty name + "MODE" (*inferred*: "EASY MODE" / "HARD MODE" on other tiers). Both values change at the same frame as the centre score.

### Wheel (the only board)
- Centre **(360, 806)**. Outer dark ring `#18191C`, outer radius **328** (bbox x 32-688, y 478-1134).
- Four quarter-ring pads between radius **122** and **289**, separated by a dark cross gap (about 40 px, `#262528`): top-left cyan `#16CFFC` (bbox 75-340, 521-785), top-right green `#78C63F` (380-645, 520-786), bottom-left yellow `#FDBE2E` (75-339, 827-1091), bottom-right red `#FC5F58` (380-646, 827-1090). Pad corners are rounded (about 16 px).
- Gloss: a light curved streak along the outer edge of the cyan pad (bbox 104-251, 578-765, `#80E4FD`-ish) and on the red pad; a small white dot near the top-left of the green pad.
- Centre disc: dark `#28282A`, radius about 112 (the dark area from radius 0 to 122 including the gap). Text "SCORE:" white heavy, x 292-426, y 766-779 visible cap (font about 40 px); score digit white, x 300-415 range, y 780-859 (cap about 55 px), centred x 360.
- Drop shadow: the same circle offset down-right by about 30-45 px, `#2E4A60` (visible below the wheel to y about 1176 and right of it to x about 684).

### Bottom controls
None. No replay, new game, hint or round label.

## 3. Interactions and animations

### 3.1 Pad light (`anim_60.843-61.260s_playback-pad-lit.png`)
- A lit pad switches **instantly** (one frame) to a pale tint of its colour and back: yellow `#FCF2D4`, cyan `#D2F3FA`, green `#E1F3DB` (red lit not observed; *inferred* about `#FDDAD8`). No scale, glow or ring.
- Lit duration **0.30-0.33 s** for both playback and player presses (8 frames at 24 fps).
- Playback onset pitch **0.62-0.67 s** (lit 0.33 s, dark 0.30 s): 69.875, 70.508, 71.174, 71.791.
- Player press: the pad lights about **0.08 s after the touch** (61.67 to 61.754) and stays lit 0.29-0.33 s regardless of finger release.

### 3.2 Score increment (`anim_61.670-62.594s_press-score-pop.png`)
- On the **last correct press of a round**, the centre digit and both header values change on the same frame as the pad lights (61.754, 68.891, 74.132; 64.468 on the double-tap round).
- The centre digit tints white to yellow `#FCE908` over **0.26 s** (61.754-62.010), holds about 0.17 s, and returns to white over **0.3 s** (to 62.46). Total about **0.7 s**. No scale change (bbox constant).
- The same yellow flash plays on the "0" at game start (59.93-60.54).

### 3.3 Round gap
From the round-completing press to the first playback light of the next round: **0.99-1.01 s** (61.754 to 62.760; 64.468 to 65.457; 68.891 to 69.875; 74.132 to 75.124). From the game appearing to the first playback: 1.0 s (59.84 to 60.843).

### 3.4 ALL TIME ripple (`anim_62.094-63.460s_alltime-ripple.png`)
After the first point (best beaten for the first time in this session) a white dot appears on the ALL TIME value 0.34 s after the score change (62.094) and expands into a soft translucent circle (bbox growing from 23x32 to 94x94 px, 62.09-62.71), then pulses twice more (62.84-63.04, 63.17-63.34) and disappears at 63.46. **Total about 1.37 s.** It did not repeat for points 2-4 (*observed*). *Inferred*: a "new record" cue that plays once per session.

### 3.5 Exit
Back at about 76.83 during the round-5 playback: fade to white over 0.13 s, launcher at 77.22 (`anim_76.832-77.222s_exit-fade.png`). No confirmation.

## 4. Full flow shown
Launcher, Sound Memory setup (MEDIUM), PLAY, white splash, game (score flash), playback, repeat, score +1 per completed round, Back.

Setup screen (f1412, 59.344 s): the shared single-player layout. Art band y 0-594 (dark wheel art), title "SOUND MEMORY" white with Back to its left, description "Classic memory game! See how long you can repeat the sequence of button presses as it grows." (three centred lines), star button, face disc (orange face for MEDIUM), "MEDIUM" `#FDA706`, **3-position slider** (orange fill x 167-307, knob white, grey `#696969` right part), single orange **PLAY** button x 177-544, y 1246-1382 `#FEA805` with no subtitle. **There is no "?" button and no settings gear on this setup screen.** Card/page `#FDF1E5`.

## 5. Colours

| Item | Hex |
|---|---|
| Page | `#375874` |
| Header badges | `#121F2C` |
| "MEDIUM MODE" text / value | `#FFFFFF` |
| "ALL TIME" text / value | `#40D8B8` / `#3DDDB9` |
| Wheel ring / gap / centre | `#18191C` / `#262528` / `#28282A` |
| Cyan / green / yellow / red pads | `#16CFFC` / `#78C63F` / `#FDBE2E` / `#FC5F58` |
| Lit cyan / green / yellow | `#D2F3FA` / `#E1F3DB` / `#FCF2D4` |
| Score digit flash | `#FCE908` |
| Wheel shadow | `#2E4A60` |
| Back button / chevron | `#FFFFFF` / `#CC89AB` |

## 6. Key frames (`frames/78_SIMON/`)
`t059.344s_f01412_setup-medium`, `t060.093s_f01430_start-score-yellow`, `t060.627s_f01443_idle`, `t060.927s_f01450_playback-yellow-lit`, `t061.754s_f01470_user-press-yellow`, `t062.010s_f01476_score-digit-yellow`, `t066.759s_f01590_cyan-lit`, `t071.840s_f01712_green-lit`, `t074.261s_f01770_score4-yellow`, `t076.765s_f01830_last-before-exit`. Strips: `anim_60.843-61.260s_playback-pad-lit.png`, `anim_61.670-62.594s_press-score-pop.png`, `anim_62.094-63.460s_alltime-ripple.png`, `anim_76.832-77.222s_exit-fade.png`. Comparison: `78_SIMON_compare_original-vs-ours.png`.

## 7. Current build delta
Compared with `Logs/setup-web-playtest/78_SIMON-gameplay.png` and `78_SIMON-setup-*.png` (420x940, x1.714). Most visible first.

1. **Board shape.** Ours: four separate rounded squares (green TL, red TR, yellow BL, blue BR) in a dark panel with a "1" disc. Original: one round wheel (r 328, centre 360,806) with four quarter-ring pads, **cyan TL, green TR, yellow BL, red BR**, a dark centre disc reading "SCORE:" + digit, gloss streaks and an offset shadow.
2. **Page colour.** Ours: dark navy `#11141D`-`#191E2A`. Original: flat steel blue `#375874`.
3. **Header.** Remove the title "Sound Memory", Restart and "?" and the ROUND/BEST cards and "Watch..." label. Add the two dark badges "MEDIUM MODE" (white value) and "ALL TIME" (teal value, crown on top) at y 124-202.
4. **Bottom.** Remove REPLAY and NEW GAME. The original has no bottom controls.
5. **Timing and feedback.** Instant pale-tint lights 0.33 s, playback pitch 0.62-0.67 s, 1.0 s gap after a completed round, yellow digit flash 0.7 s, ALL TIME ripple once.
6. **Setup.** Ours shows a gear, a "?" button and "PLAY / Level 1"; the original Sound Memory setup has none of these: just "PLAY". (Our four approved tiers and their colours stay.)

## 8. Unknowns
- Wrong-press feedback, game over and the result/score screen (never shown). Whether the best is saved per difficulty.
- Red pad lit colour; sounds (each pad presumably has a tone; audio not analysed).
- Whether playback speeds up on later rounds (rounds 1-5 all used 0.62-0.67 s).
- Whether the ALL TIME ripple means "new record" or something else.
