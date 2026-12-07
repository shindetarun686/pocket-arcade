# 64_TAPMATCH — Tap Match: original evidence and rebuild notes (2026-11-25)

Static, read-only decode of `analysis-input/reference/resources/data.unity3d` (UnityPy + il2cpp type trees; probe `dump_trees.py` plus the small probes copied to `64_TAPMATCH-evidence/probes/`), il2cpp metadata strings, `catalog-gameinfo-config.json` and the poster `analysis-input/reference/resources/original-posters-20261125/64_TAPMATCH.png`. No recording exists, so nothing here is runtime-observed. No original code was decompiled or copied; the rules below are re-implemented from data, texts and names.

Labels: **[D]** direct from packaged data · **[F]** GameInfo flag · **[I]** inferred · **[?]** unknown · **[Design]** our own choice.

## Sources

| What | Where |
|---|---|
| Game prefab `64_TAPMATCH` (2,459 nodes) | `resources.assets` tr 103144; outline `64_TAPMATCH-evidence/outline_full.txt` |
| Tutorial prefab `64_TAPMATCH_TUTORIAL` (324 nodes) | outline `64_TAPMATCH-evidence/outline_tut.txt` |
| Level binaries (Resources) | `64_tapmatch/bin/levels` (TextAsset 1772, 98,423 B) and `64_tapmatch/bin/config` (TextAsset 1271, 7,839 B) |
| Decoded layouts | `64_TAPMATCH-evidence/levels-decoded.json`, renders `levels_b.png` (y-up) / `ydown.png` (y-down, used) |
| Chapter config | `64_TAPMATCH-evidence/config-chapters.tsv` |
| Card sets per chapter | `64_TAPMATCH-evidence/tilesets.json` |
| Localised strings | `64_TAPMATCH-evidence/loc_assets.json` |
| Card sheet | `64_TAPMATCH-evidence/tiles_sheet.png` |
| Scripts (names only) | `JungleFrog.TwoPlayers.TapMatch.*`: TapMatchController, LevelView, LevelStackView/Controller, LevelInitializer(+TilePlacement), LevelLoader2, UsefulLevelData/UsefulTileData (`LXYPos`, `xDelta`, `yDelta`, `forcedTileType`), Layer (`matrix`, `IsAreaEmpty`, `GetTilesInArea`), LevelStack (`isFull`), BackPower/CompletePower/ReshufflePower, TapMatchGameOver, tutorials SolveTriples/PowerBack/PowerComplete/PowerReshuffle/FirstTimeLose |

## GameInfo flags [F]

title "Tap Match"; description "Tap to collect cards. Complete sets of 3 to clear cards. You can hold up to 7 cards in your stack, so collect strategically."; gameColor `#EB5E58` (poster coral); `isLevelBased=0` (the shell level label is not used — the game has its own `LevelInfo`); `hasTutorial=1`, `tutorialNumPages=5`, `tutorialIsPaged=1`, `tutorialRunsInGame=0`, `excludeTutorialFromRelease=1`; `soloModeUsesDifficulty=1`, `disableDifficultySelect=0`; `includeInRelease=1`; `runtime_reachable` unknown.

## Rules

