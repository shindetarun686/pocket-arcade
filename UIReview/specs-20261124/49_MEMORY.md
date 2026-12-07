# 49_MEMORY: Memory vs Bot. Original recording spec

Source: `C:\Users\shind\Downloads\WhatsApp Video 2026-11-24 at 3.24.33 PM (1).mp4` (WhatsApp re-encode, 576x1296, 901 frames, about 23.9 fps, 37.72 s). Memory occupies 2.25-37.72 s (the recording ends mid-game).
Method: every frame decoded with OpenCV; times are `CAP_PROP_POS_MSEC`. Card states (back / edge-on / face) are classified per frame for all 22 card slots with colour masks; page, table, pill and arc colours are sampled per frame; card widths are measured per frame in isolated crops.
**Coordinates**: reference 720x1612 units = video px x 1.25 (x) and x 1612/1296 = 1.2438 (y). Checked on the Back button (18-114 x 112-208, same as the 720x1612 recordings behind `4_TRIS.md`). Colours are medians over flat areas; WhatsApp compression shifts them by a few units.
Evidence: `frames/49_MEMORY/` (full frames `49_MEMORY_tSSS.SSSs_fNNNNN_*.png` upscaled to 720x1612, strips `anim_*`, comparison `49_MEMORY_compare_original-vs-ours.png`).
Labels: **[O]** observed, **[I]** inferred, **[?]** unknown. Cross-checked with `apk-ui-analysis-20261124/49_MEMORY.md` (camera `#DE8F6E`, table `#353039D9` with rounded stroke, 4 tutorial pages, `M_Icon_*` fronts on `M_Icon_Background`).

One vs-Bot game on MEDIUM. The player moves first. Seven mismatched turns, then the bot finds a pair (sun) and keeps the turn. No round end is shown.

## 1. Time ranges [O]

| t (s) | Phase |
|---|---|
| 0-2.25 | Launcher |
| 2.25-3.68 | Versus setup screen, MEDIUM; PLAY VS. BOT tapped about 3.5 |
| 3.68-3.84 | White "OFFLINE GAMES" splash; 3.84-3.92 cross-fade into the game |
| 3.92-5.59 | **Deal**: 22 cards fly out from a point near (330,780) to their slots, top rows first, about 75 ms apart (1.7 s) |
| 5.17-6.18 | Page brightens `#E2936C` to `#FC9E78`; "Your turn" arc grows 5.22-5.37 |
| 6.08-6.55 | Player flips r5c3 (camera) |
| 7.05 | Tap on r3c2 (touch circle); flip 7.09-7.59 (image). Mismatch |
| 8.92-9.39 | Both cards flip back together; page coral to blue; "Bot thinking" pill fades in 8.96-9.13 |
| 9.92-10.22 | Pill fades out while the bot flips r6c2 (candy) 9.96-10.47 |
| 10.96-11.47 | Bot flips r1c2 (ghost). Mismatch |
| 12.80-13.25 | Flip back; page blue to coral; arc grows 12.80-12.97, holds to 13.59, fades 13.63-13.93 |
| 13.79-14.38 | Player: r2c4 (mouse); 14.92-15.45 r2c2 (dice). Mismatch |
| 16.80-17.30 | Flip back, page to blue, pill fades in 16.88-17.00 |
| 17.89-18.35 | Bot: r2c2 (dice, pill fades out 17.89-18.05); 18.92-19.35 r5c4 (sun). Mismatch |
| 20.72-21.10 | Flip back, page to coral, arc |
| 21.31-21.80 | Player: r6c1 (ladybug); 22.72-23.0 r2c4 (mouse). Mismatch |
| 24.42-24.80 | Flip back, page to blue, pill |
| 25.55-25.85 / 26.55-26.85 | Bot: r3c3 (flower), r5c2 (watermelon). Mismatch |
| 28.25-28.72 | Flip back, page to coral, arc |
| 29.13-29.50 / 29.68-30.10 | Player: r2c4 (mouse), r2c2 (dice). Mismatch |
| 31.63-31.97 | Flip back, page to blue, pill |
| 32.72-33.00 / 33.72-34.00 | Bot: r4c3 (sun), r5c4 (sun): **match** |
| 34.63-34.67 | BOT score 0 to 1 (instant, no pop) |
| 34.67-36.08 | The pair flies: converge + enlarge, hold, rise under the score bar |
| 36.72-37.0 | Bot keeps the turn (page stays blue, no pill): r4c1 (football); r4c4 starts 37.04. Recording ends 37.72 |

