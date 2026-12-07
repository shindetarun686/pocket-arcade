# Parity 2026-11-26: fonts and typography

Labels: [D] APK data (UnityPy decode of `analysis-input/reference/resources/data.unity3d`), [O] recording, [I] inferred, [?] unknown.
Evidence folder: `analysis-input/reference/resources/original-fonts-20261126/` (font objects, the 15 decoded TMP_FontAssets with glyph tables, TMP_Settings, all 2,046 text components with font/material/size/style/spacing (`text-roles.json`), atlas PNGs, installed-font hashes). Generator: `analysis-input/reference/resources/trace_sdf_fonts_20261126.py`. Visual check: `fonts-compare.png`.

## 1. What the original packages [D]

Unity `Font` objects (source files), all in resources.assets:

| Font object | Family | Bytes | sha256 | Used by UI? |
|---|---|---|---|---|
| 15-Brother1816-Black (5751) | Brother 1816 (Black) | 121,020 OTF | 31f9e579…39b5 | Source of the TMP asset `15-Brother1816-Black SDF`, used by only 4 texts |
| NotoSansJP/KR/TC-Black-Mini (5754/5756/5752) | Noto Sans JP/KR/TC Black | 318k/209k/605k | — | Dynamic CJK fallbacks (already subset into our `LocJapanese/Korean/Chinese.ttf`) |
| LiberationSans (5755) | Liberation Sans | 350,200 | — | TMP default asset `LiberationSans SDF` (toasts, chess texts, Queens rules) |
| PerfectDOSVGA437 (5753) | Perfect DOS VGA 437 | 81,192 | — | No TMP asset or text found (unused) |

TMP_FontAssets (15). **The source font is NOT packaged** for these static atlases:

