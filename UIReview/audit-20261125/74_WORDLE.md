# Audit 74_WORDLE (Word Guess) vs the original app, 2026-11-25

Evidence: **no recording of the original exists** (`ui-matrix-recordings.md`). [D] prefab dump `apk-ui/trees/resources.assets__74_WORDLE.json` (Wordle MonoBehaviour fields, light/dark schemes, SubmitButton schemes, keyboard layout), Image/TMP colours decoded read-only for key `Key (1)`, DEL and Submit (`scratchpad/audit3/wordle_imgs.json`); `_TUTORIAL` texts; [F] GameInfo; static names (`JungleFrog.Games.Wordle.*`). Everything visual is therefore [D]/[I], never [O].

## Key APK data [D]
- Settings: EASY `startHints 4`, MEDIUM `2`, HARD `0`; every tier `startNumHints 1`, `extraHintEveryInitial 5`, `extraHintEveryMax 8`; `extraEasiness 7/3/2`. No row-count field: the Board has 6 rows of 5 tiles; tutorial "You have SIX attempts".
- lightScheme: empty tile `#FFFFFF` / outline `#F8E8D1`; typed `#F1D7B7` / outline `#565758` / text `#424952`; correct `#32B744`; wrong spot `#FFBF2F`; absent `#565758` with keyboard text `#A9AEB4`; key image `#F1D7B9`, key text `#424952`.
- SubmitButton lightModeScheme: canSubmit `#76CA3E`, needMoreLetters `#AEB4BC` (text `#EEEEEE`), invalidWord `#FF5F57`; label "Submit" with TMP UpperCase style → "SUBMIT".
- `showIfCorrectStaggering 0.21`, `initialShowIfCorrectDelay 0`.
- Names: `NumHintsRemaining`, `CurrentExtraHintEvery`, `IncorrectHints`, `CorrectButUnknownPosHints`, `stillShowingStartHints`, `cantHintAsAlreadyKnowAllLettersToast`, `submitInvalidWordToast`, `submitNotFiveLettersToast`.

## Table

| Aspect | Original (label, source) | Ours before | Status | Change |
|---|---|---|---|---|
| Page `#FFECCE`, Back, streak pills, flag | [D]/[F] | same | match (pill colour independent) | — |
| **Rows per tier** | 6 on every tier [D] | 8 / 6 / 5 | **fixed** | always `WordGuessGame.MaxGuesses` (6) |
| **Tier difference** | `startHints` 4 / 2 / 0 [D]; meaning [I]: absent letters marked at the start (`IncorrectHints`, `stillShowingStartHints`) | row count | **fixed** [I] | 4 / 2 / 0 absent letters greyed on the keyboard at the start (seeded) |
| **Tile colours** | lightScheme above [D] | empty `#F6DCB6`, typed white, no outline | **fixed** | empty white + `#F8E8D1` edge; typed `#F1D7B7` + `#565758` edge |
| **Key colours** | `#F1D7B9` keys, `#424952` text; absent key text `#A9AEB4` [D] | white keys, absent text white | **fixed** | — |
| Key layout | 3 rows, keys 68x97, gap 9, DEL 97 wide with ⌫ icon [D] | 3 rows, DEL 1.5 keys with arrow | match (proportions within ~5 %) | — |
| **SUBMIT look** | uppercase; grey until 5 letters, green when valid, red when not a word [D colours, I trigger] | yellow "Submit" always | **fixed** | colour follows the typed row |
| Invalid word | red "Invalid Word" `#E53537` [D] + toasts [D-names] | red text + row shake | match | — |
| **Hint count** | pool, starts 1, +1 every 5 solved words growing to 8 (`extraHintEvery*`, `CurrentExtraHintEvery`) [D+I]; video badge at 0 [D PowerButton] | 2 per word, greyed after 2 | **fixed** | keys `wordguess.hints`, `wordguess.hintsolved`, `wordguess.hintevery`; offline grant at 0 |
| Hint effect | "tap HINT for some help"; `cantHintAsAlreadyKnowAllLettersToast` [D] | reveals one unknown position (faded letter) | unknown detail | kept |
| Hint button | pink PowerButton right of Submit [D] | same | match | — |
| **Row flip stagger** | 0.21 s per tile [D] | 0.15 s | **fixed** | — |
| Win bounce / particles | `correctLetterEffect`, `correctPositionEffect` particle systems [D]; timing [?] | flip + bounce | unknown | — |
| **Win screen** | not recorded; GameInfo `isLevelBased 0`, `hasStreakAsScore 1` like Hangman, whose win shows "YEAH, YOU DID IT" [F+O by analogy] | shared level transition "NEXT LEVEL" | **fixed** [I] | `RefStreakWinOverlay` (Home / PLAY NEXT / Stats) |
| Lose screen | shell "Level Failed" + "The correct answer is:" + tiles [D shell] | own LEVEL FAILED card with the answer | match as far as known | — |
| Language flag | language list (hasLanguage) [F] | toast "Offline word list: English" | not fixable | English only offline |
| How to play | 8 prefab texts (01, 02, 03, 03b green, 03c yellow, 03d gray, 04, 05), `tutorialNumPages=7` [F] | 5 pages (03b/03c/03d missing) | **difference, not mine to edit** | lead: add the three colour pages to `HowToPlayPages.cs` |

## Saves
`wordguess.v1` unchanged (seed, guesses, hintMask). A saved game with more than 6 guesses (old EASY) fails `Restore` and starts a new word (existing fallback). New int keys above.

## Names
Unchanged: `Reference.WordGuess`, `WordKey_<L>`, `WordKey_DEL`, `WordEnter`, `WordGuess.Hint`, `WordGuess.Cell.<i>`. Log adds `absent=` and `ReferenceWordGuess hint column=N source=count|video-offline left=N`.
