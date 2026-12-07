# Brief for game-screen rebuild agents (2026-11-24)

Goal: rebuild the assigned game screens so they match the ORIGINAL app — buttons, headers, level labels, how-to-play, level-complete and failure screens, overall UI and effects. Use the original APK evidence FIRST, then the recordings.

## Evidence (read before coding)
- Original APK per-game sheets: `UIReview/apk-ui-analysis-20261124/<id>.md` (+ `summary.md`, `per-game-ui.json`).
- Recording specs: `UIReview/specs-20261124/<id>.md`, `shared-screens.md`, `ui-matrix-recordings.md`; frames in `UIReview/specs-20261124/frames/<id>/`.
- UI/UX guidelines: `../.agents/skills/ui-ux-pro-max/SKILL.md` (touch targets ≥44 px, animation timing, contrast) — apply only where it doesn't contradict the original.
- Original icons are in `Assets/Resources/ReferenceUI/` (load with `Art.ReferenceIcon("Name")`; e.g. Undo, Hint, Bulb, Add, Bolt, Erase, Pencil, PencilCircle, Pencil_Fast, Shovel, Flag, Broom, Reshuffle, Home, Heart, HeartPower, WatchAdIcon, Settings, Stats, Trophy, NextStep, Xcross, Tris_X, Tris_O, Connect4Grid, M_Icon_*, Numbers_*, SlidingPuzzle_Image_1, Tile*, CAR_*, TRUCK_*, BUS_01, Circle3b/3p, RingHighlight*, Flag_* (languages), Mano (tutorial hand), Star2, Stella).

## Shared building blocks (already implemented — USE them, don't re-create)
File `Assets/Scripts/PocketArcadeApp.ReferenceShell.cs` and `PocketArcadeApp.HowToPlay.cs`, `PocketArcadeApp.VideoReview.cs`:
- `ReviewPage(color, name)` page in 720-wide reference units (height `ReviewHeight`), `Place(rect,x,y,w,h)` (top-left), `PlaceCentered`, `ReviewText`, `ReviewButton`, `ReviewPlate`, `Panel`, `ReviewDisc()`.
- `ReviewCircle(page, name, "chevron0", null, 18, 112, 96, Color.white, ReviewPink, back)` = original Back button; `ReviewCircle(..., "restart", ...)` = Restart. `"ref:<IconName>"` kind uses any original icon.
- `ShellPower(parent, name, iconName, labelOrNull, cx, cy, size, ShellYellow|ShellPink|ShellBlue, action, ShellBadge.None|Count|Free|Video, count)` → `ShellPowerButton` with `.SetActive(bool)` (inactive grey look).
- Headers: `ShellLevelHeader(page, tierName, "Level N", lightPage)`; `ShellModeHeader(page, "MEDIUM MODE"|"CURRENT STREAK", value, "ALL TIME", best, pillFill)`; `ShellVersusBar(page, tier, you, bot)` (+ turn colours `ShellTurnPlayer` / `ShellTurnBot`), `ShellYourTurn(page)`, `ShellBotThinking(page)` (destroy when bot moves).
- `ShellToast(page, text, redKeyword, holdSeconds)` in-game tip.
- Failure: `ShowLevelFailed(saveMe, onNoThanks, playAgain, home)` (Level Failed → Save me / No thanks → LEVEL FAILED with Home / PLAY AGAIN; offline Save me grants the extra life).
- Level complete: call `ShowResult(true, title, sub, stats, "NEXT LEVEL", nextAction)` → routes to the shared recorded transition (`ShowLevelPraise`). Pass nothing else; do not build your own level-complete unless the original game has its own (e.g. Chess "Puzzle Solved!", Hangman "Word Solved", 2048 game over).
- How to play: the shared card `ShowHelp(title, body, id)` already shows the original tutorial pages (`HowToPlayPages.cs`); don't change it.
- Effects helpers: `NutsFxImage`, `NutsFxStar`, `NutsFxParticle` (see `PocketArcadeApp.ReferenceNuts.cs` for examples), `UiMotion.*`.
- Template of a complete recording-matched screen: `PocketArcadeApp.ReferencePointers.cs`, `PocketArcadeApp.ReferenceNuts.cs`, `PocketArcadeApp.ReferencePetdoku.cs`.

## Rules
- Put each game's new screen in a NEW file `Assets/Scripts/PocketArcadeApp.Reference<Game>.cs` with method `ShowReference<Game>()`. Do NOT edit shared/other files (Kit.cs, ReferenceShell.cs, HowToPlay.cs, VideoReview.cs, LogicPuzzles.cs, ClassicGames.cs, DuelGames.cs, NumberGames.cs, WordGames.cs, SortGames.cs, VerifyPocketArcade.cs, Test-SetupWeb.cjs, existing *Models.cs, other games' files). The lead adds the hook line and updates tests.
- Keep the existing game rules/models and saves unless the original's rules clearly differ (then add a NEW model file `<Game>RefModels.cs`, C# 5 only — no auto-property initializers, `?.`, `$""`, `out var`, local functions, expression-bodied members — plus `Tests/Test-<Game>RefModels.ps1` printing `PASS: N <words> assertions`, and a new save key `<game>.v2`).
- Keep difficulty tiers (0..4 via `ReferenceDifficultyFor(id)` / existing per-game logic) and Level(id)/SetLevel(id).
- Respect `MotionInstant` (tests): no animation, immediate state.
- Name things for tests: page `Reference.<Game>`, buttons `<Game>.Back`, `<Game>.Restart`, `<Game>.Hint`, `<Game>.Undo`, cells `<Game>.Cell.<i>`; log one `Debug.Log("Reference<Game> ...")` line per render with the key state (level, moves, turn, lives...).
- Do NOT remove or change games already done: Nuts and Bolts, Pointers, Petdoku, Shikaku, Matching Numbers, Settings.
- Never copy original source code. Graphics: original icons/sprites from ReferenceUI + our own drawing.
- Compile-check: `powershell.exe -NoProfile -File Tests\Compile-WithoutEditor.ps1` (retry if a concurrent compile collides). Do NOT run Unity, Test-UnityUI or builds; don't touch Builds/.

## Report back
Files created, the exact hook line(s) for the lead (top of the existing `Show<Game>()`), UI names/log lines for tests, what matches (with numbers) and what couldn't be matched.
