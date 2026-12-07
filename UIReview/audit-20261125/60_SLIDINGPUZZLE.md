# Audit 60_SLIDINGPUZZLE (Sliding Puzzle), 2026-11-25

Scope: `Assets/Scripts/PocketArcadeApp.ReferenceSliding.cs`, `SlidingRefModels.cs` (unchanged), `Tests/Test-SlidingRefModels.ps1` (unchanged).
Labels: **[O]** recording, **[D]** serialized APK data, **[F]** GameInfo flag, **[I]** inferred, **[?]** unknown.

Evidence: recording spec `specs-20261124/60_SLIDINGPUZZLE.md` (MEDIUM 4x4, scramble, 27 slides, unsolved); APK `SlidingPuzzleGameController` fields (`EasyGameImages`, `MediumGameImages`, `HardGameImages`, `moveSpeed`, `InvalidMove`/`Slide`/`winSFX` clips, `finalImage`, `winParticles`); `_TUTORIAL` texts; GameInfo flags.

| Aspect | Original (evidence) | Ours before | Status | Change |
|---|---|---|---|---|
| Page, Back only, frame ring, well, tile pitch | [O] | recording-matched | match | none |
| Restart / level / counters / bottom controls | none [O][D] | none | match | none |
| Board sizes | Easy 8, Medium 15, Hard 24 tiles [D tutorial] | 3x3 / 4x4 / 5x5 | match | none |
| Image vs numbers | one picture split into tiles + Numbers_0-9 digits bottom-left [O][D] | same | match | none |
| Picture | per difficulty: Easy Image_1/3/7/9, Medium Image_4/2, Hard Image_5/6/8 [D]; recorded Medium game = Image_2 (medal) [O] | always Image_1 (butterfly, an Easy picture) | fixed in code, assets pending | picture picked from the tier's set by the board seed (stable on resume); falls back to Image_1 until the other pictures are in `Resources/ReferenceUI` (exported to `sliding-images-staging/`) |
| Scramble | 1.95 s flicker at start [O] | implemented | match | none |
| Slide | tap or drag, 0.13-0.17 s ease-out [O] | 0.15 s, tap/drag, line slides | match (line slides [?]) | none |
| Invalid tap | `InvalidMove` sound clip [D] | silent | not fixed | no matching sound in our set |
| Move counter / hint / preview | none [O][D] | none (moves only logged/recorded as best) | match | none |
| Quit | `closeNeedsConfirmation`=1 [F]; "If you quit this game now, then next time you play you will start a new game." [D string] | Are you sure? dialog with that text, NO/YES | match | none |
| Win | `FinalImage` reveal + `winParticles` [D] + shell success [I] | full-picture fade-in + sparkle, then shared praise | match (timing [?]) | none |
| How to play | 4 pages [F][D] | same 4 texts | match | none |
