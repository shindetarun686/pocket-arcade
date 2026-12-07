# 76_HANGMAN Hangman: motion audit (2026-11-27)

Evidence: `Screen_Recording_20261124_152114.mp4` 28.85-55.84 s (spec `specs-20261124/76_HANGMAN.md`; word-solved frames 51.80-52.50 s re-extracted, `motion-b/hang_sweep.py`), `WhatsApp Video 2026-11-24 at 3.24.34 PM (2).mp4` (loss, spec `76_HANGMAN-failure.md`); APK `correctLetterDelayPerLetter 0.3`, `initialHintDelay 0.3` [D]. Ours = `PocketArcadeApp.ReferenceHangman.cs` (incl. `HangStrokeGraphic`, `RefStreakWinOverlay`, `RefScorePills`, `RefStatsCard`; signatures unchanged).

| Event | Original (evidence) | Ours before | Status | Change |
|---|---|---|---|---|
| Wrong letter slash | Grows along its length in 0.08-0.12 s [O] | 0.1 s | match | - |
| Gallows / figure part | Grows along the stroke: brace 0.22, rope 0.12, head/body 0.3, arms 0.25, leg 0.24 s; beam in one frame; first two wrong letters add nothing [O] | Per-part table with the same values | match | - |
| Correct letter | Letter appears full size in one frame; key letter turns green [O] | Same | match | - |
| Crown | Grows 10x6 > 73x48 in 0.21 s, fades 0.26-0.36 s [O] | Same | match | - |
| Key white tile | Fades in 0.6-0.75 s after the green letter, ~0.1 s [O] | 0.62 s delay, 0.1 s | match | - |
| Word solved: colour | Whole word green in one frame [O] | Same | match | - |
| Word solved: rings | From +0.42 s **all letters at once** (not a left-to-right sweep): one gold ring per letter, **~120 px** (stroke ~14), faint and ~1.2x at first, full colour and ~1.0x by +0.6 s, then fades while easing open, gone by ~+1.0 s [O, re-measured] | 70 px rings staggered left to right over 0.4 s, grow + fade 0.45 s each | **fixed** | simultaneous 120 px rings: 0.18 s tighten 1.2 > 1.0 + fade in, 0.42 s open to 1.08 + fade out |
| Word solved: sparkles | Many four-point stars (dark green, light green, white, ~10-36 px) over the word, little motion, ~0.4-1.2 s [O] | 3 green stars per letter flung at 120 px/s, spinning, 0.45 s | **fixed** | 4 per letter, 3 colours, 10-36 px, slow drift, no spin, 0.7-0.8 s life |
| Streak update | Instant at +1.18 s; ALL TIME box pulses ~1 s [O] | +1.18 s, `UiMotion.Pulse` (0.34 s) on a record | match (pulse shorter, shared helper) | - |
| Success overlay | +2.2 s; dim 0.3 s; title 1.01 > 1.0 with 0.1 s fade; **buttons arrive ~1.8 % larger and settle by +0.17 s** [O] | dim 0.3 s, title settle 0.25 s, buttons static | **fixed** | buttons and their lips settle 1.018 > 1 in 0.17 s (`RefStreakWinOverlay`, also used by Word Guess / Minesweeper) |
| Loss | Last leg 0.12 s + dead face, modal 0.43 s later (0.25 s fade); NO THANKS > word coral +0.19 s; streak 0 +1.51 s [O] | Same timings | match | - |
| Clouds | Different x in two recordings [O]; drift speed [I] | 6 px/s drift | unknown | - |
| Idle 1 s pulse near a key (46.4, 47.4 s) | Unconfirmed [?] | none | unknown | - |

Compile: PASS.
