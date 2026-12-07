<!-- Saved by the lead session from the quality agent's hand-back. Follow-ups applied by the lead: Tap Match fallback label uses CrispText; Settings FPS readout drawn above the ball; Tower/Ball Run RT resolution and Spiderette 21:9 row fixed by the arcade/card agent. -->
## Quality / responsiveness / compatibility pass (2026-11-27)


Labels: [M] measured, [E] estimated, [I] inferred, [U] still needs a Unity build or a device.

### 1. Why our APK looks softer than the original
1. **Text is drawn at 2/3 of its on-screen size [M].** Unity's legacy `Text` draws its letters at `fontSize × canvas.scaleFactor` and ignores transform scale. Every reference page is scaled by `ScreenW/720 = 1.5`, as are the confirm and help layers. So every label is a bitmap stretched 1.5×.
   - At the same scale (720×1612), our labels have about 22% less edge sharpness than the original recording: 0.557–0.583 against 0.697–0.733 on Dark Mode, Vibration and Targeted Ads.
   - Side-by-side crops: `UIReview/quality-20261127/crisp-text-compare.png`.
2. **The Android build stored UI art in lossy or reduced formats [M].** I read the texture headers inside `PocketArcadeOffline-0.5.8-setup.apk`:
   - 98 textures are ETC2 RGBA8, which gives blocky alpha edges and banding.
   - The 9 Sliding Puzzle pictures are ETC1 RGB4 (4 bits per pixel) and were shrunk from 1200 to 1024 px.
   - BottleOutline and BottleMask were also capped at 1024 px.
   - 166 textures are uncompressed RGBA32, because their sizes aren't multiples of 4 and ETC2 can't take them.
   - Your earlier reading of "textureCompression: 1" came from the per-platform rows, which aren't overridden. The setting actually in effect was "compressed high quality" with a **1024 px maximum size**.
3. **No mipmaps, although most icons are drawn well below their source size [M].** This causes shimmer and jagged edges when they are shrunk:
   - `Setup_IconaCPU` is drawn at about 0.33× on a 1080-wide phone.
   - `ArrowOnRingStroke` is drawn at about 0.22×.
   - Menu posters are drawn at 0.76× on 1080p phones and 0.51× on 720p phones.
4. **No anti-aliasing on Android [M].** The quality level Android uses ("Medium") had `antiAliasing 0`, so the 22 shapes drawn by our own code (nuts, tubes, glyphs, setup face, settings scenery) have stair-stepped edges. The Windows capture build uses "Ultra" with 2× anti-aliasing, so our captures looked smoother than the APK does.
5. **Our traced Cocogoose/Figtree fonts [I]** have slightly rounder corners and lighter strokes than the original's TextMeshPro rendering. I didn't fix this; it's a limit of the font files.