| Item | Evidence | Value |
|---|---|---|
| Cards, sets of 3, stack of 7 | [D] tutorial strings | "Tap to collect cards. Complete sets of 3 to clear cards. You can hold up to 7 cards in your stack" |
| Layered cards; top cards must be cleared to reach lower ones | [D] tutorial page 3 | "Cards are layered. You must match and clear top cards to uncover and access the cards lying beneath them" |
| Covered card look | [D] each tile view has `Open/Tile` (white) and `Locked/Tile` tinted `#ABABAB` | |
| Loss | [D] `FinishReason {Success, StackIsFull}`, GameOver text "Ohh, the stack is full", tutorial "Unlucky! You ran out of space." | stack full at 7 |
| Stack slots | [D] `StackItemBackground01..07` | 7 |
| Same cards grouped in the stack | [I] (typical; `LevelStack.Entry` / `originalLayerIndex` names) | our model inserts after the last equal card |
| Powers | [D] Back = "Made a mistake? Use the 'Back' power to undo your last move."; Solve = "Use the 'Solve' power to complete a set of 3. Perfect for getting out of a tight spot."; Shuffle = "Can't find a match? Use the 'Shuffle' power to remix the remaining cards." | |
| Power order and art | [D] `PowersContainer/Holder`: BackPower (`PowerButtonUndo`, icon `Undo`), CompletePower (`PowerButtonHint`, icon `Hint`), ReshufflePower (`PowerButtonReshuffle`, icon `Reshuffle`); yellow `#FFBF2F`, labels off; count badge default "3"; video badge `#31B743`; lock state "Unlocks at level 12" (prefab default text) | |
| Extra life | [D] GameOver `SaveButton` (green `#31B743`, `HeartPower`, "Save me!"), `Exit` (purple `#935B97`, "Home"); `TapMatchGameOver.powerButtonExtraLife` | what a save restores is [?] |
| Levels | [D] `levels` = 521 records; `config` = 598 json names with chapter 0–14; chapters 1–13 hold 10, 15, 20 … 70 levels (= 520) + 1 in chapter 14 | |
| Level record | [D] byte header, byte count, `count` × uint16 tiles, optional FTUE block (level 1 only: 3 entries) | |
| Header | [D] `header >> 3` = card kinds (3,4,5,6,7,8,9 for levels 1–7 — matches the `Chapter01-Level0N` card sets exactly); low 3 bits: 1 (level 1), 0 (levels 2–11, mixed to 23), 4 (498 levels) | low bits → [I] bit 0 = has FTUE, bits 1–2 = initial stack depth (`initializeStackSize`) |
| Tile word | [D] bits 10–15 layer (0–38), bits 6–9 x (0–8), bits 0–5 y in quarter tiles (0–42) = the 9 × 11 `LevelView` | odd layers: +½ tile x [I, best fit: fewest unsupported cards — 6.8 % vs 18.8 % at 0 / 14.5 % at −½]; even layers y ≡ 0 (mod 4), odd y ≡ 3 (mod 4) [D statistic] |
| Tile counts | [D] every level a multiple of 3; 18 → 249 cards; up to 39 layers | |
| Icons in the layout | [D] none (only positions); `LevelInitializer` names (`InitializeIconNumbersPlaceOrder`, `tilesToSolve`, `GetCandidates`, `Reshuffle`) show icons are dealt at run time | dealing algorithm [?] → **[Design]** ours |
| Orientation | [?] | y counts rows from the top [I]: shapes read naturally (boot, flag on a pole) and the original loader parses text rows (`LevelLoader.SetRow`) |
| FTUE tiles of level 1 | [D] 3 extra words `0x451/0x491/0x4d1` read by a separate `GetFTUETileFromUshort` (`forcedTileType`) | meaning [?]; not used (level 1 = 18 cards) |
| Difficulty | [D] generic `TapMatchController` intervals Easy .1–.4, Medium .5–.75, Hard .75–1 | effect [?] |

## Look

