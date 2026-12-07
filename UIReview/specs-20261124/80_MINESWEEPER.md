# 80_MINESWEEPER: Minesweeper. Original recording spec

Source: `C:\Users\shind\Downloads\Screen_Recording_20261124_152114.mp4` (720x1612, variable frame rate, about 23.8 fps). Minesweeper occupies about 112.5-122.46 s (setup to 113.77, game 114.08-122.30).
Method: every frame decoded sequentially with OpenCV at its own timestamp. Each of the 90 cells is classified per frame (white tile / revealed / red mine / pink mine) from a 40x40 centre patch; overlay alpha is solved from a white tile and the page colour per frame; buttons and text are measured with colour masks. Coordinates are frame pixels. Show-taps circles are ignored.
Evidence: `frames/80_MINESWEEPER/` (full frames `80_MINESWEEPER_tSSS.SSSs_fNNNNN_*.png`, strips `anim_*`, comparison `80_MINESWEEPER_compare_original-vs-ours.png`). Note: `..._f02716_setup-medium.png` caught the white splash; the clean setup frame is `..._t113.174s_f02700_setup-medium-clean.png`.
One MEDIUM level: a first tap opens an area, one more safe tap, then the player taps a mine, declines "Save Me", watches every mine being revealed and gets the "LEVEL FAILED" screen. **No win, flag placement or hint use is shown.**

## 1. Time ranges

| t (s) | Phase |
|---|---|
| about 112.5-113.77 | Setup (MEDIUM), PLAY |
| 113.77-114.08 | White splash, cross-fade into the game |
| 114.08-114.67 | Full board of white tiles |
| 114.672 | First tap (row 8, col 5): flood reveal in rings, 114.672-114.927 |
| 114.71-115.29 | Revealed tiles crumble into falling white debris |
| 115.496 | Second tap (row 3, col 2): single "1" |
| 116.125 | Tap on a mine (row 1, col 6): red cell + explosion |
| 116.13-116.35 | Black shards burst outward, then a grey smoke puff until about 116.7 |
| 116.72-116.93 | "Level Failed" / Save Me modal fades in (0.21 s) |
| 117.52 | NO THANKS tapped; modal disappears at 117.641 (one frame) |
| 117.88-119.93 | All mines revealed one by one (pink cells, small explosions) |
| 120.918-121.18 | "LEVEL FAILED" result overlay fades in (0.26 s) |
| about 122.30-122.46 | Home pressed: fade to white, launcher at 122.71 |

## 2. Layout (frame f2760, t 115.707 s)

### Background
Flat slate `#414A53` (same as the Tic Tac Toe neutral colour). Revealed cells show the page colour (no recessed tile).

### Header
| Element | Box | Details |
|---|---|---|
| Back | 18-115, 110-208 | White circle, `#CC89AB` chevron |
| "CURRENT STREAK" badge | x 161-343, y 124-202 | Fill `#1A191F`. Label white bold x 177-326, y 138-150; value white, y 150-189 |
| "ALL TIME" badge | x 376-558, y 93-202 (crown + bars on top, y 93-125) | Same fill; label and value teal `#41D8B7` |
| Restart | 604-701, 110-208 | White circle, `#CC89AB` circular-arrow icon |

No title, no difficulty label, no timer, no level number.

### Board (MEDIUM: 9 columns x 10 rows, 15 mines)
- Full width with 3 px side margins: x **3-717**, y **417-1218**. Cell pitch **80.3 px** horizontally and **80.1 px** vertically.
- Tile column starts x 3, 84, 164, 244, 324, 404, 484, 565, 645; row starts y 417, 497, 577, 657, 737, 818, 898, 978, 1058, 1138.
- Unrevealed tile: white `#FFFFFF` face 73x67 with a **5 px light-grey bottom lip `#E5E5E3`** (a slight 3D key), corners rounded about 4 px; 7 px gaps show the page.
- Numbers: heavy rounded font, cap **47 px**, centred in the cell; **1 = cyan `#04BFEB`**, **2 = green `#34B347`** (other digits not shown).
- Exploded mine: cell `#FD0100` (pure red) with a black round mine (spiked). Other mines after the reveal: pale pink `#FCC8CC` cells with the black mine icon.

