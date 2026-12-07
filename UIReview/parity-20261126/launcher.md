# Parity pass 2026-11-26: main menu (launcher) and navigation

Owner files: `Assets/Scripts/PocketArcadeApp.VideoReview.cs` (launcher part), `Assets/Scripts/LauncherNavigation.cs`, `Assets/Scripts/PocketArcadeApp.ReferenceLobby.cs` (setup enter/leave lines only). `PocketArcadeApp.Launcher.cs` (illustrated fallback launcher) is unchanged: it only runs when the reference posters are missing.

Labels: **[O]** measured on the original recordings, **[D]** decoded APK data (`level1__Main.json` GamesList hierarchy), **[F]** GameInfo flag, **[I]** inferred, **[?]** unknown.

## Evidence used

- `Screen_Recording_20261120_114731.mp4` (menu scroll from top to bottom, 10-36 s; settings entry). Reference frames: `UIReview/original-recording-20261120/frame-012.00s.png` (top of list, 720 x 1612).
- `Screen_Recording_20261122_123528.mp4` 5.66-6.10 s (menu → setup) and `Screen_Recording_20261124_152114.mp4` 55.9-56.5 s, 76.7-77.7 s, 99.7-100.7 s (game → menu), 129.5-130.6 s (setup → game). Frame-by-frame luminance was measured with OpenCV.
- `level1__Main.json`: `GamesList` (`TopPanel/TitleBar`, `ScrollView` ScrollRect + `ScrollViewAutoHide`, `Content` VerticalLayout, `Games` GridLayoutGroup + `GridLayoutMinColumnsScaler`, 76 `Banner_*` with `GameBannerButton`, `JButton` press elements, Title TMP, Underline Image, badges), `GameBackground/Content_Default|Intense|DarkMode`.
- `catalog-gameinfo-config.json`: `reduceBannerTextHeight` (83_2248 = 8, 115_NUMBERDROP = 4), titles.
- No `GameCategory` grouping is visible in the menu. The original shows one flat 2-column list with no tabs, sections or side drawer [O]. The `GameCategory` prefab is not used by the GamesList popup [D]. "2 Player / 4 Player Games" are trailing house-ad banners, not categories.

Crops saved in `UIReview/parity-20261126/launcher-evidence/`: original order sheets (22-36 s), menu → setup strip, game exit → menu strip, badges, bottom background.

## Element table

