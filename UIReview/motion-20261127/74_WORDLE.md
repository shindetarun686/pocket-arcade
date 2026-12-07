# 74_WORDLE Word Guess: motion audit (2026-11-27)

Evidence: **no recording of the original** (`ui-matrix-recordings.md`). APK `showIfCorrectStaggering 0.21`, `initialShowIfCorrectDelay 0`, `initialHintDelay 0.3`, `correctLetterEffect` / `correctPositionEffect` particle systems (values not decoded) [D]; audit `audit-20261125/74_WORDLE.md`. Ours = `PocketArcadeApp.ReferenceWordGuess.cs`.

| Event | Original (evidence) | Ours before | Status | Change |
|---|---|---|---|---|
| Typing | [?] | Last tile pops 0.12 s | unknown | - |
| Invalid word | Red "Invalid Word" [D]; motion [?] | Row shake + text pop, fades after 1.2 s | unknown | - |
| Row reveal stagger | 0.21 s per tile, first at 0 s [D] | 0.21 s per tile | match | - |
| Row reveal state | [?] for the flip shape; a tile cannot show its result before its turn [I, clear bug] | **Bug**: `UiMotion.Flip` collapses every tile at attach, so tiles 2-5 vanished (0.21-0.84 s) and then appeared already coloured | **fixed** | tiles keep the typed look (cover with `#F1D7B7`/`#565758` + letter) until their turn, squeeze shut 0.125 s, cover removed, open 0.125 s on the result colour |
| Win hop | [?] (APK has correct-position particles) | **Bug**: `UiMotion.Bounce` applies its offset at attach, so the winning row sat 0.4 tile too high for ~0.85-1.2 s, then dropped | **fixed** | hop starts from rest after each tile's flip (same 0.85 + 0.09·col start, 0.45 s, 0.4 tile) |
| Win overlay | Streak game like Hangman [F + O by analogy] | `RefStreakWinOverlay` after 1.6 s | match (now with the recorded button settle) | - |
| Loss | Shell "Level Failed" + answer tiles [D] | Own card, answer tiles flip 0.12 s apart | unknown | - |

Compile: PASS.
