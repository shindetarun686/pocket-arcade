# 111_NUMBERSUMS: Cross Sums. Original recording spec

Source: `C:\Users\shind\Downloads\WhatsApp Video 2026-11-24 at 3.24.34 PM (1).mp4` (WhatsApp re-encode, 576x1296, about 23.1 fps, 549 frames, 23.77 s). Game occupies 1.09-22.0 s (an interstitial ad follows; ignored).
Method: every frame decoded sequentially with OpenCV; times are `CAP_PROP_POS_MSEC`. Measurements are made on frames upscaled to the 720x1612 reference. **Coordinate convention: ref x = px x 1.25, ref y = px x 1612/1296 (1.2438)** (back button measures x 18-114, y 112-208 as in native specs). Colours are medians over flat areas.
Evidence: `frames/111_NUMBERSUMS/` (full frames `111_NUMBERSUMS_tSSS.SSSs_fNNNNN_*.png`, strips `anim_*`).
Labels: **[O]** observed, **[A]** APK static evidence (`apk-ui-analysis-20261124/111_NUMBERSUMS.md`), **[I]** inferred, **[?]** unknown.

A resumed MEDIUM "Level 1" (one life already lost, one cell already erased): two correct erases, a mistake (life lost), a third erase, a second mistake (last life lost), **"Level Failed" Save Me modal**, NO THANKS, level reset, **"LEVEL FAILED"** final screen, PLAY AGAIN. No completion, no hint use, no Confirm mode use.

## 1. Time ranges

| t (s) | Phase |
|---|---|
| 0-1.05 | Launcher, ignored |
| 1.09-1.38 | Setup fades in (0.3 s) |
| 1.38-2.80 | Setup MEDIUM, "PLAY / Level 1" |
| 2.84-3.60 | Slider dragged right: MEDIUM to HARD (2.97-3.05) to EXTRA HARD (3.21-3.35) |
| 3.80-4.22 | Dragged back: HARD (3.92-4.00) to MEDIUM (4.10-4.22) |
| 5.50 | PLAY tapped |
| 5.549-5.667 | Fade to white (0.12 s) |
| 5.67-6.17 | White "OFFLINE GAMES" splash |
| 6.138 | Banner ad appears at the bottom (y 1513-1612) |
| 6.220 | Hard cut to the game |
| 10.39-10.84 | Erase r4c2 ("5"), then r3c2 ("1") 10.62-10.97 (section 3.2) |
| 11.21-11.80 | Mistake on r2c2 ("2"): red flash + heart 2 lost (section 3.3) |
| 14.47-14.88 | Erase r0c2 ("9") |
| 16.76-17.33 | Mistake on r2c0 ("4"): red flash + heart 1 lost (last life) |
| 17.385-17.67 | "Level Failed" modal + dim fade in (0.28 s); banner ad hidden |
| 18.46-18.51 | NO THANKS tapped |
| 18.541 | Modal gone instantly; board with **three white hearts** |
| 18.833 | Level resets: all numbers restored, three red hearts, banner ad back |
| 19.750-20.00 | "LEVEL FAILED" overlay fades in (0.25 s) |
| 21.05 | PLAY AGAIN tapped |
| 21.17-21.30 | Fade to white; splash; interstitial ad from 22.05 (ignored) |

Row/column indices: rows r0-r4 top to bottom, columns c0-c4 left to right (playable cells only).

## 2. Layout (f161, 6.922 s; `111_NUMBERSUMS_t006.922s_f00161_board-initial.png`)

### Page
Flat pale blue **`#E1EEF6`** (APK camera `#F7E6DB` [A] is not the visible colour). Banner ad x 40-644, y 1513-1612 (ignore; hidden under modals).

### Header
| Element | Box | Details |
|---|---|---|
| Back | x 18-114, y 112-208 | White circle, chevron `#CC89AB` |
| Restart | x 606-702, y 112-207 (96 px, centre 654,160) | White circle, pink circular-arrow icon `#CC93AA` x 623-679, y 134-184 |
| Difficulty pill | x 270-449, y 119-146 (179x27) | Grey-mauve `#ACA6B0`; "MEDIUM" white bold, cap 12 |
| "Level 1" | x 297-422, y 157-187 | Mauve **`#96617A`** (TopBar altLevelTextColor `#9C5878` [A]), heavy, cap 30 |
| Gear | **none in game** | |
| Hearts | three, centres x **306, 360, 414**, y **320**; each about 37x33 (bbox of two hearts x 289-378, y 304-337) | Full: red `#C33624` (darker lower half, small highlight). Lost: plain **white** `#FFFFFF` heart, same size |

