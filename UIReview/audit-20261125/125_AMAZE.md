# 125_AMAZE (Maze Paint) audit, 2026-11-25

Scope: targeted audit of `PocketArcadeApp.ReferenceMazePaint.cs` (+ `MazeSlabGraphic.cs`) against the original app. The perspective slab, continuous roll, trail, squash, spawn and the AMAZING! choreography were rebuilt from the recording in the previous pass (`specs-20261124/125_AMAZE.md` section 6). This pass re-checked them.
Labels: **[O]** observed in a recording, **[D]** serialized APK data, **[F]** GameInfo flag, **[I]** inferred, **[?]** unknown.

Evidence used: recording `Screen_Recording_20261124_151914.mp4` (Medium L4 to L5) with spec and frames `specs-20261124/frames/125_AMAZE/`; prefab dump `resources.assets__125_AMAZE.json` (`AmazeController`: `colorSets`, `easySettings...startNumHints`, `ballSpeed`, sounds; `PowerButtonHint`; `HintLineRenderer`); `_TUTORIAL` texts; our capture `Logs/setup-web-playtest/125_AMAZE-gameplay.png`.

| Aspect | Original (label, source) | Ours before | Status | Change |
|---|---|---|---|---|
| Page / ground plane | `#FEF9ED` with `#FEFAE5` trapezoid [O] | same | match | - |
| Header | back circle 20-115, **no Restart**, pill `#B4ABA7`, "Level N" `#9A5879` [O]; level-based [F] | same | match | - |
| Bottom controls | Hint only, 100 px at 576-675 x 1408-1507, no caption [O]; `PowerButtonHint` only, no Undo [D] | same (Undo is an invisible test target) | match | - |
| Hint count | "1" at Medium L4 [O]; `startNumHints = 2` in every tier, `extraHintEveryInitial 4` / `Max 5` [D] | static "1" that **never changed**; hints unlimited | fixed | persistent pool `hintpool.125_AMAZE` starting at 2 [D], decrements per use. The recorded 1 fits a pool after one earlier use [I]; the refill rule is [?] and not reproduced |
| Hint at 0 | video badge (rewarded ad) [D PowerButton] | n/a (never ran out) | fixed | green video badge; offline the hint is granted directly |
| Hint presentation | `HintLineRenderer` [D]; tutorial: "tap Hint to see the steps needed to paint the next square" [D] | one line along the next slide only | fixed | line segments for every solver slide up to the first one that paints a new tile (max 6), dot at the end. Colour/width [?] |
| Paint colour per level | `colorSets` tileFilledColor order: red `#D1384D`, blue `#1EACFF`, lime `#96D41B`, pink `#FF69D8`, cyan `#21E0DD`, coral `#FF674C`, orange `#FFB320`, purple `#AD2DFF` [D]; L4 pink, L5 cyan [O] = entries 4 and 5 | 6-colour invented cycle anchored at L4 (Level 1 was **green**) | fixed | APK sequence, index (level-1) mod 8 [D+O, rule I]; measured pink/cyan kept, others APK values. Level 1 is now red |
| Tile / wall / ball colours | tile `#505A6A`, grout `#3F4A5A`, walls, ball `#E8E6E7` [O]; APK `tileEmptyColor #3C4D5B`, `ballColor #DBDBDB` (before lighting) [D] | recorded values | match | - |
| Roll | continuous ~2,700 px/s, instant paint, comet trail, dots [O]; `ballSpeed 32` [D] | implemented | match | - |
| Impact squash, spawn pop-in, exit | [O] | implemented | match | - |
| Blocked swipe | no visible reaction [O, weak] | Bad sound only | match | - |
| Wall-hit sound | "Tum_1"/"Tum_2" [D] | Place sound | unknown | audio not compared |
| Board complete + AMAZING! | ghost frames, rising squares, overlay at +1.63 s, next level under it, fade out [O] | implemented (shared praise) | match | - |
| Failure | none [I] | none | match | - |
| Restart / Undo | none visible [O, D] | none visible | match | - |
| Tutorial hand on Level 1 | none [O for L4]; `tutorialRunsInGame 0` [F] | none | match | - |
| How to play | 3 pages [F], `_TUTORIAL` TextStep01-03 [D] | identical | match | - |
| Dark mode | `darkColorSets` (wall `#21262E`, tiles `#677EA4`) [D] | not used | unknown | not recorded |

Unknown: hint refill rule and line style, colour sets beyond the recorded two in the rendered look, 3D camera parameters (`cameraZoom` curve [D] not reproduced), dark mode, sounds.

Tests: names unchanged (`MazePaint.Hint`, `MazePaint.Undo`, `MazePaint.Move.N`, `MazePaint.Cell.N`, `MazePaint.Ball`, `MazePaint.HintLine`). Extra hint segments are `MazePaint.HintLine.1..5`; badges `MazePaint.Hint.Badge` / `.Video`. The log line `ReferenceMaze screen=maze ...` gains ` hints=N hintSteps=K` at the end.
