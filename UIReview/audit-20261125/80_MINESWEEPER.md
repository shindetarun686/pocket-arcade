# Audit 80_MINESWEEPER (Minesweeper), 2026-11-25

Scope: `Assets/Scripts/PocketArcadeApp.ReferenceMinesweeper.cs`; `MinesweeperBoard` in `NumberGameModels.cs` (new method `FindLogicalHint`, nothing else changed, save format unchanged).
Labels: **[O]** recording, **[D]** serialized APK data, **[F]** GameInfo flag, **[I]** inferred, **[?]** unknown.

Evidence: recording spec `specs-20261124/80_MINESWEEPER.md` (MEDIUM board, flood, mine, Save Me, cascade, LEVEL FAILED); APK `Minesweeper` MonoBehaviour fields (`easySettings` ... `extraHardSettings`, `floodDelayStep`, `explodeDelayStep`, flag/shovel colours) from `apk-ui/trees/resources.assets__80_MINESWEEPER.json`; field/method names of `JungleFrog.Games.Minesweeper.*` (`StateForDiff.numHintsRemaining`, `numSolvedSinceLastHintGift`, `currentExtraHintEvery`, `firstMoveHintToast`, `cantTapFlagToast`, `needToUnflagToast`, `CalculateHint`); APK English strings (`apk-ui/loc_strings.json`).

| Aspect | Original (evidence) | Ours before | Status | Change |
|---|---|---|---|---|
| Page, header, board look, numbers 1-3, bottom controls | as in spec [O]; sprites Tile*/Shovel/Flag [D] | already recording-matched | match | none |
| Board sizes | easy 8x8 / 8, medium 9x10 / 15, hard 9x14 / 27, extra hard 10x15 / 35 [D] | 8x9/10, 9x10/15, 9x12/20 (+10x13/26, 11x14/30) | fixed | APK sizes; fifth row 11x16/42 independent (setup has 3 tiers) |
| First tap safety | first dig always safe, levels solvable by logic [O setup text][D tutorial] | safe 3x3, proven-solvable generator | match | none (all new sizes generate; 125 boards tested) |
| Flood reveal | ring by ring, `floodDelayStep` 0.04 [D], recorded 0.04-0.05 s [O]; crumbling tiles [O] | 0.045 s/ring + crumbs | match | none |
| Mine explosion, Save Me, cascade, LEVEL FAILED | [O]; `explodeDelayStep` 0.07 [D] | implemented; cascade compressed to fit the shared failure timing | match (timing approx.) | none |
| Dig/flag toggle | Shovel/Flag buttons, selected `#76CA3E` [D] (recorded `#78C63F`) | toggle | match | none |
| Long-press flag | [D string "hold your finger on the square"] | long press toggles flag | match | none |
| Chording | `digNumberSquaresToo`=1, `ChordingSetting` AB [D] | tap on a number chords | match | none |
| Digging a flagged square | toast "You can't dig a flagged square! To remove the flag, hold your finger on the square, or tap the flag button to switch to flagging." [D string + `cantTapFlagToast`] | silently ignored | fixed | toast shown |
| Wrong flags | `needToUnflagToast` + strings "There are still {0} tiles remaining to be cleared, so some of your flags must be on tiles without mines! ..." / single-tile variant [D] | none | fixed | shown when every hidden square is flagged but the board is not cleared [I trigger] |
| Hint count | `startNumHints` 1 for every size, `extraHintEveryInitial` 4, `extraHintEveryMax` 5 [D]; hints stored in state across boards, gift counter `numSolvedSinceLastHintGift` [D names] | reset to 1 on every new board | fixed | count carries over (first ever = 1); +1 hint after 4 solved boards, interval then 5 [I semantics] |
| Hint at 0 | video badge (rewarded ad) [D AddWithVideo] | button greyed, no hint | fixed | video badge; hint granted directly (offline rule) |
| Hint before first dig | "You don't need a hint for the first move - just tap any square on the board to start!" [D string + `firstMoveHintToast`] | revealed the centre and spent a hint | fixed | toast, no hint spent |
| Hint action | "These show you the logical next move based on what you can see" [D tutorial]; `CalculateHint` [D name] | any safe square next to the opened area | fixed | `FindLogicalHint`: a square provable from the visible numbers; safe → dug, mine → flagged; fallback to the old safe square |
| Hint badge | white badge with count [O "1"] | same | match | none |
| Mine counter | mines minus flags, white on `#76849F` [O] (prefab text colour `#292B2E` [D], overridden at runtime [I]) | same | match | none |
| Restart mid-board | shared strings "Restart game?" / "If you restart now, it will count as a loss and end your current win streak!" [D] | "Restart?" "Start a new board?", streak kept | fixed | APK strings; confirming resets the streak [I] |
| Win | shell success (not recorded) [?] | streak update + YEAH, YOU DID IT overlay (Hangman's recorded one) | unknown | kept |
| How to play | 7 pages [F][D] | `HowToPlayPages.cs` same 7 texts | match | none |

Unknown: digit colours 4-8, win screen, hint animation (`HintEffect`), exact gift semantics, chord preview behaviour, haptics.
Tests: scratch suite (outside the repo) played 125 boards of the five sizes by hints only; every hint was correct and every board finished (16 585 assertions).
