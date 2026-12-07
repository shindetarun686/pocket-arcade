# Style guide: "Grape" (approved: variant B)

Board: `style-board.png` (drawn by `style_board.py`). See `app-analysis.md` for the constraints behind it.

## Idea
Chamfered game tiles in violet: crisp and high-contrast. Keeps the friendly casual-puzzle feel while
changing hue, shape and type.

| | now | proposed |
|---|---|---|
| Base | warm cream, plum, pink, gold | lavender white / deep aubergine, violet, raspberry, blue, amber |
| Shape | large round corners, circles, lip buttons | chamfered (45 degree) corners, octagons, hard offset shadow |
| Outline | thick black icon outlines | no black outlines; light inset keyline on key surfaces |
| Type | condensed geometric sans, all caps | slab serif headings, semi-condensed sans body |
| Posters | detailed illustrated scenes | flat geometric emblems on a tile grid |

## Palette (day = light mode, night = Dark Mode toggle)
| text on background | day | ratio | night | ratio |
|---|---|---|---|---|
| ink on page | #221535 / #F1ECFA | 14.77 | #F3EEFC / #150E22 | 16.50 |
| ink on surface | #221535 / #FFFFFF | 17.12 | #F3EEFC / #251A3A | 14.33 |
| muted on page | #5C4C75 / #F1ECFA | 6.60 | #BCAED6 / #150E22 | 9.09 |
| muted on surface | #5C4C75 / #FFFFFF | 7.65 | #BCAED6 / #251A3A | 7.89 |
| on on primary | #FFFFFF / #6B2FB3 | 7.83 | #150E22 / #BE9BFF | 8.34 |
| on on danger | #FFFFFF / #B02A55 | 6.35 | #150E22 / #FF93B4 | 9.02 |
| ink on reward | #221535 / #FFC23D | 10.63 | #221535 / #FFCE5C | 11.60 |
| on on info | #FFFFFF / #1F5FA8 | 6.44 | #150E22 / #8FC4FF | 10.30 |
| primary on surface | #6B2FB3 / #FFFFFF | 7.83 | #BE9BFF / #251A3A | 7.24 |
| primary on page | #6B2FB3 / #F1ECFA | 6.75 | #BE9BFF / #150E22 | 8.34 |
| danger on surface | #B02A55 / #FFFFFF | 6.35 | #FF93B4 / #251A3A | 7.83 |
| danger on page | #B02A55 / #F1ECFA | 5.48 | #FF93B4 / #150E22 | 9.02 |
| info on surface | #1F5FA8 / #FFFFFF | 6.44 | #8FC4FF / #251A3A | 8.94 |
| info on page | #1F5FA8 / #F1ECFA | 5.56 | #8FC4FF / #150E22 | 10.30 |
lowest 5.48

All text pairs are 4.5:1 or better (lowest 5.48). Day reward yellow is a fill only: never yellow text on light.
Game pages take one of four accents (primary, info, danger, muted) with a faint tint, not a new colour per game.
Game-piece set (water, nuts, Ludo, Simon, cards) is a separate extended set, fixed during step 4 and checked for
colour-blind separation (lightness steps plus the existing symbols). That set is not yet defined.

### Shared button fills (white text, used on both light and dark)

| fill | white on it | against night page |
|---|---|---|
| primary #8A4FD6 | 5.04 | 3.73 |
| danger #C93B68 | 4.87 | 3.85 |
| info #3A74C4 | 4.69 | 4.00 |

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
