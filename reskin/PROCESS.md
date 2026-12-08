# Reskin process log

## Session 1 (2026-12-07): steps 0-2, stopped at the approval gate

### Scope
UI and assets only. This stage added files under `reskin/` and created branch `reskin/ui-v1` from `ui-changes`.
No other file was changed. Nothing pushed.

### Done
- `detect_engine.py`: unity (correct). Read the Unity section of engines.md.
- `inventory.py` on untouched assets, through a wrapper (see bug 1). All 12 contact sheets opened.
- Wrote app-analysis.md, screens.md, style-guide.md, style-board.png (`python reskin/style_board.py`).
- Downloaded Bitter and Sofia Sans Semi Condensed with licences into reskin/fonts.

### Not run
- **Build of the original app: not possible.** No Unity editor found (checked `C:\Program Files\Unity`, drive C to
  depth 4, PATH). No Unity process was running and there is no `Library/` folder.
- **ui_check (before): skipped.** No AVD (`emulator -list-avds` is empty) and no device attached. Nothing installed.
  No screen has been checked. A "before" baseline still has to be captured on a machine with a build.
- check_assets.py, preview_assets.py, compare.py: belong to later steps.

### Skill script problems found
1. `common.colours_and_references` uses `[\w\-@.]+\.\w+`, which is quadratic on long unbroken tokens.
   `Assets/Brand/AppIcon.asset` has a 2,097,152-character one; 40k characters took 18 s, so the run would take hours.
   The first run was stopped after several minutes. Workaround: same inventory.py with tokens of 1000+ characters
   removed from scanned text. Skill files were not edited.
2. `colours_in` does not read C# `new Color32(r,g,b,a)` or `new Color(...f)`. #12161E, #FFB740, #202734, #25A241,
   #FFC528 are used in code but absent from the inventory. Hex values it does list from scripts can come from comments.
   Do not treat inventory.md's colour table as the app's palette.
3. Inventory has no entry or warning for code-drawn art, synthesised audio, `.asset` textures, shaders or `.obj`
   models ("0 audio" is true for files but the app has sound).
4. Inventory scans the whole project: 14 Demo/Evidence screenshots and the Google ad placeholders are mixed in with
   app art. Exclude them from replacement.
5. `.gitignore` is not set up by inventory.py; `originals/` (large copy of the assets) was ignored by hand
   (`reskin/.gitignore`). A fresh clone needs it restored from the base commit before check_assets.py.

### Other findings (reported, not fixed)
- Art, fonts, level data and strings taken from another app: see app-analysis.md "Provenance".
- README lists 20 games; the catalogue has 60.
- Possible safe-area issue in `ApplyScreenLayout` (unverified).

### Next (only after approval)
Needs a machine with Unity 6000.3.28f1 and an emulator or device for before/after checks.

## Session 2 (2026-12-07): batch one, approved style "B" (Grape)
- Approval relayed by the coordinator: user replied "B" (variant B in variants/variants.py).
- Done: style guide and board, Grape tokens, chamfered shapes, fonts, 11 icons, launcher, settings, shared popups.
  Posters skipped. Details, risks and test steps: REPORT.md.
- check_assets.py: 0 errors, 0 warnings, 340 INFO (not reskinned yet).
- C# reviewed by reading the diff only; no compiler available. No build, no ui_check, no screen viewed.
- The skill's inventory fixes were reported by the coordinator; inventory was not re-run (baseline kept).
- variants.py reads variant A from style_board.py, which is now Grape, so re-running it would not reproduce A.

## Session 3 (2026-12-07): batch two, first 10 games
- First 10 taken from LauncherOriginalOrder. Layout changes allowed by the updated skill; kept modest.
- Posters and 10 sprites drawn by make_posters.py. One commit for shared screens, one per game, one for fixes.
- Problem found in review: duplicate case label from the title-colour edit script; fixed in the final commit.
- No compiler, build, emulator or ui_check. Details in REPORT.md.

## Session 4 (2026-12-07): 3D posters
- Nuts and Bolts poster applied; nine mock-ups drawn (mockups/first9.py), awaiting approval.
- make_posters.py no longer draws 118_RINGSORT, so re-running it keeps the 3D poster.

## Session 5 (2026-12-07)
- User approved the proposals; all 10 posters applied, two title colours changed.

## Session 6 (2026-12-08): games 11-20
- Mock-ups (mockups/next10.py) and before/after sheets; Domino, Spades, Yatzy, Darts posters redrawn larger.
- User approved; posters and in-game colours applied, details in REPORT.md. Not compiled, not pushed.
- Next: user confirms push, then other screens (40 posters, remaining games, sounds, app icon).

## Session 7 (2026-12-08): games 21-30 mock-ups
- mockups/next30.py: posters, before/after posters and screens. Awaiting approval; Assets untouched, files uncommitted.

## Session 8 (2026-12-08): 21-30 applied, richer style on 1-20
- User approved 21-30 and the richer inside style for 1-20. Commits 3cce9ae, f9153d1; sheets redrawn. Not compiled, not pushed.
- Next: developer compile and test, user confirms push, then mock-ups for games 31-40.

## Session 9 (2026-12-08)
- 31-40 mock-ups (mockups/next40.py), awaiting approval. next30.py BEFORE posters now come from 26c5d9f.
- Games 1-30 code brought closer to the mock-ups, one commit per game; differences listed in REPORT.md. Not compiled, not pushed.

## Session 10 (2026-12-08): proposal for the manager (design only)
- User: stop code and Assets changes until the manager's feedback.
- Reworked weak 1-30 proposals, drew 41-60 and shared screens, replaced reused original art in drawings.
- `Pocket-Arcade-UI-proposal.pdf` (17 pages) built by `mockups/build_pdf.py`; build notes in `build-spec.md`.
- Settings page now uses `mockups/settings_rich.py` (Proposed; NEW items need development).
- Not compiled, not pushed.

## Session 11 (2026-12-08): build of the approved designs
- User approved the designs (relayed by the launching agent): Settings, dialogs, the 11 items in 1-30, games 31-60.
- Applied, one commit per game; new pictures by `mockups/ship_pictures.py` and `ship_people.py`. Match status in REPORT.md.
- Settings NEW items left out until the user confirms them as features.
- A compiler download from nuget.org was blocked by the permission system; not worked around. Not compiled, not pushed.
- PDF rebuilt. Next: developer compile and test; user decides on push, the missing trays/bevels, and the NEW items.
