# 99_WATERSORT (Water Sort) audit, 2026-11-25

Scope: targeted audit of `PocketArcadeApp.ReferenceWaterSort.cs` (+ `ReferenceTubeGraphic.cs`, `ReferencePourMotion.cs`) against the original app. The layout, pour, completion and CONGRATS choreography were already rebuilt from the recording in the previous pass (`specs-20261124/99_WATERSORT.md`, section 6 deltas 1-16). This pass re-checked them and fixed what still differed.
Labels: **[O]** observed in a recording, **[D]** serialized APK data, **[F]** GameInfo flag, **[I]** inferred, **[?]** unknown.

Evidence used: recording `Screen_Recording_20261124_113945~2.mp4` (Easy L5) with spec and frames in `specs-20261124/frames/99_WATERSORT/`; prefab dump `resources.assets__99_WATERSORT.json` (`WaterSortController`: `allColors`, `easySettings...startNumHints`, `bottleSelectTime`, `undoTime`, sounds); our capture `Logs/setup-web-playtest/99_WATERSORT-gameplay.png`.

| Aspect | Original (label, source) | Ours before | Status | Change |
|---|---|---|---|---|
| Page / header | `#281F39`; back 19-115; pill `#382537` "EASY"; white "Level N" 293-427 x 156-187; restart 604-701 [O] | same (previous pass) | match | - |
| Restart / Undo disabled until first move | grey `#414952`; Restart white from 7.35 s, i.e. when the first pour starts travelling [O] | lit only after the pour finished | fixed | Undo and Restart light up as the pour starts (input still held) |
| Controls during a pour | keep their enabled look [O] | already kept | match | - |
| Bottom controls | Undo (39-144) and Hint (576-679) gold with labels [O]; `JustUndoButton` + `HintButton` at x -340/+340 [D] | same | match | - |
| Hint count | "2" at Easy L5 [O]; `startNumHints = 2` in every tier [D] | **3** (SortGames resets `water-sort.hints` to 3 per level) | fixed | persistent pool `hintpool.99_WATERSORT`, start 2. Pool vs per-level reset is [I]; the `extraHintEvery*` refill rule [D] is unknown and not reproduced |
| Hint at 0 | video badge (rewarded ad) [D PowerButton addWithVideo] | "No hints left on this level" toast | fixed | green video badge; offline the hint is granted |
| Hint badge look | white 36 px disc with grey ring, centre (664,1437) [O] | same | match | now drawn by the shared helper (same geometry) |
| Hint presentation | [?] not exercised in the recording | gold arrows | unknown | kept |
| Liquid colours (order) | APK order yellow `#FFCF00`, red `#EA0031`, blue `#0080C9`, green `#09A801`, orange `#FF7900`, pink `#F835E0`, cyan `#2DE7D5`... [D]; L5 with 3 colours = red, blue, yellow [O] | red, blue, green, yellow...: a 3-colour level showed red/blue/**green** | fixed | display palette reordered to the APK order; measured red/blue/yellow kept, other 4 from the APK |
| Completion balls colour | red `#FD1D97`, yellow `#FEED38`, blue `#27A0FE` [O] | same values | match | reordered with the liquids |
| Selection lift | 51 px, ~0.22 s ease-out [O]; `bottleSelectTime 0.2`, `bottleSelectYOffset 0.19` [D] | 51 px, 0.22 s | match | - |
| Pour (travel, tilt, stream, splash, return) | spec 3.2 [O] | implemented in the previous pass | match | - |
| Tube complete / level complete / CONGRATS! | spec 3.4-3.6 [O] | implemented in the previous pass | match | - |
| Locked slot + Add bottle button | dashed upper part, solid cup with lock, 75 px gold "+ bottle" with video badge [O]; `PowerButtonBottleSegment` [D] | same | match | - |
| Add flow | `RewardedVideoConfirmation` "Use a token to get a free empty bottle" No/Yes [D] | Confirm "Free empty bottle" / same text | match | offline Yes unlocks directly |
| Unlock effect | `unlockEffect` + "PowerUp_Ingrandimento" sound [D]; visual [?] | Good sound, re-render | unknown | kept |
| Undo | free (no count) [D]; `undoTime 0.2`, `playUndoEffect 1` [D]; visual [?] | instant restore | unknown | kept |
| Invalid move / deselect | `cantPourSound`, `unselectSound` "Swish_5" [D]; visual [?] | shake + Bad sound; tap again lowers | unknown | kept |
| Failure | none [I] | none | match | - |
| Tutorial / first-level hand | none on screen [O]; `tutorialRunsInGame 0` [F] | none | match | - |
| How to play | 3 pages [F]; `_TUTORIAL` TextStep01-03 [D] (TextStep04 is a stray Minesweeper text, correctly excluded by the page count) | identical | match | - |

Unknown: hint refill rule, hint visual, undo animation, invalid-move visual, unlock effect, layouts for 4/6/7+ tubes and harder tiers, right-column pour direction, how CONGRATS is dismissed.

Tests: names unchanged (`water-sort-container-N`, `water-sort-undo`, `water-sort-hint`, `water-sort-spare`). New child names `water-sort-hint.Badge` / `.Video`. The log line `VideoReview screen=water ...` gains ` hints=N` at the end.
