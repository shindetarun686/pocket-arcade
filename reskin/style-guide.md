# Style guide: "Signal Tiles" (proposal, awaiting approval)

Board: `style-board.png` (drawn by `style_board.py`). See `app-analysis.md` for the constraints behind it.

## Idea
Enamel transit signs and game tiles: cool, crisp, high-contrast. Keeps the friendly casual-puzzle feel while
changing hue, shape and type.

| | now | proposed |
|---|---|---|
| Base | warm cream, plum, pink, gold | cool mist, deep slate, teal, cobalt |
| Shape | large round corners, circles, lip buttons | chamfered (45 degree) corners, octagons, hard offset shadow |
| Outline | thick black icon outlines | no black outlines; light inset keyline on key surfaces |
| Type | condensed geometric sans, all caps | slab serif headings, semi-condensed sans body |
| Posters | detailed illustrated scenes | flat geometric emblems on a tile grid |

## Palette (day = light mode, night = Dark Mode toggle)
| text on background | day | ratio | night | ratio |
|---|---|---|---|---|
| ink on page | #10232C / #E6EFEE | 13.82 | #EAF5F3 / #0C1B22 | 15.77 |
| ink on surface | #10232C / #FFFFFF | 16.17 | #EAF5F3 / #172D37 | 12.85 |
| muted on page | #48606A / #E6EFEE | 5.68 | #A8C1C6 / #0C1B22 | 9.29 |
| muted on surface | #48606A / #FFFFFF | 6.65 | #A8C1C6 / #172D37 | 7.57 |
| on on primary | #FFFFFF / #0B6B5E | 6.40 | #0C1B22 / #63D6BA | 9.92 |
| on on danger | #FFFFFF / #B33A22 | 5.92 | #0C1B22 / #FF9A80 | 8.52 |
| ink on reward | #10232C / #F2B90C | 9.02 | #10232C / #F7C948 | 10.32 |
| on on info | #FFFFFF / #2447B8 | 7.87 | #0C1B22 / #A3B8FF | 9.08 |
| primary on surface | #0B6B5E / #FFFFFF | 6.40 | #63D6BA / #172D37 | 8.08 |
| primary on page | #0B6B5E / #E6EFEE | 5.47 | #63D6BA / #0C1B22 | 9.92 |
| danger on surface | #B33A22 / #FFFFFF | 5.92 | #FF9A80 / #172D37 | 6.94 |
| danger on page | #B33A22 / #E6EFEE | 5.06 | #FF9A80 / #0C1B22 | 8.52 |
| info on surface | #2447B8 / #FFFFFF | 7.87 | #A3B8FF / #172D37 | 7.40 |
| info on page | #2447B8 / #E6EFEE | 6.73 | #A3B8FF / #0C1B22 | 9.08 |
lowest 5.06

All text pairs are 4.5:1 or better (lowest 5.06). Day reward yellow is a fill only: never yellow text on light.
Game pages take one of four accents (primary, info, danger, slate) with a faint tint, not a new colour per game.
Game-piece set (water, nuts, Ludo, Simon, cards) is a separate extended set, fixed during step 4 and checked for
colour-blind separation (lightness steps plus the existing symbols). That set is not yet defined.

## Type (SIL OFL 1.1, from github.com/google/fonts; copies and licences in `reskin/fonts/`)
- **Bitter** ExtraBold (`ofl/bitter/Bitter[wght].ttf`): titles, buttons, big numbers. Latin, Latin-Ext, Cyrillic,
  Vietnamese. Measured width of an all-caps sample: 1558 against 1557 for the current menu face.
- **Sofia Sans Semi Condensed** 500-800 (`ofl/sofiasanssemicondensed/`): body, labels, HUD captions. Latin,
  Latin-Ext, Greek, Cyrillic; same sample about 13% narrower.
- Japanese, Korean, Chinese keep the existing OFL Noto subsets.
- To do after approval: make static instances at each weight and set vertical metrics to match the three variants
  `Art.cs` expects (current line heights 1.519 / 1.143 / 1.602; the new files are 1.2), or text will shift.

## Shape
- Chamfer about 18% of height on buttons and tiles, 30 px (720-wide page) on dialogs.
- Hard drop shadow 4-6 px, no blur. Pressed state moves down onto the shadow.
- 3 px inset keyline on dialogs, primary buttons and launcher cards only.
- Round pieces that are round by game rules (discs, balls) stay round.

## Art
Flat two- or three-colour geometric emblems, one per game, built on a 3x3 tile motif; drawn fresh as SVG.
Icons: single weight, angled joints, filled. Card faces: new flat court emblems. No tracing of existing art.
Board mock-ups on the style board are placeholders, not final poster art.

## Sound
Wooden/marimba-like synthesis: soft clicks for taps and placement, rising two-note for success, low muted knock for
errors, short four-note motif for win. Same clip names and lengths. Sound Memory keeps four clearly distinct pitches.
Own synthesis, no licence needed. No music (the build has none).

## Unchanged
App name, package, layout structure, behaviour. Launcher icon (studio logo) stays unless you ask for a new one.
