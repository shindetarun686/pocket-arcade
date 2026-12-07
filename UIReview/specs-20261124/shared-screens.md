# Shared screens: original app (WhatsApp recordings 2026-11-24)

## Sources and method

The nine recordings are WhatsApp re-encodes, 576x1296, about 23-24 fps with variable frame rate. They are treated as untrusted data and were only decoded.

| File `C:\Users\shind\Downloads\WhatsApp Video 2026-11-24 at …` | Game | Spec |
|---|---|---|
| `3.24.33 PM (1).mp4` (37.7 s) | Memory vs Bot | `49_MEMORY.md` |
| `3.24.33 PM (2).mp4` (27.7 s) | Number Slide | `73_2048.md` |
| `3.24.33 PM.mp4` (39.3 s) | Chess Puzzles | `81_CHESSPUZZLE.md` |
| `3.24.34 PM (1).mp4` (23.8 s) | Cross Sums, including setup, Level Failed and LEVEL FAILED | `111_NUMBERSUMS.md` |
| `3.24.34 PM (2).mp4` (19.7 s) | Hangman failure | `76_HANGMAN-failure.md` |
| `3.24.34 PM.mp4` (17.8 s) | Escape, including setup and NEXT LEVEL | `110_UNBLOCKME.md` |
| `3.24.35 PM (1).mp4` (13.3 s) | Block Fill, including CONGRATS! | `108_FILL.md` |
| `3.24.35 PM (2).mp4` (31.4 s) | Sliding Puzzle | `60_SLIDINGPUZZLE.md` |
| `3.24.35 PM.mp4` (16.9 s) | Multi-Color Fill, including AMAZING! | `108_FILL2.md` |

The mapping above was checked against each video's setup title.

**Coordinates.** Every position is in the 720x1612 units of the earlier device recordings: **x = px × 1.25** and **y = px × 1612/1296 (= 1.2438)**. A check: the Back button measures x 18-114, y 112-208 in all nine videos, the same box as `4_TRIS.md` (18-115 x 110-208).

**Timing.** Times are `CAP_PROP_POS_MSEC` of each frame. "fNNNNN" is the decoded frame index in that video.

**Colours.** Colours are medians over flat areas. WhatsApp compression shifts colours by a few units, so treat values within about ±6 per channel as the same.

**Labels.** [O] observed in these recordings. [A] APK static evidence (`apk-ui-analysis-20261124`). [I] inferred. [?] unknown.

**Shared crops** are in `frames/_shared-whatsapp-20261124/`:
- `shared_failure-modal_final_complete-words_pill_toast_overview.png`: Cross Sums f420/f476, Hangman f394, Escape f322, Fill f215, Fill2 f296, Memory f224, 2048 f200.
- `shared_power-buttons_badge-free-video-inactive.png`
- `shared_setup-screens_9-games.png`
- `shared_tutorial-toasts_chess-f436_2048-f200.png`

Per-game frames are in `frames/<id>/`.

---

## (a) "Level Failed" modal (extra-life offer)

**Seen in:**
- Cross Sums f420 (17.719 s): `111_NUMBERSUMS_t017.719s_f00420_level-failed-modal.png`
- Hangman f394 (16.554 s): `76_HANGMAN_t016.554s_f00394_failure-level-failed-modal.png`

The geometry is identical in both [O] and matches Minesweeper (`80_MINESWEEPER.md` 3.3).

