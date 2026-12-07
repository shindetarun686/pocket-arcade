# 87_BACKGAMMON — Backgammon: APK gameplay evidence and Pocket Arcade screen (2026-11-27)

Static evidence only (UnityPy + il2cpp type trees, scratchpad `apk-dice\trees\`; IL2CPP metadata names). The game was not run. Labels: **[D]** direct, **[F]** GameInfo flag, **[I]** inferred or our design, **[?]** unknown. Nothing original was copied. Board, checkers, dice, effects and text are our own; the APK guides gameplay only.

Implementation: `Assets/Scripts/PocketArcadeApp.ReferenceBackgammon.cs` (`ShowReferenceBackgammon`, page `Reference.Backgammon`), `Assets/Scripts/BackgammonRefModels.cs` (C# 5), `Tests/Test-BackgammonRefModels.ps1`, shared `PocketArcadeApp.ReferenceDiceKit.cs`. Save `backgammon.v1.<tier>`, mode `backgammon.v1.mode`.

## Source objects
- Prefab `87_BACKGAMMON` (564 nodes): `BackgammonController`, `BackgammonInput`, `BackgammonAudio`, `BackgammonCPU`, `BackgammonBoard` (24 `BackgammonPilon`s, `BackgammonBoardCenter`, two `BackgammonBoardSlot` bear-off trays with 15 slots each, red/blue piece prefabs), `BackgammonDices` (two `BackgammonDiceThrower`s, `BackgammonDiceIndicator` with 1x-4x bonus dice for doubles, 4 used-dice slots per colour), `BackgammonButtons` (ROLL / undo / COMPLETE per colour; BLUE's container is anchored to the top).
- Prefab `Dice` (`BackgammonDice`), `87_BACKGAMMON_TUTORIAL` (11 pages). No `_SETTINGS` prefab.
- GameInfo sharedassets1 path_id 256; gameIcon Sprite path_id 109 (not imported).

## GameInfo [F]
`title=BACKGAMMON`, `isTwoPlayer=1`, `canPlayVsHuman=1`, `hasMinigameSettings=0` (no gear), `hasTutorial=1`, `tutorialNumPages=11`, `gameColor=#325873`, `pvpScorePosition=2`, `pvpExitPosition=0`. Launcher position: **23 of 71**.

## Tiers: 3
- [D] `difficultyInvervalEasy (0.35, 0.65)`, `Medium (0.65, 0.9)`, `Hard (0.9, 1.0)`, variation 0.2. `BackgammonCPU` stores per-move play data (protected origin / destination, pieces removed, uses both dice, board-clear difference). Its formula is [?].
- [I] Our bot lists every full sequence for the roll (distinct end positions), scores each (pip difference, hits, made points / home points / primes, blot exposure, bear-off), and plays the best one with probability = strength (interval value ±20 %), otherwise a random sequence.

## Rules
| Rule | Evidence |
|---|---|
| 15 pieces each, two dice, move 1 or 2 pieces by the dice | [D] description, tutorial 1/2/4/4b |
| Doubles: each die is played twice (4 moves) | [D] tutorial 10; dice indicator 1x-4x |
| Hit a single opponent piece to the centre | [D] tutorial 5, `_pieceRemovedToCenter` sound |
| Centre pieces re-enter in the opponent's home quadrant before anything else moves | [D] tutorial 6; message "no free slot ..." |
| No landing on 2+ opponent pieces; no move = turn lost | [D] tutorial 7/7b |
| Bear off once every piece is home: exact die, or a higher die when no piece sits higher; otherwise higher pieces must move | [D] tutorial 8/8b/11/12 |
| Undo moves this turn, then COMPLETE to end the turn | [D] tutorial 3, buttons |
| No doubling cube, no gammon or match scoring | [D] absent from the prefab, strings and metadata names (absence of evidence) |
| Standard opening position (2/5/3/5) | [I] |
| Must use as many dice as possible; with only one of two usable, the larger | [I] standard rule (APK [?]) |
| Opener: RED (you) first, then it alternates per game | [I] |

## Timings / motion
[D] `BackgammonDice._rollDuration (0.5, 0.7)` with `_movementCurve` (-0.004, 0.129) (0.716, 0.936) (1, 1): ours draws a duration in 0.5-0.7 s per die and moves along that curve. `_throwForce 20` and `_rollForce 50` are physics forces [?]. The die star colours #FF5F57 / #03C2EF are for reference only; we use our own palette. [I] Checker flight 0.28 s with a hop, a hit checker flies to the bar in 0.32 s, bot steps 0.27 s apart plus the flight, bot COMPLETE after 0.45 s.

## Screen (our design)
A portrait board: wood frame, cream face, 24 alternating coral / slate triangles in two columns, with the centre bar across the middle. RED's home is bottom-left, BLUE's bottom-right, and the bear-off trays sit under the board. The dice land on the bar (a ×N badge shows doubles left). Selectable points glow green; picking a point shows its targets with a small die tag; a piece with one target moves on the first tap [I]. Controls: ROLL / DONE pill and an undo icon. In friend mode BLUE's controls are at the top, turned 180°. Shared shell: Back, Restart confirm, `VersusScoreBar` (pieces borne off), `VersusFriendHud`, `VersusBotThinking`, `VersusRoundEnd`.

## Test hooks
Page `Reference.Backgammon`; `Backgammon.Back`, `.Restart`, `.Roll` / `.Complete` / `.Undo` (vs bot; `.Red` / `.Blue` suffix in friend mode), `Backgammon.Point.<1..24>` (absolute points, RED numbering), `Backgammon.Bar`, `Backgammon.Off` / `Backgammon.Off.Blue`. Field `_backgammonRef` (`LegalSteps()`, `SelectableFrom()`, `Absolute/Relative`). Seed 87 under MotionInstant. Click path: `Backgammon.Roll` → step `s = _backgammonRef.LegalSteps()[0]`; click `Backgammon.Point.<Absolute(0, s.From)>` (or `Backgammon.Bar`), then, if it did not move at once, `Backgammon.Point.<Absolute(0, s.To)>` (or `Backgammon.Off`); repeat, then `Backgammon.Complete`. Log lines: `ReferenceBackgammon enter|turn|roll|select|step|undo|complete|bot plan|end ...` with `mode tier turn phase dice left bar off pips moves points`.

## Unknown [?]
The CPU scoring formula, physics dice behaviour, who opens, exact tray / indicator animation timings, gammons, runtime look.
