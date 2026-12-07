# Brief: whole-app parity pass vs the ORIGINAL app (2026-11-26)

User's request: "compare the original apk with our pocket arcade apk and check what is still not matching. After analyzing it, use any skill like ui/ux pro max and build me the exact same like original apk. Check everything like ui, colors, animation, effects, thumbnails, fonts, sidebars, underlines, names, motions, workflow, layout, the underline under the game name, etc. Don't build anything from scratch, and do it only if necessary."

So: find every remaining difference in YOUR AREA, then make targeted fixes in existing code. Rebuild only a part that cannot be fixed in place, and say why.

## Project and rules
- Project: `c:\Users\shind\Downloads\com.JindoBlu.OfflineGames\PocketArcadeOffline` (Unity 6, uGUI, 720-wide reference units). Coding rules and shared building blocks: `UIReview/agent-brief-20261124.md` (C# 5 in `*Models.cs`; `UiMotion.Ensure<T>`; `MotionInstant` = instant; displayed strings via `Loc.T`; never copy original code).
- UI/UX Pro Max: `c:\Users\shind\Downloads\com.JindoBlu.OfflineGames\.agents\skills\ui-ux-pro-max\SKILL.md` + `scripts/search.py`. The ORIGINAL wins on every visual decision; use the skill for quality checks (touch targets, feedback, contrast, motion timing, reduced motion) and report a short checklist.
- Our app keeps its OWN app name ("Pocket Arcade") and app icon: do not copy the original's brand name, logo or store identity. Everything inside the app (menus, games, screens) should match the original.
- Original assets you import (sprites, fonts) go in as NEW files with new-GUID `.meta`s (copy settings from an existing similar asset). Redistribution rights are not established; list every imported asset.
- Other agents and Codex work in this project at the same time. Edit ONLY the files your section owns (below). If a fix needs another area's file, write the exact change in your report instead.
- Compile after changes: `powershell.exe -NoProfile -File Tests\Compile-WithoutEditor.ps1` (retry on collisions). If you touch models, run `Tests\Test-AllModels.ps1`. Do NOT run Unity, Test-UnityUI or builds; don't touch `Builds/`, `Tests/Test-SetupWeb.cjs` or `Assets/Editor/VerifyPocketArcade.cs` (list required test changes instead). Keep existing UI object names that tests use (e.g. `Launch_<id>`, `Lobby.*`, `Settings.*`, `Poster`), or report renames.

## Evidence (strongest first)
1. Recordings of the ORIGINAL app: `C:\Users\shind\Downloads\Screen_Recording_2026112*.mp4` and `WhatsApp Video 2026-11-24 at *.mp4`; extracted frames `UIReview/original-recordings-20261122/`, `UIReview/original-recording-20261120/`, `UIReview/specs-20261124/frames/`; specs `UIReview/specs-20261124/shared-screens.md`, `ui-matrix-recordings.md`; launcher notes `UIReview/launcher-25/`, `UIReview/menu-implementation.md`. Extract more frames with Python + OpenCV (`CAP_PROP_POS_MSEC`) into your own scratch folder; measure colours/positions/timings.
2. Original APK data `analysis-input/reference/resources/data.unity3d`, decoded with UnityPy (`analysis-input\tools\unity-resources-env\Scripts\python.exe -I`, `sys.stdout.reconfigure(encoding="utf-8")`). Existing dumps: `C:\Users\shind\AppData\Local\Temp\claude\37bce292059663ab\9f3dfe6f-ec08-446b-bb38-d6bfdbde9a6e\scratchpad\apk-ui\trees\level1__Main.json` (the main menu, popups, settings, stats…), `level1__Game.json`, `resources.assets__*.json`; probe scripts in `...\scratchpad\apk-ui\` (`dump_trees.py`, `export_sprites.py`, `loc_strings.json`, `gameinfo25.json`); catalog `analysis-input/reference/resources/catalog-gameinfo-config.json`; posters `Assets/Resources/ReferencePosters/`.
3. Our build: run nothing; read code and our captures `Logs/setup-web-playtest/*.png` (launcher-*, settings-*, <id>-setup-*, <id>-gameplay).

Label findings [O] observed in recording, [D] APK data, [F] GameInfo flag, [I] inferred, [?] unknown. Change only on [O]/[D]/[F] evidence or clear bugs.

## Deliverable
`UIReview/parity-20261126/<section>.md`: a table of every element checked (original value + evidence, ours before, status: match / fixed / not fixable / unknown), then the code changes. Report back concisely: differences found, fixed, left (why), cross-area changes needed, test name changes, assets imported, UI/UX checklist, compile result.
