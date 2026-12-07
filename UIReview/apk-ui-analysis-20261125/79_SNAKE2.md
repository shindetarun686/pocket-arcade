# 79_SNAKE2 — Snake: original evidence and rebuild notes (2026-11-25)

Static, read-only decode of `analysis-input/reference/resources/data.unity3d` with the existing probe `dump_trees.py` (UnityPy + il2cpp type trees) plus two small read-only probes (sprite pixels-per-unit, transform rotations, prefab roots), `catalog-gameinfo-config.json`, `cams.json` and the decoded poster `analysis-input/reference/resources/original-posters-20261125b/79_SNAKE2.png`. Raw dumps: `%TEMP%/claude/.../scratchpad/apk-b3-snake/trees/` (`resources.assets__79_SNAKE2.json`, `SnakeSegment.json`, `SnakeTail.json`, `CrashEffect.json`, `EatEffect.json`), outline `apk-b3-snake/outline.txt`, proportion mock `apk-b3-snake/mock_design.png`. **No recording exists for this game.** No original code was decompiled or copied. No original sprite was imported (all pieces are drawn with our own disc/pill/teardrop graphics).

Labels: **[D]** direct serialized value, **[F]** GameInfo flag, **[M]** il2cpp metadata name only, **[P]** poster image, **[I]** inferred, **[?]** unknown, **[Des]** our own design.

## GameInfo [F]

`title=Snake`, `gameColor=#FFC578`, `isLevelBased=0`, `hasSinglePlayerScoreWithHighScore=1`, `hasTutorial=0` (no tutorial pages, no "?" button), `hasMinigameSettings=0`, `soloModeUsesDifficulty=1`, `isTwoPlayer=0`, `forceShowPlayAgainInGameOver=0`, `closeNeedsConfirmation=0`. Description (setup screen): "Eat food, while avoiding walls and your own tail. Swipe left / right / up / down to change direction. Keep your finger down between swipes for faster swiping!"

→ Score + ALL TIME header, no level label, score Game Over card, no level-complete transition, no How-to-play pages.

## Prefab `79_SNAKE2` (108 nodes) [D]

| Item | Value |
|---|---|
| Camera | clear colour `#00C2F0`, orthographic size 17 (scene); `GameScaler` CameraTargetWidth 17, MaxCameraAspect 0.5 |
| Dark mode | `Background_DarkMode` image `#242424`; `Cover_DarkMode` `#151618`; lines `#4646461B`; walls `#16324C` → `#0E0F11` (`spriteColorAdjustments`) |
| Arena | `Cerchio_128` sliced, `#FFEAB0` (dark cover `#151618`) |
| Stripes | `Square` sprites (PPU 4 → 1 unit thick) `#FFC57838`: 12 horizontal (y = ±1…±11, 17 long) and 8 vertical (x = ±1…±7, 25 long) → every other row/column of a 17 × 25 grid of 1-unit cells |
| Walls | `WallTop/Bottom/Left/Right` `Square` `#16324C`, 1 unit thick (default ±11 / ±19 around `GridArea` 21 × 37, moved at runtime [I]) |
| `SnakeGame` | `initialSize` 4, `direction` (1, 0), `smootheningAmount` 0.65, `nSquaresAdjX/Y` 0 / −1 |
| `easySettings` | movesPerSecond **5**, nSquaresAdj (−4, −7), avoidFoodOnEdgesProb **0.8**, numFood **3**, cameraSize 18, sizeIncreasePerEat **2** |
| `mediumSettings` | movesPerSecond **7.5**, nSquaresAdj (−3, −6), avoidFoodOnEdgesProb **0.4**, numFood **2**, cameraSize 20, sizeIncreasePerEat **2** |
| `hardSettings` | movesPerSecond **10**, nSquaresAdj (−3, −6), avoidFoodOnEdgesProb **0**, numFood **2**, cameraSize 20, sizeIncreasePerEat **2** |
| Shared difficulty base | intervals easy 0.1–0.4, medium 0.5–0.75, hard 0.75–1.0 (use not established) |
| `SwipeDetector` | swipeType 2, `swipeDistanceThreshold` 40, `swipeTimeThreshold` 0.3, `detectSwipeOnlyAfterRelease` 0, `requireFingerUpBetweenSwipes` 0, `increaseThresholdAsNotTouchUpAmount` 1.25 within `timeSinceLastBelowWhichToIncreaseMinDistThreshold` 0.17, `tapControlsAlwaysLeadToChangeInDirection` 1, `handleMultipleFingers` 1 |
| Sounds | eat `Chomp`, die `die`, turn `ZampaPinguino` (pitch 1.5, volume 0.35), `soundAscenderTimeThreshold` 1600 |
| Effects | `eatEffect` → `EatEffect` (particle systems `Stars`, `AppleParts`); `crashEffect` → `CrashEffect` (`Hit`, `Hit/Particle` active; `Stars (1)`, `Dull` inactive). Particle module values not decoded [?] |
| No on-screen buttons | the prefab has no direction buttons; control is swipe/tap only |