### 2. What I changed
- **Texture import policy.** New `Assets/Editor/TextureQualityPolicy.cs`, plus `ReferencePosterImporter.cs`, which now calls it and bumps `GetVersion()` to 3. It covers 274 textures in ReferenceUI/** (including Cards and ColorCards), ReferencePosters and PingPong:
  - **Android:** ASTC 4x4 override (8 bits per pixel, any size, near-lossless).
  - **Web:** BC7 override. Textures whose sizes aren't multiples of 4 stay RGBA32.
  - **Maximum size 1024 → 2048**, so no source is shrunk.
  - **Mipmaps on** for sources of 96 px or more (240 textures), Kaiser filter, `ignoreMipmapLimit` on.
  - **Filtering stays bilinear:** anything drawn at 0.71× or larger keeps its full-resolution image, and smaller draws use the matching mip. I rejected trilinear because it blurs posters drawn at 0.76×. Mip bias stays 0 because GLES3 and WebGL ignore it.
  - Readable, sRGB, transparency, non-power-of-two and wrap settings are unchanged. No runtime code reads these pixels.
  - It is applied in three places:
    - All 274 `.meta` files are rewritten directly. A backup of the originals is in the scratch folder, `q/meta-backup/metas.tar`.
    - The importer applies the same settings to new imports.
    - `TextureQualityPolicy.EnsureAll()` runs in `BuildReferenceReview.Android()` and `Build()`. It is idempotent and logs `texture quality policy v3: N checked, M reimported`.
  - The first Unity open will re-import about 300 textures, which may take a few minutes.
- **Sharp text.** New `Assets/Scripts/CrispText.cs` (a subclass of `Text`), and `PocketArcadeApp.Text()` now creates it. That helper is used by `ReviewText` and almost every label.
  - It draws letters at their real on-screen pixel size and divides the geometry back, so layout, best-fit, Outline/Shadow and `GetComponent<Text>()` all behave as before.
  - The extra scale is rounded to 0.25 steps and capped at 3× and at 256 px per letter.
  - Text created mid-animation sharpens once its scale settles; this is checked every 4th frame and allocates nothing.
- **Anti-aliasing.** In `ProjectSettings/QualitySettings.asset`, `antiAliasing` goes from 0 to 4 on Medium (Android's default level) and High (the web default level) only.
- **Responsiveness** (`PocketArcadeApp.cs`, `PocketArcadeApp.ReferenceSettings.cs`):
  - **Maximum FPS:** the default is now the display's highest refresh rate, 30–120, instead of a fixed 60. A value the user saved under the same key still wins, and the slider is unchanged. It is applied in `Awake`.
  - **Web pacing:** when the cap is at or above the display rate, the browser's own frame timing is used (vSync 1) instead of timer pacing, which stutters.
  - **Drag threshold:** `pixelDragThreshold` is now Android's 8 dp touch slop, with a minimum of 10 px. Unity's 10 px default is about 0.6 mm on a 420 dpi phone, so a resting finger turned taps on the scrolling menu into drags.
- **Device compatibility:**
  - **Live layout tracking:** the canvas match mode and safe area were computed once at startup. They now update when the screen size or safe area changes (split screen, folding phones, Android 16 desktop windowing, browser resize). The launcher and settings, which hold no game state, are rebuilt after 0.3 s, only if the layout size actually changed.
    - Proof of the old problem: `live-resize-stale/` shows a page about 1040 units tall and the "Use the spare bolt?" title cut off.
  - **Tablet column:** the centred-column threshold moved from height/width < 1.5 to < **1.76 (16:9)**.
    - 16:10 and 3:2 screens now get the centred column, so no page is shorter than on a 16:9 phone.
    - All phones, including 720×1280, are unchanged.
  - **Backdrop colour:** the area outside the page (tablet side bars, the strip under the system navigation bar) now takes the current page colour instead of a fixed dark strip.
  - **`Android()` build settings:**
    - `maxAspectRatio` 2.4 → 2.7. It has no effect today because the project uses the native aspect mode with a resizable activity.
    - It now also sets `resizeableActivity`, `renderOutsideSafeArea` and frame pacing (`optimizedFramePacing`) explicitly.
    - The 0.5.8 manifest already has `appCategory="game"` [M], so Android 16's large-screen override doesn't apply and the portrait lock holds.
  - **Reviewed and kept:**
    - minSdk 25 / targetSdk 36.
    - GLES3 first, then Vulkan.
    - ARMv7 + ARM64 + x86_64. x86_64 is 19 MB of the APK; drop it or ship an AAB if size matters.
    - The Android "blit" mode stays "Always". Switching to "Auto" saves one full-screen copy per frame, but I left it for device testing.

### 3. Estimated APK size and memory [E]
I used the per-texture sizes measured in the 0.5.8 APK [M] and exact ASTC block sizes. For compression inside the APK, I assumed the same ratio as the measured ETC2 group, with 2× as the upper bound.

| | 0.5.8 (measured) | After (estimated) |
|---|---|---|
| UI texture data in the APK | 3.17 MB | ~3.8 MB (up to 7.6 MB) |
| **Whole APK** | 70.4 MB | **~71–75 MB** |
| Memory if every UI texture were loaded | 60.9 MB | ~60.5 MB |
| The 43 menu posters | 20.5 MB | 27.3 MB |

- The memory total barely moves because the 166 RGBA32 textures become 4× smaller, while mipmaps add 33% and the Sliding Puzzle pictures go back to their native 1200 px.
- Font textures will grow, because letters are now drawn at about 1.5× their old pixel size: about 2.25× area, roughly +1–4 MB per heavily used font. CJK text is the worst case.
- [I] 4× anti-aliasing is mostly on-chip on mobile GPUs. If a low-end device drops frames, set it to 2 [U].
- [I] On GLES 3.0-only devices without ASTC support, Unity unpacks textures to RGBA32 at load: same image, more memory.
- The web `.data` file will grow; I didn't measure it.

### 4. Live web demo captures (current build, before my changes)
I removed the web page's fixed 720:1612 frame so the canvas fills each viewport like a phone, and used the 80-unit top inset as `Test-SetupWeb.cjs` does. Each viewport shows the menu, settings, a setup screen and 8 games, with no browser errors.
- **360×640, 360×800, 390×844, 412×915:** everything fits.
- **480×1152 (21:9):**
  - Spiderette's bottom row overflows: Undo touches the left edge and the "Add Column" label is cut off on the right.
  - The settings FPS card's "FPS" label is partly covered by the ball. This also happens at 768×1024 and 800×1280.
- **768×1024:** the centred column shows dark side bars; my backdrop fix covers these. Menu and setup clouds and hills extend outside the column into the margins.
- **800×1280:** the page gets short, the settings Language/Additional row is cut off at the bottom (it can still be scrolled to), and Connect 4 and Sliding Puzzle touch the screen edges. The new 1.76 threshold puts this size into the column layout.
- **Tall screens:** Sudoku and Spiderette leave 20–25% empty space at the bottom.

### 5. Issues for other owners (I did not edit these files)
- **Spiderette bottom row** (`ReferenceSpider.cs` / card kit): overflows at 21:9. Clamp the row's scale to `Mathf.Min(1, …)` when `ReviewHeight > 1612`, or space it from the 720 width.
- **`ReferenceTapMatch.cs:542`:** creates `typeof(Text)` directly, so it stays soft. Change it to `typeof(CrispText)` or use `Text()`.
- **`Launcher.cs` `LauncherRounded()`:** the rounded-corner sprite is 128 px with a 40 px corner, so plate corners are stretched 1.6–2.2×. Generate it at 512 px with a 160 px radius and set `pixelsPerUnitMultiplier = 160 / radius`.
- **`Art.cs` bevel/sphere/glow:** same issue. Generate them at least 2× their largest drawn size.
- **Tower and Ball Run** (`ReferenceTower.cs:178`, `ReferenceBallRun.cs:84`): their 3D render textures are capped at 1600 px on every platform. On a 1080×2400 phone that gives a 720×1600 image stretched 1.5×. Apply the cap only under `#if UNITY_WEBGL`, otherwise size it to the view's on-screen pixel size (max about 2400), and raise Ball Run's anti-aliasing to 4.
- **Settings FPS card** (`ReferenceSettings.cs`, outside my FPS-defaults scope): the ball covers the "FPS" label on short pages.
- **You (lead):** `Resources/Posters/` (20 images at 880×1168) is never displayed, since every one of those ids has a reference poster. It still ships, costing 3.35 MB of the APK. Move it out of `Resources` if the illustrated launcher isn't needed.
- **Optional:** vertically centre the top-anchored boards (Sudoku, Spiderette, Connect 4) on pages taller than 1612.

### 6. Differences that will remain
- The traced fonts' rounder corners and lighter weight.
- The original recordings are 720p H.264 video, so they can't show sharpness beyond that.
- ASTC is near-lossless, not bit-exact.
- Anti-aliasing smooths shape edges only, not textures or text.
- A real-device side-by-side is still needed [U].

### 7. Files changed
- New: `Assets/Editor/TextureQualityPolicy.cs` and `Assets/Scripts/CrispText.cs`, each with a `.meta`.
- Edited: `Assets/Editor/ReferencePosterImporter.cs`, `Assets/Editor/BuildReferenceReview.cs`, `Assets/Scripts/PocketArcadeApp.cs`, `Assets/Scripts/PocketArcadeApp.ReferenceSettings.cs`, `ProjectSettings/QualitySettings.asset`.
- 274 texture `.meta` files under `Assets/Resources/{ReferenceUI,ReferencePosters,PingPong}`.
- Backups of the originals are in the scratch folder `C:\Users\shind\AppData\Local\Temp\claude\37bce292059663ab\9f3dfe6f-ec08-446b-bb38-d6bfdbde9a6e\scratchpad\q\`: `PocketArcadeApp.cs.orig`, `QualitySettings.asset.orig` and `meta-backup\metas.tar`.

### 8. What to run next
1. Open Unity, then build `BuildReferenceReview.WebSetup`. A second build should log "0 reimported".
2. Run `Test-UnityUI.ps1` and `Test-SetupWeb.cjs`.
3. Re-run `capture-viewports.cjs` with `COLUMN_ASPECT=1.76` and the `DPR=2` capture, then `crisp.py`, to confirm sharpness now approaches the original's 0.70–0.73.
4. Before any APK: check that the size lands around 71–75 MB, and if possible test one low-end device for anti-aliasing cost.

Everything is in `c:\Users\shind\Downloads\com.JindoBlu.OfflineGames\PocketArcadeOffline\UIReview\quality-20261127\`:
- `sheets\sheet-<viewport>.png` (7 contact sheets) and `live-viewports\` (84 frames plus `capture-log.json`)
- `live-resize-stale\` (proof of the stale layout after a resize)
- `dpr2-720x1612\` (our captures at the original's scale)
- `crisp-text-compare.png`
- `capture-viewports.cjs`, `sheets.py`, `crisp.py`
