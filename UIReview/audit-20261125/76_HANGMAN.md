# Audit 76_HANGMAN (Hangman) vs the original app, 2026-11-25

Evidence: [O] `specs-20261124/76_HANGMAN.md` (win, MEDIUM, `Screen_Recording_20261124_152114.mp4`), `76_HANGMAN-failure.md` (loss, `WhatsApp Video 2026-11-24 at 3.24.34 PM (2).mp4`); [D] prefab dump `apk-ui/trees/resources.assets__76_HANGMAN.json` (Hangman MonoBehaviour fields, `PowerButtonHint`, stages), `_TUTORIAL.json`; [F] GameInfo flags; static names from `analysis-input/reference/arcade-batch-rea-evidence-20261125.json` (class `JungleFrog.Games.Hangman.Hangman`, `PowerButton`). No original code was used.

## Key APK data found in this pass [D]
`Hangman` settings (prefab root component):

| Tier | extraEasiness | startStage | numWrongLettersToGiveAtStartOfEachLevel | startShowCorrectLetters | startNumHints | extraHintEvery |
|---|---|---|---|---|---|---|
| EASY | 8 | 0 | 3 | 1 | 2 | 5 |
| MEDIUM | 5 | 1 | 2 | 0 | 1 | 6 |
| HARD | 2 | 2 | 0 | 0 | 1 | 7 |

`stages` = Pole, Top, Support, Rope, Stage1-6 (10). MEDIUM check against the recordings: post present at start (startStage 1), first 2 wrong letters draw nothing (2 free), lost on the 11th wrong letter = 2 + 9 remaining stages — exact match, so the same formula is applied to EASY (0 + 3 → 13 wrong) and HARD (2 + 0 → 8 wrong) [D+I].
Static names: `Hangman.NumHintsRemaining` (get/set, a stored count), `hintsUsed`, `GiveHint`, `OnHintButtonClick` (+ a callback lambda = rewarded-video path), `ShowOneCorrectLetter`, `stillShowingStartHints`, `ResetStreakIfMadeGuesses`, `extraLifesUsed`, `get_GetLifeAnimationCamera`; `PowerButton`: `SetNumber`, `UpdateAddButton`, `addWithVideo`, `numberOfFreeHintsAvailable`, `powerIncreaseAnimation`, `powerIncreaseSound` (= "Success"). No tutorial hand (`Mano`) exists in the game prefab; it is only in the How-to-play prefab.

## Table

