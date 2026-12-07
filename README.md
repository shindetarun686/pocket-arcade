# Pocket Arcade Offline

Clean-room Unity reconstruction project with independent code and visuals.

Working title: **Pocket Arcade Offline**  
Android package: **`com.ezygamers.offlinegame`** (official since 2026-12-03; APKs up to 0.5.9 were built as `com.pocketarcade.offlinegames` and install as a separate app)

The Unity development version now contains twenty playable independent modules:

- A portrait offline game launcher.
- Cross Sums (internal NumberSums) with generated boards, row/column targets, include/exclude marks, lives, checking, hints, undo, and local saves.
- Matching Numbers with equal/sum-to-ten pairing, clear-path validation, scoring, hints, shuffle, undo, scrolling, add-numbers behavior, and local saves.
- Unity settings for sound and haptics, Android back-button navigation, and confirmation before replacing a saved game.
- Memory with eight pairs, mismatch delay/input locking, turns, and local save/resume.
- Sliding Puzzle with solvable 4x4 boards, moves, undo, and local save/resume.
- Tic Tac Toe, 4 in a row and Reversi, with computer/local opponents and undo.
- Sudoku, Minesweeper and Number Slide, with independent puzzle/board generation.
- Water Sort, Nuts and Bolts, and Dots and Boxes.
- Word Guess, Hangman and Sound Memory.
- Pointers, Maze Paint, Petdoku and Shikaku.

These are **not twenty verified original-app matches**. The original UI, full mode/level coverage and many exact rule details remain unfinished. Per-family evidence, implementation choices and gaps are under `game-specs/`.

## Play the twenty-game Windows development preview

The user explicitly requested a preview of the current twenty modules. A separate Windows player is now built at [PocketArcadeOfflinePreview.exe](Builds/WindowsPreview/PocketArcadeOfflinePreview/PocketArcadeOfflinePreview.exe). Keep the entire neighboring directory together. The portable [ZIP](Builds/WindowsPreview/PocketArcadeOfflinePreview.zip) contains the executable and its required runtime files; extract it before running.

This runs the actual Unity game code, without an Android emulator or Unity Editor. Scroll down the launcher to reach every game. Use the mouse, the back arrow, and the window's X to close. Number Slide and Maze Paint also accept arrow keys and mouse swipes. Sound can be enabled in Settings.

The title and on-screen notice identify it as a **development preview, not the full clone**. It is unsigned. Original-game UI/rules/levels/modes and complete-app parity remain unfinished. Its successful standalone headless startup check is in `Logs/windows-preview-startup.log`; that is not a rendered visual or complete gameplay comparison. `Build-WindowsPreview.ps1` is separate from the still-gated full-demo/APK routes. Package integrity is recorded in `Builds/WindowsPreview/package-verification.json`.

## Play the twenty-game Unity browser preview

The Unity Web preview is built and browser-startup checked. It uses the same Unity game implementation as the Windows preview, not the older JavaScript prototype. Web Build Support for Unity 6000.3.28f1 is now installed.

Open **http://127.0.0.1:4174** while the server runs. To restart it, run `node Serve-WebPreview.cjs` from this directory. The server binds only to this PC's loopback address. The approved menu-only redesign now uses a dark illustrated grid and full-card launch targets. Browse using drag/scroll, the visible UP/DOWN buttons or Page Up/Page Down/Home/End keys. Your position is retained when returning from a game. The wrapper keeps the portrait layout and labels the build as an independent partial preview. Full-demo/APK gates remain unchanged.

`Tests/Test-WebPreview.cjs` verifies HTTP delivery and twenty-module Unity startup, opens all twenty routes by canvas pointer input, checks paging/keyboard Home/return position, captures desktop and small-phone layouts and checks page/console errors. Evidence is in `Logs/web-preview/`; route checks are not complete game playthroughs or original-app comparisons. Software WebGL capability warnings remain in the console log. Engine stripping is disabled for the Web preview after the stripped build produced missing-class errors; the failure log is retained as `stripping-failure.log`. Rebuild using `Build-WebPreview.ps1 -Rebuild` after reviewing an existing delivery.

