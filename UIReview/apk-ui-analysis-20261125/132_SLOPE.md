# 132_SLOPE — Ball Run: original evidence and rebuild notes (2026-11-25)

Static, read-only decode of `analysis-input/reference/resources/data.unity3d` with a copy of the probe `dump_trees.py` extended for 3D components (Camera, MeshFilter + mesh AABB, MeshRenderer + material shader/colours/textures, colliders, Rigidbody, TrailRenderer) — `%TEMP%/claude/.../scratchpad/apk-b3-slope/dump3d.py`; raw dumps in `.../apk-b3-slope/trees/` (`132_SLOPE`, `132_SLOPE_TUTORIAL`, `Tunnel`, `Starting 1-3`, `Composition 1-20`, `Chunk1/2`, `CrashEffect`), condensed composition table `.../apk-b3-slope/compact.txt`, textures viewed (not imported) in `.../apk-b3-slope/tex/`. GameInfo from `catalog-gameinfo-config.json`, poster `analysis-input/reference/resources/original-posters-20261125b/132_SLOPE.png`, il2cpp metadata names from `analysis-input/reference/arcade-batch-rea-evidence-20261125.json`. No recording exists for this game. No original code was decompiled or copied.

Labels: **[D]** direct serialized value, **[F]** GameInfo flag, **[M]** il2cpp metadata name only, **[P]** poster image, **[I]** inferred, **[?]** unknown, **[Des]** our own design.

## GameInfo [F]

`title=Ball Run`, `gameColor=#5D0F4A`, `isLevelBased=0`, `hasSinglePlayerScoreWithHighScore=1`, `hideScoreFromTop=0`, `hasTutorial=1`, `tutorialIsPaged=1`, `tutorialNumPages=4`, `soloModeUsesDifficulty=1`, `closeNeedsConfirmation=0`, `canPlayVsHuman=1`. Description: "Steer your ball by dragging your finger left and right. Avoid obstacles and stay on the track. Survive as long as you can!"

→ Score + ALL TIME header, no level label, score Game Over. Metadata has `KillPlayer`, `Restart`, `CanRestart` but no revive method [M] → no Save-me step [I].

## Scene `132_SLOPE` (100 nodes) — it is 3D [D]

| Item | Value |
|---|---|
| GameCamera | perspective, FOV 60 in prefab, `defaultCameraFOV` **65**, near 0.3, **far 120**, clear SolidColor **#000000**, local pos (0, 1.1, −2.9), **pitch 25°**; `cameraOffset` **(0, 2.3, −3)**; landing bump `hittingGroundCameraBumpDuration` 0.2, `hittingGroundAnimationIntensity` 2, curve 0 → 1 (t 0.25) → 0 |
| Fog | 8 camera-child quads 200 × 200 at z 90…120: `FogFront` black α 0.25 ×4, `FogBack` black α 0.5 ×4 (URP Unlit transparent) → far track fades to black |
| UI camera | orthographic MainCamera, clear none, culling UI; CanvasScaler 1920 × 1080 match 0.5 |
| Ball | `Player` scale 0.75 → child 0.5, SphereCollider r 1.08 → **radius 0.405**; mesh "Player" (1984 verts); material `Ball_Mat` (Shader Graph `Ball_Shader`): `_Color_Up` **#FF00CB**, `_Color_Down` **#430763**, `_Blue` #F64EF6, `_Green` #FFFFFF, `_Red` #FAFAFA, texture `Ball_Tex` (green curved bands); glow overlay sprite `Ball_Tex_Glow` #FFFFFFE5 (`showGlowOverlay` 1, size 1, screen offset (0, 0.126), depth offset 0.62) |
| Rigidbody (ball) | mass 1, drag 0.8, gravity on, interpolate, continuous collision; `useExtraGravity` 1, `extraGravityMultiplier` 6, `halfExtraGravityWhenOnGround` 1; ground check offset 0.54 r 0.15 |
| Ball trail | TrailRenderer time **0.3**, min vertex distance 0.1, width 0.717 → 1 (t 0.58), colour **#EE5CFF → white α0**, Sprite-Lit material |
| Death VFX | `VFX_Ball_Destroyed` (inactive until death): particle systems Bordo_Purple, Quad_Pink, Quad_Blue, Quad_White; `deathScaleDownDuration` 0.2 |
| Sounds | land `Tum_1`, speed up `Special & Powerup (13)`, destroy `Pop`, ramp `Swish_1`, rolling loop (AudioSource) |
| UI (MainCanvas) | `Speed_Up_TEXT` "Speed Up" white 150 pt at (0, −700), Scala 0 → 1.1 → 0 (velocita 0.5); invisible `Left` / `Right` half-screen EventTriggers (PointerDown/Up) and full-screen `TouchScroll` (Down/Up/Drag); `DebugInfoText` (off) |
| Helpers | `Player_Helper` (tap mode): two pink halves #FCADFF67 559 × 854 with hands, `DirectionArrow` #92EDFF, "Tap to go \nLEFT" / "Tap to go \nRIGHT"; `Player_Helper_Alternative` (drag mode): plate #FCADFF67 1180 × 854, slider #92EDFF 3000 × 128 × 0.23 at y +214, arrows ±400 (rot ∓90°) 180 × 86, hand `Mano` 1.5× moving ±200 px (Muovi, velocita 0.6), text **"Drag your finger to move"** (white, ≤ 72 pt, y −215.5). `helpersShowUpDelay` 0, `helpersDisappearDelay` 2 |
| StartingTunnel | 40-long floor 8 wide inside a tunnel, `SpeedPanel isHalfSpeed=1`, ramp at the end, EndPoint 15 ahead / 4.74 lower |

