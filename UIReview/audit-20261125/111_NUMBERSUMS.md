# 111_NUMBERSUMS: Cross Sums audit (2026-11-25)

Files: `Assets/Scripts/PocketArcadeApp.ReferenceCrossSums.cs`, new `Assets/Scripts/CrossSumsRefModels.cs` (hint advisor over the existing `NumberSumsPuzzle`; `sums.v1` unchanged), new `Tests/Test-CrossSumsRefModels.ps1`.

Labels: **[O]** recording `WhatsApp Video 2026-11-24 at 3.24.34 PM (1).mp4` (spec `UIReview/specs-20261124/111_NUMBERSUMS.md`), **[D]** APK data (prefab `111_NUMBERSUMS`: `NumberSumsController`, `ToggleController`, `LevelComplete`, `ToggleHint`; `_TUTORIAL`; localisation strings), **[F]** GameInfo flag, **[I]** inferred, **[?]** unknown.

| Aspect | Original (label, source) | Ours before | Status | Change |
|---|---|---|---|---|
| Page, header, hearts | Pale blue page, white circles, pill, mauve "Level N", 3 hearts (lost = white) [O] | Same | match | none |
| Targets and grid | 96 px light-blue target tiles, white 104 px cells, pale gutters [O] | Same | match | none |
| Erase effect | Grey disc collapses in 0.33 s [O] | Same | match | none |
| Mistake effect | Salmon flash 0.4 s, digit kept, heart pops and rises [O] | Same | match | none |
| **Input after a mistake** | `tapDelayAfterWrongAction = 0.75` s [D] | Taps accepted at once | **fixed** | Taps are ignored for 0.75 s after a mistake (not under `MotionInstant`) |
| Erase/Confirm toggle look | Knob left = Erase; light-blue track [O]. Icons: selected `#424952`, unselected `#8EBBCF` [D] | Recorded look | match | none |
| **Toggle slide time** | `handleSlideDuration = 0.3` s [D] | 0.18 s | **fixed** | 0.3 s |
| **Start mode** | "You begin in 'erase' mode…" [D tutorial] | The mode carried over across levels and restarts | **fixed** | Next level, restart, NO THANKS reset and PLAY AGAIN all start in Erase |
| Hint button and badge | Pink 98 px circle, badge "1" [O]; video badge after use [project rule] | Same; at 0 the hint is granted offline | match | none |
| **Hint behaviour** | Ten APK tips [D], each for rows and columns: "Hint! Start by removing numbers that are bigger than their row totals!", "Try removing the remaining numbers in rows in which the circled numbers have reached the total already!", "You can circle the cells in rows in which the remaining numbers add to match the remaining total!", "You can remove cells that are the only odd number in a row which needs to sum to an even number total!", "You can circle cells that are the only odd number in a row which needs to sum to an odd number total!", "You can circle cells that are needed as without them the rest of the numbers in the row can't reach the total!". `RowHighlighFrame` / `ColHighlighFrame` `#839FAB`, pulse from alpha 0.2 over 0.5 s [D]. Hint use was not recorded | Silently revealed the first unresolved cell in reading order | **fixed (inferred apply)** | `CrossSumsHintAdvisor` finds the first open number decided by one of those tips, in APK order. The hint then shows that tip (shared in-game toast, red words as in the APK) with the `#839FAB` row or column frame (pulse 0.2 → 1 over 0.5 s) and applies the move as a player choice. If no tip applies, the old reveal is the fallback (52 of 4923 steps in tests). Whether the original also applies the move is [?] |
| **"Erase the remaining numbers" tip** | "To finish the level, erase the remaining numbers!" [D]. Auto-finish settings: `autoFinishMode 0`, `autoWinPreDelay 1.4`, `autoWinTime 0.8` [D] | None | **fixed (partly)** | When every answer is circled but other numbers remain (our Extra/Ultra Hard tiers have line auto-complete off), the tip shows once. The automatic finish animation (1.4 s + 0.8 s) is not implemented: our auto-complete per line differs [I] |
| Failure flow | Level Failed (SAVE ME / NO THANKS) → reset 0.29 s → LEVEL FAILED (Home / PLAY AGAIN) [O] | Same (shared `ShowLevelFailed`) | match | none |
| **Level complete** | Own popup [D]: cover `#E1F2F3` at 77 %, two white "Alone" glows, "Level complete!" `#075887` above the centre, particles; then NextLevel. Timings unknown | Went straight to the shared praise | **fixed** | "Level complete!" popup (0.25 s fade, title pop, 1.5 s hold), then the shared `ShowLevelPraise`. Particles are omitted; the hold time is [I] |
| Toggle hand hint | `ToggleHint` animator with hand and eraser/mark icons [D], trigger unknown | None | unknown | Not added |
| Settings | Notes counter (Count Up/Down), Auto Finish [D] | None | not fixed | outside these files |
| Tiers | 4 tiers on setup [O] | 5 (project rule) | documented deviation | none |
| How to play | `_TUTORIAL` 5 steps [D] | `HowToPlayPages.cs` has the same 5 texts | match | none |
| Saves | `sums.v1`, `sums.ref.hints` | unchanged | ok | none |

Helper signatures used by Chess, Escape and TapMatch (`SceTween`, `SceHeart`) are unchanged. New private helpers: `SumsHintFrame`, `SumsLevelComplete`. New UI names: `CrossSums.HintFrame`, `CrossSums.LevelComplete`. New log: `ReferenceCrossSums hint rule=N line=row|column cell=i keep=bool`. Existing names (`CrossSums.Mode`, `.Restart`, `.Hint`, `.Cell.<i>`) are kept.

Tests: new `Tests/Test-CrossSumsRefModels.ps1`. It covers 300 puzzles across 5 tiers. Every tip move must be open, agree with the stored answer and be accepted by `Choose`, and hints alone must solve every puzzle. It also checks tip texts and the only-erasing state. Result: PASS 25011 assertions. It is not yet in `Tests/Test-AllModels.ps1` (shared file).
