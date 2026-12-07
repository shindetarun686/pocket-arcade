# 76_HANGMAN (failure): Hangman loss sequence. Original recording spec (supplement)

Supplements `76_HANGMAN.md` (layout, win flow). Only new facts are listed here.
Source: `C:\Users\shind\Downloads\WhatsApp Video 2026-11-24 at 3.24.34 PM (2).mp4` (WhatsApp re-encode, 576x1296, about 23.8 fps, 469 frames, 19.68 s).
Method: every frame decoded sequentially with OpenCV; times are `CAP_PROP_POS_MSEC`. Measurements on frames upscaled to the 720x1612 reference. **Coordinate convention: ref x = px x 1.25, ref y = px x 1612/1296 (1.2438)**; this places the back button, card and modal at the same coordinates as the native-resolution specs (e.g. modal title x 113-606, y 396-467 here and in Cross Sums/Minesweeper).
Evidence: `frames/76_HANGMAN/76_HANGMAN_tSSS.SSSs_fNNNNN_failure-*.png`, strips `failure_anim_*`, `failure_stages_*`, `failure_detail_*`.
Labels: **[O]** observed, **[A]** APK static (`apk-ui-analysis-20261124/76_HANGMAN.md`), **[I]** inferred, **[?]** unknown.

One MEDIUM word, **HOMER** (5 letters), lost with 3 correct (R, O, E) and **11 wrong** letters (S, G, J, Y, L, U, N, W, C, K, P), then "Level Failed" Save Me modal, NO THANKS, word revealed in coral, streak reset. The clip ends before any final result screen.

## 1. Time ranges

| t (s) | Phase |
|---|---|
| 0-0.8 | Setup (MEDIUM) visible; PLAY tapped about 0.75 |
| 0.81-1.0 | Fade to white; splash 1.0-2.30 |
| 2.344 | Hard cut to the game: base + post only, 5 empty slots |
| 2.46 / 2.96 | Wrong S, G (key slashes only, **no gallows part**) |
| 4.56-4.593 | Wrong J: **beam** appears (one frame) |
| 5.30 | R correct (last slot) + crown |
| 6.93-7.05 | Brace grows |
| 7.55-7.63 | Rope |
| 8.04-8.30 | Head (ring drawn progressively) |
| 8.43-8.60 | Body |
| 8.89 | O correct |
| 9.87-10.09 | Arm 1 (right) |
| 10.50 | E correct |
| 11.42-11.55 | Arm 2 (left) |
| 12.93-13.01 | Leg 1 (right) |
| 14.667 | Wrong P (11th wrong) tapped |
| 14.756-14.879 | **Leg 2** grows (0.12 s) and the head switches to the **dead face** in one frame (14.756) |
| 14.88-15.30 | Hold 0.42 s |
| 15.304-15.55 | "Level Failed" modal + dim fade in (0.25 s) |
| 15.55-17.5 | Modal held about 2 s |
| about 17.5 | NO THANKS tapped |
| 17.681 | Modal and dim gone instantly; game visible (word still "_ O _ E R") |
| 17.874 | Whole word revealed: **H O M E R, every letter coral `#F5725C`** (instant) |
| 19.385 | CURRENT STREAK 1 changes to 0 (instant digit swap); ALL TIME stays 1 |
| 19.68 | Clip ends; no result screen yet |

## 2. Mistake budget and stages (new) (`failure_stages_2.54-14.97s_wrong-letter-parts.jpg`)
- The base `#FD9441` and red post `#CE1E2B` are present before any guess. The **first two wrong letters add no part**; from the third wrong letter on, each wrong letter adds one part: beam, brace, rope, head, body, arm, arm, leg, leg (9 parts).
- The game is lost on the **11th wrong letter** at MEDIUM. This matches `76_HANGMAN.md` (10 wrong letters, 8 parts, not lost) [O+I]. Whether EASY/HARD change the count is unknown.
- Final part (leg 2) from the hip (400,630) to about (357,703), 12 px dark brown `#342624`, grows along its stroke in **0.12 s**.
- **Dead face** (`t014.971s_f00356_failure-last-leg-dead-face`): inside the head ring (outer about 363-438 x 463-538), two small "x" eyes (about 10-12 px each, 3-4 px strokes) centred at about (392,490) and (408,490), and a slanted rounded mouth bar (about 22x5 px, rising to the right) at about (402,511), all `#342624`. Appears in one frame, simultaneously with the start of the last part. No shake or colour change of the figure.
- Wrong key: the same dark slash as `76_HANGMAN.md`. The last wrong key (P) is slashed before the modal.