### Board (5x5)
- Column targets: 5 rounded tiles (radius about 10) **96x95**, x 143-239, 255-351, 368-464, 481-576, 593-689 (pitch **112.5**), y **417-511**. Fill light blue **`#B4D7F3`**, digit dark `#34353B` (regular weight, cap about 38 px, font about 52).
- Row targets: 5 tiles x **30-126**, y 529-623, 641-735, 753-847, 865-959, 977-1071 (pitch **112**).
- Playable cells: white `#FFFFFF` squares about **104 px** with about 8 px gutters of pale blue-grey `#DCE6EB`, forming a grid x **138-695**, y **525-1077**. Cell centre (r,c) = (191 + 112.5c, 577 + 112r). No outer frame beyond the gutter colour.
- Digits: dark `#34353B`, regular rounded sans (not bold), cap about 46-48 px (digit "6" bbox 33x48), centred.
- Erased cell: plain white, empty.

### Bottom controls
| Element | Box | Details |
|---|---|---|
| Erase/Confirm toggle | track pill light blue `#ACD2E9` x about 300-463, y about 1215-1313; knob white circle x 252-358, y 1212-1318 (**106 px**) with a 6-8 px light-blue ring (outer 244-365, y 1204-1324) | Knob on the **left** = Erase mode: dark eraser outline icon in the knob; light-blue pencil-in-circle icon in the free track end at about (415,1265). Not toggled in this recording |
| Hint | circle x 578-676, y 1215-1314 (**98 px**, centre 627,1264) | **Pink `#E573A2`** (Fill/Fill2/Word Guess style pink [A]), white bulb with rays; no label |
| Hint badge | white disc x 640-678, y 1208-1249 (about 38 px), grey ring, black "1" | One free hint |

## 3. Interactions and animations

### 3.1 Entry
Hard cut at 6.220 to the complete board (no board pop-in). [O]

### 3.2 Erase (correct removal; `anim_10.336-10.969s_erase-disc-collapse.png`)
- Touch-down (10.39): the digit greys to about 50% (`#9A9BA0`).
- Release (10.507): the digit is gone and a **light grey disc the size of the cell (about 100 px)** appears and collapses while darkening: about 100 px `#E8E8EA` (10.507), 85 px mid grey (10.540), 60 px `#5A5F68` (10.591), 48 px (10.624), 32 (10.672), 22 (10.708), 10 (10.757), 0 (10.84). **About 0.33 s**, ease-in. Final colour dark slate `#3E444E`.
- A second erase can start while the first disc is still collapsing (r3c2 at 10.62).

### 3.3 Mistake (erasing a needed number; `anim_11.206-11.834s_mistake-red-flash-heart-loss.png`)
- Touch at 11.21; at **11.339** the cell fills salmon red **`#FD8479`** (digit drawn lighter on it) and **the digit is kept**.
- The red fades back to white over **0.4 s** (11.34-11.75), with a slightly darker red 3-4 px inner border visible during the fade (`#FC9E92` 11.389, `#FDC0B7` 11.474, `#FEDCDD` 11.552, `#FEF4F4` 11.668).
- Same frame (11.339): the rightmost red heart turns bright orange-red (`#FF5A3C`), **scales to about 1.2x and rises** (about 20 px) while fading: 11.34-11.50 grow/rise, 11.50-11.80 rise further and fade out. A **white heart** is revealed in place. Total about 0.46 s.
- Second mistake: 16.843 (r2c0), heart 1 lost 16.84-17.33 (same animation).

