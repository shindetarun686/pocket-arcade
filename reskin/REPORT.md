# Reskin report: batch one, "Grape" (variant B)

Date: 2026-12-07. Branch `reskin/ui-v1`, not pushed. UI and assets only.

**Nothing has been compiled or run, and no screen has been viewed.** This PC has no Unity editor, .NET SDK or
Android emulator. Treat every screen as unchecked.

## Changed
- **Colours:** new `Grape` palette class in `Art.cs`, used by the launcher, settings, additional and game settings,
  confirm popup, help, level praise, level failed, result card and shared kit (`Ui`) colours. Day and night.
- **Shapes:** rounded corners are now chamfered, and circle buttons and knobs are octagons.
- **Launcher background:** hills and crowns replaced by a faint octagon tile field.
- **Fonts:** new static instances of Bitter and Sofia Sans Semi Condensed (SIL OFL) written over the old files under
  the same names, with the old vertical metrics. `.meta` family names and `OFL-SDFTraceFonts.txt` updated.
  Rebuild: `python reskin/make_fonts.py`.
- **Icons:** 11 sprites in `Assets/Resources/ReferenceUI` redrawn at the same size (Home, Settings, Hint, Undo,
  RestartIcon, PowerButtonFrame, HeartPower, NextStep, StarCollect, NewBadge, PopularBadge). Sources in `reskin/svg`.
- **Style guide and board** updated to Grape.

## Asset check
`check_assets.py`: 0 errors, 0 warnings. 340 INFO entries are assets not reskinned yet.

## Not done
- The 60 posters in `ReferencePosters` are still the old art, and launcher title colours are still tuned to them.
- Setup/lobby screen, individual game boards, yellow/pink/blue game HUD buttons, game piece colours.
- Sounds, app icon, remaining `ReferenceUI` sprites and card art.
- Some code comments next to colour values still quote the old hex codes.

## Risks to look at
- Chamfers, octagons and the `Ui` palette are shared, so they also change game screens. `Ui.Primary` went from amber
  to light violet and `Ui.Danger` to light pink: look for white text on a light fill inside games.
- Text boxes are laid out by hand. Widths were matched to the old fonts but not seen in Unity.
- `Tests/check-reference-assets.cjs` holds hashes of `ReferenceMenu.otf`, `Undo`, `Hint`, `RestartIcon` and
  `PowerButtonFrame`, so it is expected to fail now. It was not edited. It also needs an external evidence folder.
- The old commercial fonts are gone from the working tree but remain in git history. The other-app origin of posters,
  remaining sprites, levels and strings (see `app-analysis.md`) is not resolved by this batch.

## Test steps
1. Open the project in Unity 6000.3.28f1. Let it reimport and confirm the Console has no compile errors
   (or run `Tests/Compile-WithoutEditor.ps1`).
2. Check that headings and numbers show the new slab font, not a system fallback.
3. Launcher in light and dark: background, header, cards, favourite badge, NEW/POPULAR badges, scrolling.
4. Settings: toggles, language picker, additional settings, game settings, footer.
5. Popups: confirm, help, level complete, level failed (both stages), result card.
6. Play at least five games with Undo/Hint/Restart: button icons, text contrast, clipped corners.
7. Switch to German, Russian, Japanese, Chinese and Korean: truncation and missing glyphs.
8. Repeat on a notched phone and a small phone.
