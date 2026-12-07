# Audit brief: first 20 games vs the ORIGINAL app (2026-11-25)

User's request: "check the first 20 games we built and check if everything is exactly same as original apk; if it is not, match it with the original. Check everything: UI, effects, workflow, everything. Don't reconstruct everything from scratch. Like in hangman game the first word hint is not working like original apk."

So: AUDIT, then make TARGETED FIXES inside the existing files. Never rewrite a game screen from scratch, never replace a working mechanism that already matches. Keep everything that matches.

## Project
`c:\Users\shind\Downloads\com.JindoBlu.OfflineGames\PocketArcadeOffline` (Unity 6, uGUI, 720-wide reference units). Read `UIReview/agent-brief-20261124.md` for coding rules and shared building blocks (C# 5 only in `*Models.cs`; `UiMotion.Ensure<T>`; `MotionInstant` = no animation; never copy original code). Displayed strings go through `Loc.T("...")` (`Assets/Scripts/Localization.cs`).

## Evidence, strongest first
1. **User recordings of the ORIGINAL app** (observed behaviour beats everything):
   - specs + extracted frames: `UIReview/specs-20261124/<id>.md`, `shared-screens.md`, `ui-matrix-recordings.md` (which recording shows which game), frames in `UIReview/specs-20261124/frames/<id>/`;
   - older analyses: `UIReview/nuts-gameplay-analysis-20261124.md`, `UIReview/pointers-flow-review-20261124/`, `UIReview/original-recordings-20261122/`, `UIReview/original-recording-20261120/`;
   - source videos in `C:\Users\shind\Downloads\` (`Screen_Recording_2026112*.mp4`, `WhatsApp Video 2026-11-24 at *.mp4`). You may extract more frames with Python + OpenCV (`cv2`, use `CAP_PROP_POS_MSEC`); put outputs in your own scratch folder.
2. **Original APK data** (static, serialized):
   - per-game sheets: `UIReview/apk-ui-analysis-20261124/<id>.md` (+ `summary.md`, `per-game-ui.json`);
   - decoded prefab dumps: `C:\Users\shind\AppData\Local\Temp\claude\37bce292059663ab\9f3dfe6f-ec08-446b-bb38-d6bfdbde9a6e\scratchpad\apk-ui\trees\resources.assets__<id>.json`, `..._TUTORIAL.json`, `..._SETTINGS.json`, `level1__Main.json`, `level1__Game.json` (hierarchy, RectTransforms, Images/sprites/colours, TMP texts, MonoBehaviour fields such as power-up counts, timings, difficulty settings);
   - GameInfo flags `...\apk-ui\gameinfo25.json`, `analysis-input/reference/resources/catalog-gameinfo-config.json`; strings `...\apk-ui\loc_strings.json`;
   - static code names (class/method/field names only): `analysis-input/reference/` REA evidence files; UnityPy python `c:\Users\shind\Downloads\com.JindoBlu.OfflineGames\analysis-input\tools\unity-resources-env\Scripts\python.exe` (run with `-I`, `sys.stdout.reconfigure(encoding="utf-8")`) with read-only probe scripts in `...\scratchpad\apk-ui\` if you need more data from `analysis-input/reference/resources/data.unity3d`.
3. Our current captures: `Logs/setup-web-playtest/<id>-gameplay.png` (start of a game in our web build).

Label every finding: **[O]** observed in a recording, **[D]** serialized APK data, **[F]** GameInfo flag, **[I]** inferred, **[?]** unknown. Only change something when evidence ([O]/[D]/[F]) shows a difference, or when our behaviour is clearly broken. If something is unknown, leave it and list it.

## What to check for EVERY game (make a table)
- **Screen layout & look:** header type (level label / mode pills / versus bar), Back / Restart / gear / other top buttons, colours, sizes, positions, fonts, board look, pieces, bottom controls and their icons.
- **Power-ups / buttons workflow:** which power buttons exist (Hint, Undo, Shuffle, Add, Erase, Pencil, Flag...), their order, initial counts (badge numbers), what each one does exactly, what happens when the count reaches 0 (original: video badge; offline we grant the use directly instead of an ad — keep that), whether a free first use / tutorial use exists, disabled (grey) states and when they become active.
- **First-game / onboarding workflow:** in-game tutorial hand, tip toasts, first-level special behaviour (e.g. the user reports "in hangman the first word hint is not working like the original").
- **Game flow:** start, turns, bot timing, scoring, level/word/puzzle progression, level complete (shared `ShowLevelPraise` via `ShowResult(true, ..., "NEXT LEVEL", ...)` unless the original has its own), failure (shared `ShowLevelFailed` → Save me / No thanks → LEVEL FAILED) or game-over screen, play again, restart confirmation, back/quit confirmation, saving and resuming.
- **Effects & animations:** placements, merges, clears, wrong-move feedback, win effects, timings (from recordings where measured).
- **Rules:** board sizes per difficulty, generation, win/lose conditions vs the original.
- **How to play:** the shared card shows `HowToPlayPages.cs` pages; check the page texts/order for the game against the original `_TUTORIAL` prefab (report differences; don't edit `HowToPlayPages.cs` — the lead does).

## Rules for fixing
- Edit ONLY your assigned games' files: `Assets/Scripts/PocketArcadeApp.Reference<Game>.cs`, that game's `*RefModels.cs` (C# 5), and its model test `Tests/Test-<Game>RefModels.ps1` (extend it for rule changes). Water Sort / Nuts / Maze / Pointers also have `ReferenceTubeGraphic.cs`, `ReferencePourMotion.cs`, `NutsHexGraphic.cs`, `NutsBoltGraphic.cs`, `NutsFxParticle.cs`, `MazeSlabGraphic.cs`, `PointerPathGraphic.cs`, `PointerPathModels.cs`, `SortGameModels.cs` — only the agent assigned those games may touch them.
- Do NOT edit shared files (Kit, ReferenceShell, HowToPlay, HowToPlayPages, VideoReview, ReferenceLobby, SetupScreenData, Catalog, Difficulty, Localization, ReferenceVersus.cs is shared by the duel games — only the duel-games agent may edit it), tests other than your games' model tests, `Assets/Editor/VerifyPocketArcade.cs`, `Tests/Test-SetupWeb.cjs`, `Builds/`. If a fix needs a shared change, describe it exactly (file, what, why) in your report.
- Saves: never break existing saves. If a save format must change, add fields with safe defaults or use a new key (`<game>.v3`) and keep reading the old one.
- Keep UI object names used by tests (`<Game>.Back`, `<Game>.Cell.<i>`, `<Game>.Hint`, model field names) unless the original requires a change — then report the rename.
- Respect `MotionInstant`. Keep log lines (`Debug.Log("Reference<Game> ...")`), extend them if useful.
- Compile after your changes: `powershell.exe -NoProfile -File Tests\Compile-WithoutEditor.ps1` (other agents and Codex edit concurrently; if another file breaks the compile, retry, and report if it persists). Run your games' model tests. Do NOT run Unity, Test-UnityUI or any build.

## Deliverables
1. One audit file per game: `UIReview/audit-20261125/<id>.md` — table of every checked aspect: original (with evidence label + source), ours before, status (match / fixed / not fixable / unknown), what changed.
2. The fixes in code.
3. A concise report back: per game the differences found and fixed, the ones not fixed and why, shared-file changes needed, How-to-play text differences, test name changes, compile/model-test results.
