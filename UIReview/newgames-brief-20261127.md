# Brief: add 7 original-catalog games to Pocket Arcade (2026-11-27)

User: "can you build or add 7 more games to pocketarcade from original apk". The lead chose the classic
board/dice/table games from the 17 release-enabled original games not yet in the app:

| id | Original title | Agent |
|---|---|---|
| `66_CHESS2` | Chess | board |
| `23_DAMA` | Checkers | board |
| `87_BACKGAMMON` | Backgammon | dice |
| `70_LUDO` | Ludo | dice |
| `71_YAZY` | Yatzy | dice |
| `107_DOMINO` | Dominoes | table |
| `3_POOL` | Pool (8-ball) | table |

## Direction update (2026-11-27, supersedes anything below that conflicts)
- Use the original APK only as a guide for gameplay: rules, rule variants, tier count/bot settings, flow, timings.
- Do NOT import or trace original sprites, posters, fonts or textures, and do NOT reuse the original's text strings;
  draw boards/pieces/effects yourself and write your own tutorial/description wording. No pixel-identical copies.
- Design the screens with the UI/UX Pro Max skill (user request): read
  `c:\Users\shind\Downloads\com.JindoBlu.OfflineGames\.agents\skills\ui-ux-pro-max\SKILL.md` and use its `scripts/search.py`
  (style, color, ux domains), consistent with the rest of Pocket Arcade's shared shell. Report which recommendations you applied.

## Rules (same as earlier batches)
- Read `UIReview/agent-brief-20261124.md` and `UIReview/card-brief-20261126.md` first (coding rules, shared shell helpers,
  evidence tools, test hooks, compile). Never copy original source code; rules and layouts are reimplemented independently
  from APK data (serialized fields, prefab trees, sprites as visual reference, localisation strings) and labelled
  [D] direct / [F] flag / [I] inferred / [?] unknown.
- Templates: versus games `PocketArcadeApp.ReferenceVersus.cs` + `ReferenceReversi.cs` / `ReferenceMancala.cs` (bot turn,
  "Your turn" arc, versus bar, friend mode), dice/turn flow `ReferenceDarts.cs`, physics-ish table `ReferencePingPong.cs`,
  cards/tiles flying `ReferenceCardKit.cs`. Shared screens: setup (`SetupScreenData.cs`), HowToPlay pages, result/Game Over.
- NEW files only: `Assets/Scripts/PocketArcadeApp.Reference<Game>.cs` (`ShowReference<Game>()`, page `Reference.<Game>`),
  C# 5 models `<Game>RefModels.cs` (no C# 6+ syntax) + `Tests/Test-<Game>RefModels.ps1` printing `PASS: N ... assertions`.
  Do NOT edit shared files (launcher list, SetupScreenData, HowToPlayPages, VerifyPocketArcade, Test-AllModels,
  Test-SetupWeb, ReferenceLobby, Art). Put the exact snippets the lead must add in your report instead.
- Saves: new keys `<game>.v1.<tier>`; never touch existing keys.
- Bots: offline AI per difficulty tier (find the original tier count and per-tier bot settings in the APK).
  Friend (pass-and-play) mode where the original has `canPlayVsHuman=1`.
- Motion/effects: decode the game's tweens/particles/animator data like the motion audit did
  (`UIReview/motion-20261127/*.md`, tools in scratchpad `motion-cards\`). Match timings where the data shows them.
- Graphics: draw pieces/boards procedurally or redraw from the APK sprites as reference; check with the user's quality rules
  (CrispText via `PocketArcadeApp.Text()`, high-res sprites). Use `UiMotion.Ensure<T>`, never `GetComponent ?? AddComponent`.
- Compile with `powershell.exe -NoProfile -File Tests\Compile-WithoutEditor.ps1` (other agents compile too; retry on file
  collisions). Run your model tests. Do NOT run Unity, Test-UnityUI or builds.

## Evidence
- Catalog row (description, colour, vsHuman): `analysis-input/reference/resources/catalog-gameinfo-config.json`.
- Original data `analysis-input/reference/resources/data.unity3d` + APK assets `analysis-input/base/assets`; UnityPy python
  `analysis-input/tools/unity-resources-env/Scripts/python.exe -I`. Probe tools in scratchpad `apk-ui\`, `motion-cards\`.
  IL2CPP metadata `analysis-input/base/assets/bin/Data/Managed/Metadata/global-metadata.dat`; class/field names via your
  own metadata parsing (REA's linker hits a capacity limit; scratchpad `md31.py`/`addr.py` parse it).
- Write probe output to your own NEW scratch folder. Evidence sheet per game: `UIReview/apk-ui-analysis-20261127/<id>.md`.

## Report back (concise)
Files; per game: tier count + per-tier settings (evidence), setup-screen entry values (tiers, versus, gear, help, band colour,
description), tutorial page texts, poster sprite/asset name in the APK, UI names / log lines / test click path + model field,
launcher position in the original order, compile + model-test results, and what is [I]/[?].
