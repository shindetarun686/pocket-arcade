# 75_WORDFINDER (Word Finder) - evidence sheet (2026-11-30, board agent)

Scope: the APK is a gameplay guide only. No original sprites, fonts, strings, level data or code are used; the word
list, levels, drawing and wording are ours. Labels: [D] serialized data, [F] GameInfo flag, [I] inferred / our design,
[?] unknown. No recording exists; nothing is runtime-verified.

## Sources
- Catalog row (sharedassets1 path 247); prefabs `resources.assets:75_WORDFINDER` (566 nodes) and `_TUTORIAL` (101),
  dumped with `analysis-input/reference/resources/apk-ui-probes-20261124/dump_trees.py` (scratch `board3/out`).
- Member names: plain string scan of `global-metadata.dat` (Wordfinder / KeySequencer / CrosswordGrid blocks).
- Tutorial page meanings: original LocalizationData (resources.assets 254016) read with `loc_raw.py` - meaning only,
  wording not reused.

## GameInfo [F]
isTwoPlayer 0 (no versus even though canPlayVsHuman 1), isLevelBased 1, hasMinigameSettings 0, hasTutorial 1,
tutorialNumPages 3, hasLanguage 1, gameColor (0.576, 0.357, 0.592) = **#935B97** (SetupScreenData has #FFBF2F).

## Rules / tiers [D]
- Three level sets: `EnglishEasyLevelSet / EnglishMediumLevelSet / EnglishHardLevelSet` (+ NonEnglish) -> **3 tiers**.
- easy/medium/hardSettings: startNumHints 3 / 2 / 1, extraHintEvery 4 / 4 / 4, numHintsToPlaceAtStartOfEachLevel 3 / 2 / 0.
- Difficulty intervals Easy 0.1-0.4, Medium 0.5-0.75, Hard 0.75-1 (what they control is unknown) [?].
- Input: letters on a circle (circleRadius 170 u, circle images 530 / 581 u), swipe across them
  (touchDistanceLeniency 1, Update onSelected / onDeselected), guess text above the circle; words placed across or
  down in a CrosswordGrid (template 6 rows x 6 tiles, 900 u square at y +292); repeated words animated
  (AnimateRepeatedWord), wrong words shake (ShakeAndRemoveGuessText), right words bulge (BulgeAndRemoveGuessText).
- Power buttons: Reshuffle (left, -337, -354) and Hint (right, +337, -354) with a value badge; a report-issue button
  (not built).
- Tile states: empty fill #E6E6E6 @ 0, notFilled fill #FFFFFF text #FF5F57, filled fill #76CA3E text #424952.
  Wheel: light scheme text #433A4D, highlighted fill #FFBF2F (dark scheme text white / #281C29).
- Timings: guessBulgeTime 0.15, guessBulgePauseTime 0.03, shakeDist 12 u, shakeTime 0.05, numShakes 2,
  letterShuffleTime 0.3, correctLetterDelayPerLetter 0.15, hintOnStartInitialDelay 0.2, hintOnStartStaggering 0.2.
- Tutorial meanings: find every hidden word to pass the stage; drag over letters; words run across or down; use
  shuffle / hint when stuck.

## As built
- Our own 2,005-word list; a level = one base word (all circle letters) + words spelled from it, laid out by an own
  greedy crossword builder (every word crosses another, no side-by-side contact, grid <= 8 x 8). Sizes [I]: easy 4
  letters (levels 1-20) then 5; medium 5 (1-30) then 6; hard 6; 3-5 / 4-6 / 5-8 words.
- Hints [D values]: start 3/2/1, +1 after every 4th level, 3/2/0 free letters at level start. A word fully revealed
  by hints counts as found [I].
- Swipe across the circle (drag back one key to undo it) [D/I]; tap-to-spell fallback: tap letters, tap the bubble to
  submit [I, UI/UX]. Letters fly to the tiles 0.15 s apart, tiles turn green with sparks; repeat = tile pulse + toast;
  wrong = bubble shake 2 x 8 px x 0.05 s then fade; shuffle moves letters 0.3 s.
- Level complete -> shared ShowResult / level praise -> next level. Saves `wordfinder.ref.v1.<tier>`.

## Unknown
[?] original word lists / level sizes / bonus-word rules, what the difficulty intervals control, dark-mode default,
exact page colours and animation curves.

## Pass 2 (2026-12-01) - visual match
- [D] Canvas 915 x 1931 (Expand) -> unit min(720/915, H/1931); page #935B98 (DarkModeToggler light camera colour);
  grid 900 u square centred 292 u above the middle, tile cell 150 u x 0.9, tile corners 511 / 32 = 16 u
  (Image pixelsPerUnitMultiplier 32); circle #CE8AAA 530 u + rim #CE8AAA C9 581 u centred 586 u below the middle;
  keys 120 u on a 170 u ring, letters 80 u #433A4D, highlight #FFBF2F; line #FFBF2F 18 u; guess pill #FFBF2F,
  82 u tall, text 50 u #424952, 34 u extra width, 223 u below the middle; power buttons pink #DE669E (218 u x 0.6)
  at (+-337, -354) with the white count badge. The "Words n / m" chip was removed (not in the APK).
- Mocks: UIReview/pass2-board-20261201/mock-wf-*.png.