| Element | Box (x, y) | Details |
|---|---|---|
| Dim | full screen, including the header | Solid-looking purple-grey. Measured `#3F3445` over the `#E1EEF6` page, `#352C3F` over the blue `#2F5474` page and `#413342` over the cream Hangman card. Solving for the dim gives about **`#352A3C` at 94-95 % alpha** [I]. The board stays faintly visible. The banner ad is hidden while the modal shows [O]. |
| Title "Level Failed" | x 113-606, y 396-467 | Mixed case, white, heavy rounded display font (CocogooseNarrow [A]). Cap height about 55 px, so the font is about 75 px. Centred at x 360. |
| Body | x 33-685, y 795-891 | White, bold. Two centred lines: "Tap 'Save Me' to receive an" / "extra life to finish the level". Cap about 24 px, line pitch about 48 px. |
| **NO THANKS** | x 27-268, y 1069-1188 (241x119) | Purple **`#936199`** (`#95629D`) rounded rectangle, radius about 16. Darker bottom lip `#8A5590`, about 5 px. White heavy two-line label "NO" / "THANKS" at x 59-233, y 1091-1164. |
| **SAVE ME!** | x 303-692, y 1069-1188 (389x119) | Green **`#25A241`**, lip `#1E9238`. White heavy "SAVE ME!" at x 448-653, y 1112-1143 (cap about 31). |
| Heart icon | white disc x 322-406, y 1088-1168 (84 px) | Red heart **`#EC4E3C`** at x 338-391, y 1108-1157. A green video-ad badge (about 30 px, white clapper) overlaps the disc's lower right, centre about (395,1157). |

**Timing [O]**
- The modal appears **0.05 s after the last heart animation ends** in Cross Sums. In Hangman it appears **0.43 s after** the last body part plus the dead face.
- Dim and content fade in **together** with no scale and no slide: **0.28 s** in Cross Sums (17.385-17.67) and **0.25 s** in Hangman (15.304-15.55).
- **NO THANKS** removes the modal and the dim in **one frame**: Cross Sums 18.541, Hangman 17.681, Minesweeper 117.641.
- After that, each game does something different:
  - Cross Sums resets the level 0.29 s later (all numbers back, three red hearts), then shows the LEVEL FAILED screen (b).
  - Hangman reveals the whole word in coral `#F5725C` 0.19 s later, and the streak drops 1→0 1.51 s after the reveal. The clip ends before any result screen.
  - Minesweeper reveals all mines, then shows LEVEL FAILED.
- SAVE ME! was never tapped. In the original it plays a rewarded ad [I from the badge]. An offline replacement must be independently designed.

**Colour note.** `80_MINESWEEPER.md` gives `#9B5BA5` / `#2DB642`. The medians here, `#936199` / `#25A241`, were measured over larger flat areas. Prefer them.

## (b) "LEVEL FAILED" final screen

**Seen in:**
- Cross Sums f476 (20.134 s): `111_NUMBERSUMS_t020.134s_f00476_level-failed-final.png`
- Fade-in: f468 (19.800 s)

**Timing [O]**
- It fades in **0.92 s after the level reset**, over **0.25 s** (19.750-20.00), on top of the reset board.
- The dim is the same as in (a): measured `#3F3647`-`#403345` over `#E1EEF6`.

| Element | Box | Details |
|---|---|---|
| Title "LEVEL FAILED" | x 92-630, y 407-464 | All caps, white heavy, cap about 57. No body text. |
| Home button | x 88-207, y 1069-1188 (119x119) | Coral **`#DE715D`** rounded square, radius about 16, lip `#D36A59`. White house icon at x 116-179, y 1100-1157. |
| **PLAY AGAIN** | x 242-632, y 1069-1188 (390x119) | Green **`#24A23F`**, lip `#229D3A`. White heavy "PLAY AGAIN" at x 306-568, y 1112-1143. |

- The two buttons are centred as a group: a 35 px gap, spanning x 88-632.
- Minesweeper's version (`80_MINESWEEPER.md` 3.5) has Home / PLAY NEXT / Stats instead. Cross Sums shows PLAY AGAIN, which matches its flag `forceShowPlayAgainInGameOver=1` [A].
- PLAY AGAIN: tap at 21.05, then a **fade to white over 0.13 s** (21.17-21.30, f502), then the "OFFLINE GAMES" splash. In the recording an interstitial ad follows; ignore it.

## (c) Level-complete transition (NEXT LEVEL / CONGRATS! / AMAZING!)

**Seen in:**
- Escape: f305-f400 (`110_UNBLOCKME.md` 3.4)
- Block Fill: f205-f268 (`108_FILL.md` 3.3)
- Multi-Color Fill: f282-f346 (`108_FILL2.md` 3.3)