### 3.4 Last life lost: "Level Failed" modal (f420, 17.719 s; `t017.719s_f00420_level-failed-modal`)
- Starts **0.05 s after the heart animation ends** (17.385). Dim and modal fade in together over **0.28 s** (17.385-17.67). Banner ad hidden.
- Dim result: `#3F3445`-`#403347` over the `#E1EEF6` page (board still faintly visible).
- Title "**Level Failed**" (mixed case) white heavy, x **113-606**, y **396-466** (cap about 55, font about 75).
- Body "Tap 'Save Me' to receive an / extra life to finish the level" white bold, 2 lines, x **33-685**, y **795-891** (cap about 34).
- **NO THANKS**: purple **`#936199`** rounded rect (radius about 16) x **27-268**, y **1069-1188** (241x119), darker bottom lip `#8A5590`; white heavy two-line "NO / THANKS" x 59-233, y 1091-1164.
- **SAVE ME!**: green **`#25A241`** rounded rect x **303-692**, y **1069-1188** (389x119), darker lip `#1E9238`; white disc x 322-406, y 1088-1168 (84 px) holding a red heart `#EC4E3C` (x 338-391, y 1108-1157); small green video-ad badge (about 30 px, clapper icon) at the disc's lower right (centre about 395,1157); "SAVE ME!" white heavy x 448-653, y 1112-1143 (cap 31).
- No countdown or timer was visible.

### 3.5 NO THANKS and reset
- NO THANKS at about 18.46-18.51; modal and dim disappear **instantly** at 18.541.
- 18.541-18.72: board as it was, hearts all **white**, no ad.
- **18.833**: the level resets in one frame: all erased numbers restored, three red hearts, banner ad back.