### Bottom controls (y 1377-1504)
| Element | Box | Details |
|---|---|---|
| Mine counter | x 28-179, y 1402-1479 | Pill `#76849F`, dark mine icon + white "15" (mines left) |
| Dig / Flag toggle | x 225-493, y 1377-1504 | Dark frame `#282B30` (about 7 px). Left half (x 233-362) **green `#78C63F` with a dark shovel icon = selected (dig)**; right half (x 363-485) grey `#50596A` with a red `#FA5D56` flag icon |
| Hint | x 568-668, y 1384-1490 | Yellow `#FDC032` circle with a white light-bulb icon; white badge with "1" (hints left) at its top right |

## 3. Interactions and animations

### 3.1 Flood reveal (`anim_114.630-115.290s_first-tap-reveal-debris.png`)
- The tapped cell opens 0.04 s after the touch. The connected area opens **ring by ring**: 1 cell (114.672), 8 cells (114.710), 6 (114.757), 9 (114.846), 2 (114.876), 2 (114.927): **about 0.04-0.05 s per ring**, about 0.26 s for this area.
- Each tile does not fade: it **breaks into small white crumbs** (5-10 px fragments) that drop and fade over about **0.4-0.5 s** (debris gone by 115.25). Numbers appear immediately (with a crumb overlapping them briefly).
- The first tap is always safe (the setup description says each level is solvable by logic).

### 3.2 Mine explosion (`anim_116.081-116.719s_mine-explosion.png`)
- At the tap frame (116.125) the cell turns red with a black mine and **4-5 black triangular shards** burst from the centre out to about 80 px.
- The shards move outward and fade to grey over **0.22 s** (to 116.35); a translucent grey smoke puff (about 100 px) stays around the cell until about 116.7.
- 0.6 s after the tap the modal fades in.

### 3.3 "Level Failed" / Save Me modal (f2803)
- Fade-in **0.21 s** (116.72-116.93). Overlay: about **95% `#352639`** (dark plum) over everything; the board is faintly visible (`#3F3246` over white tiles, `#36273C` over the page).
- Title "Level Failed" (mixed case) white heavy, x 114-605, y 396-467 (cap about 55 px).
- Body (white bold, two lines): "Tap 'Save Me' to receive an extra life to finish the level", x 34-683, y 795-891.
- Buttons y 1068-1189: **NO THANKS** purple (about `#9B5BA5`) x about 28-268, two-line white label; **SAVE ME!** green `#2DB642` x 302-691 with a white circle holding a red heart and a small video-ad badge.
- NO THANKS: the modal disappears **instantly** (117.641) and the mine reveal starts 0.24 s later.

### 3.4 Mine reveal cascade (`anim_117.880-119.929s_mine-cascade.png`)
- The exploded mine flashes again (117.88), then every remaining mine is revealed one at a time in an apparently random order: new mines at 118.046, 118.129, 118.212, 118.265, 118.331, 118.430, 118.497, 118.913... about **0.05-0.13 s apart**, the last at about 119.93 (15 mines in **about 2 s**).
- Each reveal: the tile turns pale pink `#FCC8CC` with a black mine and a small shard burst + smoke puff (about 0.3 s).
- Unrevealed safe tiles stay white.

### 3.5 Result overlay "LEVEL FAILED" (f2910; `anim_120.873-121.211s_level-failed-fadein.png`)
- Fades in over **0.26 s** (120.918-121.18), about 1 s after the last mine. Same overlay colour.
- Title "LEVEL FAILED" (all caps) white heavy, x 100-622, y 405-461. No body text.
- Buttons y 1062-1177: **Home** `#D3685F` square x 22-139 (white house icon); **PLAY NEXT** `#2DB643` x 170-549 (white heavy label); **Stats** purple square x about 580-697 (white bar-chart icon).
- *Observed*: after a failure the main action is "PLAY NEXT" (not "Retry").
- Home (about 122.3): fade to white 0.15 s, launcher.

## 4. Full flow shown
Launcher, setup (MEDIUM), PLAY, splash, board, flood reveal, one safe tap, mine, explosion, "Level Failed" modal with Save Me (rewarded ad) / NO THANKS, all mines revealed, "LEVEL FAILED" with Home / PLAY NEXT / Stats, Home, launcher.

