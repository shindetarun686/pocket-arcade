# 105_DARTS — original APK evidence (2026-11-26)

Labels: [D] decoded from the APK, [F] catalog flag, [I] inferred, [?] unknown.
Sources: `data.unity3d` roots `resources.assets:105_DARTS` (422 nodes), `105_DARTS_TUTORIAL` (295 nodes), `DartOG` (dart prefab, 19 nodes); materials/textures/sprite rects read with UnityPy; catalog GameInfo `105_DARTS`. Probe scripts and dumps are in the session scratch folder `apk-darts/` (trees, sprites, `preview/layout-720x1560.png`) and `darts-tools/`. No runtime recording exists, so nothing here is runtime-verified.

## Catalog (GameInfo) [F]
- title `Darts`, description "Take turns throwing darts and be the first to score 301 points. The last dart must hit the exact score." (same as SetupScreenData).
- gameColor (0.4245, 0.2545, 0.1422) = **#6C4124**. SetupScreenData currently uses `#315872`.
- isTwoPlayer 1, **canPlayVsHuman 1** (versus layout: PLAY VS. BOT / FRIEND), hasTwoPlayerScore 1, pvpScorePosition 2, pvpExitPosition 0, **hasMinigameSettings 0 (no gear)**, hasTutorial 1, 5 paged tutorial pages, isLevelBased 0, disableDifficultySelect 0, includeInRelease 1.

## Difficulty [D]
- `ControllerDarts` intervals: Easy 0.7–0.9, Medium 0.3–0.7, Hard 0.0–0.5 (Online 0–0). difficultyRandomVariationPercentage 0.2. There are no Extra Hard or Ultra Hard intervals. The `differenceOfScoreForExtremeDifficulty` field is a shared base-class field that every game has, so it is not a tier.
- `DartsBot`: _delay 1.0, _variance 0.4, _step 0.05.
- **Report: 3 tiers.** The setup screen should show 3, not 5.
- [I] How the bot uses these values (our design): at match start a skill value is drawn in the tier interval. On each throw the slider error is Gaussian with σ = 0.4 × skill × (1 ± 20 %), and the stops are quantised to the 0.05 step. Mean points when aiming at T20 in the model test: Easy 12.5, Medium 14.8, Hard 25.6.

## Rules [D]
- `_targetScore` 301, `_dartsPerPlayer` **1** (one dart per turn, players alternate), `_maxDartsOnBoard` 1 (the previous dart is removed when the next is thrown).
- Tutorial: the score starts at 301 and each dart subtracts points. The first player to reach zero wins. The final dart must reach exactly zero, and an overshoot "is not counted". There is no double-out rule.
- Scoring colliders: inner single ×1, treble ×3, outer single ×1, double ×2, Bull 25, BullsEye 50, number ring (Circle (4)) ×0. The wall is a miss.
- [I] Who opens: the player opens the first match, then the opener alternates each match.

## Board geometry [D]
- Target at world (0, 25, 370), scale 25. Sector order is clockwise from the top: 20, 1, 18, 4, 13, 6, 10, 15, 2, 17, 3, 19, 7, 16, 8, 11, 14, 9, 12, 5. The prefab lists them counter-clockwise, with each slice rotated in 18° steps and its number counter-rotated so it stays upright.
- Radii, from the DartSlice1–4 sprite rects (rect 496×1586 px, pivot at the bottom centre, 1586 px = double edge = R): inner single 0–0.542 R, treble 0.542–0.643 R, outer single 0.643–0.880 R, double 0.880–1.0 R. The bull frame is black to 0.186 R (no collider), the bull is white to 0.138 R and the bullseye #E72D24 is within 0.093 R (Cerchio_128 at 12.4 ppu). The black number ring reaches 1.292 R, numbers sit at 1.171 R in white FigtreeExtraBold, and the shadow is #00000033 at 1.034× the ring size, offset 1.5 world units down-right.
- Colours: even sectors (20…) have black singles and #EB3D45 rings. Odd sectors (1…) have #FDF7E8 singles and #0D9739 rings. The highlight / hit-flash colour is #FFBF2F and the invalid score colour is #808080.
- The poster `ReferencePosters/105_DARTS.png` matches: white bull, red eye, red X-shaped flights seen from behind, and a diagonal dart shadow.

