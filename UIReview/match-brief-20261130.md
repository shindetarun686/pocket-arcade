# Brief: matching pass for the 7 table/board games (2026-11-30)

The user said: "ok match those 7 games also to the original". The games are complete and tested (APK 0.5.9). This pass
makes their screens, controls, flow and effects follow the original APK more closely, **without breaking the tested rule
models or saves**.

| id | Title | Agent |
|---|---|---|
| `107_DOMINO` | Dominoes | table |
| `3_POOL` | Pool | table |
| `87_BACKGAMMON` | BACKGAMMON | dice |
| `70_LUDO` | Ludo | dice |
| `71_YAZY` | Yatzy | dice |
| `66_CHESS2` | Chess | board |
| `23_DAMA` | Checkers | board |

## Direction (unchanged)
- Match the original APK for: screen layout (where the board, HUD, player panels, dice, buttons and turn indicators sit and how
  big they are), control scheme, turn/bot flow, timings and tween curves, effects (moves, captures, rolls, pots, wins), result
  and level-complete flow, per-tier settings, and the settings card contents.
- Do NOT import or trace original sprites, posters, fonts or textures, and do NOT reuse the original's text strings. Redraw
  with your own procedural art (you may use original sprites only as a *visual reference* for proportions and colour mood)
  and write your own wording.
- Design with the UI/UX Pro Max skill: `c:\Users\shind\Downloads\com.JindoBlu.OfflineGames\.agents\skills\ui-ux-pro-max\SKILL.md`
  + `scripts/search.py`. Report which recommendations you applied.
- Never copy original source code. Label claims [D]/[F]/[I]/[?].

## How to match
1. Read the existing evidence sheet `UIReview/apk-ui-analysis-20261127/<id>.md`, Codex's `Evidence/ReaSevenRebuild/evidence.md`
   and the bundle `analysis-input/reference/rea-seven-rebuild-20261130.json`.
2. Decode the game's prefab/scene from `analysis-input/reference/resources/data.unity3d` + `analysis-input/base/assets` with
   UnityPy (`analysis-input/tools/unity-resources-env/Scripts/python.exe -I`): RectTransform tree (anchors, sizes, positions),
   Image colours, serialized MonoBehaviour values (timings, speeds, bot settings, A/B defaults), DOTween/Animator data
   (see `UIReview/motion-20261127/*.md` and `UIReview/motion-brief-20261127.md` for how the motion audit decoded these).
3. Write a per-game gap list: original [D] vs ours, in `UIReview/apk-ui-analysis-20261130/<id>-match.md`, then fix the gaps.
   Resolve the open [?] items if the data shows them: Dominoes target score (150 vs 100), Pool ball-speed scale,
   Ludo/Yatzy A/B defaults, Chess/Checkers bot mapping per tier.
4. Render a reference mock of the original layout from the decoded rect tree (boxes + colours, no original pixels) and a
   matching mock of ours for the report, as PNGs in your own scratch folder, so the lead can compare.

## Code rules
- Edit only the game's own files: `PocketArcadeApp.Reference<Game>.cs`, `<Game>RefModels.cs`, `Tests/Test-<Game>RefModels.ps1`
  (dice agent also owns `PocketArcadeApp.ReferenceDiceKit.cs`; board agent owns the BoardKit helpers in `ReferenceChess2.cs`).
  Do not edit shared files (Catalog, SetupScreenData, HowToPlayPages, GameplaySkin, ReferenceGameSettings, ReferenceLobby,
  Difficulty, VerifyPocketArcade, Test-SetupWeb, LauncherArtwork); give the lead exact snippets for any shared change.
- Keep model tests passing; if you change a rule, update its test and say why. Keep save keys/format loadable
  (add fields with defaults; never rename keys). Keep UI names the tests drive (`Reference.<Game>`, existing button names,
  log line formats) or report the new ones.
- C# 5 only in `*Models.cs`. `UiMotion.Ensure<T>`, never `GetComponent ?? AddComponent`. Text via `PocketArcadeApp.Text()`.
  Respect `MotionInstant`.
- Compile with `powershell.exe -NoProfile -File Tests\Compile-WithoutEditor.ps1` (other agents compile at the same time; retry
  on file collisions). Do NOT run Unity, Test-UnityUI, WebGL or APK builds.

## Report back (concise)
Per game: the gap list (fixed / not fixed + why), resolved [?] items with evidence, changed files, shared-file snippets,
mock PNG paths, compile + model-test results.
