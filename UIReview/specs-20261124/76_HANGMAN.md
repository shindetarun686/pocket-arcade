# 76_HANGMAN: Hangman. Original recording spec

Source: `C:\Users\shind\Downloads\Screen_Recording_20261124_152114.mp4` (720x1612, variable frame rate, about 23.8 fps). Hangman occupies 28.85-55.84 s.
Method: every frame decoded sequentially with OpenCV at its own timestamp. Per-key state (green letter, dark slash, white tile) is measured in a 52x48 window around each key; gallows/figure growth from red/orange/dark-brown pixel counts; the word from purple/green masks. Coordinates are frame pixels. Show-taps circles are ignored.
Evidence: `frames/76_HANGMAN/` (full frames `76_HANGMAN_tSSS.SSSs_fNNNNN_*.png`, strips `anim_*`, comparison `76_HANGMAN_compare_original-vs-ours.png`).
One MEDIUM word, "SECRETLY" (8 letters), solved with 7 correct and 10 wrong letters, followed by the success overlay. A loss is not shown.

## 1. Time ranges

| t (s) | Phase |
|---|---|
| 28.85-29.8 | Standard (non-versus) setup screen, MEDIUM; PLAY tapped at about 29.75 |
| 29.80-30.30 | Fade to white and white splash |
| 30.333 | Hard cut to the game. The gallows base and post are already drawn; 8 empty slots |
| 30.55-31.93 | Four quick wrong letters V, J, A, F. Beam appears 31.19; brace grows 31.67-31.85 |
| 32.50 | Y correct (last slot), crown animation 32.50-32.85 |
| 33.14 | R correct |
| 35.30 / 35.96 / 36.68 | O, Z, D wrong: rope, head, body |
| 37.14 / 39.17 | S, T correct |
| 41.60 / 42.39 / 44.09 | N, M, H wrong: left arm, right arm, one leg |
| 45.30 | E correct (two slots at once) |
| 49.47 | C correct |
| 51.417 | L correct: word complete, all letters turn green |
| 51.84-52.43 | Gold ring + sparkle sweep over the word |
| 52.596 | CURRENT STREAK 0 to 1 and ALL TIME 0 to 1 |
| 53.63-53.93 | Success overlay fades in: "YEAH, YOU DID IT", Home / PLAY NEXT / Stats |
| about 55.7-55.84 | Home tapped; launcher |

## 2. Layout (frame f1210, t 50.796 s; f720 start)

### Page
- Flat slate blue `#305872` (`#2F5771`-`#365874`), whole screen.

### Header
| Element | Box | Details |
|---|---|---|
| Back | 20-114, 112-206 | White circle, chevron `#CC89AB` |
| "CURRENT STREAK" box | 162-343, 124-202 (182x79) | Near-black navy `#131F2B`, rounded r about 10. Label white bold, x 178-326, y 138-149 (cap 11 px). Number white heavy, x 242-262, y 164-189 (cap 26 px) |
| "ALL TIME" box | 376-558, 124-202, plus a crown tab on top (x 392-541, y 93-123) | Same navy; a dark crown silhouette sits on the tab with two short bars either side. Label "ALL TIME" and number in mint green `#3FDBB9` |
| Language flag | 605-700, 114-208 | White circle with a round UK flag (red `#FA5537`) |

### Card (notebook page)
- Outer purple frame `#915999` x 16-703, y 149-1345 (rounded r about 30), with a darker shadow on the right/bottom (`#814781`).
- Inner paper edge band (light orange `#F8E1B3`, about 25 px) then the cream paper `#FDF5E4`/`#FFF7E6`.
- Two grey ring binders at the top (centres x about 110 and 600, y about 205-290) with dark purple holes.
- Background art inside the gallows area: pale peach hills `#FDEDCC` and two white clouds (around (240,320) and (560,370)).

