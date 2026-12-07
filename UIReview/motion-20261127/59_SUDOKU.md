# 59_SUDOKU Sudoku: motion audit (2026-11-27)

Evidence: the only recording (`Screen_Recording_20261124_152114.mp4` 151.9-155.6 s) shows setup and an idle board; no interaction [O]. APK data decoded with UnityPy (`motion-b/ps2.py`): `Lives/Hearts/Heart/LifeLost` ParticleSystem — 1-particle burst, life 0.7 s, colour `#EB453D`, size-over-life 0.3 > 0 (linear), gravity modifier -0.3 (rises, accelerating), Box shape [D]; `WinAnimation delay 0.02` [D]; `NumberComplete` / `Ring` particle systems exist per digit (values not tied to Sudoku reliably) [D names]. Audit `audit-20261125/59_SUDOKU.md`. Ours = `PocketArcadeApp.ReferenceSudoku.cs`.

| Event | Original (evidence) | Ours before | Status | Change |
|---|---|---|---|---|
| Heart lost | One `#EB453D` heart particle, 0.7 s, shrinking from heart size to 0, rising with acceleration, no alpha fade [D]; rise distance in screen px [?] | Copy of the old Cross Sums ghost: red `#BB2A27`, grows x1.25, rises 70 px/s linearly, alpha fade 0.46 s | **fixed** [D] | 0.7 s, scale 1 > 0 linear, rise 62·t² px (distance borrowed from the recorded Cross Sums heart [I]), colour `#EB453D` |
| Empty heart | `#424952` at alpha 0x51 [D] | Same | match | - |
| Place digit / wrong digit | [?] | Pop 0.2 s / shake | unknown | - |
| Unit complete | `AnimateRoutine` layer by layer, `delayBetweenLayers` value not decodable [D names] | Pulse 0.05 s per layer [I] | unknown | - |
| Digit complete | `PlayCompleteParticle`, `NumberComplete` rings [D names] | Key pop + two white rings | unknown | - |
| Win | `WinAnimation` spiral, 0.02 s per cell [D] | Spiral pulse 0.02 s per cell, result after 2.0 s | match (delay), result timing [I] | - |
| Game over | Shell Level Failed [I] | 0.6 s then own card, 0.26 s fade | unknown | - |

Compile: PASS.