Card naming: rows r1-r6 top to bottom; rows 1 and 6 have 3 cards, rows 2-5 have 4.

## 2. Layout (f152 at 6.501 s player turn; f224 at 9.505 s bot turn)

### Page and table [O]
| Element | Box | Colour |
|---|---|---|
| Page strip top | y 0-115, full width | Player turn `#FC9E78`, bot turn `#59A7D8`; during the deal `#E2936C` |
| Black bar (top) | y 116-129 (13 px) | `#000000` |
| Table | x 0-720, y 129-1471 | Translucent dark: `#353039` at about 85% (APK `#353039D9`). Measured `#4F3F40` on coral, `#3F414E` on blue |
| Black bar (bottom) | y 1471-1494 (23 px) | `#000000` |
| Page strip bottom | y 1495-1612 | Same as top strip |

Unlike Tic Tac Toe, the turn colour shows only in the two page strips; the play area is the dark table.

### Header [O]
| Element | Box | Details |
|---|---|---|
| Back | 18-114 x 112-208 | White circle, chevron `#CC89AB`; drawn over the top black bar |
| Restart | **none** | |
| Score bar | x 160-559, y 124-205, tab x 284-436 rising to y 114 | Fill `#483440` (opaque-looking over the dark table). Identical geometry to `4_TRIS.md` |
| "MEDIUM" | x 329-391, y about 125-135 | `#CEBFC4`, bold, cap 11 |
| "YOU" / score | x 231-274, y 137-153 / x 241-262, y 164-190 | `#EB7164` / `#F66F5C` (APK `#FF5F57`) |
| "VS" | x 334-381, y 131-185 | White, heavy |
| "BOT" / score | x 449-490, y 137-153 / x 458-479, y 164-190 | `#18A0D8` / `#0EA7EA` (APK `#00C2F0`) |

### "Bot thinking" pill [O] (f224)
- Box x 84-638, y 226-367 (about 554x141, fully rounded ends). Fill `#364C59` over the table (translucent; on the TRIS page it read `#3B6170`).
- Text "Bot thinking" white, heavy, x 188-538, y 267-327 (cap about 42).
- It overlaps the top row of cards (drawn above them).

### "Your turn" arc [O] (f316)
- Circle centre (360,1592), radius 282 (ring top y 1311). White ring about 12 px, fill `#EC845D`. Text "Your turn" white heavy x 154-561, y 1493-1557.
- It is drawn above the bottom black bar and page strip. Same geometry as `4_TRIS.md`; fill differs slightly (`#E47C5F` there).

### Cards [O]
- 22 cards (11 pairs) for MEDIUM in rows of 3/4/4/4/4/3. Column centres x **117, 279, 441, 603** (pitch 162) for 4-card rows and **198, 360, 522** for 3-card rows. Row centres y **403, 564, 726, 887, 1048, 1209** (pitch 161).
- Card outer about **128x127** including a white border about 11 px; corner radius about 8. Back: flat yellow `#FFBC27` (inner about 105x104). Each card has a small random tilt (about +/-5 degrees) that it keeps all game.
- Drop shadow: darker table colour (`#433434` on coral) offset about 10 px down/right.
- Face: white border, coloured square background and a flat cartoon icon with black outline. Seen: image `#948195`, camera `#FE6C55`, candy `#0462BB`, ghost `#2D5473`, mouse `#FDB177`, dice `#FE6C55`, sun `#019EDF`, ladybug `#71B638`, flower `#71B63A`, watermelon `#2E5371`, football `#2AA143`. Faces match the APK `M_Icon_*` set.

### Bottom controls
None [O]. No hint, no restart.

## 3. Interactions and animations

### 3.1 Entry and deal [O] (`anim_3.678-5.924s_deal.png`)
- White splash to game at 3.84-3.92. All cards start hidden; they appear near (330,780) and fly to their slots with a slight overshoot, upper rows first; yellow extent per time: y 581-859 at 3.957, 399-859 at 4.224, 347-859 at 4.458, 347-1066 at 5.087, 347-1259 at 5.590 (deal done).
- The first "Your turn" arc grows 5.22-5.37 while the last cards land; the page brightens from `#E2936C` to `#FC9E78` 5.17-6.18.

