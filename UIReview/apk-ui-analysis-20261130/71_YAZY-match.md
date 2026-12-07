# 71_YAZY Yatzy: match pass against the APK data (2026-11-30)

Static evidence only. I decoded the prefab `resources.assets:71_YAZY` read-only with UnityPy and the il2cpp type trees (`apk-ui-probes-20261124/dump_trees.py`, plus a world-transform pass that resolves RectTransform anchors). The game was not run. Labels: **[D]** decoded data, **[F]** GameInfo flag, **[I]** inferred or our design, **[?]** unknown. No sprites, fonts, textures, strings or code were copied. Colours were used only as mood references, and every drawn value is our own.

Box mock (original rects vs ours, 720 x 1560): `<scratchpad>/dice/mocks/71_YAZY-layout-mock.png`.

## Decoded layout [D]
The camera is 16.4 units wide (`GameScaler.CameraTargetWidth`), so 1 unit is 43.9 px. All values are world units, measured from the screen centre with y up.
- Board panel centre (0, 3.04): dark rim 15.9 x 19.1 (#424952 tone), cream face 15.4 x 18.65, inner face 15.14 x 18.46. A faint vertical divider runs at x 0, and two guide lines (0.28 wide) sit under the upper-section cells.
- **Two columns of rows.** The left column (x -3.86) holds 1s-6s at y 10.85, 8.23, 5.61, 2.98, 0.36 and -2.26, then the bonus section at -4.93. The right column (x +3.86) holds 3x, 4x, FH, small, large and Yatzy at the same heights, then Chance at -4.69. Each row is 7.51 x 2.33, and every second row has a 7.68 x 2.63 band (#FEE6B5 tone).
- A row has an icon tile 1.94 wide at x -2.37 (a die face for 1s-6s) and one 1.98 rounded cell per player: red at x 0 and blue at +2.28. Each cell is a darker base with a lighter face raised 0.1.
- Bonus section: a caption at x -6.22 and a radial bar per player under that player's column (2.23 ring with a 1.85 cover). `YazyBonus` has max 63 and bonus 35.
- Dice: 5 `DicePlace` sockets at y -8.3, 3.08 apart, each with a dark socket and frame. A kept die shows `FrameSelected`.
- Buttons (canvas 800x600, match height): the frame is at canvas y -230 and is 264 x 46.5, fitted to x ±7.14 by `YazyButtonAdjuster`. ROLL is 184 wide at x -45 and Play is 80 wide at x +96. ROLL wears `GameRed` or `GameBlue` and shows three `redChances` / `blueChances` dots; Play is `GameGreen`; an unusable button shows `Gray`. In friend mode both players use the bottom buttons (`Top Player Buttons` is off and sits at the same height).
- `BonusAchieved`: a badge at (0, 2) that scales in over 0.2 s (JTransition) with ring/dots particles and is shown for `bonusObjectScreenDuration` 2.4 s.

## Gap list
| Item | Original [D] | Ours before | Status |
|---|---|---|---|
| Sheet structure | 2 columns x 7 rows, a cell per player, no names column | single 16-row list with names, YOU/BOT columns and a Total row | **fixed**: rebuilt to the decoded grid (positions and sizes in world units, scaled to fit short screens) |
| Row icons | die face (upper), tile (lower) | small die / text names | **fixed**: die faces; lower rows use our own short tags (3x, 4x, 3+2, 1-4, 1-5, 5x, Sum) [I wording] |
| Cells | seat-coloured rounded buttons, raised face | text in a column band | **fixed**: base and raised face per player. The used, preview and unavailable states are our design [I] |
| Upper bonus | radial bar per player, caption | text "n/63" row | **fixed**: radial fill toward 63, text n/63 or +35 |
| Totals | HUD only (no total row) | Total row | **fixed**: removed. The HUD score bar shows totals; the state log keeps them |
| Dice | sockets at y -8.3, 3.08 apart; kept = frame | dice 124 apart; kept dice rise | **fixed**: sockets plus a seat-coloured keep ring. The KEEP tag stays, so state is not shown by colour alone |
| ROLL / Play | ROLL wide in the player's colour with 3 dots; Play narrow and green; grey when unusable | green ROLL / purple PLAY, 45 % fade | **fixed** (`DiceKitState`, `DiceKitRecolor`) |
| Bonus effect | centred badge, 0.2 s scale-in, 2.4 s | toast 2.4 s | **fixed**: our gold badge plus a burst, 0.2 s ease-out, fades at 2.1-2.4 s |
| Score placed | `DiceOnField` particle | burst | burst kept, and the cell now pops [I] |
| Timings | roll 0.5 s, 0.1 s between dice, bot 0.5 / 0.3 / 0.5 / 0.31 s | same | match (unchanged) |
| Board shift on the bot's turn (`boardChangesDuration` 0.4, `rotationDuration` 1.0), collect animation `durationDiceToTarget` 1.2 | runtime meaning [?] | not shown | **not fixed**: the target transforms are runtime-only |
| Seat names | none (colour plus HUD) | column headers | kept as small labels over the first cells [I], so state is not shown by colour alone |

## A/B defaults
- `PreviewScoresDefault` and `JokerRulesDefault` are "A/B value > 0", and `YazySoloMode` is "A/B value == 1". The metadata shows Firebase remote config (`get_firebaseRemoteConfig`) and local percentage tests (`ApplyTestToPercentageOfAllUsers`, `InInitialValues`). The live assignment is therefore server-side or decided at runtime. The settings prefab has no serialized default (the `ButtonToggle` state is set at runtime). **Still [?]**: the static data cannot resolve it. I tried REA il2cpp method linking to disassemble `GetRawAbSetting`; it hit a fixed resource limit. Ours stays at previews on, multiple Yatzies on, solo off.

## Changed
`Assets/Scripts/PocketArcadeApp.ReferenceYatzy.cs` (layout, refresh, bonus badge, colours), shared `PocketArcadeApp.ReferenceDiceKit.cs` (`DiceKitRecolor`, `DiceKitState`). The model, saves, UI names (`Yatzy.Roll/.Play/.Dice.N/.Box.N/.Cell.s.c/.Bonus.s/.Keep.N`) and log lines are unchanged. `Yatzy.Total.N` was removed (nothing referenced it).
