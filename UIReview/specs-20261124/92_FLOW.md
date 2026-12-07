# 92_FLOW: Color Connect. Original recording spec

Source: `C:\Users\shind\Downloads\Screen_Recording_20261124_152114.mp4` (720x1612, variable frame rate, about 23.8 fps). Color Connect occupies about 156.0-163.08 s (setup to 159.35, game 159.75-162.97). **Only about 3.2 s of gameplay is shown.**
Method: every frame decoded sequentially with OpenCV at its own timestamp. Dots are found as saturated blobs; the path (pure `#1E6EFB` mask), the drag halo (translucent blue) and the tinted path cells are measured per frame (bbox and pixel count). Coordinates are frame pixels. The small white show-taps dot under the finger is ignored.
Evidence: `frames/92_FLOW/` (full frames `92_FLOW_tSSS.SSSs_fNNNNN_*.png`, strips `anim_*`).
MEDIUM, "Level 1": the player connects one pair (blue) and leaves with Back. **No level-complete screen, hint use, path break or undo is shown.**

## 1. Time ranges

| t (s) | Phase |
|---|---|
| about 156.0-159.35 | Setup (MEDIUM), PLAY (button shows "Level 1") |
| 159.35-159.75 | White splash |
| 159.753 | Game appears (cut from white within one frame) |
| 160.62 | Drag starts on the blue dot at row 3, col 2: translucent halo appears |
| 160.62-161.25 | Path drawn right along row 3 to col 4, overshoots to col 5 (161.13), returns |
| 161.30-161.46 | Path turns down to the blue dot at row 4, col 4 |
| 161.501 | Finger released on the matching dot: pair connected; halo gone, path cells tinted |
| 161.54-161.92 | Both blue end dots pulse (about +12% and back) and keep an outline ring |
| 162.93-163.08 | Back: fade to white, launcher at 163.33 |

## 2. Layout (frame f3815, t 160.302 s; f3860 connected)

### Background
Flat dark slate `#2A2E39` (samples `#292D38`-`#2B2F3A`).

### Header
| Element | Box | Details |
|---|---|---|
| Back | 19-115, 111-207 | White circle, `#CC89AB` chevron |
| Difficulty | x 322-397, y 126-138 | "MEDIUM", small bold caps (cap 12 px), light grey `#B0AEB2`, centred x 360 |
| Level label | x 297-423, y 156-187 | "Level 1", white heavy (cap about 24 px, font about 34 px), centred x 360 |
| Restart | 604-700, 111-207 | White circle, `#CC89AB` circular arrow |

No badges, no move/flow counters, no percentage.

### Board (MEDIUM Level 1: 6x6)
- Cells: dark squares `#1D2027` (with a subtle 1-2 px lighter edge `#21242B`), about **107 px**, pitch **118 px**, gaps about 11 px showing the page. Grid x about 12-708, y about 412-1120.
- Cell centre (r, c): x = 65.5 + 118 c, y = 471.5 + 118 r.
- Dots: filled circles, diameter **87 px**, no outline. Colours: red `#F44D45`, purple `#A14AA9`, yellow `#FDF800`, green `#00B518`, blue `#1E6EFB`, orange `#FD8C00`.
- Level 1 pairs (r, c): red (0,0)-(4,3); purple (0,4)-(1,5); yellow (1,2)-(3,0); green (2,3)-(4,0); blue (3,2)-(4,4); orange (4,2)-(5,0).

### Bottom controls
- **Hint**: yellow `#FDBE2D` circle x 575-675, y 1358-1457 with a white light-bulb icon; white badge with "2" (hints left) at its top right (badge area x 589-677, y 1350-1444). Placed bottom right, not centred.
- No undo, reset or level navigation buttons.

## 3. Interactions and animations

### 3.1 Drag (`anim_160.560-161.458s_drag-path.png`)
- Touching a dot shows a **translucent blue halo** (dot colour at about 50%, `#1E4590` over a cell) about **140 px** in diameter centred on the path head; it follows the finger.
- The path is a **34 px** wide line in the dot colour with rounded joins, running cell centre to cell centre. It extends cell by cell as the finger moves and retracts when the finger goes back (161.25-161.30, col 5 back to col 4).

