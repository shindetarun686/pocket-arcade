# 66_CHESS2 Chess: matching pass (2026-11-30)

Labels: [D] decoded APK data, [O] observed in a recording, [F] GameInfo flag, [I] inferred / independently designed, [?] unknown.
Ours = `Assets/Scripts/PocketArcadeApp.ReferenceChess2.cs` (screen + BoardKit helpers shared with Checkers) and `Assets/Scripts/Chess2RefModels.cs`.
No original sprites, fonts, text strings or code are used. Pieces, board, dots, popups and effects are drawn by our code.

## Evidence used
- Prefab `resources.assets:66_CHESS2` decoded with UnityPy + TypeTreeGenerator (`apk-ui-probes-20261124/dump_trees.py`, with Transizione/ParticleSystem decoding added in a scratch copy). Tree: 157 nodes, every MonoBehaviour named below decoded with exact byte consumption.
- Board mesh `Scacchiera` (path 367): 3 submeshes. Light squares (+-4.0), dark squares (+-4.0), frame (+-4.4). Materials `ScacchieraBianca2` (0.943, 0.862, 0.752) = `#F1DCC0`, `ScacchieraSfondo2` (0.736, 0.594, 0.455) = `#BC9774`, `ScacchieraBordo` `#000000`.
- Sprite metrics: `Chess_King/Queen` 144 px at 160 ppu (0.9 u), `Chess_Pawn` 90 x 124 px at 160 ppu, `Cerchio_128` (sharedassets0 path 67) 128 px at 12.4 ppu (10.32 u).
- The Chess Puzzles recording (`WhatsApp Video 2026-11-24 at 3.24.33 PM.mp4`, spec `UIReview/specs-20261124/81_CHESSPUZZLE.md`). It draws the same `ChessSharedCore` board. Its observations are treated as [O] for the shared core (board look, dots, move and capture behaviour, check effect). They are not observations of this game's own screen.
- Earlier sheet: `UIReview/apk-ui-analysis-20261127/66_CHESS2.md`. Bundle: `analysis-input/reference/rea-seven-rebuild-20261130.json` (structure only).

## Original layout [D]
- Camera `GameScaler`: CameraTargetWidth **8.2**, MaxCameraAspect **0.5**. The camera is centred on the board, because `ChessSharedCore` (4, 4) holds both Board (0, 0) and Camera (0, 0). On a 720 x 1600 screen (aspect 0.45) one square is 720 / 8.2 = **87.8 units**, the board is 702 units wide and sits at the vertical centre. The black frame is 0.4 squares (35 units). At the sides only 0.1 square of it is visible, because the frame runs off the screen. On a 16:9 screen [I: GameScaler widens the view above the max aspect] one square is 78 units.
- Canvas: CanvasScaler 1242 x 2150, match height 1, so every UI offset scales with the screen height.
  - `PowerButtonUndo` at (+370, -842), 218 x 0.7. In 720 units that is 0.172 H right of centre, 0.392 H below centre, and 0.071 H wide (113 units at H 1600).
  - `OfferDrawRed`: a stretched panel at scale 3.49. The caption `Text` (248 x 26) is at -202.6, which is 0.329 H below centre. The button `EndTurnButton_Red` (138.8 x 45) is at -241.6, which is 0.392 H below centre: 0.225 H x 0.073 H (360 x 117 at H 1600), centred horizontally, in GameRed `#D05A4E` (shadow `#C05146`).
  - `OfferDrawBlue`: the same panel turned 180 degrees and mirrored to the top, in GameBlue `#0975A6` / `#066995`.
  - JTransition on both: entry after **0.3 s** over **0.2 s**, opacity 0 to 1 and scale 0.99 to 1, ease-out keys (slopes 2 / 0). Exit: opacity over **0.2 s** (slopes 0 / 0), then disabled. Unscaled time.
