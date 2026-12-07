# 3_POOL (Pool, 8-ball) - match pass (2026-11-30, table agent)

Labels: [D] decoded serialized data, [F] GameInfo flag, [I] inferred / our design, [?] unknown.
No recording of Pool exists; nothing here is runtime-verified against the original.
No original sprites, fonts, textures or strings are used; all art is procedural and the wording is ours.

## Sources (re-decoded this pass)
- `resources.assets:3_POOL` (440 nodes), `3_POOL_SETTINGS` (89), `3_POOL_TUTORIAL` (802) with
  `apk-ui-probes-20261124/dump_trees.py` (plus a deeper copy for JTransition curves) and a world-transform /
  SpriteRenderer-size / Camera pass (`scratchpad/table2/xf.py`).
- ControllerPool: oldControlsCameraZoom 22, newControlsCameraZoom 25.54, camera at y +1.4, clear colour #7D7D7D [D].
- Remote-config keys on ControllerPool (metadata names): PoolUseGuidelineDefault, PoolUseNewStyleDefault,
  SplitControlsAndGuidelineDefault, MaxPowerLevel, WallBounciness(NEW), Base/HitAngularSpeed, Easy/Medium/Hard
  DifficultyTuning, NewBotEnabled, LengthOfTrajectoryGuide, OldControlsEdgeDragZoom [D names, values in code [?]].

## Gap list (original [D] vs ours before -> now)

| # | Item | Original | Ours before | Status |
|---|------|----------|-------------|--------|
| 1 | Table size / position | classic: ortho 22 -> wood 20.94 x 38.61 units fills the width (slightly cropped), centre 1.4 units below the middle [D] | table shrunk beside a separate 72 px power column | **fixed**: wood 716 px wide (K = 34.2 at H 1558), centred at H/2 + 1.4 K but below our header (y 206) |
| 2 | Split-control zoom | ortho 25.54 (table x 0.861) [D] | same size as classic | **fixed** |
| 3 | Power bar | CuePowerController only for the split ("new") controls: at (+-9.5, -8.93) over the rail, 14.78 x 1.64 units, rotated 90, dark #414141 body, frame #FF5F57, six bands #FFBF2F / #FF8F2F / #FF692F / #FF4F2F / #FF392F / #E50B00 top -> bottom with black lines, cue slides down for power [D]; leftSideControls mirrors [D] | always shown, own heat colours, own column | **fixed** (hidden in classic mode [I: InitializeControls / usingNewControls]; decoded position, size and colours in split mode) |
| 4 | Table colours | wood #93523D, black outer border, rail #00743A, felt #3D9A49, cushions #08A444 with #02BB48 face lip and #016934 shadow, wood strip #67392A, pocket holes black with #673829 rim [D] | darker greens, brown #6E4026 | **fixed** (own flat drawing in these colours) |
| 5 | Page background | camera clear #7D7D7D [D] | dark green | **fixed** |
| 6 | Cue | 14.13 x 0.48 units, maxChargeDelta 6.5 units of pull-back, tint you #F2544C / bot #0389D5 [D] | 16 units, 2.4 pull-back, ball colours | **fixed** |
| 7 | Classic input line | `inputLine` LineRenderer while dragging [D] (shape [I]) | none | **fixed** (thin line press -> finger) |
| 8 | Ball in hand cue | BilliardWhite InputFeedback disc #F3FF5170 round the white ball [D] | faint head-zone glow only | **fixed** (yellow disc while you can move the white ball; head-zone glow kept, dimmer) |
| 9 | White ball colour | Internal #FFEABA (cream) [D] | near-white | **fixed** |
| 10 | Foul sign | FoulCelebration at world y 13.43 (rack end), soft dark glow ~23 x 5 units + text; entry: scale 0.7 -> 1 in 0.5 s (curve slope 4.19 -> 0, fast ease-out) and fade-in 0.2 s; after the 1 s entry, fade-out 0.5 s [D] | dark plate in the table centre, pop 0.3 s, fade after 1.3 s | **fixed** (our wording, title + reason line) |
| 11 | Potted-ball trackers | none in the prefab; scores in the shell bar (hasTwoPlayerScore [F]) [D] | 2 x 7 tracker dots under the header | **fixed** (removed; they would also overlap the now larger table) |
| 12 | Pocket effects | PocketRing / PocketGoal bursts [D] | already matched (2026-11-27) | match |
| 13 | Physics constants, rack, pockets, cushions | decoded earlier [D] | already used | match (unchanged) |
| 14 | Settings card | Guideline, Split Controls, Cue On The Left + Classic / 3D style [D] | three toggles (shared settings file) | unchanged; 3D style not implemented [I] (shared file, no change requested) |
| 15 | Ball-in-hand area | TriggerPallaBianca circle at (0, -10) with `Segui` following the white ball (velocitaFollow 0) [D] | head-zone circle (0, -10) r 5 | **not changed**: whether the 0/-10 circle is a fixed head zone or the grab area that follows the ball is ambiguous [?]; changing it would change the rules |
| 16 | Ball speed scale | see below | x2 | **not resolved** [?] |
| 17 | Bot | difficulty intervals, extreme lead 5 [D]; betterBotAi / tuning values are remote [?] | unchanged | unchanged |

## [?] Ball-speed scale (not resolved)
The serialized data gives only potenzaLancio 5 per unit of drag, potenzaMassima 20, minimumDragDistance 1,
onBillardDragRatio 0.5, Rigidbody2D mass 10 / linear drag 1 [D]. The conversion in ShootBilliardWhite is native code,
and the max power is overridden by the remote MaxPowerLevel (UpdateMaxPower / GetMaxPowerValue) whose default is in
code. A static native link of the IL2CPP methods was tried with REA (`inspect_il2cpp_metadata` with the arm64
libil2cpp.so) and refused on its native-index capacity limit, so the method body was not read. Physically a 1:1
scale would bring the cue ball to the rack (17.7 units away) at about 2 units/s, too weak for a break, so a factor
> 1 is needed; ours stays **2 x power (max 40 units/s)** [I]. Model and its tests unchanged.

## Not changed / limits
- Rules, physics, saves (`pool.v1.<tier>`, `pool.v1.friend`, `pool.v1.mode`, `pref.pool.*`) unchanged; 9424 model
  assertions pass.
- 3D ball style and RollingBall rotation not implemented (flat look only).

## UI names
Kept: `Reference.Pool`, `Pool.Touch`, `Pool.Back`, `Pool.Restart`, `Pool.Ball.<i>`, `Pool.Cue`, `Pool.Power.*`
(now inactive in classic mode), `Pool.Guide.*`, `Pool.Banner.*`, log lines `ReferencePool ...` (same fields).
Removed: `Pool.Tracker.<p>.<i>`. New: `Pool.HandRing`, `Pool.Border`, `Pool.Cushion*`, `Pool.InputLine`,
`Pool.Power.Frame`, `Pool.Power.Line<i>`, `Pool.Power.Shadow`.

## Mocks (boxes + colours only)
`scratchpad/table2/mocks/3_POOL-original-classic-mock.png`, `3_POOL-ours-classic-mock.png`,
`3_POOL-original-split-mock.png`, `3_POOL-ours-split-mock.png`, `3_POOL-classic-compare.png`, `3_POOL-split-compare.png`.