### 3.6 "LEVEL FAILED" final screen (f476, 20.134 s; `t020.134s_f00476_level-failed-final`)
- Fades in **0.92 s after the reset**, over 0.25 s (19.750-20.00), over the reset board.
- Dim `#3F3647`-`#403345`.
- Title "**LEVEL FAILED**" (caps) white heavy, x **92-630**, y **407-464** (cap 57). No body text.
- **Home** button: coral `#DE715D` square, rounded (radius about 16), x **88-207**, y **1069-1188** (119 px), darker lip `#D36A59`; white house icon x 116-179, y 1100-1157.
- **PLAY AGAIN**: green `#24A23F` x **242-632**, y **1069-1188** (390x119), lip `#229D3A`; white heavy "PLAY AGAIN" x 306-568, y 1112-1143.
- (Minesweeper's final screen shows Home / PLAY NEXT / Stats; Cross Sums shows Home / PLAY AGAIN only, matching `forceShowPlayAgainInGameOver=1` [A].)
- PLAY AGAIN: tap at 21.05, fade to white 21.17-21.30 (0.13 s), splash, then (in this recording) an interstitial ad.

## 4. Completion
Not shown. APK: own "Level complete!" popup (`#075887`, 119.6pt) on a light cover `#E1F2F3C5` with white glows, plus the NextLevel transition [A].

## 5. Tutorial / hints
No in-game toast. Hint not used. Tutorial is 5 paged steps behind the setup "?" [A].

## 6. Setup screen (f40, 1.750 s; `t001.750s_f00040_setup-medium`)
Shared setup layout with these specifics:
- Art band y 0-596: bright blue `#0088BA` with faint large digits/grid art.
- Back (left) + title "**CROSS SUMS**" white heavy x 176-546, y about 140-185 + **gear** white circle x 608-701, y 113-206 (pink gear icon).
- Description (white bold, 5 centred lines, x 36-685, y 249-339... to about 450): "Mark the numbers so that the sums / in each row and column match the / numbers on the side of the board. / Remove the ones that don't match. / Each puzzle has a unique solution."
- Star button white circle at about (654,525).
- Face icon centre (360,655); "MEDIUM" orange `#FDA906`, x 186-534, y 831-894.
- Slider: white track x 93-626, y 950-1069 (wider than Chess). **Four tiers**; MEDIUM knob at about x 280. Fill = tier colour; knob = darker shade; the unfilled part is grey `#69686D` with a gradient to indigo `#535CC0` at the right end.
- Tiers seen: MEDIUM orange (`#FDA703`), HARD coral (`#FF6A4A`-ish, PLAY `#FE8D27`), EXTRA HARD indigo (`#5E66B9`, PLAY `#545EBF`, face dark indigo). Colours interpolate continuously while dragging; label changes with a vertical cross-slide (old label moves up and fades, new label rises from below, about 0.15 s) (`anim_2.844-4.217s_setup-slider-drag-tiers.png`).
- PLAY orange `#FFA800` x 175-545, y 1246-1383 with "Level 1"; **"?"** purple `#98629F` rounded square x 600-706, y 1264-1364.

## 7. Colours

| Item | Hex |
|---|---|
| Page | `#E1EEF6` |
| Target tiles | `#B4D7F3` |
| Cells / gutters | `#FFFFFF` / `#DCE6EB` |
| Digits | `#34353B` |
| Mistake flash | `#FD8479` fading to white |
| Erase disc (end) | `#3E444E` |
| Hearts full / lost | `#C33624` / `#FFFFFF` |
| Level text / pill | `#96617A` / `#ACA6B0` |
| Toggle track / knob ring | `#ACD2E9` / light blue |
| Hint | `#E573A2` |
| Modal dim | about `#3F3445` |
| NO THANKS / SAVE ME! / heart | `#936199` / `#25A241` / `#EC4E3C` |
| Home / PLAY AGAIN | `#DE715D` / `#24A23F` |

## 8. Key frames (`frames/111_NUMBERSUMS/`)
`t001.750s_f00040_setup-medium`, `t003.009s_f00070_setup-slider-hard`, `t003.592s_f00084_setup-extra-hard`, `t006.922s_f00161_board-initial`, `t010.540s_f00248_erase-disc-collapse`, `t011.389s_f00268_mistake-red-cell-heart-pop`, `t017.467s_f00414_level-failed-modal-fadein`, `t017.719s_f00420_level-failed-modal`, `t018.541s_f00440_after-no-thanks-white-hearts`, `t018.833s_f00445_board-reset-3-hearts`, `t019.800s_f00468_level-failed-final-fadein`, `t020.134s_f00476_level-failed-final`, `t021.208s_f00502_play-again-fade-white`. Strips: `anim_10.336-10.969s_erase-disc-collapse.png`, `anim_11.206-11.834s_mistake-red-flash-heart-loss.png`, `anim_2.844-4.217s_setup-slider-drag-tiers.png`.

## 9. Current build delta (vs `Logs/setup-web-playtest/111_NUMBERSUMS-gameplay.png`, 420x940, x1.714)
1. **Theme.** Ours: dark navy page, white panel with grey bevelled tiles and bold digits. Target: pale blue `#E1EEF6` page, light-blue target tiles `#B4D7F3`, flat white cells with pale gutters, regular-weight dark digits, no panel.
2. **Header.** Remove title "Cross Sums", "EASY / PUZZLE 1", "?" and LIVES/TIME/MISTAKES cards. Add pill + mauve "Level N", Restart (keep), and three heart icons centred at y 320.
3. **Grid geometry.** Targets top y 417-511 and left x 30-126; cells 104 px at pitch 112.5 (x 138-695, y 525-1077). Ours has the targets inside the panel.
4. **Bottom.** Replace KEEP/ERASE/HINT/UNDO/NEW PUZZLE bars with the Erase/Confirm knob toggle (left, knob centre about 305,1265) and the pink 98 px hint circle (627,1264) with count badge. No Undo, no New Puzzle.
5. **Feedback.** Erase: grey disc collapse 0.33 s. Mistake: red flash 0.4 s and heart pop/rise to white heart; digit stays.
6. **Failure flow.** Add the Level Failed Save Me modal (0.28 s fade), instant dismissal on NO THANKS, level reset 0.3 s later, then LEVEL FAILED with Home + PLAY AGAIN (0.25 s fade, 0.92 s after reset). The original Save Me requires a rewarded ad; an offline replacement must be independently designed.
7. **Setup.** Ours: EASY green, 5-tier gradient. Original: 4 tiers (MEDIUM/HARD/EXTRA HARD seen, plus presumably EASY), blue art band `#0088BA`, the five-line description above.

## 10. Unknowns
- Confirm mode visuals (circled numbers), row/column completion frames, notes counter, auto-finish (APK settings only).
- Level-complete popup and transition timing; hint behaviour.
- What SAVE ME! restores (one heart, assumed) and whether the board is kept.
- EASY tier colour on this screen (not shown; shared setup uses green for EASY elsewhere).