Only the main menu has been restyled. In-game setup, instructions, gameplay and result screens are the next UI stages; game logic and the twenty-entry catalog are unchanged. Menu artwork is independently drawn with Unity meshes, not imported APK textures; the current bundled font remains. See [menu implementation review](UIReview/menu-implementation.md). The previously packaged Windows player/ZIP still has the earlier menu.

## Older four-game browser preview

Open **http://127.0.0.1:4173** while the demo server is running. This is a separate browser implementation for reviewing the first four games; it is not a Unity WebGL export or an Android APK.

To restart it, run `node server.cjs` from the `Demo` directory. You can also open `Demo/index.html` directly in a browser. All visual assets and game logic are local; the preview does not load fonts, scripts, or assets from an external service.

Preview features: four playable games, generated puzzles, hints, undo, local save/resume, sound toggle, matching score, add numbers, shuffle, search, and responsive desktop/phone layout. The complete inventory and visual/behavioral equivalence to the original APK remain unfinished.

The full-app delivery requirement is recorded in `reconstruction-plan.md`: complete the original-app reconstruction first, present a Windows Unity demo sharing the Android runtime code, then proceed to user testing and APK generation. The four-game browser preview is not that full demo. The progress ledger tracks 71 static GameInfo declarations, twenty prototypes and zero certified original-app matches. Sixty declarations have their release flag set, but no runtime-reachable count is confirmed. `Test-ReconstructionReadiness.ps1` guards demo and APK packaging against incomplete delivery. The emulator is stopped and will not be restarted without a user request.

## Validation

- `powershell -NoProfile -ExecutionPolicy Bypass -File Tests/Test-AllModels.ps1`: six suites passed **1,508,632 assertions**. Source hashes and per-suite results are in `Logs/models/results.json`. These tests do not prove original-app equivalence.
- `powershell -NoProfile -ExecutionPolicy Bypass -File Tests/Compile-WithoutEditor.ps1`: runtime and Editor build scripts compile against the installed Unity 6000.3.28f1 assemblies; this is a compiler check, not a player build.
- `powershell -NoProfile -ExecutionPolicy Bypass -File Tests/Test-UnityUI.ps1`: twenty-module null-graphics Play Mode navigation and selected action checks passed using isolated saves. Unity's Search-index startup exception is reported separately in `Logs/unity-ui-integration.log`; this is not an error-free Editor startup or visual comparison.
- `node Tests/check-module-inventory.cjs`: twenty executable registrations agree with source titles and progress owners.
- `npm test` in `Demo`: browser checks passed for desktop/phone layouts, search, four game flows, local save/resume, hints, undo, scoring, offline actions, Memory input locking, Sliding Puzzle completion, and settings. Screenshots are under `Demo/screenshots`.
- The project now targets Unity **6000.3.28f1**. The previously installed 6000.0.86f1 release requires an extended-support entitlement; its licensing requirement is unsuitable for assuming standard Personal access.
- The supported Editor is installed and Unity reports an active signed-in license. All matched Android archives are downloaded and verified, but module installation stopped on a Windows Program Files permission error. APK generation is on hold pending original-app comparison and revised-demo approval. See `build-readiness.md` and `original-app-parity.md`.

## Unity Android build

After installing the supported editor and activating an eligible Unity license:

1. Run `powershell -ExecutionPolicy Bypass -File Setup-AndroidModules.ps1` to install the verified matching Android dependencies if they are not installed yet.
2. Run `powershell -ExecutionPolicy Bypass -File Build-Android.ps1` to build the demo APK. The script checks Unity's exit code and requires a fresh output file.

The intended output is `Builds/Android/PocketArcadeOffline.apk`, with a build summary alongside it. The script prints its SHA-256 after success. Detailed current limitations and game inventory are recorded in `reconstruction-status.md`.
