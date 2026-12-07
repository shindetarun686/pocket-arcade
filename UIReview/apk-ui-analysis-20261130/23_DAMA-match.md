# 23_DAMA Checkers: matching pass (2026-11-30)

Labels: [D] decoded APK data, [O] observed in a recording, [F] GameInfo flag, [I] inferred / independently designed, [?] unknown.
Ours = `Assets/Scripts/PocketArcadeApp.ReferenceCheckers.cs`, which uses the BoardKit helpers in `PocketArcadeApp.ReferenceChess2.cs`. The model is `Assets/Scripts/CheckersRefModels.cs` (unchanged).
No recording of this game exists. No original sprites, fonts, text strings or code are used.

## Evidence used
- Prefab `resources.assets:23_DAMA` (207 nodes) and `23_DAMA_SETTINGS` (18 nodes), decoded with UnityPy + TypeTreeGenerator.
- `ControllerDama` itself does not decode with the current schema (EOF). Its values come from the earlier raw decode in `UIReview/apk-ui-analysis-20261127/23_DAMA.md`.
- Board mesh/materials: the same `Scacchiera` mesh and materials as Chess. Light `#F1DCC0`, dark `#BC9774`, black frame 0.4 squares [D].
- Sprite metrics:
  - `Snake_Corpo` (resources path 5979): 256 px at 100 ppu.
  - `Cerchio_128` (sharedassets0 path 67) and `Cerchio_128_Bucato`: 12.4 ppu.
  - `BordoCircle`: 278 px at 100 ppu.
  - `BeyBlade`: 590 x 580 px at 100 ppu.
  - `Scacchi_Regina`: 137 x 147 px at 200 ppu.

## Original layout [D]
- Board and camera:
  - Camera `GameScaler`: CameraTargetWidth **8.5**, MaxCameraAspect **0.6**. The camera is centred on the board (`Centro` (4, 4)). A square is 720 / 8.5 = **84.7 units** on 9:16 and 9:20 screens. The frame runs off the screen sides (0.25 square visible).
  - `Ombra` board shadow: Quad x (57.12, 56.02), which is 9.14 x 8.96 squares, at (+0.17, -0.08), `#00000021`.
- Pieces (`PezzoDama`):
  - `SpritePezzo` Snake_Corpo x 0.3 gives a disc of **0.768 squares**. Colours: coloreRosso `#FFFFFF`, coloreBlu `#424952`.
  - `Ombra`: Cerchio_128_Bucato x 0.25 (same size as the piece) at (+0.078, -0.09) squares, `#00000026`.
  - `Ring`: BordoCircle x 0.81, which is 0.675 squares, at (-0.033, +0.033), `#0000000B`. It is inactive in the prefab.
  - `Corona` (King marker): the Scacchi_Regina sprite x (1.46, 1.2), about 0.30 x 0.26 squares, **black**.
  - `Selettore` ("must capture"): the BeyBlade sprite x 0.6 = **1.06 squares**, black. It has `Rotazione` z -1.5, linear, looping, unscaled time, and a `SelettoreShadow` at (+0.097, -0.09) squares, `#0000001B`, that spins the same way.
- `Evidenziatore` move dots: Cerchio_128 x 0.08 = **0.83 squares**, `#DBB2759A`.
- The prefab has **no** move highlight object and **no** ParticleSystem (no capture or promotion particles), apart from the Undo button's power-increase effect.
- Canvas (CanvasScaler 800 x 600, match 0.94; scale s = (W/800)^0.06 x (H/600)^0.94, so s = 2.50 at 720 x 1600):
  - `EndTurnRed` / `OfferDrawRed`: caption `Text` 248 x 26 at -211 (0.33 H below centre); `EndTurnButton_Red` 138.8 x 45 at -250 (**0.39 H** below centre, 347 x 112 at H 1600), GameRed.
  - The Blue copies are turned 180 degrees and mirrored, in GameBlue.
  - JTransition: as Chess (entry 0.3 s delay + 0.2 s ease-out with scale 0.99 to 1; exit 0.2 s).
  - `PowerButtonUndo` at (+108.5, -250), scale 0.2 (x 631, about 109 units at H 1600).
- No GameOver popup in this prefab [D absence].
- Settings: `DamaSettingsUI` with one card ("Choose the rule", one toggle). The toggle colours are On `#E5BFD2` / `#AD71B2` / `#935B98` and Off `#D2D2D2` / `#606060`. It belongs to the shared settings card (ReferenceGameSettings, not edited here).

## Gap list

