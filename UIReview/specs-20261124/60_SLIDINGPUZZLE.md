# 60_SLIDINGPUZZLE: Sliding Puzzle. Original recording spec

Source: `C:\Users\shind\Downloads\WhatsApp Video 2026-11-24 at 3.24.35 PM (2).mp4` (WhatsApp re-encode, 576x1296, 751 frames, about 23.9 fps, 31.39 s). Sliding Puzzle occupies 1.3-31.39 s (recording ends unsolved).
Method: every frame decoded with OpenCV (`CAP_PROP_POS_MSEC` times). The gap (dark cell) is tracked per frame in all 16 cells with a dark-pixel fraction, which gives the start, progress and end of every slide.
**Coordinates**: reference 720x1612 units = video px x 1.25 (x) and x 1612/1296 = 1.2438 (y) (Back button 18-114 x 112-208, as in the 720x1612 recordings). Colours are medians over flat areas (WhatsApp shifts them slightly).
Evidence: `frames/60_SLIDINGPUZZLE/` (full frames upscaled to 720x1612, strips `anim_*`, `60_SLIDINGPUZZLE_compare_original-vs-ours.png`).
Labels: **[O]** observed, **[I]** inferred, **[?]** unknown. Cross-checked with `apk-ui-analysis-20261124/60_SLIDINGPUZZLE.md` (camera `#325873`, frame `#191A18`, bg `#293133`, picture tiles `SlidingPuzzle_Image_1` + `Numbers_0-9` digit sprites, `closeNeedsConfirmation=1`, 4 tutorial pages: Easy 8 / Medium 15 / Hard 24 tiles).

One MEDIUM game (4x4, 15 picture tiles). Automatic shuffle, then 27 player slides. No completion, no move counter.

## 1. Time ranges [O]

| t (s) | Phase |
|---|---|
| 0-1.3 | Launcher; Sliding Puzzle card tapped |
| 1.34-2.26 | Setup screen, MEDIUM; PLAY tapped about 2.25 |
| 2.26-2.54 | White "OFFLINE GAMES" splash |
| 2.54-2.63 | Splash cross-fades into the game (board already scrambled) |
| 2.59-4.54 | **Shuffle**: the board jumps to a new arrangement on every frame (about 45 states, about 24 per second; the gap jumps to non-adjacent cells) |
| 4.54-7.34 | Final start position at rest (gap r2c2) |
| 7.34-27.75 | 27 player slides: 7.34, 8.33, 8.89, 12.05, 12.93, 13.97, 14.83, 15.63, 16.13, 16.88, 17.33, 17.80, 18.67, 19.27, 19.88, 20.26, 20.71, 22.55, 23.00, 23.47, 24.59, 24.97, 25.34, 26.21, 26.59, 26.97, 27.64 |
| 27.75-31.39 | Idle; recording ends unsolved |

## 2. Layout (f130 at 5.511 s)

### Page and header [O]
| Element | Box | Details |
|---|---|---|
| Page | full screen | Flat blue `#2F5474` (APK camera `#325873`) |
| Back | 18-114 x 112-208 | White circle, chevron `#CC89AB` |
| Anything else | **none** | No restart, no level, no difficulty pill, no moves/time counters, no bottom controls |

### Board [O]
| Element | Box | Colour |
|---|---|---|
| Frame (outer) | x 24-696, y 473-1141 (672x668), outer radius about 30 | Near-black `#171916` ring about 21 px (APK `#191A18`) |
| Inner well | inset about 15 px inside the ring (x 45-675, y 494-1120) | `#263037` (APK `#293133`) |
| Tiles | columns x 60-200 / 214-354 / 366-506 / 519-659; rows y 510-648 / 663-804 / 815-954 / 968-1106. Tile **140x139**, pitch **153 x 152**, gutter about 13-14 | Picture fragments; corners radius about 6 |
| Gap | one cell | Shows the inner well colour `#263037` |

### Tiles [O]
- One continuous picture (light cyan `#D1F8F7` background with large yellow `#FFBC27` / orange `#FF9629` / light orange `#FFC476` circles and a red `#FD6C55` + white diagonal striped bar) cut into 15 pieces; no per-tile border or bevel.
- Number in the **bottom-left** corner of each tile: dark `#3B3941`, heavy rounded font, cap about 36 px (e.g. "5": x 534-556, y 602-638 in a tile at x 519-659, y 510-648, i.e. about 15-20 px from the left edge and 10 px above the bottom).
- Solved order: numbers 1-15 reading order, gap bottom-right [I from APK tutorial "The gap should end at the bottom right"].

## 3. Interactions and animations

### 3.1 Entry and shuffle [O] (`anim_2.592-4.594s_shuffle.png`)
- The game fades in from the splash over about 0.08 s with the board already scrambled. From 2.59 to 4.54 (1.95 s) the arrangement changes every frame (gap positions (0,1), (0,2), (2,2), (3,0), (2,1), (1,1), ... (1,1)). Individual slide motion is not visible at this rate; it reads as a rapid scramble flicker. It stops instantly at 4.54.