### Gallows and figure
| Part | Geometry | Colour |
|---|---|---|
| Base (present at start) | x 114-605, y 752-773 (22 px, rounded), a short darker band on its left end | Orange `#FD9441` |
| Post (present at start) | x 207-225 (19 px), y 380-751 | Red `#CE1E2B` |
| Beam (wrong 1) | x 206-461, y 380-400 | Orange-red `#E75836` |
| Brace (wrong 2) | diagonal from about (230,495) to (322,405), about 20 px stroke | Red `#E02A36` |
| Rope (wrong 3) | x 395-406, from the beam down to y about 455 | Dark brown `#342624`, 12 px |
| Head (wrong 4) | ring, outer x 363-438 (about 75 px), centre (400,500), stroke 12 px | `#342624` |
| Body (wrong 5) | x 395-406, y about 540-630 | `#342624` |
| Arms (wrong 6, 7) | from the shoulder (400,545) up/out to about (353,520) and (453,520) | `#342624`, 12 px |
| Leg (wrong 8) | from (400,630) to about (443,703) | `#342624`, 12 px |

The second leg (the final, losing part) was not reached.

### Word
- 8 slots: black `#000000` bars 64x10 px at y 968-977, x 85-149, 154-218, 224-287, 293-357, 362-426, 432-495, 501-565, 570-634 (**pitch 69.3 px**, gap 5 px).
- Revealed letter: purple `#824780`, heavy sans, cap 42 px (e.g. "Y" x 585-619, y 917-958), centred on its slot, baseline about 10 px above the bar.
- Solved word: every letter turns green `#32B747`.

### Keyboard (QWERTY, on the card, no key backgrounds by default)
- Letters dark grey `#424851`, heavy sans, cap 31 px.
- Row 1 (QWERTYUIOP) letter centres x 102.5 + 57.2 k, y 1069 (letters 1054-1084).
- Row 2 (ASDFGHJKL) x 131 + 57.2 k, y 1134.
- Row 3 (ZXCVBNM) x 188 + 57.2 k, y 1199.
- Correct key: letter turns green `#32B747`; a white `#FFFFFF` rounded tile 52x52 (e.g. x 192-243, y 1044-1096) appears behind it.
- Wrong key: a dark brown `#342825` diagonal slash (lower-left to upper-right, about 31x50 px, 8 px stroke) drawn over the grey letter.

### Hint button
- Gold circle `#FDBF2E` x 313-407, y 1269-1362 (95 px, centre 360,1315), overlapping the card's bottom edge, with a white light-bulb icon and a darker gold lower rim.
- White count badge "1" at its upper right (about 40 px, centre about (395,1275)).

## 3. Interactions and animations

