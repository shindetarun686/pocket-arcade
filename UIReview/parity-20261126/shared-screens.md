# Parity 2026-11-26: shared in-game screens and components

Scope: components used by many games: How to play card, level-complete praise, Level Failed / LEVEL FAILED, power buttons and badges, headers (level, score/streak pills, versus bar, Your turn, Bot thinking), tip toasts, streak win overlay and Statistics popup, score Game Over card, confirmation popups, Back/Restart circles.

Labels: [O] observed in a recording, [D] APK data (UnityPy dumps `scratchpad/apk-ui/trees/level1__Game.json`, `level1__Main.json`), [F] GameInfo flag, [I] inferred, [?] unknown. All positions are 720 x 1612 reference units. APK popup units convert at 1612 / 600 = **2.687 px per unit** (canvas 800 x 600, match height). This was checked against the recorded Level Failed buttons: 90 x 45 u gives 241 x 119 px.

Font sizes were recalibrated on 2026-11-26 for the traced Cocogoose Narrow now loaded by `Art.ReferenceMenuFont`. The recorded text widths, divided by the font's advance width at size 100, give these sizes: Level Failed 79, YEAH, YOU DID IT 78, Your turn 79 (the wrapper uses 80), Bot thinking 55, SAVE ME! / PLAY AGAIN / PLAY NEXT 43-44, MEDIUM MODE 20, ALL TIME 22, YOU / BOT 21, VS 31 and HOW TO PLAY 54. The values agree to within ±1 with the APK sizes × 2.687.

## 1. How to play card (`PocketArcadeApp.HowToPlay.cs` ShowHowToPlay)

Evidence: recording 123528 at 16.0 s (`original-recordings-20261122/123528/frame-016.01s.png`) [O]; APK `Main/Popups/Tutorial` [D].

| Element | Original | Ours before | Status |
|---|---|---|---|
| Dim | `#000000D0`. The white setup title behind it reads `#2F2F2F` [D+O] | `(10,4,18)` @ 72 % (white read `#4E4A54`) | **fixed** |
| Card | x 6-714, y 189-1431, `#FFF2E1` [O+D] | y 185-1427, `#FDF3E4` | **fixed** (+4 px, APK colour) |
| Title "HOW TO PLAY" | `#424952`, x 175-541 (font ~54) [O+D] | `#3A404A`, font 52 | **fixed** |
| White panel, art panel, text | panel x 28-692, y 312-1192; art x 53-666, y 335-907 [O] | same | match |
| Body text | `#424952`-ish, font ~37 [O] | font 37, ink `#3A404A` | **fixed** (ink) |
| Dots | 34 px, pitch 46, centre y 1245; `#FF9B5D` / `#FFDDAF` [O+D] | 36 px, `#F8955A` / `#FAD8AE` | **fixed** |
| Previous / Next | 95 px at x 74-167 / 552-647, y 1306-1401 [O] | 96 px at y 1292-1388 | **fixed** |
| OK | x 204-517, y 1294-1412, `#935B98` [O+D] | `#93599E`, no lip | **fixed** |
| Button lip | ~6 px darker bottom: purple `#8D5590`, grey `#4F5760` [O+D] | none | **fixed** |
| Disabled button | Gray `#536467` with icon `#6E888E` (JButton `foregroundColorWhenDeactivated`) [O+D] | `#546470`, white arrow | **fixed** |
| Arrow icon | `NextStep` sprite (->\|), mirrored for previous [D] | drawn glyph plus bar | **fixed** (uses ReferenceUI/NextStep; glyph kept as fallback) |
| Art panel per game | per-game demo art [O] (Water Sort tubes) | Nuts / Pointers drawn, other games show their poster | not fixable here (per-game art belongs to game agents) |
| Open animation | APK `Transizione` (values not decoded) [?] | 0.18 s fade + pop | unknown, kept |

## 2. Level-complete praise (`ShowLevelPraise`, HowToPlay.cs)

Evidence: Escape f305-f400, Block Fill f205-f268, Multi-Color Fill f282-f346 [O] (`specs-20261124/frames/110_UNBLOCKME/…f00314`, `f00334`, `f00350`); APK `NextLevelTransition` [D].