| Element | Original (evidence) | Ours before | Status |
|---|---|---|---|
| Structure | One flat 2-column scroll list, no tabs/sections/drawer [O][D] | same | match |
| Header bar | White to y 209 (`TitleBar/Bar` #FFFFFF) [O][D] | white to y 209 | match |
| Header shadow line | `Shadow` #CB805E at α 0.71, 9 px (y 209-217), drawn **over** the scrolling cards [D][O] | opaque #D89F7F, cards never pass under it | **fixed** (translucent, viewport starts at y 209) |
| Menu icon (opens Settings) | 2 pill lines #CD89AB: 66 x 10 at x 38, y 140; 41 x 10 at x 38, y 164 [D][O] | #C584A7, 64 x 10 / 39 x 10, second line at y 165 | **fixed** |
| Header title | `TitleBar/Title` "Offline Games" inactive [D]; no title visible [O] | none | match (our brand is not shown) |
| Tap header → scroll to top | `Bar/ScrollToTopTapArea` [D] | absent | **fixed** (0.35 s ease-out [I]; instant under reduced motion) |
| Tokens pill / REMOVE ADS button | Visible in the 2026-11-24 recording only (coins "0", purple "REMOVE ADS") [O] | absent | not fixable. This needs a store/IAP/currency the offline app does not have. |
| Page background | `Content_Default`: Quad #FEF2E1 [D] (video #FEF2E6) | #FEF2E6 opaque viewport | **fixed** (#FEF2E1, transparent viewport over the background) |
| Background clouds | 2 white 3-circle clouds (pill 140.8 x 67.8 + discs 91.8 / 81.8, scale 0.4) at centre (-118.2, -145.7) and (109.1, 49.0) units; `Muovi` drift ±179.42, 0→1→0 flat curve, speed 0.03 / 0.02 [D]; seen between cards [O] | none | **fixed** (cycles/s and unit interpretation [I]) |
| Bottom hills / ground / tufts | 9 ellipses #FEE8D7, ground bar #FED7BE 30 units high, 8 `BackgroundCrown` tufts #FED7BE [D]; visible at the list end [O] | none | **fixed** |
| Dark mode menu | bg #202224, hills/clouds #252729, ground #2C2F30, header #181818, shadow #242829 α .945, card frame #2F2E2F, menu icon white [D] | purple-tinted ReviewCream/HeaderFill | **fixed** (no dark recording [?]) |
| Grid | Cells 126 x 160 units, spacing 8, padding 2/2/13/60 [D] → cell 338 x 430 px, gap 21.5 px, margins 11-12 px, first card top y 253, row pitch 451 [O] | cell 339 x 435, gap 18, padding 12/12/34/30 | **fixed** (11/11, 21.5, top 253, bottom 161) |
| Small/wide screens | `GridLayoutMinColumnsScaler` scales the whole banner [D] | cell resized but title/underline anchors stretched | **fixed** (fixed-size `Banner` scaled per cell) |
| Card frame | `Frame` BordoRounded white, fills the cell; outer radius ≈ 43 px [D][O] | white plate radius 46 | **fixed** (43) |
| Poster | `Image` 118.3 x 151.8 units centred (inset 10.35 / 11 px), poster has its own rounded corners [D][O] | inset 10 / 10, game-colour plate behind (coloured corner fringe possible) | **fixed** (frame-coloured plate) |
| Card shadow | none [D][O] | none | match |
| Card title font | CocogooseNarrow-Regular SDF, UpperCase, autosize 13.6 → 5.05 [D] | ReferenceMenuFont (Brother) | **fonts agent** (ReferenceMenuFont → Cocogoose trace). The title code now measures the bundled font's cap height, so it adapts to either font. |
| Card title size/position | Caps 27 px high, from x 41, cap top y 46 below the card top, line pitch 34; box 274 px wide [O][D] | size 36 best-fit 28-36, anchored .1-.93 / .81-.94, lineSpacing .66 | **fixed** (each line placed by its cap centre) |
| Title line breaks | Two lines only for Nuts and Bolts, Matching Numbers, Multi-Color Fill, Spider Solitaire, Color Connect, Sound Memory, Chess Puzzles, Sliding Puzzle, Dots and Boxes, Wooden Blocks [O] | forced breaks for 5 games only | **fixed** (translated titles wrap automatically) |
| reduceBannerTextHeight | Number Connect (8) on one line, shrunk to 22 px caps; Number Merge (4) on one line at full size [F][O] | ignored | **fixed** (one line; shrinks to the 274 px box [I]. NUMBER CONNECT measures 22 px caps in the original; the width fit gives about 23-24) |
| Title colours | Per banner `m_fontColor` [D] (e.g. Spades #0D4114, Hearts #950F13 confirmed [O]) | 16 sampled values, white for the other 27 games | **fixed** (all 43 from [D]) |
| Underline | Rounded pill (Cerchio_1024 sliced), 43.7 x 3.36 units = 117.5 x 9 px, x 40 from the card edge, top 17 px under the last title line (moves with the line count and size), colour per banner [D][O] | 105 x 6 px, fixed anchors, title colour | **fixed** |
| MOST POPULAR! badge | `PopularBadge` sprite at (-35.5, -39.2) units, scale 0.4, overhangs the left edge; "MOST" caps 28 px, "POPULAR!" 15 px, white [D][O]; shown on Nuts and Bolts, Matching Numbers [O] | absent | **fixed** (sprite imported) |
| NEW! badge | `NewBadge` sprite, same anchor; "NEW!" caps 31 px [D][O]; Shikaku [D][O] | absent | **fixed** (sprite imported). The text stroke material (StrokeLite) is not reproduced [?]. |
| Favourite badge | 56 px white disc + StarCollect #FFBF2F at 21 px from the right / 17 px from the top, overhanging the corner, not clipped [D] | 32 px gold glyph inside the clipped card | **fixed** |
| Card order | Original visible order [O] (list below) | custom order (2048 before Sudoku, Cross Sums near the end, …) | **fixed** |
| Favourites first | `GameBannerButton.originalIndex` suggests re-ordering [I] | favourites first | kept [I] |
| Trailing cards | 2 PLAYER GAMES, 4 PLAYER GAMES, ANTISTRESS, "OFFLINE GAMES – share now", MORE COMING SOON! (translucent #FFB594 α .43 card, crown #D47C55) [O][D] | absent | left out. The first four are house ads or the original's brand/store. "More coming soon" would change the tested child count (43); see "Requests to other areas". |
| Press feedback | `JButton` Frame only: scale 1.01, 0.35 s in / 0.2 s out; no tint; poster not scaled; title/underline not scaled [D] | whole card shrinks to 0.94 instantly + grey ColorTint | **fixed** (curve shape [I]) |
| Tap while scrolling | `avoidTapsWhenScrolling` [D] | Unity ScrollRect drag cancel | match (equivalent) |
| Scroll physics | Elastic 0.05, deceleration 0.125, sensitivity 65 [D] | Clamped, default 0.135, 70 | **fixed** |
| Scrollbar | 40 px pill #22272B α .43 (dark #FFF1DC), right edge 15 px from the screen edge [D][O]; auto-hide: in 0.3 s, out 0.5 s after 1 s idle, 30 units away [D] | 23 px, (.42,.4,.37,.45), always visible | **fixed** |
| Scroll position on return | Returns to the same list position (game exit) [O] | saved `_launcherPosition` | match |
| Menu → setup | Cut to white, then the setup fades in from white (~50 % in 0.03 s, 84 % at 0.12 s, 95 % at 0.2 s); band poster continues its own 0.7 s fade [O] | 0.22 s fade + 70 px slide from the dark backdrop | **fixed** (0.25 s ease-out-cubic white reveal, no slide) |
| Setup rebuilds (favourite, settings close) | No transition [O: no slide visible] | slide + fade on every rebuild | **fixed** (instant) |
| Setup → game (PLAY) | Fade to white 0.13 s, white splash with the original logo 0.2-0.3 s, then a hard cut to the game [O] | instant `game.Open()` + game's own slide | **fixed** up to the cut: 0.13 s fade, 0.25 s plain white hold (no logo, our own brand). The game's entrance belongs to another area (see below). |
| Setup Back → menu | not recorded [?] | instant + slide | **fixed** [I]: same pattern as the recorded exits (0.12 s fade to white, menu fades in 0.12 s) |
| Game Back → menu | Game Back goes **straight to the menu**: fade to white ~0.12 s, ~0.2 s white, menu fades in ~0.1 s [O] (4 in a Row, Tic Tac Toe, Sound Memory, Reversi, 152114) | games go back to the setup screen (`BackToLobby`) | **cross-area** (`Lobby.cs`, not mine). The menu fade-in is ready (`_launcherRevealFromWhite`). |
| Settings entry | Menu icon → Settings popup [O] | same | match |
| Stats entry | Only on some setup screens (e.g. Hangman), not on the menu [O] | none on the menu | match |

### Original order (our 43 games) [O]

Nuts and Bolts, Petdoku, Pointers, Maze Paint, Shikaku, Matching Numbers, Color Blocks, Escape, Ball Run, Multi-Color Fill, Tower, Water Sort, Block Fill, Spades, Spiderette, Spider Solitaire, Darts, Number Merge, Cross Sums, Number Connect, Color Cards, Color Connect, Freecell, Solitaire, Sudoku, Hearts, Reversi, Tap Match, Number Slide, 4 in a Row, Tic Tac Toe, Word Guess, Minesweeper, Hangman, Sound Memory, Snake, Chess Puzzles, Memory, Sliding Puzzle, Ping Pong, Wooden Blocks, Dots and Boxes, Mancala.

The full original list also has Snakes, Guess the Person, Fruit Merge, Animal Stack, Dominoes, Sand Fall, Flappy Jump, Yatzy, Word Finder, Archery, Ludo, Sea Battle, Soccer Pool, Backgammon, Chess, Checkers and Pool. These are not in this app. The runtime order differs from the hierarchy order: Backgammon, Soccer Pool and Tap Match are moved [O].

## Code changes

- `PocketArcadeApp.VideoReview.cs`
  - `BuildVideoLauncher` rebuilt in place (same object names: `VideoReview.Launcher`, `Launcher.Viewport`, `Game shelf`, `GameCard_<id>`, `Launch_<id>`, `Poster`, `Launcher.Settings`, same log line).
  - New helpers: `LauncherOriginalOrder`, `LauncherTitleBreak`, `LauncherBannerInk` (43 title/underline colours), `LauncherBannerTitle`, `LauncherBannerBadge`, `LauncherBackground`, `LauncherHeader`.
  - New transition helpers: `ReferenceWhiteReveal`, `ReferenceFadeToWhite` (uses `Sequence`, so it is instant under `MotionInstant`), `LeaveSetupToLauncher`, `OpenGameFromSetup`, `RevealSetupIfEntering`, and the flags `_launcherRevealFromWhite` / `_setupRevealFromWhite`.
  - `ReviewHeader`/`ShowVideoSettings` are untouched. The old `ReviewCardTitleColor` is replaced.
- `LauncherNavigation.cs`
  - `CellAspect`, `BannerWidth` (scales each card's `Banner`) and `ScrollToTop()`.
  - New components `LauncherBannerPress`, `LauncherScrollbarAutoHide` and `LauncherCloudDrift`. All respect `UiMotion.Reduced`.
- `PocketArcadeApp.ReferenceLobby.cs` (6 lines)
  - `_back` and `Lobby.Back` → `LeaveSetupToLauncher`.
  - `Lobby.Play` / `Lobby.PlayBot` / `Lobby.PlayFriend` → `OpenGameFromSetup(game)`.
  - `ScreenEnter(direction)` → `RevealSetupIfEntering(direction)`.

New card hierarchy: `GameCard_<id>/Banner/{Frame, Launch_<id>/{Poster}, PopularBadge|NewBadge, Favourite, Title.0[, Title.1], Underline}`.

## Imported original assets (redistribution rights not established)

| File | Source | SHA-256 |
|---|---|---|
| `Assets/Resources/ReferenceUI/NewBadge.png` (+ new-GUID meta from StarCollect) | data.unity3d sharedassets0 #39 `NewBadge` 178 x 118 | a8a4a5e4…b677 |
| `Assets/Resources/ReferenceUI/PopularBadge.png` (+ new-GUID meta) | data.unity3d sharedassets0 #70 `PopularBadge` 188 x 119 | e7f9ddcb…ffd9 |

The following were already in the project: StarCollect, BackgroundCrown. Clouds, hills, pills and frame are drawn with our own runtime primitives.

## Requests to other areas (exact changes)

1. **Game Back → menu** (`PocketArcadeApp.Lobby.cs`, `BackToLobby`) [O]. With reference artwork, go to the menu instead of the setup:
   `if (Art.HasReferenceArtwork) { ReferenceFadeToWhite(.12f, .2f, () => { _launcherRevealFromWhite = true; ShowLauncher(); }); return; }`
   This changes the workflow, so the lead/user should decide. Tests: `VerifyPocketArcade.cs` (~l.130-145, 199-220) and `Test-SetupWeb.cjs` (~l.335-345) currently expect `Lobby.Back` after a game Back.
2. **Game entrance after PLAY** (`PocketArcadeApp.GameplaySkin.cs:53` `ScreenEnter(1)`, plus per-game screens that call `ScreenEnter`). The original is a hard cut from the white hold (or ≤ 0.08 s cross-fade); ours slides 70 px and fades from the dark backdrop. Suggest skipping `ScreenEnter` when `Art.HasReferenceArtwork`, or replacing it with `ReferenceWhiteReveal(.08f)`.
3. **Fonts**:
   - Card titles and badges use the original CocogooseNarrow-Regular (role "menu game name / badge"). This is already routed through `Art.ReferenceMenuFont`.
   - NEW! badge material is StrokeLite (outline colour not decoded).
   - Header title role is unused (hidden in the original).
4. **"More coming soon!"** trailing card (optional, [O][D]). This needs `VerifyPocketArcade.cs:585` to accept 43 games plus 1 static card (e.g. count only `Launch_*`).

## Test notes

- Names kept: `Launch_<id>` (the Poster's parent is still `Launch_<id>`), `GameCard_<id>`, `Launcher.Settings`, `Launcher.Viewport`, `VideoReview.Launcher`, `Lobby.*`. The log line `VideoReview screen=launcher games=43` is unchanged.
- The content still has 43 children, and the 2/4-column rule is unchanged.
- New/moved names:
  - `Favourite` now lives under `GameCard_<id>/Banner`, not inside `Launch_<id>`.
  - New: `Frame`, `Title.N`, `Underline`, `PopularBadge`, `NewBadge`, `Launcher.Background`, `Launcher.Scrollbar`, `Launcher.HeaderShadow`, `Transition.Cover`.
- With motion on (web test), `Lobby.Back` takes 0.12 s and PLAY takes 0.38 s before the next screen, and taps are locked meanwhile. Under `MotionInstant` both are synchronous.

## UI/UX Pro Max checklist (original wins on visuals)

- Touch targets: cards 338 x 430 px; menu icon hit area 112 x 116; the whole header bar is a tap target. ✓
- Press feedback: the original 1 % frame grow is subtle. The tap sound still plays. Kept per the original. ✓/note
- Motion timing: 0.12-0.35 s, ease-out, no slide. ✓
- Reduced motion: clouds stop; scrollbar, press, scroll-to-top and white fades are instant (`UiMotion.Reduced` / `MotionInstant`). ✓
- Contrast: card title colours are the original's. Some low-contrast pairs (e.g. Multi-Color Fill #B8B8BE on dark art) are kept on purpose. note
- Keyboard: `LauncherCardFocus` outline, Page Up/Down/Home/End and `Reveal` are kept. ✓

## Verification

`Tests/Compile-WithoutEditor.ps1`: PASS, with no warnings in the touched files. Unity, Unity UI tests and builds were not run (per brief). No visual capture of our build was made, so the numbers above are code targets, not measured renders of our build.