### 3.1 Wrong letter (`anim_31.630-31.934s_wrong-letter-brace.png`, `anim_35.841-36.218s_wrong-letter-head.png`)
- The slash is drawn over the key in **about 0.08-0.12 s** (O 35.30-35.34, Z 35.96-36.08, D 36.68-36.79, N 41.60-41.67, M 42.39-42.48), growing along its length. The first one (V) took about 0.35 s, partly hidden by the touch circle.
- The next gallows/figure part is drawn at the same time and **grows along its stroke** over **0.25-0.30 s**: head 35.88-36.18 (ring drawn progressively), body 36.58-36.88, arm 41.47-41.71, arm 42.26-42.51, leg 43.97-44.21; brace 31.67-31.89 (0.22 s); rope 35.26-35.38 (0.12 s). The beam appeared within one frame at 31.19.
- **Mapping caveat**: 10 wrong letters produced only 8 parts. The four quick guesses V, J, A, F (within 1.1 s, partly during each other's animations) produced only the beam and the brace. From O onward the mapping is one letter, one part. See Unknowns.
- No shake, colour flash or sound indicator is visible.

### 3.2 Correct letter (`anim_32.425-32.876s_letter-reveal-crown.png`)
- The letter appears in its slot(s) **at full size in one frame** in purple `#824780`, at the same time as the key letter turns green.
- A purple crown (same purple) appears above the letter and grows from about 10x6 px to **73x48 px** (x 566-639, y 851-899, centre about (602,875)) over **0.21 s** (32.50-32.71), then fades to transparent over about 0.1 s (32.76-32.85).
- Multiple occurrences (E at 45.30) reveal and crown together.
- The key's white tile fades in later, about 0.6-0.75 s after the green letter (Y: 33.14-33.22; R: 33.89-33.98), over about 0.1 s.

### 3.3 Word solved (`anim_51.338-52.928s_word-solved-sparkle.png`)
1. 51.417: the final letter appears and the whole word switches to green `#32B747` instantly; the last letter's crown plays (51.42-51.80).
2. 51.84-52.43: gold `#FCBE2E`-ish rings (about 70 px, one per letter, overlapping) plus small green four-point sparkles sweep across the word, peaking at 51.96-52.05, then dissolve into sparkles by 52.43 (**about 0.6 s**).
3. 52.596: both header numbers change 0 to 1 (instant digit swap). The ALL TIME box pulses for about 1 s afterwards (52.96-53.6).
4. 53.627: the success overlay starts (2.2 s after the solving tap).

### 3.4 Success overlay (`anim_53.593-54.011s_result-overlay-in.png`, f1298)
- Dim: page `#305872` becomes `#382A41` and the cream card `#413342` over **0.30 s** (53.63-53.93). This is a near-opaque plum `#38293E` at about 95%; the card and gallows are still faintly visible.
- Title "YEAH, YOU DID IT": gold `#FCBE2E`, heavy sans, bbox **x 26-693, y 404-470** (cap 66 px, font about 90 px), centred x 360. It appears at 53.68 already almost full size (x 23-697 at 53.76) and settles to 26-693 by 53.93: a small 1.01 to 1.0 scale with a 0.1 s fade.
- Buttons (row y 1062-1177, height 116, rounded r about 14, darker bottom rim):
  - Home: x 22-138 (117 px square), coral red `#D3685E`, white house icon.
  - PLAY NEXT: x 170-549 (380 px), green `#2EB644`, white "PLAY NEXT" x 244-478, y 1104-1133 (cap 30 px).
  - Stats: x 581-698, purple `#905999`, white bar-chart icon.
  - They appear with the overlay, slightly larger (166-553 at 53.68), and settle by 53.85.
- No confetti or particles on the overlay. The overlay was held for 1.9 s before Home was tapped.

### 3.5 Header and other states
- The hint button was not used. The flag button was not used.

## 4. Full flow shown
Launcher, standard setup (MEDIUM), PLAY, white splash, game (gallows base + post already present), guesses, solved word, sparkle, streak +1, success overlay, Home, launcher.

Setup screen (f700, 29.415 s): the standard single-PLAY layout. Art band y 0-593 in red `#A21F0D` (stick-figure poster art); title "HANGMAN", description "Guess all the letters that make up the word before you hang!"; star button; face 293-427, 591-725 (orange for MEDIUM); "MEDIUM" `#FDA806` at y 831-890; slider fill y 975-1044 (orange, 3 positions); **PLAY** button `#FEA805` x 177-544, y 1247-1382 with white "PLAY" (no level label); "?" button `#91599A` x 598-705, y 1264-1365. Page `#FAE7D6`.

## 5. Colours

| Item | Hex |
|---|---|
| Page | `#305872` |
| Header boxes | `#131F2B` |
| ALL TIME label/number | `#3FDBB9` |
| Card frame / shadow | `#915999` / `#814781` |
| Paper / paper edge / hills | `#FDF5E4` / `#F8E1B3` / `#FDEDCC` |
| Gallows base / post / beam / brace | `#FD9441` / `#CE1E2B` / `#E75836` / `#E02A36` |
| Figure, slash | `#342624` |
| Slot bars | `#000000` |
| Revealed letter, crown | `#824780` |
| Correct key letter, solved word | `#32B747` |
| Key letter | `#424851` |
| Hint button | `#FDBF2E` |
| Overlay | `#38293E` at about 95% (page becomes `#382A41`) |
| "YEAH, YOU DID IT" | `#FCBE2E` |
| Home / PLAY NEXT / Stats | `#D3685E` / `#2EB644` / `#905999` |

## 6. Key frames (`frames/76_HANGMAN/`)
`t029.415s_f00700_setup-medium`, `t030.415s_f00720_start`, `t031.140s_f00737_slash-on-key`, `t031.192s_f00738_beam-added`, `t031.748s_f00752_brace-growing`, `t032.600s_f00772_letter-reveal-crown`, `t032.761s_f00776_crown-full`, `t032.928s_f00780_crown-fading`, `t035.301s_f00837_rope`, `t036.004s_f00854_head-growing`, `t036.676s_f00870_body-growing`, `t044.176s_f01050_leg-drawn`, `t045.763s_f01088_double-E-reveal`, `t051.417s_f01224_word-solved-green`, `t051.878s_f01235_sparkle-start`, `t052.012s_f01238_sparkle-peak`, `t052.262s_f01244_sparkle-end`, `t052.928s_f01260_streak-updated`, `t053.711s_f01279_overlay-fadein`, `t054.512s_f01298_result-overlay`. Strips: `anim_31.630-31.934s_wrong-letter-brace.png`, `anim_32.425-32.876s_letter-reveal-crown.png`, `anim_35.841-36.218s_wrong-letter-head.png`, `anim_51.338-52.928s_word-solved-sparkle.png`, `anim_53.593-54.011s_result-overlay-in.png`.

## 7. Current build delta
Compared with `Logs/setup-web-playtest/76_HANGMAN-gameplay.png` and `76_HANGMAN-setup-*.png` (420x940, x1.714). Most visible first.

1. **No card.** Ours draws the gallows in a dark rounded panel on a dark navy page. The original puts everything on a cream notebook card (purple frame `#915999` x 16-703, y 149-1345, binder rings, hills and clouds) on a slate `#305872` page.
2. **Gallows colours and start state.** Ours is a beige/wooden gallows fully built at the start (post, beam and rope). The original starts with only the orange base `#FD9441` (x 114-605, y 752-773) and red post `#CE1E2B` (x 207-225); beam, brace and rope are the first three wrong-guess stages, then head, body, arm, arm, leg (and presumably the second leg). The figure is dark brown `#342624`, 12 px strokes, drawn progressively over 0.25-0.3 s.
3. **Keyboard.** Ours uses 3D grey key caps across the bottom (y about 1130-1310). The original uses bare dark-grey letters (cap 31 px) on the card at y 1054-1214 with pitch 57.2; correct keys turn green with a white 52 px tile, wrong keys get a dark diagonal slash (no greying).
4. **Header.** Replace the title "Hangman", "STREAK 0", Restart and "?" and the LIVES 8/8 / LETTERS 5 cards with the CURRENT STREAK and ALL TIME boxes (`#131F2B`, crown tab on ALL TIME) and the round UK flag button on the right.
5. **Word slots.** Ours shows short thin grey dashes near y 1085. The original has black 64x10 bars at y 968-977 with pitch 69.3; revealed letters are purple `#824780` (cap 42 px) with a crown pop (0.21 s grow, 0.1 s fade).
6. **Bottom controls.** Remove HINT and NEW WORD bars; use the single gold hint circle (95 px, centre 360,1315) with a white count badge.
7. **Win flow.** The word turns green instantly, a gold ring sparkle sweep of about 0.6 s, streak counters +1 at +1.2 s, then the overlay at +2.2 s: plum dim (0.3 s), gold "YEAH, YOU DID IT" (cap 66 px at y 404-470) and the Home / PLAY NEXT / Stats buttons at y 1062-1177.
8. **Setup.** The original Hangman setup uses the standard single PLAY button (orange `#FEA805`, x 177-544, y 1247-1382, no "Level" label) and a red poster band `#A21F0D`. Ours shows "PLAY / Level 1" in green with a gear button. Keep the approved four-tier slider.
9. **Mistake budget.** Ours shows LIVES 8/8 (presumably 8 mistakes). The original drew 8 parts for 10 wrong letters at MEDIUM and had not lost; confirm the rule (see Unknowns) before changing the model.

## 8. Unknowns
- The exact mistakes-to-parts mapping: four rapid wrong guesses produced only two parts (beam, brace). Either fast taps during an animation do not advance the drawing, or the stage count differs per difficulty. The total allowed mistakes and the loss screen are not shown.
- What the hint does, what the flag button opens (word language), Stats and PLAY NEXT behaviour.
- The periodic 1.0 s pulse seen on the R key area (46.43, 47.43, ...) may be an idle hint cue; unconfirmed.
- Sound and haptics; exact easing.