All three use the same NextLevelTransition [A]; only the word changes.

**1. Game-side finish (before the overlay)** [O]
- Escape: the red truck drives off through the exit gap in 0.29 s (13.13-13.42), leaving gold stars and orange smoke (f309).
- Fill games:
  - A star pops onto the last tile in about 0.1 s.
  - A dark dot grows in the start disc.
  - A white wave runs along the path at about 0.07 s per tile (f166, f175 / f241, f250).
  - Then a 0.67 s (Fill) or 0.87 s (Fill2) pause.

**2. Cover** [O]
- A purple tint covers the **whole screen, header and power buttons included**. It fades in over **0.75-0.9 s**.
- At full strength it measures `#503E58` / `#513F59`, which matches the APK cover `#594064` at alpha 0xC5 (0.77) [A+O].
- The board stays visible through it.

**3. Entry** (starts with the cover fade):
- A thin magenta light streak (about `#E040A0`, soft glow) crosses the word's centre line for about 0.17 s.
- About **20 five-point stars** (gold `#FFC83A`, orange `#FF9A4A`, pink `#FF6FA8`, magenta `#D23CF0`) with thin tails burst outward from the word centre. Their radius goes from about 90 to 260 px over 0.3 s; they then drift and fade by about +0.55 s.
- Letters appear **left to right** over about 0.25-0.33 s. Escape example: "NE" 13.555, "NEXT" 13.623, "NEXT LE" 13.673, "NEXT LEV" 13.723, complete 13.805-13.889.
- Each letter pops in slightly larger and darker, then settles; the gold brightens for another 0.4 s.

**4. Word** [O]
- Heavy rounded display font, cap **68-72 px** (font about 96-100 px). Centre y about **805**, centred at x about 360.
- Flat gold fill **`#FCCA43`** with a dark brown drop edge **`#44271B`** offset about 3 px down-right.
- In the APK, the EveryLevel title is `#FFB600` and the Every10s title is magenta `#E92BC6` [A].

| Word | bbox | Word complete | Frame |
|---|---|---|---|
| NEXT LEVEL (Escape L4) | x 82-642, y 771-841 | 13.889 | `110_UNBLOCKME_t013.889s_f00322_nextlevel-word-complete.png` |
| CONGRATS! (Block Fill L3) | x 95-639, y 770-842 | 9.094 | `108_FILL_t009.094s_f00215_congrats-word-complete.png` |
| AMAZING! (Multi-Color Fill L3) | x 126-594, y 771-839 | about 12.26 | `108_FILL2_t012.343s_f00296_amazing-word-complete.png` |

- Water Sort's CONGRATS! was **pink** `#F466DA` (`99_WATERSORT.md` 3.6), but the Block Fill CONGRATS! here is **gold**. So the colour is not tied to the word. It is probably the EveryLevel or Every10s variant [I; selection rule unknown].
- Maze Paint's AMAZING! (`125_AMAZE.md`) is gold with the same box (x 120-594).

**5. Twinkles.** After the burst, small 4-point sparkles (pink, white, gold, 6-12 px) spread in an elliptical ring around the word and board for about 1.2 s (f222, f320) [O].

**6. Next level appears underneath** in a **single-frame cut** while the cover is at full strength [O]:

| Game | Cut at | After word complete | Frame |
|---|---|---|---|
| Escape | 14.522 | +0.63 s | `110_UNBLOCKME_t014.522s_f00337_level5-swapped-under.png` |
| Block Fill | 9.742 | +0.65 s | `108_FILL_t009.742s_f00229_level4-swapped-under.png` |
| Multi-Color Fill | 12.757 | +0.50 s | `108_FILL2_t012.757s_f00306_level4-swapped-under.png` |

- The header "Level N" changes to N+1 in the same frame.
- The new label then gets the **NewLevelEffect** sparkle for about 1 s: two white dots on either side cross the label, then become an expanding ring of small dots that fades out. See `110_UNBLOCKME_t015.042s_f00350_level5-header-sparkle.png` and `108_FILL_t010.178s_f00240_…`.

