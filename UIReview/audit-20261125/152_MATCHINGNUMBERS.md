# 152_MATCHINGNUMBERS: Matching Numbers audit (2026-11-25)

Files: `Assets/Scripts/PocketArcadeApp.ReferenceMatching.cs`, `Assets/Scripts/MatchingRefModels.cs`, `Tests/Test-MatchingRefModels.ps1`.

Labels: **[O]** recording `Screen_Recording_20261124_152006.mp4` (spec `UIReview/specs-20261124/152_MATCHINGNUMBERS.md`), **[D]** APK data (prefab `152_MATCHINGNUMBERS` including the `MatchingNumbersController` configs and `GameCompletePromptView`, plus `_TUTORIAL`), **[F]** GameInfo flag, **[I]** inferred, **[?]** unknown.

| Aspect | Original (label, source) | Ours before | Status | Change |
|---|---|---|---|---|
| Page, header | White page, pink chevron and restart without circles, "MEDIUM MODE n" pill, "ALL TIME" teal pill with crown, lavender "Stage N" [O] | Same | match | none |
| Board | 9 columns of 73 px ruled paper, black digits, grey ghosts [O]. `GridWidth 9` [D] | Same | match | none |
| Continue dialog | "Continue your previous game?" with RESTART / CONTINUE [O] | Same | match | none |
| Select, match, +1 flight, sparkles | Recorded timings [O] | Same | match | none |
| Hint | Orange pair about 0.15 s after the tap; badge "1" → video badge [O] | Same. At 0 the hint is granted offline | match | none |
| Power buttons shown | Only Hint and Add, right-aligned [O]. The prefab also has Undo and Shuffle [D], not visible at runtime | Hint and Add | match (recording) | none |
| **Add limit** | `MaxAddNumbersCount = 5` on every difficulty [D]. Tutorial: "add more numbers to the board, up to 5 times" [D]. Tutorial: "If no matches are possible, and no remaining new numbers to be called, it's game over!" [D]. Badge "5" at Medium [O] | Free adds 6/5/4/4/3 by tier, then unlimited (video badge) | **fixed** | 5 adds on every tier, then Add is used up: no badge, button dimmed to 40 % (the original's used-up look is [?]). With no pair and no add left the game is over. Old Easy saves with 6 load clamped to 5 |
| **Start numbers per tier** | Configs [D]: easy, medium and hard `StartingPairCount 21` (42 numbers); impossible 28 (56). Available matches at start: 7-10, 4-6, 1-3, 1-2. Same-number matches: 2-8, 2-6, 0, 0. Medium 42 numbers [O] | 27/42/54/63/72 random digits with a minimum pair count | **fixed** | Start numbers are built from matching pairs (equal, or adding up to 10). Counts are 42/42/42/56, plus 56 for our extra fifth tier. A layout search keeps the available and same-number matches inside the APK range for the tier (all tested seeds in range). Tier 4 reuses the impossible config [I] |
| **Game over** | `GameCompletePromptView` [D]: "No more matches!" in bold `#0046FF` on a white box (`#FFFFFF` at 96 %, shadow) centred on the grid. Pops 0.78 → 1.08 → 1 over 0.18 + 0.08 s, holds 2.2 s, fades 0.18 s. Then the shell score Game Over (`hasSinglePlayerScoreWithHighScore=1`, `forceShowPlayAgainInGameOver=1`) [F] | Generic result card "No more moves" with TRY AGAIN (restarted the same stage) | **fixed** | Prompt with the APK timings, then the shared score Game Over card (`NumbersGameOver`: score, all-time best, NEW BEST, Home / PLAY AGAIN). PLAY AGAIN starts a new game at Stage 1 with score 0 [I: score game] |
| Stage clear | NextLevel transition [D] | Shared `ShowLevelPraise` | match | none |
| "Well Spotted!" toast | Shown after the hint-assisted diagonal pair [O]. Controller has 10 emoji animations [D]. Trigger and message list unknown [?] | Shown for non-neighbour matches | unknown | none |
| Header restart | Not recorded; RESTART in the dialog gave Stage 1, score 0 [O] (the old game was also at Stage 1) | Restarts the current stage at its start score | unknown | none |
| Difficulty slider | 3 positions on the original setup screen [O] vs 4 configs [D] | 5 tiers (project rule) | documented deviation | none |
| How to play | `_TUTORIAL` 7 steps [D] | `HowToPlayPages.cs` has the same 7 texts | match | none |
| Saves | `matching.v2` | Same fields | ok | `addsLeft` is clamped on load instead of rejected |

New UI names and logs: `Matching.NoMoreMatches`; game-over card names `Matching.GameOver`, `Matching.Home`, `Matching.PlayAgain` (from the shared card); log `ReferenceMatching game over stage=… score=… best=…`. Existing names are unchanged.

Tests: `Tests/Test-MatchingRefModels.ps1` adds checks for the APK counts, Add = 5 on every tier, the add cap (no 6th add, game over with no pair and no add), old-save clamping, starts built from pairs, the APK match ranges (≥ 90 % required; 200/200 measured), and the fast pair count equalling brute force. Greedy hint play now clears 38 of 60 stages (the add cap makes some stages unclearable for a greedy player; the floor was lowered from 45 to 20). Result: PASS 72889 assertions.
