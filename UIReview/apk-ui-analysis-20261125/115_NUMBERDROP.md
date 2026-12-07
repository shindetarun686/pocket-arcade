# 115_NUMBERDROP — Number Merge: original evidence and rebuild notes (2026-11-25)

Static, read-only decode of `analysis-input/reference/resources/data.unity3d` with the existing probe `dump_trees.py` (UnityPy + il2cpp type trees), the il2cpp metadata string table, `catalog-gameinfo-config.json`, `cams.json`, `loc_strings.json` and the decoded poster `analysis-input/reference/resources/original-posters-20261125/115_NUMBERDROP.png`. Raw dumps: `%TEMP%/claude/.../scratchpad/apk-b2-numbers/trees/` (`resources.assets__115_NUMBERDROP*.json`, `Block__1.json`, `EliminationEffect.json`, `NewHighNumberEffect.json`). No recording exists for this game. No original code was decompiled or copied.

Labels: **[D]** direct serialized value, **[F]** GameInfo flag, **[M]** il2cpp metadata name only (a name, not behaviour), **[P]** poster image, **[I]** inferred, **[?]** unknown, **[Des]** our own design.

## GameInfo [F]

`title=NUMBER MERGE`, `gameColor=#315872`, `isLevelBased=0`, `hasSinglePlayerScoreWithHighScore=1`, `hasMinigameSettings=1`, `hasTutorial=1`, `tutorialIsPaged=1`, `tutorialNumPages=6` (marker indexes 0,2,4,6,8,10), `soloModeUsesDifficulty=1`, `closeNeedsConfirmation=0`. Description: "Score points by dropping blocks onto other blocks with the same number to combine them into bigger numbers. The game is over when the blocks reach the top!"

→ Score + ALL TIME header, no level label, score Game Over, no level-complete transition.

## Prefab `115_NUMBERDROP` (165 nodes) [D]

| Item | Value |
|---|---|
| Camera clear colour | `#2D2F37` (DarkModeToggler camera light `#424952`, dark `#16181A`); tutorial GameBG `#2D2F37`; poster charcoal ≈ `#2D2F37` [P] → we use `#2D2F37` |
| CanvasScaler | 915 × 1931, match height |
| Columns | 795 × 1000 HorizontalLayoutGroup, 5 images alternating `#303437`, `#35393E`, `#303437`, `#35393E`, `#303437` (dark mode `#1B1D1F` / `#1F2224`) |
| Frame | `Cerchio_128_Bucato` ring `#232529`, 822.2 × 1309.9 at y −150; `framePadding` 24 |
| Template grid | `NumberDropGrid`: 6 Rows × 5 `CanvasNode` (160 × 160, scale 0.86, `#33333380`) |
| Undo | `PowerButtonUndo` anchor top-centre, pos (−320, −318), scale 0.55, yellow `#FFBF2F`, label `#Label` **inactive** |
| Upcoming block | `TopPreview` anchor top-centre, pos (310, −324); `previewBlockScale` 0.7; `numPreview` [M] |
| Top warning | red gradient `GradienteBiancoVerticale1 #FF00000E` 156.9 high + top bar `#FF000024` 10.9 high |
| Game over layer | red gradient `#FF000091`, 5 curtains `#935B9726`, frame ring, quad particles; JTransition scale 0.2 s |
| Combo | `ComboInfo`: "Combo" (white, GrayOutline material, 91 pt) + "x12!" `#FFB178` 125.5 pt; scale-in 0.2 s / value 0.18 s after 0.1 s; AppearEffect ring/light/dots |
| Block prefab (`JungleFrog.Games.NumberDrop.Block`) | rounded `Cerchio_1024` background, white TMP text (auto-size 2–6, spacing −3, outline material), border (off), shadow `TileShadow #00000014` (off), **trail** sprite + TrailRenderer |
| Palette `_types` (2 … 2^24, text all white) | `#FF7777 #A976F3 #FFC801 #82CD64 #64C7FE #FFB177 #598CDD #AA8364 #00DDAA #8787F9 #77FAFF #8290AB #FA7CAB #BDFF77 #FF8C17 #00C86F #FA77FF #77BDFF #77FF94 #FFFA77 #B75950 #8D6084 #6E8DAE #679170` |
| Timings | `dropDuration` 0.13, `landBounceHeight` 0.06 / `landBounceDuration` 0.14, soft land 0.04 / 0.10, `newPreviewBlockScaleInTime` 0.3 after 0.1, `previewToDropPointMoveTime` 0.5, `waitBeforeDropStart` 0.5, `ghostBlockAlpha` 0.5, `topWarningFrequencyWhenJustWarning` 2.5, warning alpha bar 0.2–0.5 / gradient 0.1–0.3, game-over alphas 0.5, `topWarningFadeTime` 0.5, `cantMoveFadeDuration` 0.2, `cantMoveFrameColor` `#902F30` |
| Sounds | preMerge `PopMio_1`, merge `PowerUp_Ingrandimento` 0.8, undo `Terra_1`, landing `Dama_1`, game over `Boing` 0.9, combo `Special (6)`, new high `Success`, elimination `Win` |
| Effects | `NewHighNumberEffect` (ring), `EliminationEffect` (ring, glow, dots, beam, light), merged/clear/land particle systems |
| Difficulty | `difficultyInterval` easy 0.1–0.4, medium 0.5–0.75, hard 0.75–1.0 (shared controller base; use not established) |

