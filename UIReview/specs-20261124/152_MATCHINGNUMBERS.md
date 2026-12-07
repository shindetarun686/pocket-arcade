# 152_MATCHINGNUMBERS: Matching Numbers. Original recording spec

Source: `Screen_Recording_20261124_152006.mp4`. The file is 720x1612 with a variable frame rate of about 23.5 fps. It has 530 decoded frames and runs 0 to 22.59 s.
Method: every frame was decoded with OpenCV. Measurements come from blue/orange/yellow colour masks, connected components and row/column profiles. Coordinates are frame pixels. Show-taps circles and the ad banner (y 1512-1612) are ignored.
Evidence frames are in `frames/152_MATCHINGNUMBERS/`. `orig_*` files are full-resolution frames; `anim_*` files are per-frame strips labelled with frame number and timestamp.

## 1. Time ranges

| t (s) | Phase |
|---|---|
| 0.00-0.50 | Launcher; the Matching Numbers card is tapped |
| 0.54-1.09 | Setup screen fades in |
| 1.09-2.97 | Setup screen, MEDIUM (3-step slider), "PLAY" with no level subtitle |
| about 2.85 | PLAY tapped |
| 3.00-3.25 | Cross-fade to white (`anim_3.013-3.337s_play-to-splash.png`) |
| 3.25-3.69 | "OFFLINE GAMES" splash |
| 3.708 | Hard cut to the "Continue your previous game?" dialog over the previous saved board (MEDIUM MODE score 5) |
| 5.17 | RESTART tapped. The button reacts 5.21-5.26 |
| 5.425 | Hard cut to a fresh board: MEDIUM MODE 0, ALL TIME 5, "Stage 1" |
| 10.71-12.26 | Pair 1 (6 above 6, vertical): select, match, "+1" flies to the score; score 0→1 |
| 18.27-18.42 | Hint used: the pair 6 (r2c4) and 4 (r3c5) is highlighted orange |
| 19.02-20.59 | Pair 2 (diagonal, sum 10) matched. "Well Spotted!" banner shown 20.00-22.00. Score 1→2 at 20.59 |
| 22.48 | Tap on an empty cell: no change. The recording ends |

No end-of-stage, row compaction, "Add" or game-over behaviour is shown.

## 2. Layout (fresh board f0200 at 8.845 s)

### Background
- The page is pure white `#FFFFFF`.

### Header (no circular button backgrounds)
| Element | Box | Details |
|---|---|---|
| Back arrow | 53-78, 138-180 | `#CC89AB` chevron, no circle |
| Restart icon | 620-678, 133-185 | `#CC89AB` circular arrow, no circle |
| Mode score pill | 161-343, 124-202 (183x79, radius about 12) | Fill `#60625F`. Label "MEDIUM MODE" `#FFFFFF`, bold, cap 16 px, x 178-327, y 136-152. Value "0" `#FFFFFF`, heavy, cap 28 px, centred at x 252, y 163-190 |
| All-time pill | 376-558, 124-202, plus a crown | Same pill. A grey crown/tiara above it (y 93-124) with two side bars at x 392-435 and 498-541, y 111-119, all `#60625F`. Label "ALL TIME" teal `#37E3BA`/`#39DFB8`, cap 18 px, x 416-517, y 136-153. Value "5" teal, cap 30, y 162-191 |
| Stage label | "Stage 1", x 312-407, y 258-285 | `#ABACC3` (lavender grey), heavy, cap about 22 px, centred at x 360 |

### Board ("ruled paper")
- Outer border: 3 px `#AAABC2` on the left (x 30-32), right (x 687-689) and top (y 298-300). The board runs from y 298 to about 1290. The bottom 40 px (y 1248-1290) is a soft grey gradient strip (`#E8E6F0`→`#EEEEEE`) that looks like the page continues or curls.
- 9 columns of 73 px (x 33-687), with column lines at x 103, 176, 249, 322, 395, 468, 541 and 614. Rows are also 73 px; row lines are at y 371, 444, 517, 591, 664, 737, 810, 883, 956, 1029, 1102, 1175 and 1248, giving 13 visible rows. Interior grid lines are 3 px `#E6E6E6` on white cells.
- Digits: near-black `#181A21`, regular weight geometric sans, cap height 45-46 px (font about 64 px), centred in the cell.
- Removed digits stay in place as ghosts in `#E8EAED`. There is no compaction in this recording.
- Fresh Medium board after restart (42 numbers, filling row by row):