- `GameOver` popup: Cover `#04003896` over the full screen. BackgroundGlow `#070707BA` (1765.8 x 422, 262 from the top). Title `Value` (911 x 134, 287 from the top, i.e. 0.134 H). `Exit` button 306.7 x 169.6, 280 from the bottom (0.13 H), `#DE8F6E` with shadow `#D17F5E`. Transizione on enable; its values were not decoded [?].
- ChessSharedCore:
  - Highlight colours: PlayerMoveHighlight `#CF5B4159`, OpponentMoveHighlight `#3E9ACA6E`, HintHighlight (selection) `#FF986E9D`.
  - ValidMove dots `#DBB2759A` and InvalidMove dots `#D9696CC5`, both Cerchio_128 x 0.08 = **0.83 squares**.
  - Piece shadow: a copy of the piece at `#0000003F`, offset +0.1 to the right.
  - Avvertimento_Scacco particle: looping, lifetime 0.5 s, speed 10, size 0.6.
  - allowPreMoves 0, playTremolo 1.
- ControllerChess2: minimumCPUThinkTimeMs 1000; difficulty intervals Easy (0.25, 0.75), Medium (0.75, 1), Hard (1, 1); variation 0.2; differenceOfScoreForExtremeDifficulty 5; numeroPezzi 16/16.

## Gap list

| # | Area | Original | Ours before | Status |
|---|---|---|---|---|
| 1 | Board size/position | GameScaler 8.2 squares across, max aspect 0.5, centred on the screen [D] | 80-unit squares in a 656 frame, top at max(250, H/2-328) | **Fixed**: `BoardKitBoard` uses the GameScaler fit (87.8-unit squares at 720 x 1600, 78 at 16:9), centred; it shrinks only if the frame would reach under the top HUD [I] |
| 2 | Frame | Black, 0.4 squares, square corners, running off the screen sides [D mesh + O puzzle] | Dark brown rounded 8-unit frame with drop shadow | **Fixed** |
| 3 | Square colours | `#F1DCC0` / `#BC9774`, a8 light [D] (recording `#F4DABF` / `#BE9871` [O]) | `#F3E2C7` / `#C08A5B` | **Fixed** |
| 4 | Coordinates | None [O puzzle] | a-h / 1-8 drawn on the squares | **Fixed** (removed) |
| 5 | Move dots | 0.83 squares `#DBB2759A`; captures not marked differently [D + O] | 0.32-square dots, capture rings | **Fixed** |
| 6 | Illegal targets | InvalidMove pool `#D9696CC5` [D] | None (toast only) | **Fixed**: red dots on moves that would leave the King in check, plus a toast when tapped. When the original shows them is [I] |
| 7 | Capture effect | None [O puzzle]; captured piece removed at DelayedCall 0.1 s [D] | Spark burst | **Fixed** (burst removed; 0.1 s removal kept) |
| 8 | Promotion | Punch 1.2x, 0.3 s; no particle [D] | Punch + spark burst | **Fixed** (burst removed) |
| 9 | Check | Avvertimento_Scacco particle; the recording shows "sweat drops" from the king, about 3-4/s, 0.4 s, and about 2 s after mate [D + O] | Red disc under the king + pulse + king shake | **Fixed**: shared `ChessSweat` (as Chess Puzzles) from 0.3 s after the move while in check, and for 2 s after mate. With reduced motion only, a static red disc stays [I] |
| 10 | Undo button | 0.172 H right of centre, 0.392 H below, about 0.071 H wide [D] | x 628, under the board, 92 units | **Fixed** (`BoardKitUndoX/ControlsY/Size`) |
| 11 | Draw-offer panel | Centred caption 0.329 H and GameRed button 0.392 H below centre; blue copy turned to the top; 0.3 s + 0.2 s fade-in, 0.2 s fade-out [D] | Left-aligned cream button under the board, instant show/hide | **Fixed** (`BoardKitSeatPanel`, `BoardKitFade`). Caption keeps a soft dark pill for contrast [I] |
| 12 | Game over | GameOver popup: cover, top glow + title, coral bottom button [D] | Dark banner over the board centre, result screen after 1.4 s | **Fixed** (`BoardKitGameOver`): popup after 0.35 s, "Continue" opens the shared result, which also follows by itself after 3 s [I]. Fade 0.25 s [I] |
| 13 | Piece size/shadow | 0.9 squares, shadow to the right [D]; thick outline, charcoal fill [O] | 0.9 squares, `ChessPieceGraphic` (outline + lower-right shadow) | Match (unchanged) |
| 14 | Selection, last move | HintHighlight square colour, no lift; player/opponent colours [D + O] | Same | Match |
| 15 | Slide | Muovi 0.3 s [D]; ease-out by eye [O] | 0.3 s quad ease-out | Match |
| 16 | Bot think | ≥ 1000 ms [D]; puzzle reply 1.42 s after landing [O, other game] | ≥ 1 s from turn start (about 1.55 s after landing) | Match |
| 17 | Bot search time | Native multithreaded engine | Synchronous search, up to 90 k nodes (Extra Hard about 120 ms on desktop .NET, slower in WebGL) | **Fixed**: `Chess2RefGame.TimeBudgetMs` caps one search at 450 ms on screen (0 = off in tests/MotionInstant) [I] |
| 18 | Page colour per turn, Your-turn arc, thinking pill, score bar, friend HUD | Shell/Colore [D] | Shared versus shell | Unchanged (shared files) |
| 19 | Entry | [?] (the puzzle shows the board first and the pieces 0.62 s later, but that is a puzzle flow) | Neutral page 0.45 s, then the first turn | Not changed: no evidence for this game |
| 20 | Haptics (`playTremolo`) | Vibration on moves [D field, I meaning] | None | Not done (no haptics API in the web build) |