| Element | Original | Ours before | Status |
|---|---|---|---|
| Cover | `#594064` @ C5 (77 %). The board shows clearly through it (f334) [D+O] | `#503E58` @ 97 %, board hidden | **fixed** |
| 100th / 1000th cover | `#406164C5` / `#644046C5` [D] | not varied | **fixed** |
| Order | Streak, star burst and the first letters start together, before the cover is visible (f314) [O] | Cover first (0.8 s), then letters, then the burst | **fixed** |
| Letter reveal | Left to right over ~0.33 s; letters land darker and brighten over ~0.4 s [O] | 0.3 s, starting at 0.8 s | **fixed** |
| Star burst | ~20 stars, radius 90 → 260 in 0.3 s, gone by ~0.55 s [O] | Ellipse start (90 x 50), 0.85 s life | **fixed** (circular, 0.55 s) |
| Swap | Single-frame cut under the full cover, word complete +0.63 s [O] | +0.6 s after a late reveal (~1.7 s from start) | **fixed** (0.96 s from start) |
| Word hold / fade | Holds ~1.7 s after completion, fades 0.3 s, then the cover fades 0.5-0.8 s [O] | 1.1 s hold; word and cover faded together over 0.5 s | **fixed** (word 0.3 s, then cover 0.6 s) |
| NewLevelEffect | Two white dots cross the new "Level N", then a ring of dots (f350) [O] | missing (only Nuts had its own) | **added** for every `ShellLevelHeader` game (`Shell.Level`) |
| 10th / 100th variants | magenta `#E92BC6` / green `#2BE98F`, plus 1000th `#9BE92B` [D] | applied only when the caller passed `level` (only Escape) | **fixed**: the level is read from the `Shell.Level` label when it is not passed |
| Word size / colour | Cap 68-72, centre y ≈ H/2, gold `#FCCA43`, brown edge `#44271B` [O] | 98 max, best fit | **fixed** (96 max) |
| Word choice | Selection rule unknown [?] | cycles the APK praise set | unknown, kept |

## 3. Level Failed / LEVEL FAILED (`ShowLevelFailed`, ReferenceShell.cs)

Evidence: Cross Sums f420 / f476, Hangman f394 [O]; APK `GameOverExtraLife` and `GameOverFail` [D].

| Element | Original | Ours before | Status |
|---|---|---|---|
| Dim, geometry, colours, timings | per spec (a)/(b) | matched | match |
| Title size | x 113-606 / 92-630 → font 79 [O] | 75 / 76 | **fixed** |
| NO THANKS label | x 59-233, two tight lines [O] | font 36, spacing 0.85 | **fixed** (43, 0.72) |
| SAVE ME! / PLAY AGAIN | font ~43-44 [O] | 40 | **fixed** |
| Video badge on the heart disc | green clapper badge at (395,1157) [O] | none | **not fixable**: offline, SAVE ME grants the life without an ad, so the ad badge would mislead |

## 4. Power buttons (`ShellPower`)

Evidence: `frames/_shared-whatsapp-20261124/shared_power-buttons_badge-free-video-inactive.png` [O]; APK `PowerButton` [D].

| Element | Original | Ours before | Status |
|---|---|---|---|
| Circle, sizes, fills, count-badge position, Free pill | spec (d) | matched (badge offset within ±3 px) | match |
| Count-badge ring | dark translucent `#0000003C` (grey on light pages, dark on blue) [O+D] | light grey `#D6D6D6` | **fixed** |
| Count digits | Figtree ExtraBold [D, fonts.md §6] | menu font | **fixed** (`Art.BadgeNumberFont`) |
| Video badge | `#31B743` disc inside a dark `#0000003C` stroke [O+D] | white ring | **fixed** |
| Inactive look | flat `#2E333A` disc covers the ring [D+O] | ring stayed visible | **fixed** (`ShellPowerButton.Frame`, hidden when inactive) |
| Label | centre ~0.71 × size below the circle centre (2048 "Undo") [O] | ~0.65 × size | **fixed** |

## 5. Headers

