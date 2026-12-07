# Phase 0 parity metrics — Water Sort and Maze Paint

Reference canvas: **720 × 1612 portrait**. Measurements below exclude the phone status/navigation bars because they are not part of the game UI. Source hashes and media metadata remain in `original-recordings-20261124/new-reference-set/index.json` and the per-recording manifests.

## Evidence bookmarks

| State | Recording / sampled frame | Use |
|---|---|---|
| Maze initial board | `151914` / `frame-000120-0005.034s.jpg` | Header, board bounds, tile and ball scale, Hint placement |
| Maze continuous travel | `151914` / `frame-000144-0006.041s.jpg` through `frame-000210-0008.810s.jpg` | Path timing, progressive magenta fill, sparkle trail |
| Maze completion | `151914` / `frame-000456-0019.131s.jpg` through `frame-000492-0020.641s.jpg` | Scene dim, yellow `AMAZING!`, particle ring, automatic next level |
| Water board / selection | `113945~2` / `frame-000240-0010.144s.jpg` through `frame-000288-0012.173s.jpg` | Tube layout, selected lift, controls |
| Water pour | `113945~2` / `frame-000312-0013.187s.jpg` through `frame-000408-0017.245s.jpg` | Lift, travel, tilt, stream, fill, return |
| Water completed tube | `113945~2` / `frame-000444-0018.766s.jpg` through `frame-000480-0020.288s.jpg` | Glow and sparkle treatment |
| Water completion | `113945~2` / `frame-000498-0021.049s.jpg` through `frame-000522-0022.063s.jpg` | Pink `CONGRATS!`, dim, particles, automatic next level |

## Measured shared geometry

Values are rounded to the nearest practical Unity UI unit. A range means perspective, glow, or compression makes a single edge ambiguous.

| Element | Observed measurement | Implemented value | Evidence status |
|---|---:|---:|---|
| Back control | about 98 px diameter; x 19, y 110 | 98 px; x 19, y 110 | Observed |
| Difficulty pill | x 271, y 119, 178 × 28 | 271, 119, 178 × 28 | Observed |
| Level label top | about 150 px | 150 px | Observed |
| Bottom action control | 100–106 px diameter | 104–106 px | Observed |
| Bottom action top | about 1402 px | `height - 210` = 1402 px | Observed at 720 × 1612 |
| Minimum interactive target | at least 48 dp equivalent | 86 px or larger visible controls; 96 px swipe edge targets | Design/accessibility constraint |

## Maze Paint

| Property | Observed measurement / behavior | Implemented value | Evidence status |
|---|---|---|---|
| Background | warm cream, approximately `#FFFAE6` | `#FFFAE6` | Observed/rounded |
| Board top | about y 535 px on Level 4 | `height × .332` = 535 px | Observed |
| Tile pitch | about 79–82 px | 80 px | Observed/rounded |
| Ball diameter | about 68–73 px | 70 px | Observed/rounded |
| Unpainted tile | dark blue-gray with light top bevel and dark lower edge | three-layer procedural tile | Observed; exact color approximated |
| Painted tile | bright magenta with lighter top bevel | three-layer procedural tile | Observed; exact color approximated |
| Motion | continuous slide; each crossed tile paints during travel | 85 ms per crossed tile, model commit after final landing | Observed behavior; duration approximated from 23.836 fps samples |
| Visible actions | Hint only, with count badge `1` | Hint only; Undo retained as invisible automation/accessibility target | Observed UI; compatibility choice documented |
| Completion | centered yellow `AMAZING!`, purple dim, particles, no card/buttons, automatic next | shared celebration overlay; 1.65 s hold | Observed; hold rounded from sampled frames |

## Water Sort

| Property | Observed measurement / behavior | Implemented value | Evidence status |
|---|---|---|---|
| Background | deep plum | `#281F39` | Observed/rounded |
| Header controls | about 98 px circles at y 110 | 98 px at y 110 | Observed |
| Easy board | three tubes over two active tubes plus locked spare position | model-driven 3-over-remaining layout | Observed |
| Tube width | roughly 86–100 px depending on row | capped at 102 px | Observed/scale responsive |
| Selection | source raises before transfer | 20 px selected elevation | Observed; amount approximated |
| Pour | lift/travel/tilt, visible stream, target growth, return, then model commit | `ReferencePourMotion`; commit callback after completion | Observed behavior |
| Completion | pink `CONGRATS!`, dim board, fireworks/particles, no card/buttons, automatic next | shared celebration overlay; 1.45 s hold | Observed; hold rounded from sampled frames |

## Unknown or deliberately approximate

- Exact original font files, kerning, and glyph outlines are not proven by the recordings.
- Exact shader parameters for glass refraction, liquid meniscus, metallic ball, bloom, and particle blend modes are not recoverable from compressed video frames.
- Frame sampling at 0.25 seconds bounds the visible choreography but does not prove sub-frame easing curves.
- The supplied Maze recording shows Medium Levels 4–5; it does not prove board geometry for every level and difficulty.
- The supplied Water recording shows Easy Level 5 and the transition to Level 6; higher-difficulty tube spacing is inferred responsively.
- Advertisement content and ad-network behavior are excluded. Only the gameplay-safe lower spacing is retained.