### ControllerSlope fields [D]

Per-difficulty arrays (index 0..3 = Easy, Medium, Hard, Extra Hard):

| Field | Value |
|---|---|
| `ballForwardSpeed` | 0.9, 1.0, 1.1, 1.1 |
| `ballForwardSpeedIncreaseRatio` | 0.02, 0.03, 0.05, 0.05 |
| `boostSpeedMultplier` | 0.5 ×4 |
| `permanentSpeedIncreaseAfterSpeedBoost` | 0.02, 0.04, 0.06, 0.02 |
| `maximumForwardSpeed` | 80 ×4 |
| `rampAngles` | 30 ×4 |
| `boxColliderSizeMultipliers` | **0.7, 0.8, 1.0, 1.0** (obstacle hit boxes are smaller on Easy/Medium) |
| `spawnTunnelEvery` | 2 ×4; `beginningPlatformSpawnAmount` 2 |

Scalars: `sphereSideSpeed` 42, `touchDragMultiplier` 6, `useTapControls` 0 (drag is the default control), `instantSideMovement` 0, `scoreTimeInterval` 0.5, `speedUpDuration` 1, `minimumSpawnDistance` 110, `objectsDestroyDistanceBehindCamera` 410, `buildingsSpawnXDistanceFromTheMiddle` 25 ± 1, pools 30/30/5/50, difficulty intervals easy 0.1–0.4 / medium 0.5–0.75 / hard 0.75–1.0. Metadata names [M]: `IncExtraGravityWithSpeed`, `ZoomDuringBoost`, `LessTunnelsWhenFaster`, `StartPlatformWider`, `StartMovementSlower`, `EndMovementOnFingerUp`, `DragSpeedCap`, `ShowPauseButton`, `LimitGuideShows`, `StartTouch`, `CheckScore`, `highestScoredZPosition`.

Pools: first platform ← {Starting 1, 2, 3}; beginning ← {Composition 5, 6, 7, 8} (all tiers); normal ← Compositions 1–20 (same list for every tier); tunnels ← {Tunnel}; buildings ← {Chunk1, Chunk2}.

## Course pieces [D]

Every platform is an `All_Pivot` pitched **15°** down-slope; floors use the cube "Floor" mesh with scale (4, 0.5, L/2) → **8 wide, 1 thick**; next platform at `EndPos` ≈ (0, −4, L + 5).

| Platform | Floor (L × W) | Contents |
|---|---|---|
| Basic | 60 × 8 | — |
| Angled | 60/80 × 7.97, rolled 20 / −24.8 / ±30° | — |
| Single Block | 50 × 8 | stacked DeathCubes 2.5 (two high) at s 40.2, x 0 / ±2.65 / {0, ±2.5} |
| X | 100 × 8 | cube 2.5 at (0, 64.7); cubes 1.25 at (±3, 45.7) and (±3, 90) |
| Side to Side | 90 × 8 | cube 2.5 at (0, 68.9) moving ±3 (Muovi velocita 0.4) |
| Thin | 90 × 2.67 (floor shifted 0 / ±3), ramp 1.35 long scale, −30° | — |
| V / Moving V | 100 × 8 | cube (0, 60) [moving ±3 in Moving V], cubes (±2.65, 90) |
| Fake Tunnel | 120 × 8 | walls 2.5 × 2.5 × 20 at x ±2.7 (+ caps), roof 3 × 3 × 20 at y 4.5, ramp 3 wide at the end |
| Dual-Boxes | 140 × 8 | cubes at (0, 55) and (0, 116) |
| Curved | 7 mesh pieces, S-shaped centre line ±7.7 over ~240 | — |
| Tunnel | 60-long lead-in, then 36.5 floor inside a half-pipe (mesh "Tunnel 1", 9.2 wide, ~6.7 high), full `SpeedPanel`, 6 chevrons 5 apart, ramp −25.4°, magenta rim colliders |

Compositions [D]: 1 X×3; 2/3 Thin×3 (floor shifts 0, +3, −3); 4 Side-to-Side×3; 5/6 Angled ±30 (second offset −5 / +5); 7/8 Single×3; 9/10 Curves; 11 V×3; 12/13 Fake Tunnel×3 (offsets 0, ∓4, 0); 14/15 Dual×2; 16 X, Side, X; 17 Thin, Side, Side; 18/19 Angled + Dual (±5); 20 Moving V×3. Starting 1: Angled 20° + Single {0, −2.5}; Starting 2: Angled −24.8° + Single {0, +2.5}; Starting 3: Basic + Single {0}. Curves: composition 9 swings left first, 10 right first. Composition 8 mirrors 7 (−2.65, then {0, +2.5}).