| # | Area | Original | Ours before | Status |
|---|---|---|---|---|
| 1 | Board size/position | 8.5 squares across, max aspect 0.6, centred [D] | 80-unit squares, top max(250, H/2-328) | **Fixed** (`BoardKitBoard`, 84.7-unit squares) |
| 2 | Frame and board colours | Black 0.4-square frame; `#F1DCC0` / `#BC9774`; Ombra shadow [D] | Plum rounded frame; `#F4E4D0` / `#9C6B61` | **Fixed** |
| 3 | Coordinates | None in the prefab [D absence] | a-h / 1-8 | **Fixed** (removed) |
| 4 | Piece look | Flat disc 0.768 squares, offset shadow 15 %, faint 4 % ring [D] | 0.82 squares with a rim, an inner ring and a core | **Fixed** (flat disc + shadow + faint ring) |
| 5 | King marker | Black crown about 0.30 x 0.26 squares [D] | Gold crown 0.49 squares | **Fixed**: our own black three-point crown. On dark pieces it gets a light outline (`#B0B8C2`) for 3:1 non-text contrast [I] |
| 6 | Must-capture marker | Black spinning blade ring 1.06 squares with an offset shadow; Rotazione z -1.5 [D] | Ten gold dots spinning at 90 deg/s | **Fixed**: own blade-ring drawing (`CheckersBladeGraphic`), black + 11 % shadow, spinning clockwise at 540 deg/s. Reading -1.5 as turns per second is [I] |
| 7 | Move dots | 0.83 squares `#DBB2759A` [D] | 0.34 squares | **Fixed** |
| 8 | Last-move highlight | None [D absence] | White 16 % squares | **Fixed** (removed) |
| 9 | Capture/promotion FX | No particle systems [D absence]; Corona shown on promotion [D] | Spark bursts; whole-piece punch | **Fixed**: no bursts; the crown pops in (1.25x, 0.3 s) [I values; Transizione not decoded] |
| 10 | Undo | 0.39 H below centre, about 0.17 H right, about 0.07 H wide [D] | x 628 under the board, 92 units | **Fixed** (shared BoardKit placement; within 4 % of the Dama canvas numbers) |
| 11 | End-turn / draw panels | Centred caption + GameRed/GameBlue button 0.33 / 0.39 H from centre, fades [D] | Left-aligned, green End turn / cream draw, instant | **Fixed** (`BoardKitSeatPanel` + `BoardKitFade`) |
| 12 | Game over | No popup in the prefab, so the shared flow [D] | Banner over the board for blocked/draw, result after 0.7/1.4 s | **Fixed** in part: a win by capture goes straight to the result (0.7 s). Blocked games and draws show the BoardKit reason popup (Chess layout) first [I], because the reason is otherwise invisible |
| 13 | Timings | Muovi 0.4 s, chain gap 0.8 s, StartTurn 1 s [D] | Same | Match |
| 14 | Slide curve | Muovi with SetCurvaAnimazione [D]; curve keys not serialized [?] | Smoothstep + small hop | Unchanged [I] |
| 15 | Selected piece | [?] (no selection sprite in the prefab) | Piece scaled 1.1x | Unchanged [I] |
| 16 | Rule chip under the board | Not in the original | "Captures are compulsory/optional" chip | Kept [I] (UI/UX: visible state of the setting that changes the rules) |

## Per-tier bot mapping
- Resolved [D]:
  - Easy, Medium and Hard intervals are (0.5, 0.5), (0.75, 0.75) and (1, 1), with variation 0.2.
  - `MaybeDoCleverMove` uses the engine move with chance **0 / 0.5 / 0.925** at the default AB values.
  - There are three tiers (no Extra Hard reference).
  - `CheckersRefGame.CleverChance` already uses these values.
- Not resolvable from serialized data [?]:
  - the native engine's search depth (ours is 2/4/6 [I]);
  - the fallback "non-clever" move (ours: random, avoiding an immediate give-away [I]).

## UI/UX Pro Max recommendations applied
- `color-not-only`: the must-capture marker is a moving shape, not a tint.
- Non-text contrast 3:1 (search "non-text contrast icon state"): the crown on dark pieces gets a light outline.
- `reduced-motion`: no spin, fades or pops under MotionInstant.
- `touch-target-size`: buttons are at least 84 units tall and the squares are 84.7 units.
- `excessive-motion`: particles removed, only the moving piece and the marker animate.
- `primary-action`: one centred button per seat.
- `state-clarity`: a visible rule chip.

## Mocks (boxes only, no original pixels)
`C:\Users\shind\AppData\Local\Temp\claude\37bce292059663ab\9f3dfe6f-ec08-446b-bb38-d6bfdbde9a6e\scratchpad\chessmatch\mocks\23_DAMA-compare.png` (original | ours after | ours before, 720 x 1600). Generator: `...\chessmatch\mock.py`.

## Unknown
- [?] `ControllerDama` serialized values beyond the earlier raw decode, such as `canContinueMoveAfterPromotion`.
- [?] Whether men may capture Kings.
- [?] Transizione values for the pieces and the crown.
- [?] The slide curve keys.
- [?] The Rotazione unit.
- [?] Who opens the first game.