**7. Exit.**
- The word holds **1.6-1.8 s** after completion, then fades out over about 0.3 s (f370 / f262 / f338).
- The cover fades out over **0.5-0.8 s** (f376 / f266 / f344).
- **No tap needed: it advances by itself.**
- Time from the last game action to a playable next level: Escape about 3.1 s, Block Fill about 4.5 s, Multi-Color Fill about 4.7 s.
- In the Fill games, the next level starts with Restart greyed out again.

**Other completions in this batch (not this transition)** [O]
- **Chess Puzzles** has **no** overlay. "Puzzle Solved!" (green `#72B441`, y 248-294) and "Checkmate!" (gold `#E4B74A`) appear instantly as text under the header (f772). About 0.66 s later, a step panel and a coral **NEXT PUZZLE** button `#DC715D` (x 206-515, y 1347-1432) replace VIEW SOLUTION (f808).
- Memory, 2048 and Sliding Puzzle show no round or game end in these clips.

## (d) Power buttons

Crops: `frames/_shared-whatsapp-20261124/shared_power-buttons_badge-free-video-inactive.png`. All circles are flat with a slightly darker bottom edge about 4 px deep (the `PowerButtonFrame` ring [A]). Icons are white.

| Game / button | Circle bbox | Diameter, centre | Fill | Label | Badge | Frame |
|---|---|---|---|---|---|---|
| 2048 Undo, inactive | x 298-422, y 1340-1465 | **126**, (360,1402) | `#2E323B`, icon `#646C79` | "Undo" dark `#493336` below (y about 1455-1480) | white "1" | `73_2048_t003.011s_f00070_…undo-inactive` |
| 2048 Undo, active | same | 126 | **`#FEBB27`**, lip `#DE9B32` | "Undo" yellow `#FCB435` | white "1" | `73_2048_t012.877s_f00307_undo-turns-yellow` (switches instantly after the first move) |
| Escape Undo, inactive | x 44-143, y 1296-1393 | **100**, (93,1344) | `#2E3237`, icon `#626A75` | none | none | `110_UNBLOCKME_detail_t02.962s_undo-inactive-crop` |
| Escape Undo / Hint, active | Undo x 44-143; Hint x 578-676, y 1296-1393 | 100; Hint centre (627,1344) | **`#FEBB28`** | none | Hint: video badge | `110_UNBLOCKME_t004.222s_f00090_…` |
| Block Fill / Multi-Color Fill Hint | x 578-676, y 1358-1456 | **99**, (627,1407) | **pink `#E273A0`** | none | white "2" | `108_FILL_t002.629s_f00060_…` |
| Cross Sums Hint | x 578-676, y 1215-1314 | **99**, (627,1264) | pink `#E373A1` | none | white "1" | `111_NUMBERSUMS_t006.922s_f00161_board-initial` |
| Chess Hint | x 607-686, y 1351-1429 | **80**, (646,1390) | yellow `#FDBB29` | none | "1", then **Free**, then video | `81_CHESSPUZZLE_t006.928s_f00160_…`, `t016.591s_f00392`, f640 |

**Badges** [O]
- **Count badge**
  - A white disc about **40 px** (2048: 44 px) with a thin grey ring and a black digit (FigtreeExtraBold [A]; the digit is `#3A3F4A`).
  - It sits at the upper right, offset about (+34…+44, −40…−52) from the circle centre. Examples: 2048 centre (403,1352); Fill (659,1375); Cross Sums (661,1233); Chess (669,1366).
- **Free pill**
  - Green **`#27A142`** rounded pill, x 605-686, y 1411-1436 (82x26), with white "Free" (cap about 17). It overlaps the **bottom** of the hint circle.
  - Chess showed it right after the first hint was used (f392, 16.591 s), replacing the count badge.
- **Video badge**
  - A green **`#2FB745`/`#2D9F44`** disc with a white ring and a white clapper/play icon, at the **lower right** of the circle.
  - Size: Escape 41 px at centre (662,1379); Chess 34 px at (674,1417), f640 after VIEW SOLUTION.
  - It means no free uses are left (rewarded ad [I]).