Setup screen (f2700, 113.174 s): single-player layout, dark grey art band (tiles, flags), title "MINESWEEPER", five-line description "Find all the mines by clearing all the squares that are not mines. The numbers tell you how many adjacent squares are mines, and use flags to mark to yourself that a square has a mine. Each level is always fully solveable using logic!", star, orange face, "MEDIUM", 3-position slider, **PLAY** orange x 175-545, y 1247-1384 (no "Level N" subtitle), **"?"** purple x 599-706, y 1264-1367. No gear.

## 5. Colours

| Item | Hex |
|---|---|
| Page | `#414A53` |
| Tile face / lip | `#FFFFFF` / `#E5E5E3` |
| Number 1 / 2 | `#04BFEB` / `#34B347` |
| Exploded mine cell | `#FD0100` |
| Revealed mine cell | `#FCC8CC` |
| Header badges | `#1A191F` |
| "ALL TIME" text | `#41D8B7` |
| Mine counter pill | `#76849F` |
| Dig (selected) / Flag (unselected) | `#78C63F` / `#50596A`, frame `#282B30` |
| Hint | `#FDC032` |
| Modal overlay | about 95% `#352639` |
| SAVE ME / PLAY NEXT | `#2DB642` |
| Home | `#D3685F` |

## 6. Key frames (`frames/80_MINESWEEPER/`)
`t113.174s_f02700_setup-medium-clean`, `t114.460s_f02730_start`, `t114.672s_f02735_first-tap`, `t114.710s_f02736_reveal-wave-1`, `t114.757s_f02737_reveal-wave-2`, `t114.846s_f02739_reveal-wave-3`, `t115.080s_f02745_reveal-debris`, `t115.707s_f02760_layout-after-reveal`, `t116.125s_f02770_mine-tap-red`, `t116.255s_f02773_explosion`, `t116.464s_f02778_explosion-late`, `t116.845s_f02787_modal-fadein`, `t117.520s_f02803_level-failed-modal`, `t118.046s_f02816_mine-cascade-1`, `t118.629s_f02830_mine-cascade-mid`, `t119.263s_f02845_mine-cascade-late`, `t120.769s_f02881_all-mines`, `t121.045s_f02888_final-overlay-fadein`, `t121.960s_f02910_level-failed-final`. Strips: `anim_114.630-115.290s_first-tap-reveal-debris.png`, `anim_116.081-116.719s_mine-explosion.png`, `anim_117.880-119.929s_mine-cascade.png`, `anim_120.873-121.211s_level-failed-fadein.png`.

## 7. Current build delta
Compared with `Logs/setup-web-playtest/80_MINESWEEPER-gameplay.png` and `80_MINESWEEPER-setup-*.png` (420x940, x1.714). Most visible first.

1. **Board.** Ours: a 9x9 grid of grey `#9AA3AC` rounded tiles inside a dark inset panel (x about 40-680, y 400-1000). Original MEDIUM: **9x10**, full width (x 3-717, y 417-1218), **white tiles with a grey bottom lip**, revealed cells are just the page colour, cyan/green numbers.
2. **Page and header.** Ours: dark navy page, title "Minesweeper", "EASY", Restart + "?", MINES / TIME / BEST cards. Original: slate `#414A53`, Back, "CURRENT STREAK" and "ALL TIME" badges (crown), Restart on the right. No timer, no title.
3. **Bottom controls.** Ours: DIG / FLAG / HINT text buttons and NEW GAME. Original: mine-counter pill (mine icon + count), a green/grey **segmented shovel/flag toggle** and a round yellow **hint bulb with a count badge**. No new-game button.
4. **Feedback.** Flood reveal ring by ring (0.045 s/ring) with crumbling tiles; mine explosion with shards and smoke; all mines revealed one by one in pink.
5. **Failure flow.** Add the "Level Failed" modal (Save Me / NO THANKS; without ads, *independently designed* replacement needed) and the "LEVEL FAILED" result overlay with Home / PLAY NEXT / Stats.
6. **Setup.** Ours: gear, "?" and "PLAY / Level 1" in green (approved tier colour). Original: no gear, "PLAY" without a level subtitle, "?" present, different description.

## 8. Unknowns
- Win screen (level complete wording, streak update), flag placement visuals, hint behaviour, number colours 3-8.
- Board size and mine count on other difficulties (MEDIUM: 9x10, 15).
- What "Save Me" does without a rewarded ad (the original shows an ad icon). What the Stats button opens.
- Whether "PLAY NEXT" after a failure moves to a new level and resets the streak (streak was 0 here).
- Sound and haptics; exact debris physics.