Sprite sizes: `Cerchio_128` PPU 12.4 (10.32 units), `Square` PPU 4, `Apple` 187 × 201 PPU 100.

### Snake pieces (sizes in cells; 1 cell = 1 unit) [D]

| Piece | Serialized | Cells |
|---|---|---|
| Body segment (`SnakeSegment`, scale 0.75) | rim `#498251` ×0.15, fill `#32B744` ×0.12, three light dots `#76CA3E` ×0.02 at x 0, ±0.35 (rotated 90°), shadow `#0000002D` ×0.17 (`ShadowPositioner`) | rim 1.16, fill 0.93, shadow 1.32 |
| Head (`SnakeHead`, scale 0.75) | rim `#3D994A` ×0.16, fill `#76CA3E` ×0.12, nostrils `#498251` at (±0.39, 0.51), eyes at (−0.5 / 0.52, −0.8): black ×0.11, white frame ×0.72, pupil ×0.37 offset (−0.18, 2.64), eye shadow `#0000003D`; tongue (`Pendolo` 30° + `Muovi`) **inactive** | rim 1.24, fill 0.93, eyes 0.85 at the back, pupils looking forward |
| Tail (`SnakeTail`) | `SpriteShape` Shadow/Frame/Shape teardrop (points from y −0.70 to 1.49 × 0.8), deco dot `#76CA3E`; SpriteShape colours not decoded [?] | 1.16 wide, round end ~0.75 toward the body, point 0.42 beyond the cell centre |
| Food (scale 0.8) | `Apple` sprite (white) + circles rim `#95413D` ×0.16, fill `#FF5F57` ×0.13, green drop `GocciaSudore` `#76CA3E` ×1.02, shadow `#0000002D` ×0.15; ring/crown children inactive | rim 1.32, fill 1.07 |

Poster [P] (624 × 800 crop, ~59 px per cell): cream `#FFE9AF`, stripe `#FFE1A3`, crossing `#FFDB9A`; segment rim `#488250`, fill `#33B744`, deco `#76C93D` as a long pill along the travel direction with two short parallel dashes; corner segments rotate 45°; head light green with dark rim, two googly eyes (white ≈ `#F7EFD6`) at the back overlapping the next segment, pupils toward the front, two dark nostrils at the front; pointed tail cone; food red disc with dark-red rim and a black drop with a green centre (the `Apple` sprite outline is not visible); soft shadows up-left of every piece.

## What the rebuild uses

| Aspect | Rebuild | Label |
|---|---|---|
| Speeds per tier | 5 / 7.5 / 10 moves per second, constant | D (constancy I) |
| Food on board | 3 / 2 / 2 | D |
| Growth per food | +2 segments (one per following step) | D value, I timing |
| Start | length 4, heading right, centre of the grid | D length/direction, I position |
| Edge avoidance for food | probability 0.8 / 0.4 / 0 | D value, I behaviour |
| Grid | Easy 14 × 21, Medium/Hard 17 × 25 (17 × 25 = the authored stripe grid; Easy scaled by cameraSize 18 / 20 and its nSquaresAdj) | I |
| Score | +1 per food; best per tier (`best.79_SNAKE2.score.<tier>`) and overall (`best.79_SNAKE2.score`, launcher) | I |
| Colours (page, walls, arena, stripes, snake, food, dark mode) | as serialized | D |
| Piece sizes and positions | as serialized / poster | D / P |
| Smooth movement | linear interpolation between grid steps; corner segments turn halfway | I (`smootheningAmount` 0.65 exists, formula unknown) |
| Swipes | 40 px (scaled to a 1080-px-wide screen), 0.3 s window, no finger-up needed, ×1.25 threshold within 0.17 s | D values, I behaviour |
| Taps | always turn at right angles toward the side of the tap relative to the head | D flag, I mapping |
| Turn queue | up to 3 queued turns; reverse/same ignored | M (`queued inputs`), I limit |
| Crashes | walls and own body; the moving tail cell is free | I |
| Eat effect | red/dark-red apple parts + white/yellow stars, head chomp pulse, food removed half a step later | D names, Des details |
| Crash effect | white hit flash, dust, board shake, then Game Over after 1.1 s | D names, Des details |
| Sounds | turn → Tap, eat → Pop, die → Bad, card → Lose | I mapping to our clips |
| Game over | shared score card (`NumbersGameOver`: Game Over / Mode / Score / ALL TIME / Home / PLAY AGAIN) | F (score game) / Des |
| Start hint | "Swipe to move" plate + `Mano` hand until the first input | Des (original has no tutorial) |
| Keyboard | arrows / WASD | Des (WebGL) |
| Tongue | not shown (inactive in the prefab) | D |
| Revive | none (no revive member found for `SnakeGame`) | M absence, I |

## Unknown [?]

Actual runtime grid formula and screen layout, scoring formula, whether the snake waits for the first swipe, the `smootheningAmount` formula, particle colours/sizes/lifetimes, the tail SpriteShape colours, sound pitch ascending (`soundAscenderTimeThreshold`), game-over timing, and any difference between this static prefab and runtime. Not verified on a device or against a recording.
