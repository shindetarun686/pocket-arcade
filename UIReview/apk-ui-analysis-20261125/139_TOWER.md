# 139_TOWER — Tower: original evidence and rebuild notes (2026-11-25)

Static, read-only decode of `analysis-input/reference/resources/data.unity3d` with the probe `dump_trees.py` plus a copy extended for 3D transforms, meshes, materials and particle systems (`%TEMP%/claude/.../scratchpad/apk-b3-tower/tools/probe_tower.py`; outputs `apk-b3-tower/trees/resources.assets__139_TOWER*.json`, `apk-b3-tower/out/probe1.json`), the il2cpp metadata bundle `analysis-input/reference/arcade-batch-rea-evidence-20261125.json` (names only), `catalog-gameinfo-config.json`, `cams.json` and `loc_strings.json`. No recording exists for this game. No original code was decompiled or copied; no textures were exported (all effects are drawn by our code).

Labels: **[D]** direct serialized value, **[F]** GameInfo flag, **[M]** il2cpp metadata name only (a name, not behaviour), **[I]** inferred, **[?]** unknown, **[Des]** our own design.

## GameInfo [F]

`title=Tower`, `gameColor=#B372C4`, `isLevelBased=0`, `hasSinglePlayerScoreWithHighScore=1`, `soloModeUsesDifficulty=1`, `hasTutorial=1`, `tutorialIsPaged=1`, `tutorialNumPages=6` (markers 0,2,4,6,8,10), `hasMinigameSettings=0`, `closeNeedsConfirmation=0`, `includeInRelease=1`. Description: "Time your taps to stack blocks. Build the tallest tower you can!"

→ Score + ALL TIME header, no level label, score Game Over (no level-complete transition).

## Prefab `139_TOWER` (210 nodes) — it is a real 3D game [D]

| Item | Value |
|---|---|
| GameCamera | **orthographic, size 12**, position (20, 35, −20), rotation quaternion (0.3536, −0.3536, 0.1464, 0.8536) = **Euler (45, −45, 0)**, near 0.3 / far 1000, clear colour `#7EBEFF00` (transparent; the sky is a canvas behind) |
| Stack prefab (`Stack` + `StackMovement`) | unit cube mesh (built-in, FileID 2), `StackMat`, scale **6.4 × 1.05 × 6.4** (`solidScale`), `dropSpeed` 20, `maxDistance` **8**, `perfectEffectDelayUntilClose` 0.5, bonus 0.6, `perfectEffectScale` 3.0 |
| StackStill (bottom slab) | position y −1, scale 6.4 × 1.0 × 6.4; child sprites `Top` pureWhite (y +0.505), `BottomLeft` darkGrey (z −0.505), `BottomRight` lightGrey (x +0.505) → face shading top/left/right |
| TowerBase (`SimpleStack`) | position y −9, scale **6.4 × 15 × 6.4**, `dropSpeed` 1200 |
| StackLost | scale 4 × 1 × 4 (resized at runtime), Rigidbody mass 1 with gravity + ConstantForce, `sliceTime` 0.2, `sliceForce` 450, `destroyPosY` −75 |
| SpawnStacks | (−37.2, −50, 37.2) — offset along the view direction (keeps the tower ≈ 62 % down the screen at start [I]) |
| ControllerTower | `baseSpeed` **8.1**, `incrementSpeed` **0.8**, `DefaultScale` **6.4**, `PlatformHeightOffset` 0, `StackCountUntilDespawn` 100, `startAnimEase` 3 (DOTween OutSine [I]), `startAnimDuration` 1.5, `startAnimDelay` 0, `backgroundElementZoomEffect` 0.15, `backgroundElementDefaultH` −1090, `backgroundElementVerticalMovementGain` **80**, `parallaxBackgroundOffsetStart` −222, `parallaxBackgroundPower` 1.5; difficulty intervals easy 0.1–0.4, medium 0.5–0.75, hard 0.75–1.0 (shared base; use unknown) |
| Sounds | grow `stone-slide`, piano `Medal`, slice `Palla_0/1/3`, `Scacchi_0/1`, perfect `Medal`, perfect bonus `Corretto` |
| StackMat (shader 550, custom) | `_FogColor` `#CDA1BD`, `_FogStart` −59.8, `_FogEnd` −49, `_PlatformH` → height fog that fades the lower tower; colours come from the mesh (`ColoredCubeMeshGenerator.SetFaceColor` [M]) |
| BackgroundGradient (`GradientBackground`) | full-screen image with `BackgroundMat` (`_TopColor` / `_BottomColor`), `clicksPerTransition` **10** |
| Background Elements | Earth1 `Cerchio_1024` white α 0x0E, 7061² × (1.1, 0.47); Earth2 white α 0x26, 5720 × (1.19, 0.47); Earth3 `#00D6FF` α 0x16, 4317 × (1.34, 0.72); Stars + Shooting star particles **active**; Clouds, Sun, Rim **inactive** |
| PerfectStackFeedback (inactive until used) | `Isometric Diamond` sprite (256 × 128) + TMP counter "0" (white, CocogooseNarrow, scale 4) → streak counter on the top face [I] |
| TouchArea | full-screen transparent `Bottone`, callback **onPress** (press, not release) |
| ParticlesUp (two) | inactive |