### 3.2 Connection (`anim_161.421-162.001s_connect-pulse-tint.png`)
- On release on the matching dot (161.501) the halo disappears and every cell on the path gets a **blue tint** (`#26314F` instead of `#1D2027`) at once.
- Both end dots pulse: width 87, 92, 97, 98 px at 161.54, 161.58, 161.63, 161.66, back to 87 by 161.92 (**about 0.42 s**), and keep a slightly darker ring outline afterwards (connected state).
- No sound/praise text visible; no counter changes.

### 3.3 Exit
Back at about 162.9: fade to white over 0.15 s (162.93-163.08), launcher.

## 4. Full flow shown
Launcher, setup (MEDIUM) with "PLAY / Level 1", splash, Level 1 board, one pair connected, Back.

Setup screen (f3790, 159.132 s): single-player layout, purple-brown art band with coloured pipes, title "COLOR CONNECT", description "Connect dots of the same color by dragging lines between them." and, after a blank line, "Connect all dots to complete the level!", star, orange face, "MEDIUM", **slider with a grey-to-blue/purple gradient end (more than three positions; orange fill x 117-227)**, **PLAY with a "Level 1" subtitle** (x 177-544, y 1247-1382, `#FEA805`), "?" purple x 598-705, y 1264-1365. No gear.

## 5. Colours

| Item | Hex |
|---|---|
| Page | `#2A2E39` |
| Cell / tinted path cell | `#1D2027` / `#26314F` |
| Dots: red, purple, yellow, green, blue, orange | `#F44D45`, `#A14AA9`, `#FDF800`, `#00B518`, `#1E6EFB`, `#FD8C00` |
| Drag halo | dot colour at about 50% |
| "MEDIUM" / "Level 1" | `#B0AEB2` / `#FFFFFF` |
| Hint | `#FDBE2D`, badge `#FFFFFF` |

## 6. Key frames (`frames/92_FLOW/`)
`t159.132s_f03790_setup-medium`, `t159.831s_f03804_start-level1`, `t160.705s_f03825_drag-start-halo`, `t161.133s_f03835_drag-overshoot`, `t161.458s_f03843_drag-down`, `t161.541s_f03845_connected`, `t161.663s_f03848_endpoint-pulse-peak`, `t162.168s_f03860_connected-state`, `t162.996s_f03880_exit-fade`. Strips: `anim_159.384-159.913s_entry.png`, `anim_160.560-161.458s_drag-path.png`, `anim_161.421-162.001s_connect-pulse-tint.png`.

## 7. Current build delta
Compared with `Logs/setup-web-playtest/92_FLOW-gameplay.png` and `92_FLOW-setup-*.png` (420x940, x1.714). Most visible first.

1. **Board.** Ours: a 5x5 board inside a dark panel (x about 33-695, y 430-1060) with glossy shaded balls (red, yellow, green, blue). Original MEDIUM Level 1: **6x6**, cells directly on the page (107 px, 118 px pitch, x 12-708), flat 87 px dots in **six** colours (adds purple and orange).
2. **Header.** Ours: title "Color Connect", "EASY Level 1", Restart + "?", CONNECTED 0/4 and BOARD 5x5 cards. Original: Back, centred "MEDIUM" (small grey) over "Level 1" (white), Restart. No counters, no "?".
3. **Bottom.** Ours: UNDO / HINT / RESET row. Original: only a round yellow hint bulb with a count badge at the bottom right (x 575-675, y 1358-1457).
4. **Page colour.** Ours: dark navy gradient `#141E25`-`#1D2A35`. Original: flat `#2A2E39`.
5. **Drag feedback.** Add the 140 px translucent halo at the path head, 34 px path, tinted path cells on connection and the 0.42 s end-dot pulse.
6. **Setup.** Ours: gear present, green "PLAY / Level 1" (approved tier colour). Original: no gear; PLAY with "Level 1" subtitle (matches ours); different description.

## 8. Unknowns
- Level-complete screen and its timing, level numbering per difficulty, board sizes on other levels/difficulties.
- What the hint shows, path breaking/crossing rules, what Restart does.
- Whether a path through another colour cuts it (standard Flow behaviour, not observed).
- Sound and haptics.