## Per-tier bot mapping
- Resolved as far as the static data goes:
  - Easy, Medium and Hard draw a strength from (0.25-0.75), (0.75-1) and (1-1) with +-20 % variation [D].
  - Extra Hard is an AB-gated fourth tier that draws the search depth from {1: 12.5 %, 2: 12.5 %, 3: 75 %} [D].
  - Our model already uses exactly these values (`IntervalMin/Max`, `RandomVariation`, `ExtraHardDepthWeights`).
- **Not resolvable from serialized data**: how the old engine (`ChessEngine.ChooseCPUMove(difficultyCalculatedInverse)`, IDAS with maxDepth 255) turns the 0..1 value into depth or time. It is native IL2CPP code, so it is kept as [?]. Our mapping stays [I]: depth 1/2/3 by strength, blunder chance (1 - s) x 0.7 on Easy/Medium, Extra Hard = weighted depth + 1 with quiescence.

## UI/UX Pro Max recommendations applied
- `color-not-only`: legal dots and red "not allowed" dots differ in colour, and a tapped blocked move also gets a toast.
- `touch-target-size`: Undo is at least 88 units and the draw button at least 84 units tall.
- `reduced-motion` (search "reduced motion animation disable", High): drops, fades and punches are skipped under MotionInstant, which keeps a static check disc instead.
- `excessive-motion`: capture and promotion particles removed, so only the moving piece animates.
- `exit-faster-than-enter`: panel fades are 0.3 + 0.2 s in and 0.2 s out.
- `primary-action`: one centred button per seat.
- `color-contrast`: a dark pill sits behind the white caption on the coral/blue pages, and the white labels on `#D05A4E` / `#0975A6` meet about 4:1 / 5:1 for large bold text.

## Mocks (boxes only, no original pixels)
`C:\Users\shind\AppData\Local\Temp\claude\37bce292059663ab\9f3dfe6f-ec08-446b-bb38-d6bfdbde9a6e\scratchpad\chessmatch\mocks\66_CHESS2-compare.png` (original | ours after | ours before, 720 x 1600) and `...\mocks\66_CHESS2-gameover-compare.png`. Generator: `...\chessmatch\mock.py`.

## Unknown
- [?] GameOver/Transizione durations and the Exit target.
- [?] Native engine strength mapping and the bot's draw-offer answer.
- [?] When InvalidMove dots are shown in the original.
- [?] The "tremolo" meaning.
- [?] The exact text colour and size of the captions (TMP text was not serialized).