### `usableColors` (4 palettes) [D]

| # | SkyStart | SkyEnd | SkyAltStart | SkyAltEnd | StackStart | StackEnd | StackAltStart | StackAltEnd |
|---|---|---|---|---|---|---|---|---|
| 0 | `#D5308A` | `#243C6F` | `#4AA3DE` | `#D32F8A` | `#8BEC77` | `#FFEE00` | `#FF716D` | `#1EFFFB` |
| 1 | `#8771C3` | `#010F3E` | `#06ACD0` | `#4CBA7D` | `#F184A2` | `#FFFA70` | `#D646C4` | `#45FFDC` |
| 2 | `#BE59AC` | `#FF7920` | `#63AB9F` | `#214F71` | `#77FFE5` | `#FFB400` | `#152F40` | `#D24FF2` |
| 3 | `#3FA6BF` | `#5DDD6C` | `#F184A2` | `#3F1980` | `#FFEB3D` | `#D647C5` | `#00FF8B` | `#0061FF` |

(Palette 1's stack colours carry alpha 0; treated as opaque.)

### Perfect effects [D]

- `PerfectEffectSimplePrefab`: flat `stackEffectGradientFadeOut` sprite (9-sliced square, border 30) lying at y −0.49 under the placed slab, active child `PerfectSimplePlacement (3)`: 33 white glow particles, speed 5, size 0.1, life 1 s.
- `PerfectEffectBonusAltPrefab`: same square glow + `PerfectPlacement/Flash` (glow `#FF00AB` → white, size 7, 0.6 s) and `FireworksWin` (Flash 18.4 `#FF00AB`, RingBlur, StarBurst/Burst/confetti `#FFC92A`).

## Metadata names [M] (no bodies)

ControllerTower: `OnClickTouchArea`, `CreateStack(FromPool)`, `GetSpeedLevelAnalytical`, `GetSpeed`, `UpdateCameraPos`, `SignPreservingSqrt`, `GetTargetCameraPosition`, `SetFogColor`/`DoFogColorAnim`, `IncrementScore`, `PlayPianoSound` (`pianoPitchIdx`, `pianoMaxPitch`), `CheckPerfectCounter`, `CheckExtraPerfectCounter`, `GameOver`, `Revive`, `SaveState`/`LoadState`, `_tapDebounceTimer`, `_reviveSequence`, `_riseSequence`; A/B settings `TapDebounceDuration`, `BaseSpeedOffsetX10`, `IncrementSpeedOffsetX100`, `PerfectWindowMultiplier`, `PerfectPlacementCount`, `ExtraComboSizeAddX10`, `ReviveSizeReset` (defaults not in the data [?]). Stack: `Slice`, `Brighten`, `StartPerfectAnimation`, `StartPerfectBonusAnimation`, `DoExpand`. StackMovement: `MoveAxis`, `GetExpandDirection`, `moveOnX`, `axisIndex`. TowerGameState: `perfectCounter`, `stackSliceGap`, `DefaultStackSliceGap`, `colorPaletteIndex`, `stackColorIndex`, `skyGradientColorIndex`; `TowerGamePhase {WaitingToStart, Playing, Paused, GameOver}`; `LoadedStack {position, scale, color}`.

## Tutorial `139_TOWER_TUTORIAL` [D]

Tutorial camera orthographic 19. HUD miniature: Score pill and HighScore pill (`Cerchio_128` / `Cerchio_1024` **`#0000009C`**, crown `#0000009C`), "MEDIUM mode", highscores This week `#FF879F`, Today `#FFCE1F`, All Time `#37E3BC`. Sky miniature: top `#CF338C`, bottom `#565D97`. Stack animations show slices and three expanding `stackEffectGradient` borders. Game over plate `#332A3AF2` "Game Over". Tutorial hand `Mano`.

Tutorial texts (6, `#424952`):
1. Build the tallest tower by tapping to freeze and stack each block on top of the last.
2. Try to tap when the block is positioned perfectly on top of the tower
3. Time your taps well: overhanging sections are lost, making later stacks harder to time.
4. If you miss completely, it’s game over.
5. Time your taps perfectly to enter a combo streak: score bonus points and even grow the stack wider!
6. Build as high as you can to score as much as you can!

## What the rebuild uses

| Aspect | Rebuild | Label |
|---|---|---|
| 3D scene, ortho camera size 12, Euler (45, −45, 0), offset (20, 35, −20) | yes (own camera → RenderTexture → RawImage; layer 31; world at x 5000) | D |
| Slab 6.4 × 1 × 6.4 on a 6.4 × 15 × 6.4 base | yes (moving slab drawn 1.0 high, not 1.05, to avoid coplanar side z-fighting) | D / Des |
| Slide ±8 along X then Z alternately, 8.1 u/s + 0.8 per speed level | yes; level = height / 10, max 8; tier factor ×0.85 / 1.0 / 1.15 | D values / Des curve and tiers |
| X slabs enter from −8 (upper-left), Z from +8 (upper-right) | yes | I |
| Tap anywhere on press, debounce 80 ms; Space/Enter on desktop | yes | D (onPress) / Des debounce, keys |
| Slice: overlap kept, overhang falls (outward push, gravity, tilt) | yes, simple simulation, no physics engine | D (StackLost fields) / Des motion |
| Perfect window | 0.30 / 0.20 / 0.13 units per tier | Des (A/B default unknown) |
| Score | +1 per slab, +1 bonus per perfect from a streak of 2 | I (tutorial 5) / Des amounts |
| Growth | from the 3rd consecutive perfect: +0.5 on the moving axis, up to 6.4 | I (tutorial 5) / Des numbers |
| Miss | game over; falling slab; after 1.1 s the shared "Level Failed / Save me" (once) → revive restores the top to 6.4 × 6.4; "No thanks" or second miss → score Game Over card | M (Revive, ReviveSizeReset) / I flow |
| Colours | palette random per game; slab colour cycles StackStart→End→AltStart→AltEnd, 10 slabs per step; face shading top 1.0 (+6 % white), right 0.86, left 0.70 | D colours / I cycle / I shading |
| Sky | vertical gradient SkyStart/SkyEnd, switching to SkyAlt every 10 slabs (1 s blend) | D colours + clicksPerTransition / I mapping |
| Fog | lower tower fades into the sky bottom colour (custom shader `Resources/Tower/TowerSlab.shader`) | D (StackMat fog) / Des distances |
| Camera | rises with the tower (smoothed), top face ≈ 58 % down; intro: drops 8 units in 1.5 s OutSine on a fresh game | D duration/ease / I offset |
| Earth arcs | three translucent ellipses with tutorial proportions, scrolling down 80 px per unit of rise; stars brighten with height; rare shooting star | D colours/gain / I mapping |
| Perfect effect | expanding soft square glow on the seam (0.5 s, bonus ×3 rings 0.6 s), white sparkle burst, streak counter on an isometric diamond (≥ 2), bonus pink flash + gold burst | D look / I sizes |
| Placement flash | placed slab brightens 0.25 s (`Brighten` [M]) | I |
| HUD | Back, Restart (confirm), `<TIER> MODE` score pill + ALL TIME best pill in black 61 % | D colour / shared shell |
| Saves | `tower.v2.<tier>` (board, resume), best `best.tower.v2.best.<tier>` | Des |

Unknown [?]: exact speed curve (`GetSpeedLevelAnalytical`), perfect window, growth amount/streak, bonus point amount, piano pitch steps, camera target formula and intro direction, whether new slabs drop in (`dropSpeed` 20), Today/This-week high scores, the in-game revive screen text, the stack colour/sky cycle formula and runtime look on a phone.