- **Inactive look**
  - A dark `#2E323B` circle with a grey `#626A75`-`#646C79` icon and no colour (2048, Escape Undo before the first move). APK values: `#2E333A` / `#646E7B` [A].
  - The count badge stays visible while the button is inactive (2048).
- **Active hint.** While a hint is active, the bulb icon gets extra rays (Chess, Cross Sums) [O].

**Labels.** Only 2048 showed a label in these clips ("Undo", about 22 px cap, centred under the circle). Escape, Fill, Fill2, Cross Sums and Chess have **no labels**, matching the APK [A].

**Placement**
- Escape: the two buttons sit at bottom left and bottom right, centre y 1344.
- Fill / Fill2: hint at bottom right, y 1407, which is 62 px lower than Escape, matching APK y 260 vs 340 [A].
- Cross Sums: hint at y 1264, with the Erase/Confirm toggle to its left.
- 2048: one centred button at y 1402.
- Chess: hint at the right of the VIEW SOLUTION bar, y 1390.

## (e) Header variants

**Common to all [O]:**
- Back: a white 96 px circle at x 18-114, y 112-208 with a pink 2-bar chevron `#CC89AB`-`#CD94AC`.
- Restart, when present: a white circle at x 605-702, y 112-208, icon `#CC93AA`-`#CE93AB`.
- Greyed Restart: `#414753` circle with a `#6F7687` icon (Fill games until the first finished line, f60). Escape's and Cross Sums' Restart are white from the start.
- No gear inside any game.

**1. Level games** (Escape, Block Fill, Multi-Color Fill, Cross Sums, Chess)
- Difficulty pill:
  - Box x about 270-449, y 119-146 (about 180x27; the fill-game pill measured y 119-141).
  - White bold "MEDIUM", cap 12.
  - Measured fill per page:

    | Game | Pill fill |
    |---|---|
    | Escape | `#312F30` |
    | Fill games | `#372F3C` |
    | Chess (blue page) | `#394865` |
    | Cross Sums (light page) | `#ACA6B0` |

  - It is a translucent dark pill (APK `#46303A` at alpha C8 [A]), but the measured values do not fit a single alpha, so the exact blend is [?].
- "Level N": x about 292-429, y 157-188 (cap about 30).
  - White on dark pages.
  - Mauve **`#96617A`** on the light Cross Sums page (APK altLevelTextColor `#9C5878` [A]).
- Chess adds:
  - "Current Streak: N" in `#13A1DE` at y 199-222.
  - A status line below it: green "Here's one move. / Now find the next." or "Puzzle Solved!", and gold "Checkmate!".
  - It has no Restart.
- Cross Sums adds three hearts, centres x 306/360/414, y 320, about 37x33. Full heart `#C33624`; a lost heart is white. On a mistake the heart pops to 1.2× and rises while fading (0.46 s).

**2. Score-pill games**
- 2048 (`73_2048_t003.011s_f00070`):
  - Two dark pills `#50312E` (184x81, radius about 12): "MEDIUM MODE" at x 160-344, y 123-204, and "ALL TIME" at x 376-561 with teal values `#36C7B5`.
  - A dark crown ornament rises above the ALL TIME pill.
  - White labels (cap about 11) and white values (cap about 26).
  - A sparkle plays on the ALL TIME value at a new record (f366).
- Hangman and Minesweeper use the "CURRENT STREAK" / "ALL TIME" variant (`76_HANGMAN.md`, `80_MINESWEEPER.md`; boxes `#121F2F` / `#1A191F`).
- Sliding Puzzle: **Back only** (no Restart, no pills).

**3. YOU vs BOT** (Memory f224 9.505 s `49_MEMORY_t009.505s_f00224_bot-thinking.png`; same system as `4_TRIS.md` / `44_CONNECT4.md`)
- Score bar:
  - Box x 160-559, y 124-205; centre tab x 284-436 rising to y 114.
  - Fill `#483440` (translucent plum).
  - "MEDIUM" `#CEBFC4` in the tab, "YOU" + score `#EB7164`, "VS" white, "BOT" + score `#18A0D8`.