### 3.2 Card flip [O] (`anim_6.835-7.640s_player-flip.png`)
- Touch circle at 7.05; the card responds at 7.09 (about 0.04 s).
- 3D rotation about the vertical axis with perspective. Card width (ref px) during the r2c4 flip: 128 (13.79), 130, 126, 116, 101, 65, 35, **edge-on 14.08**, 19, 65, 101, 116, 130, 128 (14.38). The projected height grows to about 148-150 (x1.16) near edge-on and the centre drifts about 25 px towards the hinge side.
- Total about **0.5 s** (0.25 s to edge-on, back face swapped for the face, 0.25 s to open). Bot flips use the same animation (r6c2: 9.96-10.47, edge 10.17).

### 3.3 Mismatch [O] (`anim_8.838-9.386s_flipback-turn-change.png`)
- After the second card is fully open the pair stays up about **1.5 s** (7.46 to 8.96; 15.45 to 16.85; 11.47 to 12.80 for the bot).
- Both cards flip back **simultaneously** (same 3D flip, 0.45 s, edge-on mid-way: 9.167, 17.02).
- The turn change runs at the same time: page strips blend over about **0.45 s** (`#FC9E78` 8.92, `#DF9E88` 9.00, `#B4A2A0` 9.13, `#9AA2B5` 9.22, `#6AA5CD` 9.34, `#59A7D8` 9.39) and the pill fades in over 0.17 s (8.96-9.13). Towards the player the arc grows during the blend (12.80-12.97).
- No shake, no red tint, no sound cue visible.

### 3.4 Bot turn timing [O]
- Pill fully visible to first bot flip: 0.83 s (9.13 to 9.96), 0.89 s (17.00 to 17.89).
- The pill fades out (about 0.3 s) as the first bot card starts to flip.
- Between the bot's first and second flip starts: 1.0 s (9.96 to 10.96; 17.89 to 18.92; 25.55 to 26.55; 32.72 to 33.72).
- The bot re-flipped a card it had just seen (dice r2c2) and found the sun pair from memory [I: bot remembers seen cards on MEDIUM].

### 3.5 "Your turn" arc [O] (`anim_12.756-13.928s_your-turn-arc.png`)
- Grows from a small disc at the bottom centre with fade-in, 12.80-12.97 (0.17 s); holds to 13.59 (about 0.62 s); fades 13.63-13.93 (0.3 s) **whether or not the player has moved**. In the first turn the player tapped during the hold and the arc faded at once (6.05-6.33).

### 3.6 Match [O] (`anim_34.583-36.215s_match-fly-to-score.png`)
- Second matching card open at about 34.0; hold about 0.65 s.
- BOT score changes 0 to 1 instantly at 34.63-34.67 (before the cards move).
- 34.67-35.38: both cards straighten their tilt, slide towards each other and scale up to a side-by-side pair; blue face boxes: x 382-500 / 548-660 (34.58) to x 144-335 / 388-578 at y 711-902 (35.38). Pair centred on (361,806); faces about 190 px (about 1.75x).
- 35.38-35.50 hold. 35.50-36.05 the pair rises with acceleration (face top y 704, 688, 672, 642, 616, 571, 535, 475, 430, 356, 301, 211 at 35.50-35.97) and slides **under the score bar** (clipped at about y 204). Gone at 36.08. Total 1.4 s.
- The cards are removed from the table (empty slots stay empty; no re-layout). The same player keeps the turn: page stays blue, no pill; next bot flip 36.72 (0.64 s after the pair disappears).

## 4. Completion, failure, tutorial
- End of round: not shown [?]. APK: shell Victory "You win!" / Defeat "You lost!" / Draw [I].
- No in-game tutorial toasts or hints were shown [O]. APK has a 4-page `_TUTORIAL` ("Tap on a card to turn it over...", "If both cards match, you get a point and an extra turn.", "If the cards don't match, your turn ends...", "Whoever matches the most cards wins the game!"). The recording confirms the extra-turn rule.

## 5. Setup screen (f70 at 3.089 s) [O]
Shared versus layout (`44_CONNECT4.md` section 4: face disc, MEDIUM `#FDA706`, 3-position slider, PLAY VS. BOT orange, PLAY VS. FRIEND purple, "?" and star buttons). Differences:
- Art band: dark maroon `#3D272D` with large faint Memory cards (image icon visible).
- Title "MEMORY" (white heavy), description one line "Flip 2 cards and find pairs." white, x 118-604, y 245-281.
- Page `#FEE3D2`.