## 3. "Level Failed" modal over the card (f394, 16.554 s; `t016.554s_f00394_failure-level-failed-modal`)
- Starts **0.43 s** after the last part finishes; dim and contents fade in together over **0.25 s** (15.304-15.55).
- Dim colour: page `#2F5474` becomes `#352C3F`, cream card becomes `#413342`, header box becomes `#2E2C39`. Solving against the Cross Sums light page (`#E1EEF6` becomes `#3F3445`) gives a dim of about **`#352A3C` at 94-95% alpha** [I]. Card, figure, header and keyboard remain faintly visible.
- Content is pixel-identical in position to Cross Sums (`111_NUMBERSUMS.md` 3.4): title "Level Failed" x 113-606, y 396-467; body "Tap 'Save Me' to receive an / extra life to finish the level" x 33-685, y 795-891; NO THANKS `#95629D` x 27-268, y 1069-1188; SAVE ME! `#24A341` x 303-692, y 1069-1188 with white disc x 322-406, y 1087-1169, red heart `#ED4B36` x 338-391, y 1107-1158 and a small green video badge at the disc's lower right.
- The hint button, flag and header are not interactive/visible above the dim [I].

## 4. NO THANKS and word reveal (`failure_anim_17.470-18.425s_no-thanks-word-reveal.png`)
- Modal and dim vanish in one frame (17.681), the same as Cross Sums and Minesweeper.
- 0.19 s later (17.874) the missing letters appear **and all letters (including the guessed O, E, R) change from purple `#834F7F` to coral `#F5725C`**, in one frame, no crown and no animation.
- Word geometry for 5 letters: slot bars 64x9 px at y 968-976, x **149-212, 239-302, 328-391, 417-480, 507-570** (pitch **89.5**, gap 26; the 8-letter word in `76_HANGMAN.md` used pitch 69.3, so the pitch depends on word length). Letters heavy, cap about 43 px (x 164-554, y 917-960 for the whole word).
- 1.51 s after the reveal the CURRENT STREAK number changes 1 to 0 (instant); the ALL TIME box keeps 1 (`failure_detail_t014.29-19.64s_streak-1-to-0.png`).
- No "LEVEL FAILED" result screen within the remaining 0.3 s of the clip. By analogy with Cross Sums (final screen 0.92 s after the reset) and Minesweeper, a "LEVEL FAILED" / "Word not Solved" screen probably follows [I]; the APK lists a Hangman-specific "Word not Solved" panel with Next [A].

## 5. Setup difference (f40, 1.677 s)
The Hangman setup in this clip shows an **orange bar-chart (Stats) button to the left of PLAY** and the purple "?" to the right (`hasStatistics` style); the earlier spec described only PLAY. Gear: none. [O]

## 6. Colours (new)

| Item | Hex |
|---|---|
| Dead face, last leg | `#342624` |
| Dim (solved) | `#352A3C` at about 94-95% |
| Dimmed page / card / header box | `#352C3F` / `#413342` / `#2E2C39` |
| NO THANKS / SAVE ME! / heart | `#95629D` / `#24A341` / `#ED4B36` |
| Revealed word after loss | `#F5725C` |
| Guessed letters before loss | `#834F7F` |

## 7. Key frames (`frames/76_HANGMAN/`)
`76_HANGMAN_t014.971s_f00356_failure-last-leg-dead-face`, `t015.387s_f00366_failure-modal-fadein`, `t016.554s_f00394_failure-level-failed-modal`, `t017.681s_f00421_failure-after-no-thanks`, `t018.458s_f00440_failure-word-revealed`, `t019.638s_f00468_failure-end-of-clip`; strips `failure_anim_13.543-15.589s_last-leg-dead-face-modal-fadein.png`, `failure_anim_17.470-18.425s_no-thanks-word-reveal.png`, `failure_stages_2.54-14.97s_wrong-letter-parts.jpg`, `failure_detail_t014.29-19.64s_streak-1-to-0.png`.

## 8. Current build delta (failure flow only; `Logs/setup-web-playtest/76_HANGMAN-gameplay.png` shows LIVES 8/8 and a fully built wooden gallows)
1. Mistake budget: ours shows 8 lives. Original MEDIUM loses on the 11th wrong letter; the first two wrong letters draw nothing, then 9 parts (beam, brace, rope, head, body, arm, arm, leg, leg). Keep per-difficulty settings independent if other tiers are unknown.
2. Add the dead face (x eyes + slanted mouth) on the losing part.
3. Add the shared "Level Failed" Save Me modal 0.43 s after the last part (0.25 s fade, dim about `#352A3C` 95%). Without ads, the SAVE ME! action must be independently designed.
4. After NO THANKS: instant dismissal, then 0.19 s later reveal the full word with every letter coral `#F5725C`; reset CURRENT STREAK to 0 about 1.5 s later.
5. The build's result screen after a loss could not be checked from the screenshot; the original's final loss screen is not shown in this clip.

## 9. Unknowns
- The screen after the word reveal ("LEVEL FAILED" vs "Word not Solved" + Next) and its timing.
- What SAVE ME! restores (probably removes one part / gives one more guess).
- Whether rapid taps (S at 2.46, G at 2.96) can skip parts; here both were spaced and still drew nothing, so the 2 free mistakes are taken as the rule [I].
- Mistake budgets for EASY/HARD; sound and haptics.
