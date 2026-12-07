# 158_SHIKAKU: Shikaku audit (2026-11-25)

Files: `Assets/Scripts/PocketArcadeApp.ReferenceShikaku.cs`, `Assets/Scripts/ShikakuRefModels.cs`, `Tests/Test-ShikakuRefModels.ps1`.

Labels: **[O]** observed in recording `Screen_Recording_20261124_151941.mp4` (spec `UIReview/specs-20261124/158_SHIKAKU.md`; extra frames at 20.2-21.25 s extracted in this audit), **[D]** APK data (prefab `158_SHIKAKU`, `ShikakuHintOverlayView`, TextAsset `ShikakuLocalization2`), **[F]** GameInfo flag, **[I]** inferred, **[?]** unknown.

| Aspect | Original (label, source) | Ours before | Status | Change |
|---|---|---|---|---|
| Page, header | Peach page, white circles, pill, near-black "Level N", "4 × 6" subtitle [O] | Same | match | none |
| Board, clues, entry | 4x6 Medium, 153 px white cells, sparse large clues, diagonal pop-in about 0.075 s per step [O] | Same | match | none |
| Drag preview, commit, invalid look, replace fade | Recorded timings and colours (lift 10 px, lip, overshoot; pale tiles for invalid rectangles; replaced rectangle fades in 0.18 s) [O] | Same | match | none |
| Tap without drag | 1x1 pale flash, nothing created [O] | Same | match | none |
| Tap inside a rectangle | Frames at 20.6 s: a tap inside the blue rectangle changes nothing [O]. The tutorial text "Tap a rectangle to remove it." exists [D] | Nothing happens | match (recording) | Not changed. Recording and data conflict; observed behaviour wins. Listed |
| Undo | Yellow button bottom-left with label [O][D] | Same | match | none |
| **Hint badge and count** | Green video badge at the lower right in the recording [O]. Other recorded games start with a white "1" count badge that turns into the video badge [O Petdoku, Matching, Cross Sums]. The free count for Shikaku is unknown [?] | 3 hints per level shown as a number in a green disc. At 0 a toast "No hints left on this level" appeared and no hint was given | **fixed** | 1 free hint per level, shown as a white count badge with a grey ring. At 0 the green video badge shows and the hint is granted offline with no toast (project rule). Older saves holding 3 are clamped to 1 |
| **Hint behaviour** | `ShikakuHintOverlayView` [D]: dim `#0E0B13` at 55 %, highlight layer, and a cream card `#FFEED5` along the bottom (full width minus 12 units a side, 124 units tall). Title `#935B98`, body `#34383D`, white close circle with pink X, progress dots, Previous button, and a primary button that is purple (Next), green (Apply) or red (Remove). Texts [D]: "Incorrect Rectangle(s)" / "This rectangle cannot be part of the solution. Remove it to continue.", "Hint", "Only the outlined rectangle for {0} can cover the highlighted squares.", "No hint is available.", and multi-step deductions | Placed a solution rectangle immediately, with no explanation | **fixed (single step)** | The hint now opens the dimmed overlay with the target squares outlined (`#FFAB1F`) and the cream card. If any drawn rectangle is invalid or not in the solution: title "Incorrect Rectangle(s)", the APK text, and a red **Remove** button that removes those rectangles as undoable steps (new model `Remove`, `IncorrectRects`). Otherwise: title "Hint", "Only the outlined rectangle for the number N can cover the highlighted squares.", and a green **Apply** button that draws it. The close button cancels without spending the hint. Multi-step Previous/Next explanations, progress dots and the exact highlight style are not implemented [I] |
| **Level complete delay** | `levelCompleteDelaySeconds = 1.1` [D], then NextLevel (EveryLevel "Great!") [D] | 0.45 s | **fixed** | 1.1 s, then the shared praise |
| Failure | none [D, I] | none | match | none |
| In-game tutorial | `tutorialRunsInGame=1` [F]. Texts [D]: "How to Play", "Each number needs a rectangle with that many squares.", "Drag across the highlighted squares to draw the rectangle for the 2.", "A rectangle holds only one number, so this 4 must be 2 × 2.", "Rectangles cannot overlap, so the rectangle for this 3 must go down.", "Every square must be covered. Now finish the board!", "Well done! You know all the rules.", Skip / Start Game | None | **not fixed** | Tutorial boards and steps are not in the evidence. Listed for the lead |
| Live drag-size pill "1 × 1" | Exists [D] with setting "Show size while drawing". Not visible in the recording [O] | None | match (recording) | none |
| Emoji toasts | `ShikakuEmojiToastController` [D]; trigger unknown | None | unknown | none |
| Settings | Show size while drawing, Draw over rectangles, Classic/Colorful style [D] | None | not fixed | outside these files |
| Other tiers | Only Medium 4x6 observed [O] | Independent sizes | unknown | none |
| Saves | `shikaku.v2` transcript of 5 ints per step | Same | ok | New step kind: colour `-1` = remove the rectangle with these bounds. Old saves load unchanged. A save holding a remove step needs this build |
| How to play | No `158_SHIKAKU_TUTORIAL` prefab [D] | No pages in `HowToPlayPages.cs` | report | The lead could add pages from the tutorial texts above |

New UI names: `Shikaku.HintOverlay`, `Shikaku.HintDim`, `Shikaku.HintCard`, `Shikaku.HintApply` / `Shikaku.HintRemove`, `Shikaku.HintClose`, `Shikaku.HintBadge` (`Shikaku.HintCount` or `Shikaku.HintVideo`). New log line: `ReferenceShikaku hint card title=… action=apply|remove areas=N`. The existing `Shikaku.Hint` and `Shikaku.Undo` names are kept. Note: tapping `Shikaku.Hint` now opens the card. A UI test that expects an immediate rectangle has to click `Shikaku.HintApply` (or `Shikaku.HintRemove`) next. `VerifyPocketArcade` currently does not click the hint.

Tests: `Tests/Test-ShikakuRefModels.ps1` adds checks for incorrect-rectangle detection, Remove (count, saved, undoable) and solved boards with no incorrect rectangles. Result: PASS 16953 assertions.