## Scene / camera [D]
- The camera sits at the origin and looks along +z. Vertical FOV: aiming 35, throw 45, pre-throw 35. Focus distance 150, zoomOffset (0.5, 0, −7.5), `_focusOnDart`/`_followDart` on. Clear colour #314D79.
- Wall: a plane at z 377.3 coloured #38627E. The `Stripes` 2×2 texture (234/255 grey, point filtered) is tiled 40× across 750 units, giving alternating bands 9.375 units wide at 92 % / 100 %. The floor is #AA5A41 with the same stripes at y −79.25. The skirting board is #71331F from y −79.25 to −66.75, with a black 12 % shadow strip.
- Dart (`DartOG`): Unlit flat colours with a white body, coloured part #CC0003 (0.8, 0, 0.012), black outlines, three torus rings, a black tip sphere, two crossed flights, a trail and speed particles. It spawns at (0, −17.5, 140), the bot spawns at (0, 25.07, 140), the throw takes 0.5 s along `_verticalThrowCurve` (Hermite 0 → ~0.9 → 0), and play continues 1.5 s after the throw.
- WorldSpaceCanvas (628×1116 at 0.16, on the board plane):
  - Horizontal slider: 475×31.3 × 0.75, centred at canvas y 35 %, about 26.8 world units below the camera axis.
  - Vertical slider: rotated 90°, placed right of the target through a reversed 30/100/30 HorizontalLayoutGroup.
  - Slider parts: BG #372E37 pill, white Bull mark 5×31.3, black HitPlace 9×61.5, white Knob 9.1×61.5, PressEffect flash. Disabled state is #FFFFFF55. Speed is 2.0.
  - MagnifyingButton: bottom-left, #00000069 disc, #394076 ring, white lens and handle outlined in #384076.
  - BotsTurnText "BOTS TURN": 47 units at canvas y −323.4, over a #00000088 gradient.
  - TouchArea covers the whole canvas.
  - AimHelper reticle: Circle #446DA8D2 plus Ring.
  - DartShadow: pieces rotated 45°.
  - HintsContainer at scale 0.33, inactive: "1X POINTS" (−600, −350), "2X POINTS" (0, −350), "3X POINTS" (600, −350), "25 POINTS" (−550, 1250), "50 POINTS" (550, 1250), all white CocogooseNarrow 95 with arrows outlined in #384076.
- `_detailedModeHighlightedColliders`: Bull, DartSlice2 of 2 (T2), DartSlice1 and DartSlice3 of 7 (singles), DartSlice4 of 3 (D3).
- Effects: ScoreText ("50", 100) and MultiplierText (90), white with a grey outline. Particles HitParticle1x, 2x, 3x, Bullseye (+HitLines) and Miss. Win reuses the bullseye burst.
- Sound names: PlayerTurnStarts, ReticleAiming, ReticleLockIn, DartLaunch, DartTravel, BoardHit, WallHit, ScoringNormal, ScoringDouble, ScoringTriple, ScoringBull, Victory.

## Tutorial pages (5) [D] — for HowToPlayPages.cs
1. Your score starts at 301. Each dart subtracts points. First player to get their score down to zero wins
2. Tap to fix your horizontal aim. Then tap to fix your vertical aim. Time your taps well!
3. A <color=#F14841>BULLSEYE</color> (Center) scores 50 points, and the <color=#F14841>BULL</color> (outer center) scores 25 points
4. Hitting the outer ring doubles your points, while the inner ring triples your points
5. To win, your final dart must take you to exactly zero points. If it takes you below zero, that throw is not counted

Tutorial scene: score pill #303030 @ 57 % with red "15" (#FE5E56), "VS" and blue "301" (#50D4F3). Floor #A95A40, WallBG #DD8D6E, hit text #EB3C46 with gold StarCollect stars, "X2"/"X3" chart labels, and the victory medal with "You win!" #CF463E.

## Implementation mapping
- Screen: `PocketArcadeApp.ReferenceDarts.cs`, a flat 2D page. The original board is a set of flat sprites facing the camera, so no RenderTexture is needed. The wall, floor and dart are projected with the decoded camera geometry, using 2475.3 px per unit at depth 1 (vertical FOV 35, 720-px-wide 9:19.5 page).
- The board is drawn independently from the radii and colours above; no original sprites are copied. ReferenceUI icons used: Ring, BordoCircle, DirectionArrow and GradienteBiancoVerticale1, which were already imported.
- Model: `DartsRefModels.cs` (C# 5), tested by `Tests/Test-DartsRefModels.ps1`. Saves are written to `darts.v2.bot.<tier>` / `darts.v2.friend`, and the mode to `darts.v2.mode`.
- [I] Choices with no direct evidence:
  - The camera follow is drawn as a 2D zoom of the scene layer: ×1.88, computed from FOV and distance, with the hit point moving towards the centre.
  - The slider sweep is a triangle wave starting at the left end.
  - The magnifier toggles the hint labels and the 5 highlighted regions. It is a "detailed mode", not a real zoom.
  - The checkout regions are highlighted in #FFBF2F while you aim.
  - Popup words: "x2", "x3", "BULL", "BULLSEYE".
  - Particle shapes.
  - The blue bot dart (#008CD9).
  - The bot's slide-then-lock timing (0.35 s + 0.2 s + 0.35 s).

## Unknown [?]
- What the magnifier really does at runtime: zoom, hints or both.
- Exact slider motion curve and speed units.
- Camera path while the dart flies.
- Particle colours and sizes.
- How the bot uses _variance and _step.
- Who opens each match.
- The in-game score bar look (we use the shell VersusScoreBar).
- Sounds: the names exist, but there is no audio match.
