# Nuts and Bolts gameplay recording — analysis and implementation (24 Nov 2026)

## Evidence

- Recording: `C:\Users\shind\Downloads\Screen_Recording_20261124_115226.mp4` (user supplied), 720 × 1612, 23.99 FPS, 745 frames, 31.06 s.
- Sequential 0.25 s frames, manifest and seven contact sheets: `original-recordings-20261124/115226/`.
- Shows Easy Level 1 played to completion, the transition, Easy Level 2 played to completion, and the start of Level 3.
- The small white circles in the recording are Android's "show taps" developer overlay, not game graphics.

## Observed flow and effects

| Stage | Observation (approximate times) |
| --- | --- |
| Level layout | Filled bolts on the top row; two empty bolts and a ghosted locked spare on the bottom row. L1: 3 colours × 3 nuts (short bolts). L2: 2 colours × 5 nuts (tall bolts). L3: 4 filled bolts (3 top + 1 bottom), 2 empty, 1 spare. |
| Select | Top nut lifts above the bolt tip and spins (~0.25 s). |
| Move | Every matching top nut moves in one turn; nuts leave one after another ~0.25 s apart, arc over the target and spin down the thread (~0.5 s each). |
| Bolt complete | A silver cap drops onto the bolt, a glow in the nut colour swells at the base, light streaks rise and sparkles scatter (~1 s). The cap remains. |
| Level complete | Bursts over the bolts, then confetti with light trails (~1.5 s). |
| Transition | Screen dims purple; large gold praise word with stars ("AWESOME!", then "OUTSTANDING!"). Under it the next level's nuts drop onto their bolts and the level number changes with a sparkle ring; overlay fades and play resumes automatically (~2.5 s). No results dialog. |
| Controls | Undo and Restart grey until the first move; Hint shows 2; Add shows an ad badge. |

## Implemented (web review 0.5.6)

User approved option B on 2026-11-24 (per-level bolt size; Nuts progress restarts).

- Model: levelled Nuts boards (save version 2) move the whole matching run and size bolts per level: L1 3×3, L2 2×5, L3 4 colours × 4; later levels are an independent progression (colours from the shared curve, height 4 or 5). Water Sort and the classic board are unchanged.
- Saves: new key `sort.nuts.v2` and level tracks `118_RINGSORT.v2.<tier>`; old v1 saves are left in place, not deleted. Hints reset to 2 per level.
- Screen: bolt length follows the level; top/bottom row split as recorded; staggered multi-nut flight with screw-down spin; cap + glow + rising light + sparkles on bolt completion; fireworks + confetti; dimmed praise banner; automatic next level with drop-in nuts. Each colour has a light symbol on the nut face.
- Graphics for the cap, glow, light, fireworks, confetti and praise banner are independently drawn; praise words are generic.

## Second pass (user: "not matching the video", "bolts look very bad")

Full-resolution measurements (720-wide frames) and 24 fps tracking replaced the first approximation:

- Board: columns 187 apart, nuts 113 wide, stack pitch ~41 (ratio .37), about 15° view elevation, base-to-base rows ~373; the board block is centred near 49% of screen height.
- Nuts: chamfered hex prism with a flat face to the viewer, tight stacking, threaded hole on top, darker embossed symbol (red heart, blue drop, yellow sun; others independent). A lifted nut tips its top toward the viewer.
- Bolts: wide thick base disc, thick shaded shaft with rounded ridges exactly as long as the stack, dome tip emerging through the top nut's hole; the locked spare is a short stub.
- Timing (24 fps): selection lift ~.33 s ease-out; first nut crosses ~.12 s then screws down ~.3 s; the next nut rises meanwhile and lands ~.37 s later. Win: bursts ~.25 s after the last landing, praise ~2 s, next level ~1 s later, play ~1.5 s after that.
- Implementation: `NutsHexGraphic`, `NutsBoltGraphic`, `NutsCapGraphic`, `NutsStarGraphic` (independently drawn); the projected original nut mesh is no longer used for Nuts gameplay.

## Unknowns

- Exact easing curves, particle counts and colours are visual estimates from sampled frames.
- Level design beyond Level 3, hint refill rules and the Add (ad) flow were not observed.
