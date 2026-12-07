# 118_RINGSORT (Nuts and Bolts) audit, 2026-11-25

Scope: targeted audit of `PocketArcadeApp.ReferenceNuts.cs` (+ `NutsHexGraphic.cs`, `NutsBoltGraphic.cs`, `NutsFxParticle.cs`) against the original app.
Labels: **[O]** observed in a recording, **[D]** serialized APK data, **[F]** GameInfo flag, **[I]** inferred, **[?]** unknown.

Evidence used:
- Recording `Screen_Recording_20261124_115226.mp4` (Easy L1-L3), contact sheets `UIReview/original-recordings-20261124/115226/contact-sheet-0{1,4,5,7}.jpg`, frame `specs-20261124/frames/ui-matrix/118_RINGSORT_115226_t03.002s_gameplay.png` (pixel-sampled).
- Prefab dump `resources.assets__118_RINGSORT.json`: `RingSortController` (easy/medium/hard/extraHardSettings), `RingSortShared` (palette `allColorsNew`, timings), `PowerButton`s, `RewardedVideoConfirmation`.
- Our capture `Logs/setup-web-playtest/118_RINGSORT-gameplay.png` (before this pass).
- The user approved the Nuts design earlier and asked for the lifted nut WITHOUT tilt. That is kept.

| Aspect | Original (label, source) | Ours before | Status | Change |
|---|---|---|---|---|
| Page colour | `#261541` [O t03.0] | `#24143E` | fixed | `#261541` |
| Back / Restart circles | 19-115 / 604-700 x 111-207, white, pink icons [O] | 20/606, 94 px | fixed | 97 px at the measured boxes |
| Restart disabled until first move | grey at start, turns white when the first nuts start moving (2.51 s) [O] | grey until the move *finished* | fixed | lit as the move starts |
| Difficulty pill | plum `#331B3B`, 272-447 x 120-145 [O] | 30 % black, 112 px wide | fixed | 178 x 27 `#331B3B`, text 19 |
| "Level N" | white, 296-423 x 156-188 (font ~44) [O] | font 36 | fixed | font 45 (same box as Water Sort) |
| Bottom controls | Undo (x 40-145), Hint (410-515), Add (575-680), gold `#FFBF2F` with yellow labels [D ButtonsWithUnlock, O] | same positions | match | - |
| Undo | no count; free and unlimited (tutorial step 5) [D]; grey until the first move [O] | same | match | - |
| Controls during a move | Hint and Add stay gold, Undo/Restart light up when the move starts [O 2.27-4.26 s] | **every button greyed** during the flight | fixed | input blocked by `busy` only; no greying |
| Controls during level complete | Undo/Hint/Add stay gold through confetti and praise [O 13.5-16.0 s] | Undo/Hint/Add greyed when solved | fixed | they keep their look; taps ignored while solved/busy |
| Hint badge | white disc with grey ring, "2", ~40 px top right [O] | 35 px plain disc | fixed | shared 40 px ring badge |
| Hint count | `startNumHints = 2` in every tier, plus `extraHintEveryInitial 4` / `extraHintEveryMax 6` [D]; "2" on L1, L2, L3 with no hint used [O] | 2, reset every level (`nuts-sort.hints`, SortGames.cs) | changed | persistent pool `hintpool.118_RINGSORT`, starting at 2 [D]. Pool vs per-level reset is [I] (field name "start..." + Maze Paint showing 1). The extra-hint refill rule is [?] and is not reproduced |
| Hint at 0 | video badge (rewarded ad) [brief/D PowerButton addWithVideo] | button disabled, "No hints left" toast | fixed | green video badge; the hint is granted directly offline |
| Hint presentation | [?] not shown in any recording | gold arrows over source/target | unknown | kept |
| Add button icon | `PowerButtonAddBolt` with the **Bolt** sprite [D]; "+ and bolt" icon [O] | plain "+" glyph | fixed | `ref:Bolt` icon |
| Add badge | green rewarded-video badge, lower right [O] | none | fixed | video badge (hidden once the spare is unlocked) |
| Add flow | `RewardedVideoConfirmation` popup with No/Yes ("Use a token to get a free empty bottle") [D]; runtime text [?] | Confirm "Use the spare bolt?" | match (flow) | kept; offline Yes unlocks without an advert |
| Add after use | [?] | greyed | unknown | kept |
| Nut colours (order) | palette order yellow, red, blue, green, orange, pink, cyan [D `allColorsNew`]; L1 (3 colours) = yellow/red/blue, L2 (2) = yellow/red [O] | red, blue, green, yellow... (L1 showed red/blue/green) | fixed | display palette reordered to the APK order; colour 7 is cyan [D] instead of purple. L3 in the recording was red/blue/green/orange, so the original may pick a subset [?] |
| Nut symbols | yellow sun, red heart, blue drop [O] | same per colour | match | symbol array reordered with the colours |
| Lifted nut | above the bolt tip, no tilt (user decision) [O] | same | match | - |
| Move timing | `nutsSelectionDuration 0.25`, `nutPourDuration 0.25`, `nutPourStagger 0.18` [D]; measured rise ~.25 / cross ~.12 / screw ~.3, next nut ~.37 s later [O] | recording-measured values | match (O) | kept |
| Invalid move feedback | `cantPourSound`/`cantSelectSound` "Swish_5" [D]; visual [?] | shake + Bad sound | unknown | kept |
| Undo effect | `playUndoEffect = 1`, undo sound [D]; visual [?] | instant | unknown | kept |
| Bolt complete | cap, glow, light streaks, sparkles (~1 s) [O] | implemented earlier | match | - |
| Level complete | bursts, confetti, dim + gold praise (AWESOME!, OUTSTANDING!), next level drops in under it, auto-advance [O] | implemented earlier | match | - |
| Failure | none (puzzle cannot fail) [I] | none | match | - |
| Tutorial hand on Level 1 | none seen on L1 [O]; `tutorialRunsInGame = 0` [F] | none | match | - |
| Hidden nuts | tutorial step 4 "Some levels have hidden nuts" [D], `nutHiddenPrefab` [D]; not in L1-3 [O] | not implemented | not fixed | needs model + level design (unknown which levels) |
| Colorblind mode | settings "Game Assistance: Colorblind mode" [D] | symbols always shown | unknown | kept (symbols were observed on the recorded nuts) |
| How to play | 7 pages [F], texts = `_TUTORIAL` TextStep01-07 [D] | `HowToPlayPages.cs` identical | match | - |

Unknown / not fixable: hint refill rule, hint presentation, undo animation, invalid-move visual, Add state after use, hidden-nut levels, which colours later levels use, praise-word selection.

Tests: UI names unchanged (`nuts-sort-container-N`, `nuts-sort-undo`, `nuts-sort-hint`, `nuts-sort-spare`, `nuts-sort-back`, `nuts-sort-restart`). New child names `nuts-sort-hint.Badge` / `.Video`, `nuts-sort-spare.Video`. The log line gains ` hints=N` after `selected=`, so `moves=0 selected=0` and `selected=N ` matching still work.