| Aspect | Original (label, source) | Ours before | Status | Change |
|---|---|---|---|---|
| Page, card, rings, hills, clouds | slate `#305872`, purple-framed notebook card [O] | same | match | — |
| Header | Back, CURRENT STREAK / ALL TIME pills, round UK flag [O] | same | match | — |
| **Hint: start count** | EASY 2, MEDIUM 1, HARD 1 (`startNumHints`) [D]; badge "1" on MEDIUM [O] | 1 on every tier | **fixed** | `HangmanRefGame.StartHints = {2,1,1,…}` |
| **Hint: persistence** | a stored pool (`NumHintsRemaining` property; `extraHintEvery`) [D-names]; recording 2 (2nd word, hint unused) still "1" [O] | reset to 1 every word | **fixed** | pool per tier in `hangman.v2.hints.<tier>`; survives words and sessions |
| **Hint: earning** | +1 every 5 / 6 / 7 solved words (`extraHintEvery`) [D]; "every N solved words" [I] | none | **fixed** | `hangman.v2.solved.<tier>` counter, `EarnsHint`; button pulses |
| **Hint: at 0** | PowerButton `AddWithVideo` (green video badge) and the button stays usable [D] | button greyed and dead after one use | **fixed** (the reported "first word hint" bug) | video badge; tap grants the hint offline |
| Hint: what it fills | "Use HINT to fill a correct letter" [D tutorial] | fills the letter of the first hidden slot (all occurrences, key turns green) | match as far as known | which letter the original picks is [?] |
| Hint: first word / tutorial hand | no in-game hand or free first hint in the game prefab [D]; badge "1" on the first recorded word [O] | — | match | — |
| Hint button look | gold circle 95 px at (360,1315), white count badge [O]; yellow `PowerButtonHint` [D] | same | match | rebuilt when the badge type changes |
| **Start stages** | EASY none (post drawn by a wrong letter), MEDIUM post [O], HARD post + beam [D startStage] | post on every tier | **fixed** | post is now stage 0 (`Hangman.Post` stroke, grows up) |
| **Mistake budget** | EASY 13, MEDIUM 11 [O], HARD 8 [D+I] | 13 / 11 / 10 | **fixed** (HARD) | `TierMistakes = {13,11,8,…}`; old saves migrated (see below) |
| EASY start letter | `startShowCorrectLetters` 1 on EASY (`ShowOneCorrectLetter`) [D] | none | **fixed** | one correct letter revealed at the start of each EASY word [I: which letter] |
| Wrong letter: slash 0.1 s, stage grows 0.12-0.3 s | [O] | same | match | — |
| Correct letter: purple + crown 0.21 s, key tile fades in later | [O] | same | match | — |
| Win: green word, gold sweep, pills +1 at 1.2 s, overlay at 2.2 s, "YEAH, YOU DID IT", Home / PLAY NEXT / Stats | [O] | same | match | — |
| Prefab "Word Solved" / "Word not Solved" popups | exist in prefab [D] but not seen; recording shows the streak overlay [O] | streak overlay | match ([O] wins) | — |
| Loss: dead face, Level Failed (0.43 s, 0.25 s fade), NO THANKS → coral word 0.19 s → streak 0 at +1.5 s | [O] | same | match | — |
| Final screen after NO THANKS | none within 2.0 s of NO THANKS [O]; afterwards unknown | shared LEVEL FAILED appears 1.2 s after NO THANKS (covers the coral word and the streak reset) | **not fixable here** | needs a shared change (report) |
| Save Me | offered (Level Failed modal) [O]; effect [?] | one more wrong letter, last stage removed (independent) | unchanged | — |
| **Back during a word** | `closeNeedsConfirmation=1` [F]; `ResetStreakIfMadeGuesses` [D-name]; dialog look recorded in Dots and Boxes [O] | no confirmation, word kept | **fixed** | "Are you sure?" NO / YES when the player has guessed; YES resets the streak and abandons the word [I] |
| Language flag | opens a language list (UK/FR/DE/IT/ES/PT flags, tutorial "different languages") [D]; not used in recordings | toast "Offline words are in ENGLISH only." | not fixable | only an English word list exists offline |
| Stats button (overlay) | exists [O], content [?] | independent stats card | unknown | — |
| Word list / extraEasiness | original lists and word-difficulty rule [?] | independent English list | unknown | — |
| Idle 1 s pulse on a key (spec 8) | [?] | none | unknown | — |
| How to play | prefab: 6 texts (Step03 empty, Step07 "You can also try hidden words in different languages!"); `tutorialNumPages=5` [F] | 5 pages (Steps 01, 02, 04, 05, 06) | match in count | Step07 omitted (sensible offline: no languages); report only |

## Saves
- `hangman.v2` gains `rules` (0 = older save). Older saves keep exactly the wrong letters they had left: HARD (10 → 8) gets +2 internal extra lives on load; EASY/MEDIUM unchanged. EASY start letters are not re-applied on load.
- New int keys: `hangman.v2.hints.<tier>` (pool, default StartHints), `hangman.v2.solved.<tier>`.

## Test / UI names
Unchanged: `Reference.Hangman`, `Hangman.Back`, `Hangman.Key.<L>`, `Hangman.Cell.<i>`, `Hangman.Hint`, `Hangman.Part.0-8` (beam..leg), `Hangman.Language`. New: `Hangman.Post`, `Hangman.QuitDialog`, `Hangman.QuitNo`, `Hangman.QuitYes`. Model: `PartsShown`/`Parts`/`HintsLeft`/`TierHints` replaced by `StagesShown`/`Stages`/pool helpers (`StartHints`, `ExtraHintEvery`, `EarnsHint`). Log: `ReferenceHangman … stages=N hints=pool hintsUsed=N …`, plus `ReferenceHangman hint letter=X source=count|video-offline left=N` and `ReferenceHangman quit …`.
