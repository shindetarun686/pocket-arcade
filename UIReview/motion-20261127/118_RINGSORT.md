# 118_RINGSORT (Nuts and Bolts): motion audit, 2026-11-27

Evidence: [O] = original recording `Screen_Recording_20261124_115226.mp4` (24 fps), decoded every 42 ms or 84 ms. Ours = the live web demo (http://127.0.0.1:4179, build from before this pass), Easy Level 1, captured with CDP screencast (about 50 fps). Strips are in `evidence-sort/`: `n_*` are the original, `o_*` are ours.
Labels: [O] observed, [D] APK data, [I] inferred, [?] unknown.
The user's constraints are kept: the lifted nut has no tilt, and landed nuts stay in place until the whole run has finished (`AnimateReferenceNut` is unchanged).

| Event | Original (evidence) | Ours before | Status | Change |
|---|---|---|---|---|
| Select lift | Top nut rises and spins for about 0.3 s, no tilt [O 2.11-2.47 s, `n_move1d`] | 0.3 s slide + spin, no tilt | match | - |
| Multi-nut run | Nut 1 lands about 0.42 s after the target tap. Nut 2 starts rising about 0.15 s after nut 1 leaves and lands about 0.86 s after the tap [O 2.43-3.29 s] | Nut 1 at 0.46 s, nut 2 at 0.83 s [`o_move1`] | match | - |
| Bolt complete: cap | Cap grows from a dot about 45 px above the stack (about 0.15 s), hovers, then drops onto the tip about 0.47 s after the last nut lands [O 10.51-10.97 s, `n_bolt2`] | Cap bounces down from 1.3 nut heights in 0.3 s, starting immediately [`o_bolt`] | **fixed** | `NutsCapDrop`: grow 0.15 s, hover, ease-in drop, lands at +0.47 s |
| Bolt complete: light | Four-point sparkles rise beside the stack while the cap hovers. The base glow, rising orange beams, ring flash and stack brightening start only after the cap lands, at 10.97-11.7 s [O] | Glow, beams and shine started at +0.1-0.15 s | **fixed** | Glow, beams, shine, ring and nut pulse are delayed to cap landing (+0.47 s). Sparkles at +0.05-0.45 s |
| Sparkle colour | Yellow and green sparkles on a yellow stack [O, one sample] | Light tint of the nut colour and white | unknown | kept (one sample only) |
| Level complete bursts | Ring bursts over the bolts about 0.45 s after the last landing, then confetti with light trails, about 1.5 s [O 13.55-15.5 s, `n_overview`] | Bursts at +0.52 s, confetti | match | - |
| Praise start | About 2.0 s after the last landing [O 13.55 to 15.55 s] | 2.0 s | match | - |
| Praise cover | Dimmed page measured (78-80, 51-55, 86-98) over `#261541`. This equals the shared cover `#5C4064` at 0.77. Fades in over about 0.45 s. A darker purple band sits behind the word [O 15.55-16.05 s] | `#4E3068` at 0.62 (gives `#3E2658`), 0.2 s fade, orange glow | **fixed** | `NutsDim` = (89,64,100,197). Cover fades in over 0.45 s; dark purple band (55,39,94,217) |
| Praise word entry | Letters appear left to right in about 0.25 s, with a thin magenta streak along the word line and a ring of stars bursting outward from the word centre. Letters land darker and brighten to gold [O 15.55-15.92 s, 28.83-29.25 s, `n_word`, `n_praise2`] | Whole word scale-pop (0.34 s) | **fixed** | `NutsPraiseReveal`: 0.26 s letter reveal (shared `RevealText`), streak, 18-star ring burst, gold ramp |
| Per-letter overshoot | Each letter seems to appear slightly larger and settle [O, low confidence] | - | unknown | not reproduced (uGUI Text has no per-letter scale) |
| Old board under cover | Bolts and nuts fade out about 0.5-0.92 s after the praise starts; the new board appears at about +1.0 s [O 16.05-16.55 s, 29.4-29.83 s] | Old board stayed visible until a hard cut at +1.0 s [`o_win`] | **fixed** | Bolt containers fade out over 0.42 s from +0.5 s, then the next level loads at +1.0 s |
| Next level drop-in | Each nut fades in just above its bolt tip and screws down to its slot in about 0.45 s. Layers follow about 0.32 s apart (5 nuts: 16.55-18.25 s). All top-row bolts run together; the bottom-row bolt in L3 started about 0.3 s later [O `n_drop`, 16.5-18.3 s, 29.8-30.9 s] | Nuts bounced in from about 520 px above, staggered per bolt, about 0.85 s in total | **fixed** | `NutsDropIn`: start = lifted position above the tip, fade in over 0.08 s, spin, 0.45 s, delay 0.05 + layer × 0.32 (+0.3 s on the bottom row [I]) |
| Level label sparkle | Dot ring around "Level N" [O 16.9-18.3 s] | Dot ring | match | - |
| Praise dismissal | Cover and word fade out over about 0.25 s, about 1.45 s after the new level appears (2.7 s after the praise starts) [O 18.0-18.25 s] | Held 1.25 s, then a 0.35 s fade | **fixed** | Hold 1.45 s, then a 0.25 s fade. Input resumes after the fade and the drop-in finish |
| Hint, undo and invalid move visuals | Not recorded [?] | Arrows, instant undo, shake | unknown | kept |

Note: the web demo was not rebuilt (brief: no builds). The fixes are compiled but not yet visible at :4179.