- Turn colour:
  - Player coral **`#FC9E78`**, bot blue **`#59A7D8`**.
  - In Memory only the top strip (y 0-115) and bottom strip (y 1495-1612) show it. Black bars at y 116-129 and 1471-1494 frame a dark translucent table `#353039` at about 85 %.
  - The blend between colours takes 0.45 s.
- "Bot thinking" pill:
  - Box x 84-638, y **226-366**, fill `#364C59`, white text at x 188-538, y 267-327.
  - It fades in over 0.17 s during the page blend and fades out when the bot's first card flips.
  - Measured on Memory f224 along three columns. `4_TRIS.md` gives y 225-339, but its text centre (296) implies about 226-367, so the 339 there is probably a mismeasurement [I].
- "Your turn" arc:
  - Circle centre (360,1592), radius 282, white ring about 12 px, fill `#EC845D`, white text "Your turn".
  - It grows in 0.17 s, holds about 0.62 s, then fades over 0.3 s even if the player has not moved. It fades at once on a tap (`49_MEMORY_t012.888s_f00305_arc-growing`, `t013.338s_f00316_arc-full-player-turn`, `t013.721s_f00325_arc-fading`).
- Bot timing (Memory):
  - First flip 0.83-0.89 s after the pill is fully shown; second flip 1.0 s later.
  - A mismatch stays face up 1.5 s.
  - A match keeps the turn: the pair converges, enlarges to about 190 px at (361,806), then flies under the score bar in about 1.4 s. The score changes instantly.

## (f) Setup screen variants

Crop: `frames/_shared-whatsapp-20261124/shared_setup-screens_9-games.png`. Frames: `<id>_t…_setup-medium.png` in each folder.

**Shared light layout [O]:**
- Picture band y 0-595, with the game art at low contrast. The colour depends on the game:

  | Game | Band |
  |---|---|
  | Cross Sums | blue `#0D8BBA` |
  | Escape | rust `#703D28` |
  | Hangman | red `#AE2503` |
  | Block Fill | charcoal `#36353A` |
  | Sliding Puzzle | navy |
  | Chess | grey-blue |
  | 2048 | brown `#865C50` |
  | Memory | dark `#3F262A` |

- Title: white heavy, caps, y about 142-185. Description: white bold, 1-5 centred lines.
- Back chevron circle at top left.
- **Star** (favourite) button: white circle at about x 610-700, y 480-571.
- Cream page `#FEF2E6` with a ground strip `#FDD9B9`.
- Emoji face: a dark disc with a yellow face. Its outer disc spans x 240-488, y 544-771 in the Fill games (yellow face about 135x134 at x 293-427, y 592-726).
- Difficulty word "MEDIUM": `#FDA706`, x 185-535, y 830-893.
- Slider row: y 950-1069. The knob is a white-ringed orange disc; colours interpolate while dragging. The label cross-slides vertically in about 0.15 s (`111_NUMBERSUMS_t003.009s_f00070_setup-slider-hard`, `t003.592s_f00084_setup-extra-hard`).
- **PLAY** `#FEA700`: x 176-545, y 1247-1382. On level games it has a small "Level N" line underneath. PLAY changes colour with the tier: HARD `#FE8D27`, EXTRA HARD `#545EBF`.
- **"?"** (how to play): purple `#96639D`, x 600-706, y 1264-1364.
- Transition into the game: PLAY, then a fade to white (about 0.12 s), then a white "OFFLINE GAMES / NO WIFI GAMES" splash for 0.3-0.5 s, then a hard cut (or about 0.08 s cross-fade) to the fully drawn game.

**Per-game differences [O]:**