## Materials (Shader Graph `Block_Shader`, texture `Building_Tex`: red border, green face) [D]

| Material | Line (`_Red`) | Face (`_Green`) |
|---|---|---|
| Floor / Platforms_* / Ramp | #5864FD | #0B0F39 |
| Death_Block | #D61BEF | #7706FD |
| Building_Base / Building_Top | #4260FF / #5864FD | #06071C |
| Tunnel_Inside | #4260FF | #0D0C23 |
| Death_Tunnel (rim) | #FF2DFF | #4D03B1 |
| Speed_Up (`SpeedUp_Tex` chevron) | #00F1FF | #0B0F39 |

Buildings (`Chunk1/2`): two towers 8 × 160 × 8, tilted −30°, at (±4, +10/0, 13.8 apart), spawned ~25 units each side [D]. Poster [P]: navy floor with bright blue grid, blue grid walls, magenta cube, glossy magenta ball with pink trail on black.

## Tutorial (`132_SLOPE_TUTORIAL`, 4 pages) [D]

1. Hold and drag your finger left and right to steer your ball as it speeds up
2. Guide your ball to avoid hitting obstacles, or your run ends!
3. Steer carefully and don't let your ball fall off, or your run ends!
4. At each speedpoint the ball accelerates again - survive as long as you can to get the highest score!

(Tutorial scene shows "Speed Up", the drag slider with arrows, and a tutorial hand with a `BordoCircle` #F5CF00 click effect.) Not yet in `HowToPlayPages.cs` (shared file; for the lead).

## What the rebuild uses

| Aspect | Rebuild | Label |
|---|---|---|
| Real 3D scene, black clear, camera FOV 65, offset (0, 2.3, −3), pitch 25°, far 120 | yes (dedicated camera behind the transparent page) | D |
| Distance fade to black | shader fog 70 → 118 instead of 8 alpha planes (cheaper on WebGL) | D look / Des technique |
| Slope 15°, floors 8 wide × 1 thick, steps of 4 between platforms, gaps 5 (10 after ramps) | yes | D |
| Platform catalogue, composition list, starting/beginning pools, tunnel every 2 compositions | yes | D (curve shape I) |
| Grid colours per material, tile ≈ 2.7 (36 × 3 tiles on a 100 × 8 floor) | yes, own grid shader | D colours / I tiling |
| Ball radius 0.405, gradient #FF00CB → #430763, highlight, pink rim, rolling bands | yes, own ball shader | D colours / Des shading |
| Trail 0.3 s, #EE5CFF → transparent, width 0.717 → 1 × diameter | yes | D |
| Forward speed 20 × {0.9, 1, 1.1, 1.1} u/s | yes | D factors / Des base 20 |
| Speed increase ratio per second (linear on tier base), cap 80 | yes | D values / I semantics |
| Speed panel ×1.5 (×1.25 half) for 1 s, then permanent +2/4/6/2 % of base | yes | D values / I semantics |
| Ramps 30° launch (vertical = speed × sin 30°) | yes | D angle / I |
| Gravity 20 + speed (u/s²) | designed (extra gravity, `IncExtraGravityWithSpeed` M) | Des |
| Drag steering, side speed ≤ 42 u/s, 13 world units per page width | yes | D side speed + multiplier 6 / Des scale |
| Hold-still on a screen half steers that way (12 u/s) | single-pointer alternative, mirrors the original `Left`/`Right` tap zones | D zones / Des timing |
| Banked platforms drift the ball to the low side | 14 × sin(roll) u/s | I / Des |
| Obstacle hit boxes × {0.7, 0.8, 1, 1} | yes (horizontal size) | D |
| Moving blocks ±3, period 2.5 s | yes | D amplitude / I period |
| Tunnel half-pipe keeps the ball inside, speed chevrons | yes | D shape / I behaviour |
| Fall (below last floor − 12) or crash ends the run, no revive | yes | I |
| Score +1 per 0.5 s of forward progress | yes | D interval / I rule |
| Landing camera bump 0.2 s, boost FOV +6°, "Speed Up" pop 0 → 1.1 → 0 (2 s) | yes (off under reduced motion) | D bump/text / Des zoom |
| Start on first touch; helper with hand/slider/arrows until 2 s after start | yes | D layout / I timing |
| Side towers ±25 (±4, +10/0), every 13.8 | yes | D / I height above track |
| Death: ball shrinks 0.2 s + pink/blue/white burst, Pop sound, Game Over card after 1 s | yes | D look / Des timing |
| Header: Back, Restart, "<TIER> MODE" score + ALL TIME best | shared shell | F / D |

Unknown [?]: real units of `ballForwardSpeed` and how ratio/boost/permanent increase are applied; exact Rigidbody behaviour (bounces, side collisions with the 0.9 physical bodies, how banking drifts); exact curve meshes; tower heights relative to the track; rolling sound; ad/pause behaviour; final game-over layout at phone size; whether helpers appear every run (`LimitGuideShows`).