| Element | Original | Ours before | Status |
|---|---|---|---|
| `ShellLevelHeader` pill and "Level N" | pill x 270-449, y 119-146; level cap ~30 (font ~41) [O] | 179 x 27 pill, font 40 | match |
| `ShellModeHeader` labels | "MEDIUM MODE" x 178-326, cap y 137-151 → font 20; "ALL TIME" font ~22 [O 2048 f70] | font 16 | **fixed** (21 max, best fit, heavier) |
| ModeHeader values | cap y 164-189 → font ~33-35 [O] | 36, thin | **fixed** (35, heavier) |
| ALL TIME label colour | teal like its value (2048, Hangman) [O] | white except via RefScorePills | **fixed** in ShellModeHeader |
| Crown | Crown peak at y 92 plus two wing bars at y 110-117 (x 392-437 / 500-542) [O] | 60 x 32 crown, no visible wings | **fixed** (full `BackgroundCrown` sprite 140 x 93 behind the labels) |
| Weight | heavier strokes in the recordings [O] | single weight | **fixed** (0.8 px same-colour outline, `ShellHeavy`) |
| `ShellVersusBar` fill | `#46303A` @ C8 [D]; reads `#604851` over the coral page [O] | `#483440` @ 86 % | **fixed** |
| Versus tab | x 284-436, rising to y 113 [O] | missing (the ReferenceVersus wrapper drew one) | **fixed** in the shell (clipped, no double alpha; removes the wrapper's tab) |
| YOU / BOT | `#FF5F57` / `#00C2F0` centred at x 252 / 468, cap y 135-153 (font ~21) [O+D] | `#EB7164` / `#18A0D8` at x 233 / 486, font 20 | **fixed** |
| Scores / VS | font ~36 / ~31, centres y 177 / 172 [O] | 32 / 30 | **fixed** |
| `ShellYourTurn` | Centre (360, H-20), r 282, 13 px ring, `#E2805F`, text font ~79 at y 1492-1556; grows from the centre in 0.18 s, holds 0.62 s, fades 0.35 s [O+D] | r 288, `#EC845D`, font 44 at the arc top, 160 px slide | **fixed** |
| `ShellBotThinking` | x 78-641, y 226-367, `#33545B` @ D4, text x 182-537 (font ~55), 0.13-0.17 s alpha fade [O+D] | x 84-638, opaque `#364C59`, font 46, pop | **fixed** |

The ReferenceVersus wrappers (`VersusScoreBar`, `VersusYourTurn`, `VersusBotThinking`) still override some of these values. See the cross-area notes below.

## 6. Tip toast (`ShellToast`)

Evidence: 2048 f200 and Chess f436 [O]; APK `ToastHint` [D].

| Element | Original | Ours before | Status |
|---|---|---|---|
| Box | `#000000D0` (reads `#201617` over the 2048 page), radius ~24 [O+D] | `#221E28` @ 92 % | **fixed** |
| Bulb badge | ~70 px **dark grey `#504B4E`** disc on the top-left corner, yellow `#EFBD4C` bulb [O] (APK `#424952` / `#FFBF2F`) | 56 px **yellow** disc, white bulb | **fixed** |
| Text | white, cap ~26 (font ~35-36), red keyword `#E62C07` [O] | font 32 | **fixed** (36 max, best fit) |
| Motion | slides up ~160 px with a 0.38 s fade, holds, fades 0.35 s [O] | 60 px slide | **fixed** |

## 7. Streak win overlay and Statistics popup (ReferenceHangman.cs)

| Element | Original | Ours before | Status |
|---|---|---|---|
| "YEAH, YOU DID IT" overlay | Hangman f1298 [O]; APK `GameOverSuccess` [D] | matched; title font 76 | **fixed** (78, from the recorded width) |
| RefScorePills ALL TIME label | teal [O] | the code tinted child 0 (now the crown) | **fixed** (finds the labels by type) |
| Stats button target | APK `Main/Popups/Statistics` [D]: How to play card shell, game icon disc on the top edge, "STATISTICS" `#424952`, plum `#7D5360` panel, left-aligned `#FEE8D7` rows (15 u) with `#905F6E` underlines, value column, purple OK | Independently designed dark "STATISTICS" card with a green OK | **rebuilt in place** to the APK layout. Row labels are original strings ("Words solved", "Percentage success", "Current Streak", "Best streak" for word games; "Wins", "Losses", "Win percentage", "Current streak", "Best streak" for the others). Which rows each game shows is [I] |
| Statistics in the top bar | APK `TopBar/GameStatistics/StatisticsButton` (white disc, Stats icon) for hasStatistics games [D/F] | not present | cross-area (game headers) |

## 8. Score Game Over (`NumbersGameOver`, ReferenceNumberDrop.cs)

Evidence: APK `Game/GameOverWonScore` [D] only, with no recording. It was previously built from the tutorial's miniature.

| Element | Original [D] | Ours before | Status |
|---|---|---|---|
| Layout | Large plum `#7D5360` card x 3-717, y 225-1239, with "GAME OVER" `#FEE6D7` inside (y ~314) | Separate cream card with a plum title plate | **rebuilt in place** |
| Score | "Score" `#FEAA78` (y ~485) above the value (y ~573) | similar, inside the cream card | **fixed** |
| Difficulty | Cream panel x 32-688, y 840-1209; cream crown, face on the panel edge, "<TIER> Mode" | inside the cream card | **fixed** |
| Bests | Today's `#FFCE1F` / Week's `#FF879F` / All-time `#00FEC6` rows with trophies | "ALL TIME n" text and a "NEW BEST!" line (not in the original) | **fixed**. Today's and week's bests are new `gameover.<prefix>.<tier>.*` keys; old saves are untouched. A new record now sparkles the All-time row [I] |
| Buttons | Home + PLAY AGAIN at bar centre y ~1378 (below the card) | y 1069-1188 | **fixed** |
| Pendulum light beams | `Light_Left/Right` `#FF9755` @ 1B [D] | none | not added (orientation [?]) |

## 9. Confirmation popups (`Confirm`, PocketArcadeApp.cs)

Evidence: APK `RestartPopup`, `ConfirmClosePopup`, `ResumeGamePopup` and the per-game `RewardedVideoConfirmation` [D]. Not recorded.

| Element | Original [D] | Ours before | Status |
|---|---|---|---|
| Style | Full-screen `#332A3A` @ F2 dim, no card | grey rounded card on a 62 % black dim | **fixed** |
| Title | yellow `#FFBF2F`, 30 u (~80 px), centre y ~438 | white, card heading | **fixed** |
| Description | white, 16 u, centre y ~846 | grey body text | **fixed** |
| Buttons | "NO" / "YES" (upper-case style), 260 x 121 px, 32 px apart, centre y ~1128 | "CANCEL" / "START NEW" | **fixed**. Colours by variant: restart / new / reset → NO green, YES red; "Use … / free / token" → NO red, YES green; others ("Are you sure?") → NO red, YES purple |
| Animation | `Transizione` [?] | fade + pop | 0.25 s fade (as recorded for Level Failed) |

## 10. Back / Restart circles

| Element | Original | Ours before | Status |
|---|---|---|---|
| Back chevron | Ink bbox **25 x 42 px**, stroke ~10 px, rounded ends, centred in the 96 px circle; `#CC89AB` [O] (4_TRIS f375, 110_UNBLOCKME f90) | ~18 x 34 px, stroke 6 px, square ends | **fixed** in `GameplayGlyph.cs` chevron0 (1.6× stroke, round caps, larger span). This applies to every `ReviewCircle(..., "chevron0")`, including `Lobby.Back` on the setup screen |
| Chevron colour | `#CC89AB` [O] / APK `#CE8AAA` [D] | `ReviewPink #C584A7` | cross-area (VideoReview.cs constant) |
| Restart inactive | `#424952` disc, `#707A87` icon [D]; recorded `#414753` / `#6F7687` | not checked in game files | cross-area |

`ReferenceResults.cs` `ShowReferenceCelebration` has **no callers**. It is left unchanged; the shared praise (2) is the recorded completion.

## Code changes

- `Assets/Scripts/PocketArcadeApp.HowToPlay.cs`: APK/recorded colours, dim, card offset, dots, lip buttons (`HowLipButton`), NextStep arrows with the disabled tint, title size. The praise sequence was rewritten for the recorded timeline: cover `#594064C5` with variant covers, word sub-group fade, `PraiseCurrentLevel`, `ShellNewLevelEffect`, `PraiseTwinkles`. The public behaviour is unchanged: `ShowLevelPraise(advance, word, color, level)`, overlay `LevelPraise` with a CanvasGroup (Maze Paint's checks still work).
- `Assets/Scripts/PocketArcadeApp.ReferenceShell.cs`: `ShellPowerButton.Frame` (new field), badge rings, Figtree digits, label offset, `ShellModeHeader` sizes/crown/teal label/`ShellHeavy`, `ShellVersusBar` (tab, fill, centres, sizes; bar renamed `Shell.VersusScore`), `ShellYourTurn` (+ `ShellArcGrow`), `ShellBotThinking`, `ShellToast`, Level Failed font sizes.
- `Assets/Scripts/PocketArcadeApp.ReferenceHangman.cs`: `RefScorePills` label lookup; `RefStatsCard` rebuilt to the APK Statistics popup; YEAH title 78.
- `Assets/Scripts/PocketArcadeApp.ReferenceNumberDrop.cs`: `NumbersGameOver` rebuilt to `GameOverWonScore` (same signature and object names `<prefix>.GameOver`, `.GameOver.Card`, `.GameOver.Score`, `<prefix>.Home`, `<prefix>.PlayAgain`).
- `Assets/Scripts/PocketArcadeApp.cs`: `Confirm` restyled (same signature; overlay `ConfirmationOverlay`, buttons `Confirm.No` / `Confirm.Yes`).
- `Assets/Scripts/GameplayGlyph.cs`: chevron0 only.

All public and internal signatures are unchanged.

## Cross-area changes needed (not my files)

1. `PocketArcadeApp.ReferenceVersus.cs` `VersusScoreBar`: remove its own `Versus.BarTab` clip and the ±18 px label loop. Both are now dead: the shell removes the tab and the bar is no longer named `Shell.VersusBar`. `VersusYourTurn`: use `PlaceCentered(arc, 78, …, 564, 564)` (r 282) and fill `#E2805F` unless a game-specific colour is measured. `VersusBotThinking`: the label `Place(…, 0, 24, 563, 92)` matches the new 563-wide box; font 55 rather than 56 (calibrated).
2. `PocketArcadeApp.VideoReview.cs` `ReviewPink` `(197,132,167)` → `#CC89AB` `(204,137,171)` (recorded) or APK `#CE8AAA`.
3. hasStatistics games (Sudoku, Minesweeper, Hangman, Word Guess): APK top-bar Statistics button (white 99 px disc, `Stats` icon, left of Restart/flag) could open `RefStatsCard(id)`.

## Test changes needed (not edited)

- `Assets/Editor/VerifyPocketArcade.cs` line ~606: replace `ButtonWithText("CANCEL").onClick.Invoke();` with `NamedButton("Confirm.No").onClick.Invoke();`. `ButtonWithText` reads the button's first child Text, which is empty on lip buttons. `HasText("Restart level?")` still works, because the title is unchanged.

## Assets imported

None. The only sprites used are those already in `Resources/ReferenceUI`: NextStep, Trophy, BackgroundCrown, Bulb, Home, Stats, WatchAdIcon, HeartPower, PowerButtonFrame.

## UI/UX Pro Max checklist (original wins on visuals)

- Touch targets: NO / YES 260 x 121, prev/next 95, OK 314 x 118, Home 121 and stats OK are all at least 44 px. Pass.
- Contrast: yellow on `#332A3A` (> 8:1), white on `#000000D0`, `#FEE8D7` on `#7D5360` (~5:1) and white on green buttons (large text ≥ 3:1). Pass.
- Destructive confirmation: restart/reset is confirmed, and its YES is red (APK). Pass.
- Feedback and motion timing: fades 0.15-0.38 s; praise ~3 s total as recorded. No input is accepted under the praise cover. Pass.
- Reduced motion: every path honours `MotionInstant` (instant state; praise advances immediately). Pass.
- Focus states: not applicable (touch-only Unity uGUI).

## Compile

`powershell.exe -NoProfile -File Tests\Compile-WithoutEditor.ps1`: PASS (only pre-existing warnings). No model files were touched. Unity, Test-UnityUI and builds were not run.