`115_NUMBERDROP_SETTINGS` [D]: one toggle "Game Mode" — "Blocks fall automatically" (`autoFallToggle`; `NumberDropSettingsModel.AutoFallDefault` [M]). Default value at runtime [?].

`115_NUMBERDROP_TUTORIAL` [D]: two timelines (auto-fall on / off). Board frame aspect 114 × 160 (5 : 7); columns `#272930` / `#292B33`; blocks 42 u with white text; `BGPlace` gradient tinted with the block colour, rotated 180°, above the block (light lane, matches poster [P]); `PlaceEffect` 3 white squares 8 / 6 / 4; `SquareMergeEffect` × 6; column highlight `Frame (n)` `#64508091`; tutorial combo "x4"; Game Over miniature: plum plate `#7D5360` "Game Over" `#FEE6D7`, cream card `#FFE6D7`, "Score" `#FEAA78`, crown badge, "MEDIUM [difficulty face] Mode" `#F3B52A`.

Metadata names [M] (names only): `AutoFall`, `fallSpeed`, `moveThreshold`, `ghostBlock`, `UpdateCurrentBlockColumn`, `closestCol`, `StartDrop`, `GetBlocksToMerge`, `MergeIfNecessary`, `DropThenMergeIfNecessary`, `mergeSequenceNumber`, `mergeSequencePointsTotal`, `CheckForNewHigh`, `eliminateEveryNewHigh`, `RemoveBlocksWithPower(upToExcludingPow)`, `MultiplyAllBlocksBy`, `ProgressionType {IncreaseMinAndMax, JustIncreaseMax}`, `StartRange`, `GetRangeNow`, `MinHighestBlockPower`, `OneLessRowWhenNotFalling`, `OnlyEndWhenNoMergePossible`, `FreeUndoEachGame`, `MinPowerToHighlight`, `MarkAsHighest`, `AreWeStuck`, `topmostRow`.

## Tutorial page texts [D] (6 pages; grouping of 7 texts into 6 pages [I])

1. Tap and drag to select the column in which you want to place the block
2. Release to drop the block quickly in the chosen column
3. When two blocks of the same number collide, they merge into a single block with double the number
4. Check the top right corner to see the upcoming block, to help plan your next move!
5. Merge multiple blocks in a row to earn <color=#DF1B00>combo</color> points and boost your score!
6. Tap on the <color=#DF1B00>UNDO</color> button to go back a move
7. The game is over when one column becomes completely filled *(auto-fall timeline)*
7b. The game is over when the board becomes completely filled *(no-fall timeline)*

Suggested 6-page grouping for `HowToPlayPages.cs` [I]: [1+2], 3, 4, 5, 6, 7b.

## What the rebuild uses

| Aspect | Rebuild | Label |
|---|---|---|
| Page / columns / frame colours | `#2D2F37`, `#303437`/`#35393E`, `#232529` | D |
| 5 columns, block palette, white outlined numbers | as serialized | D |
| Undo top-left, no label, count badge | prefab position scaled to 720 u; badge count 3 | D position / Des count |
| Upcoming block top-right at 0.7 | yes | D |
| Hovering block, drag to choose column, release (or tap) to drop | yes (auto-fall **off**) | D tutorial text; auto-fall mode not implemented [Des] |
| Ghost block alpha 0.5, tinted light lane | yes | D (alpha, BGPlace) / P |
| Drop 0.13 s (+0.012 s per row), land bounce 0.06 × 0.14 s, land squares | yes | D / Des row term |
| Merge: equal neighbours (L/R/below/above) merge into the landed block, ×2 per neighbour; chains after gravity | yes | I (description + tutorial; exact formula unknown) |
| Combo "Combo xN!" from the 2nd chained merge | yes, `#FFB178` | D look / I trigger |
| Score per merge = merged value × chain index | yes | Des |
| Rows | Easy/Medium 7, Hard+ 6 (+1 drop row) | I from frame aspects (8:5 prefab, 7:5 tutorial); per-tier split Des |
| Spawn range | powers MIN … MIN+{3,4,5,6,6}−1, linear bias to small, capped below highest | Des |
| Small-number elimination | when highest − minimum ≥ 9 (Ultra 8): minimum +1, smaller blocks removed with EliminationEffect | M names / Des thresholds |
| Full column | accepts the block only if its top block matches (merge) | I (`OnlyEndWhenNoMergePossible`) |
| Game over | no column accepts the block → frame `#902F30` + curtains → score Game Over card | D look / I trigger |
| Top warning | red gradient + bar pulsing when any column has ≤ 1 free cell | D look / Des threshold |
| Highest-block crown (≥ 128) | yes | M (`MarkAsHighest`) / Des look |
| New high ring, "+N" fly-up | yes | D effect name / Des |

Unknown [?]: auto-fall default and fall speed; exact merge/score/progression formulas; row count per mode; when the warning appears; undo allowance (`FreeUndoEachGame`, ad-based extra undos); exact Game Over panel layout at phone size.
