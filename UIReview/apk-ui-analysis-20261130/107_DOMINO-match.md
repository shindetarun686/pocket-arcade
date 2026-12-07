# 107_DOMINO (Dominoes) - match pass (2026-11-30, table agent)

Labels: [D] decoded serialized data, [F] GameInfo flag, [I] inferred / our design, [?] unknown.
No recording of Dominoes exists; nothing here is runtime-verified against the original.
No original sprites, fonts, textures or strings are used; all art is procedural and the wording is ours.

## Sources (re-decoded this pass)
- `resources.assets:107_DOMINO` (2404 nodes) and `107_DOMINO_TUTORIAL` (2104) with
  `apk-ui-probes-20261124/dump_trees.py` (and a deeper copy for curves), plus a world-transform /
  SpriteRenderer-size / Camera pass (`scratchpad/table2/xf.py`, output `xf.json`).
- Camera: orthographic 11.5, GameScaler CameraTargetWidth 11.5, background #3B343D [D].
  Visible area for a 1170 x 2532 screen: 10.63 x 23 units -> our K = min(720 / 10.63, H / 23) px per unit.

## Gap list (original [D] vs ours before -> now)

| # | Item | Original | Ours before | Status |
|---|------|----------|-------------|--------|
| 1 | Background | dark plum #3B343D + soft warm glow (Alone sprite #FFEC88 @ 13 %, 13.1 units) [D] | green felt table + inset field | **fixed** |
| 2 | Player areas | bot: blue band #00C2F0 at top with dark lip #244257; you: red band #FF5F57 at bottom with lip #59201E; band edge 7.70 units from centre, lip 0.18, faint shadow [D] | none | **fixed** |
| 3 | Hand pieces | both hands 1.24 x 2.48 units, 1.5 apart, centred 7.85 units from centre; bot hand face down (revealHands 0) [D] | your tiles 74 px, bot tiles 30 px | **fixed** (84 x 168 px at K 67.7; squeezed when > 7). Bot hand kept below our header (y >= 212 + half tile) [I] |
| 4 | Piece art | black outline, cream #FEEECF, inner #FFEFCF / #F1DEBB bevel, divider #23232C 80 % x 5.5 %, pips 21 % of width [D]; face-down = plain cream [I from HideElement / BackgroundColorOnRotation] | ivory with grey edge, back colour blue | **fixed** (own drawing) |
| 5 | HUD | own GameScoresWithGoal (hideScoreFromTop [F]): red / blue score plates, GOAL box #16273A in the middle, difficulty tab on top [D] | shared VS bar + separate "GOAL - ROUND" pill | **fixed** (own bar with names + goal box; round number moved to the round card only, as in the original) |
| 6 | Board fit | BoardSizeReference (width - 350) x 1080 of the 1170 canvas; pieces start at hand size [D] | 660 px wide box, max 52 px unit | **fixed** (505 x <=665 px box, max unit = hand piece) |
| 7 | Placeholders | gold rounded square #FFBF2F @ 60 %, ~1 piece wide, white total @ 56 % [D] | tile-shaped outline with label | **fixed** (gold squares; white outline marks a scoring spot [I]) |
| 8 | Control | drag the piece to a placeholder, drop within 1.5 units (touchPlaceholderMaxDistance) [D] | tap tile, tap spot | **fixed**: drag added; tap kept as the single-pointer alternative [I] |
| 9 | Unplayable pieces | DarkenRenderer #0000007D [D] | 38 % dim | **fixed** (49 %) |
| 10 | Deal | introAnimation 1 + distribution sound [D] | none | **fixed**: pieces fly from the middle, 0.05 s stagger, 0.3 s, piece curve [I timing] |
| 11 | Draw pile | DrawingBoardGood board off-screen (x -30) at rest, slides in 2.3 x 0.7 units toward the drawer; brown board (outline #3F1B10, face #925441, title #B16A4E) [D] | always-visible row of 9 backs + label | **fixed**: slides in only while drawing; small count chip kept [I] |
| 12 | Draw timing | playerBoneyardDelay 0.5, botBoneyardDelay 0 [D] | 0.5 / 0.22 | **fixed** (bot: flight time only, 0.3 s) |
| 13 | Bot move | pieceFlyToBoardHold 0.5 [D] | 0.7 s think then fly | **fixed**: 0.35 s think [I], piece shown lifted 0.5 s, then flies |
| 14 | Flight | pieceMoveCurve Hermite, extraMoveDuration 0.25 [D] | same | match (0.4 s flight [I]) |
| 15 | Points text | FlyingPoints: plain text, red #FF5E57 / blue #00C2F0, rises 1.9 units in 0.55 s, no plate [D] | dark plate, rise 1.9 board units | **fixed** (no plate, 1.9 world units) |
| 16 | Goal effect | 6 gold particles, speed 40-50 clamped to 1, life 0.5-1, size 2-3 x 0.13, gravity 0.1 [D] | particles thrown 260-380 px/s with gravity | **fixed** (slow twinkles near the spot) |
| 17 | Shake | uniform camera shake, one-shot 0.5 x (0.3, 0.3) over 0.15 s [D] | board only, 6 px | **fixed** (whole table layer, 0.15 units) |
| 18 | Pass / stuck signs | SkipTurnSign / NoPlacableDominosLeftSign: black 70 % rounded panel 800 x 400 ref px, centred [D] | bottom toast | **fixed** (centred sign, our wording; pop/fade timings [I]) |
| 19 | Round end | delayBetweenFxAtEnd 0.15, delayBeforeTotalGameEnd 0.5, pieceCountSound [D] | card at once | **fixed**: bot hand shown, left pieces counted 0.15 s apart with flying points, 0.5 s, card |
| 20 | Round card | cover #000000DB; slate card #415871 with difficulty badge, title, lines #526984, note, Player / Round / Total header, peach rows #FDE6D6 with gold / silver coin medals, Restart + wide green Next [D]; totals count up (numberIncreaseCurve ease-out) [D] | cream card, 4 columns (Hand), one button | **fixed** (3 columns; hand bonus as a caption under Round [I]; our own badge disc instead of the difficulty face; count-up 0.6 s [I]) |
| 21 | Turn indicator | usesSmallerYourTurnIndicators [F] (shape not decoded [?]) | pills at y 362 / H-372 | partly: pill moved into your band / top of the board; exact shell indicator not reproduced [?] |
| 22 | Target score | see below | 150 | **resolved** [D]: 150 default |
| 23 | Bot strategy | IDominoAI family: Random, AimForMultipleOf5, ...DoubleFirst, ...HighSecond, ...OrderByBranchCount, ...AndAttack, ...WithBoneyard [D names]; mapping to tiers native [?] | best-heuristic with probability d | not changed (our heuristic already covers multiple-of-5, doubles, branch options and the rival's reply) |

## Resolved [?] - target score
`107_DOMINO_TUTORIAL`, Scene01/GameScoresWithGoal: `DominoTutorialABBasedEnabler` on the Goal and red score
switches between **GoalScore150 / 200 / 250 / 300** (and TotalFinalRedValue / 200 / 250 / 300). In the prefab the
150 objects are active and the others inactive [D]. The "100" seen before is only the placeholder text of the round
popup's note TMP (`targetScoreText`, rewritten at runtime). So the A/B set is 150 / 200 / 250 / 300 with 150 as the
shipped default; 100 is not a variant. Ours stays **150** (no rule or save change). Which variant a live install gets
remains [?] (remote A/B).

## Not changed / limits
- Board geometry (legs [2,3,2,3] / [8,7,8,7]) and rules unchanged; model tests unchanged (5756 assertions pass).
- Transizione timings (pile slide, sign pop) are not decoded (the dumper skips that component) -> ours [I].
- Difficulty face character on the card is original art -> replaced by a plain tier-coloured disc with the tier name.
- Save key `domino.v1.<tier>` and format unchanged.

## UI names
Kept: `Reference.Domino`, `Domino.Back`, `Domino.Restart`, `Domino.Hand.<i>`, `Domino.Slot.<b>`, `Domino.NextRound`,
`Domino.Continue`, `Domino.Goal`, `Domino.Boneyard`, `Domino.RoundCard.*`, log line `ReferenceDomino ...` (same fields).
New: `Domino.World`, `Domino.Band.*`, `Domino.ScorePlate.<p>`, `Domino.GoalBox`, `Domino.YardPanel`, `Domino.YardChip`,
`Domino.Sign`, `Domino.RoundCard.Restart`, log lines `ReferenceDomino sign=...` and `ReferenceDomino pile=open player=...`.

## Mocks (boxes + colours only)
`scratchpad/table2/mocks/107_DOMINO-original-mock.png`, `107_DOMINO-ours-mock.png`, `107_DOMINO-compare.png`.