```
r0: 2 5 8 9 5 4 7 4 5
r1: 3 1 6 7 8 9 2 1 2
r2: 5 2 6 9 6 7 5 4 5
r3: 3 1 3 7 8 4 5 8 1
r4: 5 8 5 6 9 3
```

### Bottom controls (right-aligned; there is no Undo)
| Element | Box | Details |
|---|---|---|
| Hint | circle x 411-520, y 1333-1447 (centre 465,1394, about 110 px) | `#FDBE2E` 3D with a rim; white bulb. Badge "1" at (499,1354), a white disc with a grey ring and a dark `#484B54` digit. Label "Hint" `#FEBD2E`, y 1455-1477 |
| Add | circle x 578-686, same y (centre 632,1394) | White "+" icon. Badge "5" at (666,1354). Label "Add" |
| After the free hint | Badge "1" replaced by a green video badge at the lower-right of the Hint button | |

### Continue dialog (f0100 at 4.676 s)
- Full-screen overlay: `#42354A` (dark purple, nearly opaque). The underlying board (previous game, score 5) is faintly visible.
- Title: "Continue your / previous game?" `#FEBD2C`, heavy rounded sans, 2 lines in y 346-532 (cap about 60 px, font about 80 px). It spans nearly the full width (x 24-700).
- RESTART button: x 64-343, y 1066-1185, fill `#D56A61`, bottom lip `#CD605A` (about 8 px). White heavy text, cap about 34.
- CONTINUE button: x 376-655, y 1066-1185, fill `#31B949`, lip `#2FB041`. White heavy text.

## 3. Interactions and animations

### 3.1 Select and match: pair 1, vertical equal 6/6 (`anim_10.672-12.291s_pair1-vertical.png`)
| t (s) | Blue element (bbox) | Event |
|---|---|---|
| 10.712 | — | Tap on r1c2 ("6") |
| 10.844 | Light fill `#B4DFFC`, full cell x 180-249, y 374-443 | Selected state, about 0.13 s after touch. The digit stays black |
| 10.918 | — | Tap on r2c2 |
| 11.001 | Solid `#1888FC`, two 64x64 squares at (182,378) and (182,450) joined by a bar | Both cells become solid blue squares (inset about 4 px) joined by a connector. The digits disappear and the cells become ghosts |
| 11.05-11.21 | Width 53→48→40→29→24 px, height 127→96 | The squares shrink into the connector, leaving a thin bar between the two centres |
| 11.258 | 33x98 | Light-blue 4-point sparkle stars appear at both ends; a small "+1" tag appears at the midpoint |
| 11.29-11.375 | "+1" label grows 76→105→112x66 (peak) | "+1" pill pops: `#2F83EE` fill, white bold "+1" |
| 11.42-11.59 | 108x62 → 101x56 → 97x48 → 92x45 → 85x43 | Shrinks to its resting size. The sparkles fade by about 11.63 |
| 11.59-11.96 | 85x42 at (172,388)-(256,430) | Hold for about 0.37 s |
| 11.96-12.18 | Centre (214,409)→(219,381)→(224,349)→(235,290)→(240,250)→(249,207); size 85→78→72→58→49→38 px | Flies up to the MEDIUM MODE value (about 252,177), shrinking. It disappears at 12.23 |
| 12.26 | — | Score changes 0→1 |

- Total time from second tap to score update: 1.34 s.

### 3.2 Hint (`anim_18.268-20.057s_hint-pair-diagonal.png`)
- 18.268: Hint tapped. At 18.419 (+0.15 s), both cells of a valid pair (6 at r2c4, 4 at r3c5) fill with orange `#FDBE2D` in one frame. There is no fade and the digits stay black. The Hint badge changes to the video badge.
- The orange highlight persists until the user taps the cells.

### 3.3 Pair 2: diagonal sum to 10
| t (s) | Event |
|---|---|
| 19.015 | Tap the 4 (r3c5) |
| 19.170 | That cell turns light blue `#B3DEFC`; the selection replaces the orange |
| 19.227 | Tap the 6 (r2c4) |
| 19.341 | Both cells become solid `#1687FC` 70x69 squares, joined by a diagonal connector |
| 19.38-19.56 | Squares shrink 70→66→64→56→52 px, leaving a diagonal line |
| 19.589 | Small "+1" tag appears near the upper cell |
| 19.64-19.72 | "+1" pops 84x44 → 92x54 → 96x56 (peak). Sparkles appear at both cell centres. The connector line fades by 19.72 |
| 19.92 | "+1" rests at 82x42, (318,390)-(399,431). The sparkles are gone by about 19.97 |
| 20.30-20.50 | "+1" flies to the mode score, as in pair 1 |
| 20.588 | Score 1→2 |