| Game | Gear (top right) | Slider span (x) / right end | Tiers [I from length] | PLAY line | "?" | Extra |
|---|---|---|---|---|---|---|
| Memory | no | 164-554 / grey `#686866` | 3 | **PLAY VS. BOT** orange x 128-593, y 1182-1322 + **PLAY VS. FRIEND** purple `#96639D` x 127-593, y 1382-1521 (robot / person icons) | at x 543-650, y 601-702 (right of the face) | Face and MEDIUM about 27 px higher (MEDIUM y 804-857) |
| Number Slide | no | 164-555 / grey | 3 | PLAY, no level line | yes | |
| Sliding Puzzle | no | 164-555 / grey | 3 | PLAY, no level line | yes | |
| Chess Puzzles | no | 164-554 / grey | 3 | PLAY + "Level 2" | **no** (hasTutorial=0 [A]) | |
| Hangman | no | 164-554 / grey | 3 | PLAY, no level line | yes | **Stats** button, orange `#FEA700`, x 12-116, y 1265-1364 (bar-chart icon), left of PLAY |
| Cross Sums | **yes** | 114-605 / indigo `#565EC1` | 4 (MEDIUM, HARD, EXTRA HARD seen) | PLAY + "Level 1" | yes | 5-line description |
| Escape | **yes** | **70-649** / magenta `#BC4694` | 5 | PLAY + "Level 4" | yes | |
| Block Fill | **yes** | 113-606 / indigo `#5261C0` | 4 | PLAY + "Level 3" | yes | 4-line description |
| Multi-Color Fill | **yes** | 113-605 / indigo `#555DC0` | 4 | PLAY + "Level 3" | yes | 4-line description |

## (g) In-game tutorial toasts

**One component, seen twice [O].** Crop: `frames/_shared-whatsapp-20261124/shared_tutorial-toasts_chess-f436_2048-f200.png`.

| | 2048 (f200, 8.427 s) | Chess (f436, 18.419 s) |
|---|---|---|
| Trigger | Automatic at the start of the first game | Tapping a piece of the wrong colour (a white knight) |
| Text | "**SWIPE** your finger to move all / tiles in the desired direction / (up, down, left or right)." "SWIPE" in red **`#E62C07`** (APK tutorial red `#DF1B00` [A]), the rest white | "In this puzzle, you are playing / as Black, so you need to move / a Black piece!", all white |
| Box | x 19-701, y 704-908, rounded (radius about 24), near-black `#201617` at about 85-90 % (the board shows through faintly) | Same width, y 717-894. Over the black board band only the faint tint shows |
| Bulb badge | Dark grey disc `#504B4E` (about 70 px) on the box's top-left corner, with a yellow `#EFBD4C` bulb outline (about 28x40) at x 19-46, y 689-727 | Same, bulb at y 702-741 |
| Font | White bold rounded, cap about 26, line pitch about 46, centred | Same |
| Timing | Slides up about 160 px while fading in (0.38 s), holds **4.2 s**, fades out 0.35 s. No dim, input not blocked | Fades in 0.3 s, holds **1.75 s**, fades out 0.35 s |
| Frames | `73_2048_t006.512s_f00154_toast-sliding-in`, `t008.427s_f00200_toast-swipe-your-finger`, `t011.094s_f00264_toast-fading-out` | `81_CHESSPUZZLE_t017.097s_f00404_tap-white-knight`, `t018.419s_f00436_toast-playing-as-black` |

No toast appeared in Memory, Cross Sums, Hangman, Escape, Block Fill, Multi-Color Fill or Sliding Puzzle in these clips. Which other events trigger toasts is [?].

## Unknowns

- What SAVE ME! does (the original uses a rewarded ad); what Hangman shows after the word reveal; whether "LEVEL FAILED" offers PLAY NEXT or PLAY AGAIN per game. For the latter the flag `forceShowPlayAgainInGameOver` is the best predictor [I].
- How the praise word is chosen (NEXT LEVEL, CONGRATS!, AMAZING!, AWESOME!, OUTSTANDING!), and why Water Sort's CONGRATS! was pink while Block Fill's was gold.
- The exact pill alpha and font sizes; these are estimated from cap heights.
- How many slider tiers each game has. The counts above are inferred from slider length and end colour.
- Failure in Memory, 2048 and Sliding Puzzle, and their game-over screens.
- Sound, haptics and exact easing curves.