### 3.2 Player slide [O] (`anim_17.084-17.550s_touch-drag-slide.png`)
- Input: touch on a tile adjacent to the gap and drag towards it (show-touch dot at 17.25 on tile 7, dragging up 17.25-17.33). Tile starts moving about 0.08 s after touch-down (at the drag), so the swipe direction or the tap triggers the move [I: tap probably also works].
- Slide duration **0.13-0.17 s**, ease-out. Gap fraction of the source cell during the 7.34 slide: 0.10, 0.28, 0.60, 0.82, 1.00 at 7.343, 7.384, 7.427, 7.461, 7.511. Typical: 12.052-12.219 (0.17 s), 15.634-15.751 (0.12 s), 26.206-26.339 (0.13 s).
- Fastest repeat seen: 0.37 s between slide starts (19.88 to 20.26). No scale, tint, sound cue or move counter change visible.

### 3.3 Completion / failure
Not shown [?]. APK: `FinalImage` reveal (Solve) plus a shell success screen [I].

## 4. Tutorial
No in-game hint or toast [O]. APK: 4-page `_TUTORIAL` (difficulty tile counts, "Tap a tile to slide it into this gap", ... "The gap should end at the bottom right").

## 5. Setup screen (f40 at 1.761 s) [O]
Single-player setup (same family as Number Slide):
- Art band dark blue `#2B435A` with a faint large sliding board (numbers 4, 5, 6 visible).
- Title "SLIDING PUZZLE" white heavy; description 3 centred lines "This is a classic Sliding Puzzle / game. Move the boxes into the / correct order.".
- Face disc + "MEDIUM" `#FDA706`; **3-position** slider; orange **PLAY** button with no level line; purple "?"; star on the band; **no gear**. Page `#FEF1E6`.

## 6. Colours

| Item | Hex |
|---|---|
| Page | `#2F5474` |
| Frame ring / inner well and gap | `#171916` / `#263037` |
| Picture: cyan / yellow / orange / light orange / red / white | `#D1F8F7` / `#FFBC27` / `#FF9629` / `#FFC476` / `#FD6C55` / `#FFFFFF` |
| Tile numbers | `#3B3941` |
| Back chevron | `#CC89AB` on white |

## 7. Key frames (`frames/60_SLIDINGPUZZLE/`)
`t001.761s_f00040_setup-medium`, `t002.460s_f00057_splash`, `t002.626s_f00061_game-appears-shuffle-start`, `t003.428s_f00080_shuffle-mid`, `t004.594s_f00108_shuffled-start-state`, `t005.511s_f00130_board-layout`, `t017.250s_f00412_touch-on-tile-7`, `t017.334s_f00414_drag-up-tile-starts`, `t017.417s_f00416_tile-sliding-up`, `t017.501s_f00418_slide-done`, `t022.586s_f00540_slide-left-mid`, `t029.251s_f00700_final-state-unsolved`. Strips: `anim_2.592-4.594s_shuffle.png`, `anim_17.084-17.550s_touch-drag-slide.png`.

## 8. Current build delta
Compared with `Logs/setup-web-playtest/60_SLIDINGPUZZLE-gameplay.png` and `60_SLIDINGPUZZLE-setup-selected.png` (420x940). See `60_SLIDINGPUZZLE_compare_original-vs-ours.png`.

1. **Tiles.** Ours: plain mint/white number tiles with large centred numbers. Target: one picture split over 15 tiles, small dark number bottom-left (cap 36), tile 140x139, pitch 153.
2. **Board.** Ours: dark teal panel at about y 300-770 (scaled). Target: near-black frame ring `#171916` + well `#263037`, x 24-696, y 473-1141, centred lower on the screen.
3. **Header.** Remove the title "Sliding Puzzle", "EASY", Restart, "?" and MOVES/TIME/BEST cards. Only the Back button remains.
4. **Bottom.** Remove UNDO and NEW PUZZLE; the original has no bottom controls.
5. **Page.** Ours: dark teal gradient. Target: flat blue `#2F5474`.
6. **Start.** Add the 1.95 s scramble flicker before play.
7. **Slides.** 0.13-0.17 s ease-out, triggered by tap/drag on a tile next to the gap.
8. **Setup.** Ours: EASY green PLAY with "Level 1", gear, 5-tier slider and different text. Target: MEDIUM orange PLAY without level, no gear, 3-position slider, text "This is a classic Sliding Puzzle game. Move the boxes into the correct order.". Back closes with confirmation per APK flag [I].

## 9. Unknowns
- Completion: final image reveal (gap filled?), any praise word, result screen, stats.
- Easy (3x3) and Hard (5x5) layouts and pictures (APK has one `SlidingPuzzle_Image_1` [D]).
- Whether a single tap works and whether multi-tile row slides exist.
- Back confirmation dialog (`closeNeedsConfirmation=1`) appearance.
- Sound, haptics, exact easing.