Note: in both pairs the resting "+1" sits at y 388-431, horizontally centred on the column of the upper or first-matched cell. The exact anchor rule is unknown.

### 3.4 "Well Spotted!" banner (`anim_19.920-22.083s_well-spotted.png`)
- Shown only after pair 2 (the hint-assisted, diagonal pair). It was not shown after pair 1.
- Position: centred at x 360, just below the last number row. The emoji overlaps row 4's bottom edge.
  - Emoji 😉/🙂 (yellow, about 117x115) at x 301-417, y 644-759.
  - Box: x 113-606, y 737-854 (494x118). White fill with a 5 px `#EEEEEE` border and square corners.
  - Text "Well Spotted!" in `#0047FD`, bold sans, bbox x 156-556, y 774-828 (cap about 41 px, font about 56 px).
- Scale over time, using the text width (settled = 401 px):

| t (s) | Scale | Note |
|---|---|---|
| 20.005 | 0.75 | Appears |
| 20.057 | 1.06 | |
| 20.088 | 1.13 | Peak |
| 20.137 | 1.12 | |
| 20.17 | 1.10 | |
| 20.22 | 1.03 | |
| 20.25 | 1.00 | Settled |
| 20.67-21.21 | 1.00 | The emoji winks |
| 21.80 | 1.02 | |
| 21.83 | 1.06 | |
| 21.87 | 1.09 | Exit swells first |
| 21.92 | 1.02 | |
| 21.96 | 0.67 | |
| 22.00 | 0 | Gone |

- The banner is visible for 2.0 s. The entry pop takes about 0.25 s and the exit about 0.16 s.

### 3.5 Continue / Restart
- The dialog appears instantly at 3.708 after the splash.
- Tapping RESTART (5.17) gives a brief press response (bbox grows to x 59-348, y 1064-1187 at 5.21-5.26, about +2%). The fresh board then cuts in at 5.425 with no transition animation.

## 4. Full flow shown
1. Launcher.
2. Setup screen. It differs from the other two games (section 7).
3. PLAY.
4. White splash.
5. Continue? dialog (a saved game existed).
6. RESTART.
7. Fresh Stage 1 board.
8. Pair 1 (+1, score 1).
9. Hint, then pair 2 (+1, Well Spotted!, score 2).
10. End.

Setup screen (`orig_t02.010s_f0040_setup-medium.png`):
- Art band: y 0-593, a blue tint `#62A9BD` over the number-grid poster.
- Title "MATCHING NUMBERS" is left-aligned beside the back button. There is no gear button; the star button is at the right.
- Description: "Find and match pairs of numbers that are the same or add up to 10. Clear all the possible pairs from the board and try to remove every number." 5 lines.
- Body `#FEF2E6`, with a MEDIUM face and label.
- The slider is short (outer x 146-573, y 962-1056): a three-position orange → grey track, implying 3 tiers in the original.
- PLAY button (176-544, 1246-1383) has no "Level N" subtitle.

## 5. Colour table
| Use | Hex |
|---|---|
| Page and cells | `#FFFFFF` |
| Board border | `#AAABC2` |
| Grid lines | `#E6E6E6` |
| Digits / removed ghost | `#181A21` / `#E8EAED` |
| Stage label | `#ABACC3` |
| Score pills / crown | `#60625F` |
| Mode label and value | `#FFFFFF` |
| All-time label and value | `#37E3BA` |
| Header icons | `#CC89AB` |
| Selected cell | `#B4DFFC` |
| Matched squares / connector | `#1888FC` (`#1687FC`) |
| "+1" pill | `#2F83EE`, white text |
| Sparkles | light cyan, about `#B7EEFF` |
| Hint pair highlight | `#FDBE2D` |
| Well Spotted text / box border | `#0047FD` / `#EEEEEE` |
| Hint/Add buttons | `#FDBE2E`, label `#FEBD2E` |
| Continue overlay / title | `#42354A` / `#FEBD2C` |
| RESTART / lip | `#D56A61` / `#CD605A` |
| CONTINUE / lip | `#31B949` / `#2FB041` |