| TMP asset | Face / pt size | Atlas | Glyphs | Source font packaged? |
|---|---|---|---|---|
| **CocogooseNarrow-Regular SDF** (sharedassets0 #86) | CocogooseNarrow, 37 pt, line 46.75, asc 36.06, desc −9.75, cap 27.5 | 512² static, pad 5 | 213 (Latin-1 + punctuation) | **No**, atlas only |
| FigtreeExtraBold-Regular_Numbers+ SDF (#87) | Figtree ExtraBold, 101 pt | 256² static | 11 (`0-9 +`) | No |
| FigtreeMedium-Regular_Numbers+ SDF | Figtree Medium, 102 pt | 256² | 44 listed, 11 drawn | No |
| Figtree-Regular_Numbers+ SDF | Figtree Regular, 102 pt | 256² | 11 | No |
| Figtree-Bold_Numbers+ SDF | Figtree Bold, 102 pt | 256² | 44 listed, 11 drawn | No |
| Brother1816-Medium SDF Numbers | Brother 1816 Medium, 104 pt | 512² | 209 | No (only the Sudoku tutorial uses it) |
| 15-Brother1816-Black SDF | Brother 1816 Black, 35 pt | 512² | 209 | **Yes** (= our `ReferenceMenu.otf`, identical sha256) |
| NotoSansOthers-Black SDF | Noto Sans Black, 37 pt | 512² | 69 (Cyrillic, œŒ…№) | No |
| NotoSans-Black SDF - Currency Symbols / NotoSansArabic-Black SDF | Noto Sans (Arabic) Black | static | 23 / 3 | No |
| NotoSansJP/KR/TC-Black-Mini SDF | dynamic | 1024² | 0 (dynamic) | Yes (Font objects above) |
| LiberationSans SDF (+ "- Fallback") | Liberation Sans 86 pt | static + dynamic | 250 | Yes |

TMP_Settings [D]: the default font asset is `CocogooseNarrow-Regular SDF`, default size 36. The global fallback order is Currency Symbols → Arabic → **NotoSansOthers-Black (Cyrillic)** → JP → KR → TC. Kerning is enabled, but no pair records exist. Font weights are not used: weight tables are empty, and every text has m_fontWeight 400 with "bold" only as TMP faux-bold (0.75).

Materials [D]: `SDF Material` (plain, 1,357 texts), `SDF_StrokeLite` (304: the NEW!/Featured!/Most Popular! badges and other outlined labels), `3D` (60: level-praise titles such as GREAT!/next puzzle), `_Stroke_ForMesh`/`_ForMesh` (23, world-space).

## 2. Role → original font [D] (from `text-roles.json`)

| Role | Original asset, size, style | Our font before | Our font now | Status |
|---|---|---|---|---|
| Menu game names (Banner_*/Title) | Cocogoose Narrow, 13.6 autosize, UpperCase, lineSpacing −32.24 | Brother 1816 Black (ReferenceMenuFont), 36, lineSpacing .66 | Cocogoose trace, same size/spacing | **fixed** |
| Menu badges NEW!/Featured!/Most Popular! | Cocogoose + StrokeLite | (launcher's sprites/ReviewText) | Cocogoose trace through ReviewText | fixed (font only; stroke is the launcher's) |
| Top-bar titles ("Offline Games", "Select Difficulty", SETTINGS) | Cocogoose 22, UpperCase, −30 | Brother | Cocogoose trace | **fixed** |
| Setup GameTitle / GameDescription | Cocogoose 22 UpperCase / 12.84 mixed case | Brother (ReviewText bold) | Cocogoose trace | **fixed** |
| Difficulty names Easy…Ultra Hard | Cocogoose 35, UpperCase, −34 | Brother | Cocogoose trace | **fixed** |
| Play / Play vs. / Solo / Bot buttons, "Level 13" | Cocogoose (23–26 / 10–11) | Brother | Cocogoose trace | **fixed** |
| Settings labels, stats rows, popups (Rate, Report word, hints) | Cocogoose | Brother / Lilita / Baloo | Cocogoose trace / -Title / -Body | **fixed** |
| In-game level header, power-up labels (Hint/Undo/Free), Level complete, GREAT!/next puzzle | Cocogoose (3D material for praise) | Brother / Lilita | Cocogoose trace | fixed (font); 3D/stroke material look belongs to the shell owner |
| Number tiles: 2048, Sliding coins, Minesweeper count, Shikaku clues, Simon score | Cocogoose | Brother/Baloo/LegacyRuntime per game | Cocogoose trace where the game uses ReviewText/Text | partly fixed (games using `_font`/LegacyRuntime are not mine) |
| Sudoku cell digits, Cross Sums cells, Matching Numbers cells | **FigtreeMedium** Numbers | Baloo (ReviewText non-bold) / LegacyRuntime | Accessor `Art.TileNumberFont` added | **cross-area** (call sites) |
| Sudoku keypad | **Figtree Regular** Numbers 169 | Baloo | `Art.KeypadNumberFont` | cross-area |
| Sudoku pencil notes | **Figtree Bold** Numbers 38 | Baloo | `Art.NoteNumberFont` | cross-area |
| Power-up count/price badges ("3", "+6", "125") | **FigtreeExtraBold** Numbers, charSpacing −5 | Brother (ReferenceShell badge) | `Art.BadgeNumberFont` | cross-area |
| Toast/emoji messages, "No more matches!", chess "Checkmate!/Try Again!", Queens rules, Fill/Flow HINT | Liberation Sans SDF | various | unchanged | not changed ([D] Liberation; our toasts were laid out against the recordings. Note only.) |
| Sudoku game-over "Save me!"/"Home", house-ad button | Brother 1816 Black | — | `Art.Brother1816Font` available | n/a |
| Russian | NotoSansOthers-Black (TMP global fallback) | Liberation Sans subset (LocCyrillic, Regular weight) | trace of NotoSansOthers-Black (first fallback); LocCyrillic is kept second | **fixed** |
| Japanese/Korean/Chinese | Noto Sans JP/KR/TC Black Mini | Loc* subsets of the same fonts | unchanged | match |
| Letter case | TMP UpperCase style (16) on titles/buttons/labels | call sites upper-case themselves | unchanged | match where call sites upper-case; not audited per site |
| Letter spacing | 0 everywhere except Figtree badges (−5 em/100) | 0 | 0 | match (badge −5 is cross-area, legacy Text cannot express it; ignore) |

Correction of an earlier assumption: the menu font is **not** Brother 1816. The original uses Brother 1816 Black on only 4 texts. Game names, badges and the whole setup/settings UI use Cocogoose Narrow [D]. The recording confirms it: the a/t/y/S shapes on the cards and settings match the Cocogoose atlas, not Brother [O] (`fonts-compare.png`).

## 3. Recovery

- **Brother 1816 Black**: packaged. It is already in the project as `ReferenceMenu.otf`, byte-identical (sha256 31f9e579dd8ea317f80ce684654f0b17339fadbe5397edd798dc1f5acaba39b5). Not duplicated.
- **Cocogoose Narrow, Figtree ×4, Noto Sans Black (Cyrillic)**: SDF atlas only, no source font data. Reported as asked. To still get the original letterforms, I **traced** each atlas: 8× cubic upsample of the SDF, 0.5 iso-contour, ~0.07 px simplification, mapped with TMP's own quad/UV mapping (glyph metrics = pixels at the atlas point size = 1 em). Glyph shapes and advances are the original's; corners are as soft as TMP's own SDF rendering. Missing characters fall back (see the metas). These are approximations, **not** the original font files.
- Brother 1816 Medium Numbers (Sudoku tutorial only), Currency/Arabic atlases: not imported (no role in our app).

## 4. Imported assets (all NEW files, new-GUID metas based on `ReferenceMenu.otf.meta`)

| File (Assets/Resources/Fonts) | Family name | Scale / vertical metrics | Fallback chain (meta) | sha256 |
|---|---|---|---|---|
| CocogooseNarrow-Regular-SDFTrace.ttf | CocogooseNarrow SDF Trace | 1.0, metrics like Brother 1816 (line 1.519 em, cap centre aligned) | Noto Cyrillic trace, Loc Cyr/JA/ZH/KO | 6faa5503…462c |
| CocogooseNarrow-Regular-SDFTrace-Title.ttf | … Trace Title | 0.88, Lilita One metrics (line 1.143) | Noto trace Title, Loc… | see installed-traces.json |
| CocogooseNarrow-Regular-SDFTrace-Body.ttf | … Trace Body | 0.82, Baloo 2 metrics (line 1.602) | Noto trace Body, Loc… | 〃 |
| NotoSansOthers-Black-SDFTrace(.ttf/-Title/-Body) | NotoSans Black Cyrillic SDF Trace [Title/Body] | 1.0 / 0.88 / 0.82 | none | 6b920612…1808 (1.0) |
| FigtreeMedium-Regular_Numbers-SDFTrace.ttf | Figtree Medium Numbers SDF Trace | 1.0, TMP metrics | Cocogoose trace, Noto trace, Loc… | 〃 |
| Figtree-Regular_Numbers-SDFTrace.ttf, Figtree-Bold_Numbers-SDFTrace.ttf, FigtreeExtraBold-Regular_Numbers-SDFTrace.ttf | Figtree … Numbers SDF Trace | 1.0 | same | 〃 |
| OFL-SDFTraceFonts.txt | licence/provenance notice | | | |

Why there are three Cocogoose files (size calibration, not new design): at equal font size, Cocogoose is +23% wider in lower case than Baloo 2 and +17% wider than Lilita One. Hundreds of call sites (and `fontSize` overrides after creation) were sized for those stand-ins. The -Title/-Body files put the same outlines at the footprint of the font they replace, with that font's line metrics, so no layout, wrapping or `lineSpacing` value changes. The plain trace replaces Brother 1816 on the reference screens (cards, setup, settings, header, buttons). Those screens were calibrated against the recordings: upper case and cap height are within ±4% of Brother, lower case is +10.6% wider. That moves toward the original, which measures +7% (setup description) to +14% (settings "Dark Mode") wider than our Brother capture. Brother-compatible vertical metrics keep every existing `lineSpacing` (.66 card titles, .757 setup description, …) and cap-centre placement valid. Measured card-title line pitch in the recording is 0.97 em, ours stays 1.0 em.

Character coverage: every non-CJK character in `Assets/Scripts/*.cs` and `Resources/Localization/strings.txt` is covered by Cocogoose plus the Noto Cyrillic trace, except ♠, ✓ and ZWSP. ♠ and ✓ were also missing in Lilita/Baloo (pre-existing). French œ now comes from the Noto trace, as in the original.

## 5. Code changes

`Assets/Scripts/Art.cs` (font section only):
- `TitleFont` → `Fonts/CocogooseNarrow-Regular-SDFTrace-Title` (falls back to LilitaOne if missing)
- `BodyFont` → `…-SDFTrace-Body` (falls back to Baloo2)
- `ReferenceMenuFont` → `…-SDFTrace` (falls back to ReferenceMenu/Brother). `BuildReferenceReview`/`VerifyPocketArcade` null checks are still satisfied.
- New accessors: `Brother1816Font`, `TileNumberFont`, `KeypadNumberFont`, `NoteNumberFont`, `BadgeNumberFont`, plus private `LoadFont`.

No change was needed in `ReviewText`, the card-title lines in `PocketArcadeApp.VideoReview.cs`, `Text(...)`, `Kit.cs` or `Localization.cs`. They pick fonts only through the `Art` properties, and the metrics are drop-in. The Loc* fallback chain is unchanged, with the Cyrillic trace prepended.

## 6. Cross-area changes requested (exact)

- Sudoku (`ReferenceSudoku.cs`): cell digits `label.font = Art.TileNumberFont`; keypad `ReviewText(key.transform, d.ToString(), …, false)` → afterwards `.font = Art.KeypadNumberFont`; notes → `Art.NoteNumberFont`. Sizes need re-tuning: Figtree digits are ~15% narrower than Cocogoose at equal size.
- Cross Sums (`ReferenceCrossSums.cs`, 3 `ReviewText(..., false)` number calls) and Matching Numbers (`ReferenceMatching.cs:188` uses `_font` = LegacyRuntime/Arial) → `Art.TileNumberFont`.
- Power-up badges (`ReferenceShell.cs:79` count badge) → `Art.BadgeNumberFont`.
- Texts still on built-in `_font`/LegacyRuntime (`ReferenceMatching.cs:492/530/567`, `ReferenceTapMatch.cs:544`) → `Art.ReferenceMenuFont` (original: Cocogoose).
- Optional for the shell owner: original outline (StrokeLite) on badges and the 3D material on praise titles, using `Outline`/`Shadow` components.

## 7. Licensing [I: foundry names are general knowledge, not in the APK]

| Font | Foundry / licence | Redistribution |
|---|---|---|
| Cocogoose Narrow (traced) | Zetafonts, commercial | **Not established.** A traced outline is still derived from the commercial design. |
| Brother 1816 Black (`ReferenceMenu.otf`) | Tipo Pèpel, commercial | **Not established** |
| Figtree (traced digits) | Erik Kennedy, SIL OFL 1.1 | OFL; notice in `OFL-SDFTraceFonts.txt` |
| Noto Sans Black / JP/KR/TC (traced Cyrillic, Loc* subsets) | Google/Adobe, SIL OFL 1.1 | OFL |
| Liberation Sans (LocCyrillic) | Red Hat, SIL OFL 1.1 | OFL |
| Lilita One, Baloo 2 (now load fallbacks only) | OFL | OFL |

## 8. UI/UX checklist

- Contrast: unchanged colours. Cocogoose is heavier than Baloo at body sizes, so legibility is equal or better.
- Text size: footprints preserved (−Title/−Body), so no new truncation from Text() sites. Reference screens grow ≤ +10.6% in lower-case width. The setup description has best-fit 31–40 and absorbs it.
- Localisation: Russian now uses the heavy Noto (matches the original). CJK unchanged. No new missing glyphs.
- Not verified at runtime: Unity was not run, per the brief. The import of the TTFs and fallback resolution by family name need the next Unity/Web build to confirm. Check: menu cards, setup, settings, a Russian and a Japanese run.

## 9. Tests

- `Tests/Compile-WithoutEditor.ps1`: PASS.
- No object names changed. `Tests/check-reference-assets.cjs` still hashes `ReferenceMenu.otf`, which is unchanged. Suggested addition to `VerifyPocketArcade.cs` (not edited): `Require(Art.TitleFont != null && Art.TitleFont.name.Contains("SDFTrace"), "Cocogoose trace fonts failed to import.")`.
