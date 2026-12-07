# 49_MEMORY (Memory vs Bot) audit, 2026-11-25

Scope: targeted audit of `PocketArcadeApp.ReferenceMemory.cs`, `MemoryRefModels.cs`, `Tests/Test-MemoryRefModels.ps1` (+ shared `PocketArcadeApp.ReferenceVersus.cs`). The screen was rebuilt from the recording in the previous pass (`specs-20261124/49_MEMORY.md`).
Labels: **[O]** observed in a recording, **[D]** serialized APK data, **[F]** GameInfo flag, **[I]** inferred, **[?]** unknown.

Evidence: recording `WhatsApp Video 2026-11-24 at 3.24.33 PM (1).mp4` (MEDIUM vs Bot, ends mid-game); prefab `resources.assets__49_MEMORY.json` (`MemoryController`: `numCardsEasy 14`, `numCardsMedium 22`, `numCardsHard 30`, `easyPositions` / `mediumPositions`, `cardFlipTime 0.5`, `cardFlipScale 1.3`, `timeBetweenCards 0.05`, `timeLookingFlippedCards 1.8`, `delayForBotToFlipCards 1.0`, `maxCardAngle 8`, `backgroundChangeColorTime 0.5`, `scaleAfterMatch 1.8`, `timeToGoMiddle 0.8`, `timeToLeaveScreen 0.8`, `Red Leave Point (0,-7)`, `Blue Leave Point (0,+7)`, 16 `M_Icon_*` pictures); shell `level1__Game.json`; GameInfo `pvpScorePosition=2`, `pvpExitPosition=0`.

| Aspect | Original (label, source) | Ours before | Status | Change |
|---|---|---|---|---|
| Card count / layout | Easy 14 (rows 3/4/4/3), Medium 22 (3/4/4/4/4/3), Hard 30 [D]; Medium observed [O] | Easy 16 (4x4), Medium 22, Hard 26 | fixed | `TierCards` 14 / 22 / 30; Hard rows 3/4/4/4/4/4/4/3 (`hardPositions` not serialized, pattern [I]); legacy 16- / 26-card saves still load and keep their old layout (`MemoryDuelBoard.Rows`, `LegacyTierCards`) |
| Page strips / table | strips `#FC9E78` / `#59A7D8`, black bars, table `#353039`@85 % [O] [D] | same | match | - |
| Header | Back only, score bar with tab (pair counts) [O] | same | match | - |
| Card tilt | small random tilt kept all game (about +/-5 sampled) [O]; `maxCardAngle 8` [D] | +/-5 degrees | fixed | +/-8 degrees |
| Deal | from (330,780), upper rows first, ~75 ms apart, 1.7 s [O]; `timeBetweenCards 0.05`, `cardTripTime 0.7` [D] | 75 ms, 0.32 s trips | match (observed kept) | - |
| Flip | 3D turn ~0.5 s, projected height x1.16 near edge-on [O]; `cardFlipTime 0.5`, `cardFlipScale 1.3` [D] | 0.5 s, x1.16 | match | observed kept |
| Mismatch | pair stays 1.5 s after the second card is open, both turn back together 0.45 s, page blend 0.45 s, pill [O]; `timeLookingFlippedCards 1.8` from the tap [D] | same | match | - |
| Bot timing | first bot flip 0.83-0.89 s after the pill; flips 1.0 s apart [O]; `delayForBotToFlipCards 1.0` [D] | same | match | - |
| Match flight | score changes at once; pair converges + enlarges (~1.75x) 0.71 s, holds, rises under the score bar [O, bot pair]; `scaleAfterMatch 1.8`; leave points Red (0,-7) **below** the table, Blue (0,+7) above [D] | every pair flew up | fixed | your (red) pairs now leave downwards off the bottom edge; the bot's (blue) pairs still rise under the bar [O] |
| Extra turn | match keeps the turn, no pill [O]; tutorial page 2 [D] | same | match | - |
| "Your turn" arc | fill `#EC845D`, grows 0.17 s, holds ~0.62 s, fades; fades at once on a tap [O] | same | match | - |
| Bot memory | `difficultyInterval` Easy 0-0.2, Medium 0-0.5, Hard 0-0.7 [D] (meaning [?]) | independent `TierMemory` 35/65/80 % | unknown | kept |
| Card faces | 16 `M_Icon_*` pictures [D]; only 5 are in our ReferenceUI | 5 originals + 10 independently drawn | not fixable here | the other 11 originals are not imported (asset/import task for the lead) |
| Round end | `*WithButtons` shell screens (`You win!` / `You lost!` / `Draw`) [D]; not recorded | shared result screen | fixed | shared [D] `VersusRoundEnd` |
| Next game starter | [?] | alternates | unknown | kept |
| PLAY VS. FRIEND | `PvPLayout` [D]: score disc bottom-left, EXIT top-right [F]; BLUE arc rotated 180 degrees `#479ABE` [D]; pairs leave towards the owner's side [D] | top bar with RED/BLUE, blue arc at the bottom | fixed | friend HUD, BLUE arc at the top, red pairs down / blue pairs up |
| Back | exits directly; `closeNeedsConfirmation=0` [F] | direct | match | - |
| Bottom controls | none [O] | none | match | - |
| How to play | 4 pages [F], TextStep01-04 [D] | identical | match | - |