## 6. Key frames
- `orig_t02.010s_f0040_setup-medium.png`: setup.
- `orig_t03.254s_f0070_splash.png`: splash.
- `orig_t04.676s_f0100_continue-dialog.png`: Continue dialog.
- `orig_t08.845s_f0200_fresh-board.png`: reference layout.
- Pair 1: `orig_t10.877s_f0249_first-selected.png`, `orig_t11.001s_f0252_pair-solid-connector.png`, `orig_t11.209s_f0257_connector-collapsed.png`, `orig_t11.375s_f0261_plus1-pop-sparkles.png`, `orig_t11.756s_f0270_plus1-settled.png`, `orig_t12.093s_f0278_plus1-flight.png`, `orig_t12.291s_f0283_score-incremented.png`.
- Hint and pair 2: `orig_t18.623s_f0435_hint-orange-pair.png`, `orig_t19.251s_f0450_hint-first-tapped.png`, `orig_t19.341s_f0452_hint-pair-solid.png`, `orig_t19.558s_f0457_diagonal-connector.png`, `orig_t19.720s_f0461_sparkles.png`.
- Banner: `orig_t20.088s_f0470_well-spotted-overshoot.png`, `orig_t20.303s_f0475_well-spotted-settled.png`, `orig_t20.920s_f0490_well-spotted-wink.png`, `orig_t21.958s_f0515_well-spotted-exit.png`.
- `orig_t22.545s_f0529_final.png`: last frame.
- Animation strips: `anim_*.png`.

## 7. Current build delta
Compared with `Logs/setup-web-playtest/152_MATCHINGNUMBERS-gameplay.png` and `152_MATCHINGNUMBERS-setup-*.png` (420x940; ×1.714).

Visual:
1. Theme: the build uses a dark teal page with a dark header bar and three dark stat cards ("SCORE 0", "BEST 0", "LEFT 18"). The original is a pure white page. It has a pink back chevron and restart icon (no circles), and two dark-grey pills: "MEDIUM MODE / 0" in white, and "ALL TIME / 5" in teal with a crown. A "Stage 1" lavender label sits above the board. Remove the "LEFT" counter and the "?" button from gameplay.
2. Board: the build has 6 columns of rounded white 3D tiles with multicoloured digits, inside a dark rounded panel. The original is a ruled-paper grid: 9 columns x 73 px, 3 px `#E6E6E6` lines, a `#AAABC2` outer border, plain black regular-weight digits (`#181A21`, 64 px font) and empty ruled rows below the numbers down to y about 1290.
3. Initial count: the build's Easy capture shows 18 numbers. The original Medium starts with 42 numbers (4 full rows + 6) at 9 per row.
4. Removed numbers: the original keeps them as light-grey ghosts `#E8EAED` in place. Verify that the build does not delete or compact them immediately.
5. Bottom controls: the build has four buttons ("HINT", "SHUFFLE", "ADD", "UNDO"). The original has only Hint (badge 1 free) and Add (badge 5), both yellow 3D circles at the bottom-right (centres x 465 and 632, y 1394) with yellow labels. There is no Shuffle or Undo.
6. Setup: the build uses a purple-tinted art band with a centred title and a gear button. The original uses a blue `#62A9BD` band, a left-aligned title, no gear, and a PLAY without "Level 1". The original slider has 3 positions; the user-approved 4-tier project rule overrides this, so keep 4 tiers but treat this as a documented deviation. The copy differs: the build says "Tap two numbers that are equal or that add up to 10."

Flow/animation:
1. Add the "Continue your previous game?" dialog (RESTART / CONTINUE) when a saved board exists.
2. Selection: first tap fills the cell light blue `#B4DFFC` (about 0.13 s after touch).
3. Match: both cells turn into solid blue squares with a connector (0 s); they shrink into a line over about 0.2 s; sparkles appear at both ends; a "+1" pill pops (peak 1.3x at about +0.37 s) and settles. After holding about 0.37 s it flies to the mode score in about 0.22 s, and the score then increments. Total about 1.3 s.
4. Hint: orange `#FDBE2D` fill on both cells of a valid pair, instant. After the free hint, the badge becomes the video badge.
5. "Well Spotted!" banner: emoji + bordered box, pop 0.75→1.13→1.0 over 0.25 s, 2.0 s visible, wink, swell-then-shrink exit 0.16 s. The trigger rule is unknown (see below).

## 8. Unknowns
- What triggers "Well Spotted!": it appeared after the hint pair (diagonal) but not after pair 1 (vertical). It could be hint use, diagonal matches, distance, or chance.
- The "+1" resting-position rule (both observations: y 388-431, x centred on the column of the upper cell).
- Row removal and compaction when a full row is cleared (not shown). "Add" behaviour (copying remaining numbers to the end) and its animation. Stage completion. Invalid-pair feedback (no invalid tap was shown). Deselect behaviour.
- Whether non-adjacent pairs (across gaps or wrapping rows) are animated differently.
- CONTINUE path (not taken).
- Board size and starting count for other tiers. The original setup slider shows 3 positions.
