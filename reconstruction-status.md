# Reconstruction status

Current direction: APK generation is on hold while original-app visual and behavioral evidence is collected. The complete-app demo comes before user acceptance testing and APK generation. See `reconstruction-plan.md` for the agreed sequence. The Editor and license are now available; Android build-module installation remains incomplete because of a Windows filesystem permission error.

The source metadata inventory identifies 39 game namespaces (38 base IDs if the two FlappyDunk variants are merged). Metadata names do not establish menu visibility, exact mechanics, balance, visuals, or runtime reachability.

Deeper resource parsing identified 71 uniquely named GameInfo declarations and 76 banner components. Sixty GameInfos have their release-inclusion flag set; eleven do not. These are static flags, not confirmed playable-game counts. The progress manifest tracks twenty independently implemented prototypes, 51 unimplemented declarations, and zero certified original-app matches. Forty release-flagged declarations still have no implementation. See `original-resource-inventory.md` and its exact-object evidence.

## Current milestone

| Area | Implemented | Verification | Remaining |
|---|---|---|---|
| Browser preview | Launcher, search, NumberSums, MatchingNumbers, Memory, Sliding Puzzle, save/resume, sound, settings, instructions | Automated desktop/phone browser checks | Native APK integration and original-app visual comparison |
| Unity launcher | Portrait UI, safe-area handling, independent colors, twenty executable game routes | Unity Play Mode routing checks; source/title/progress-owner joins | Original ordering, filtering, UI and runtime reachability comparison |
| Unity Cross Sums (NumberSums) | Generated boards, sum targets, marking, hints, undo, lives, save/resume, reset confirmation | Models and Unity navigation/reset-cancel checks | Original unique-puzzle generation, full rules/modes and UI not matched |
| Unity MatchingNumbers | Equal/sum-to-ten pairs, clear horizontal/vertical paths, hints, score, undo, shuffle, add, scrolling, save/resume | Models and Unity navigation/scroll checks | Original path variants, scoring, balance and UI not matched |
| Unity Memory / Sliding Puzzle | Playable boards, completion, local saves; mismatch locking / solvability and undo | Models and Unity navigation checks | Original modes, rules and UI not matched |
| Tic Tac Toe / 4 in a row / Reversi | Full board rules, wins/draws/passes, CPU strengths/local two-player, undo, rules, saves | 1,338,401 model assertions; Unity navigation | Original board/mode/AI/UI variants unverified; `game-specs/duel-games.md` |
| Sudoku / Minesweeper / Number Slide | Unique Sudoku generation/notes; proof-checked Minesweeper generation/flags/chord; directional merging/spawn/undo | 5,464 model assertions; Unity navigation | Original generation, difficulty, scoring and UI unverified; `game-specs/number-games.md` |
| Water Sort / Nuts and Bolts / Dots and Boxes | Legal transfers/solvable starts, capture turns/CPU/local opponent, undo and saves | 91,214 model assertions; Unity navigation | Original capacities, levels, variants and UI unverified; `game-specs/sort-games.md` |
| Word Guess / Hangman / Sound Memory | Feedback/letter rules, bounded independent vocabulary, pattern playback/input locking, saves | 16,562 model assertions; Unity navigation | Original vocabulary, languages, limits, timing, modes and UI unmatched; `game-specs/word-games.md` |
| Pointers / Maze Paint / Petdoku / Shikaku | Solvable independent puzzles, uniqueness where applicable, marking/moves, undo, saves and restart confirmation | 52,732 model assertions; Unity navigation plus basic move/undo/selection checks | Original levels, progression, gestures, art and full UI unmatched; `game-specs/logic-puzzles.md` |
| Unity shared systems | Sound, haptics, settings, Android back button, local saves | C# compiler | On-device verification |
| Android build | Build script, pre-build model validation, fresh-output check, build summary and SHA-256 | Build script compiles; 6.3 LTS Editor installed and license active | Resolve Android toolchain installation permissions; user approval of revised demo; first APK build |

All six model suites passed **1,508,632 assertions**. Runtime and Editor scripts compile against Unity 6000.3.28f1. Twenty-module Unity Play Mode integration passed with null graphics; this is not a rendered screenshot or complete gameplay test. The known Unity Search startup exception is retained separately, so this is not an error-free Editor startup. Test saves use a unique namespace and are removed after the test, preserving normal game progress.

A separate twenty-module Windows **development preview** is now built, following the user's explicit request to try the current games. It is not the full-application demo or completed clone, and does not approve APK generation. The standalone executable passes a headless launcher-startup check; original-app parity and rendered visual comparison are not established. See `Builds/WindowsPreview/PocketArcadeOfflinePreview/READ-ME-FIRST.txt` and `Logs/windows-preview-startup.log`. The Windows build also exposed and fixed a mobile-only vibration call missing a platform guard.

No APK or completed full-app demo has been built. The browser preview still contains only the old four games. The reference emulator remains stopped; no original launch or capture is confirmed.

## Remaining games in the initial metadata subset

The following IDs are inventory candidates awaiting gameplay specifications and implementation:

SoccerStars, Pool, Freecell, FlappyDunk (one-/two-player variants), TapMatch, BlockPuzzle, Solitaire, Hearts, Backgammon, Yazy, LudoClassic, Mancala, GuessThePerson, AnimalTower, SpiderSolitaire, CardParty, Snakes, Spades, SandFall, BlockBlast, NumberDrop, UnblockMe, Fill, Domino, Z248.

These are not implemented games or hidden launcher entries. The older suffix list does not cover the full application. Additional resource candidates are tracked by exact IDs in `reconstruction-progress.json`; some now have independent modules, but none has runtime-verified original reachability or parity. Release-unset declarations are retained, not silently counted as live games or excluded without evidence.

## Build and setup

- `Setup-AndroidModules.ps1` obtains the matching Android package manifest from Unity, restricts downloads to official Unity/Google hosts, verifies declared hashes, and keeps extraction targets within the selected editor's Android directory.
- `Build-Android.ps1` runs the selected editor in batch mode and only reports success when a fresh APK exists.
- `Tests/Compile-WithoutEditor.ps1` compiles the runtime and build scripts without launching Unity. It does not satisfy an APK build or runtime test.
- `Tests/Test-AllModels.ps1` runs six fresh-process suites and saves source-hashed results in `Logs/models/results.json`.
- `node Tests/check-module-inventory.cjs` checks that executable registrations, static titles and progress owners agree.
- `Tests/Test-UnityUI.ps1` runs the actual Unity UI with isolated test saves and reports the separate Editor Search issue.
- The older 6000.0.86f1 installer requires `com.unity.editor.access.xlts`; the project now targets the regular-support 6000.3.28f1 release.