| Item | Evidence | Value |
|---|---|---|
| Background per chapter | [D] `LevelBackgrounds/Chapter01..13` | `#6F2D42 #264C6F #6F3927 #227659 #9A3B3E #76345F #315224 #1B7BA4 #6A417D #05895F #95445A #3A7B7A #37325E` (also tutorial `GameBG #6F2D42`) |
| Cards | [D] sprites `Tile01..Tile36` (160 × 175, white rounded card with a light blue-grey edge and a fruit/food picture; `Tile00` "?"; `Tile27` not referenced). `tileScale (1, .95)`; shadow `TileShadow` offset (+.1, −.1) tile | |
| Card sets | [D] `TileSet01/ChapterNN` (new "Mandatory" cards first) and `Chapter01-Level01..07` | levels 1–7: 3/4/5/6/7/8/9 cards; chapter 1: 10, ch. 2: 13, ch. 3: 16, ch. 4: 18 (its "Orange" reuses the kiwi sprite `Tile25`), ch. 5–13: 20 |
| Level label | [D] `LevelInfo` (top, safe area): "Level" + value "12", white, CocogooseNarrow 75 pt (canvas 1473 wide) | we use the shared level header (same white "Level N") with the difficulty pill `#46303AC8` [I] |
| Stack tray | [D] `LevelStack/Container`: plate `Cerchio_128` `#0000003A` 1172 × 235; seven slots 160 × 170 at scale .9, `#FAFFD728`, pitch 159.6 | → 573 × 115, slots 70 × 75, pitch 78 |
| Layout | [D] bottom padding 140, powers row 277, stack row 230, top padding 200; canvas 1473 × 2760 | |
| Solve effect | [D] `LevelStackController.tilesSolvedAnimationPrefab` = `Tile_CollectLastCard` (particle systems "Light", "Dots", inactive "Ring", "Glow", "Beam") + `Tile_Solve` sound | drawing [Design] |
| Sounds | [D] `Tile_Click`, `Layer_FlyIn`, `Stack_Full`, `Tile_Solve`, `PowerBack_Click`, `PowerComplete_Click` | layers fly in at level start [I] |
| In-game tutorial | [D] speech bubble `#FFE19E` (`Cerchio_1024`), dark text, `Mano` hand pointer, hole highlight, "Tap to continue"; FirstTimeLose bubble with blue "Try again" `#3781B4` | |
| Poster | [D] coral page, white cards with dark outline, blueberries / watermelon, lower cards pink-tinted | promotional art; in-game sprites have a light edge |

## How-to-play pages (`64_TAPMATCH_TUTORIAL`, 5 pages) [D]

1. Your objective is to clear the entire board by finding and matching all sets of three identical cards
2. Tap a card to move it to the Stack Area. After collecting three of the same card, they automatically get cleared from the stack
3. Cards are layered. You must match and clear top cards to uncover and access the cards lying beneath them
4. The Stack Area holds a maximum of seven cards. You must match and clear cards strategically to keep space open
5. Take care! If you fill your stack, you will run out of space and lose the game!

## Rebuild (`PocketArcadeApp.ReferenceTapMatch.cs`, `TapMatchRefModels.cs`)

- **Matches [D]:** 521 original layouts (positions/layers) shipped as `Resources/ReferenceUI/B2_TapMatchLevels.txt`; chapter mapping and per-chapter card sets; original card sprites `B2_TapTile01..36` + `B2_TapTileShadow`; covered tint `#ABABAB`; 7-slot tray colours and proportions; chapter background colours; power order/icons/colour and count badges; "Ohh, the stack is full"; level-1 tutorial text in a `#FFE19E` bubble with the `Mano` hand.
- **Inferred [I]:** odd-layer half-tile x offset; y orientation; header low bits as stack depth; grouping inserts; Solve picks the set with most cards in the stack; Save me returns the last 3 cards; layers fly in at level start.
- **Designed:** the solvable dealer (random uncovering order, icons assigned along it with 1–3 sets open, so the plan never holds more than 6 cards); tiers 0–4 change open sets (−1 / 0 / 0 / +1 / +1 on the header depth) and power counts (3 / 2 / 2 / 1 / 1 per level); empty power = free +1 offline (replaces the ad); powers are not locked (the "Unlocks at level 12" rule is not confirmed); flight/merge/pop timings; level cycling after 521 (from level 101); fallback pyramid layouts if the data file is missing.
- **Unknown [?]:** runtime reachability, real dealing algorithm, exact animations, what the FTUE words encode, power unlock levels, whether the shell difficulty pill is shown.
- Asset/data provenance does not establish redistribution rights.