## 6. Colours

| Item | Hex |
|---|---|
| Page strips player / bot / during deal | `#FC9E78` / `#59A7D8` / `#E2936C` |
| Table (on coral / on blue) | `#4F3F40` / `#3F414E` (= `#353039` @ 85%) |
| Black bars | `#000000` |
| Card back / border | `#FFBC27` / `#FFFFFF` |
| Score bar | `#483440` |
| YOU / BOT | `#EB7164`-`#F66F5C` / `#0EA7EA` |
| Pill | `#364C59` (on table) |
| Arc fill / ring | `#EC845D` / `#FFFFFF` |
| Face backgrounds | see section 2 |

## 7. Key frames (`frames/49_MEMORY/`)
`t003.089s_f00070_setup-medium`, `t003.753s_f00086_splash`, `t004.172s_f00096_deal-from-centre-stack`, `t005.503s_f00128_first-turn-arc-full`, `t006.501s_f00152_first-card-face-up`, `t007.218s_f00169_flip-lift-squash`, `t007.340s_f00172_flip-edge-on`, `t008.506s_f00200_two-faces-mismatch`, `t009.084s_f00214_flipback-page-to-blue-pill-fadein`, `t009.505s_f00224_bot-thinking`, `t010.139s_f00239_pill-fadeout-bot-flip`, `t012.888s_f00305_arc-growing`, `t013.338s_f00316_arc-full-player-turn`, `t013.721s_f00325_arc-fading`, `t034.884s_f00833_match-pair-converge`, `t035.416s_f00846_match-pair-enlarged-centre`, `t035.832s_f00856_match-pair-rising`, `t036.050s_f00861_match-pair-under-scorebar`, `t036.632s_f00875_bot-score-1-board-20-cards`. Strips: `anim_3.678-5.924s_deal.png`, `anim_6.835-7.640s_player-flip.png`, `anim_8.838-9.386s_flipback-turn-change.png`, `anim_12.756-13.928s_your-turn-arc.png`, `anim_34.583-36.215s_match-fly-to-score.png`.

## 8. Current build delta
Compared with `Logs/setup-web-playtest/49_MEMORY-gameplay.png` (420x940) and `49_MEMORY-setup-selected.png`. See `49_MEMORY_compare_original-vs-ours.png`.

1. **Mode.** Ours is a single-player 4x4 grid (16 cards, "PAIRS 0/8", "TURNS", "TIME"). The original is **vs Bot** with 22 cards (11 pairs) on MEDIUM in rows 3/4/4/4/4/3, YOU vs BOT score bar, alternating turns and an extra turn after a match.
2. **Page/table.** Ours: dark navy page and purple header strip. Target: coral `#FC9E78` / blue `#59A7D8` page strips (y 0-115 and 1495-1612), black bars, dark translucent table `#353039`@85%.
3. **Header.** Remove the title "Memory", "HARD", Restart, "?" and the PAIRS/TURNS/TIME cards. Add the shared score bar (section 2), "Bot thinking" pill and "Your turn" arc.
4. **Cards.** Ours: purple rounded tiles with a star. Target: yellow `#FFBC27` backs with a white 11 px border, random small tilt, drop shadow; faces with coloured backgrounds and cartoon icons (independently drawn).
5. **Animations.** Add the 1.7 s deal, the 0.5 s 3D flip, 1.5 s mismatch hold with simultaneous flip-back, and the 1.4 s match flight under the score bar.
6. **Bottom.** Remove NEW GAME. The original has no bottom controls.
7. **Setup.** Ours: single PLAY + "Level 1", gear, 5-tier slider. Target: PLAY VS. BOT / PLAY VS. FRIEND, 3-position slider, description "Flip 2 cards and find pairs." (ours has a 3-line rule text).

## 9. Unknowns
- Round end screen (win/lose/draw), what happens with the last pair, and score display on 2-player mode.
- Card counts for other difficulties (EASY/HARD) and whether the deal order/positions are random.
- How "Your turn" behaves when the player keeps the turn after a match (not shown; the bot matched).
- Whether the bot's memory is perfect on MEDIUM; bot delay ranges.
- Sound, haptics, exact easing.
