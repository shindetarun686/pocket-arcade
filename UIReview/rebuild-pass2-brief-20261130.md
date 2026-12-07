# Pass 2 brief: match the 10 rebuilt games to the original APK (2026-11-30)

The user tried the web demo and said: "for the 10 games it is not matching the original apk ... match it with the original apk:
the UI, animation, effects, colors, quality, everything I want same as the original apk."

The first pass got rules and rough layout from data, but nobody compared screens. This pass is screen-by-screen visual
matching. Same games, same agents, same file ownership as `rebuild-brief-20261130.md`.

## What must match the original (everything)
- **Layout:** every element's position, size, anchoring, z-order on the 720-unit page (RecordedTopInset 80), for each state:
  start/idle, aiming/playing, mid-game, scoring moment, round end, game over/result.
- **Colours:** exact hex values from the data (SpriteRenderer/Image colours, camera background, materials, gradients,
  gameColor). No "own palette" any more: use the original's colours.
- **Shapes and proportions of all graphics:** redraw each sprite (pieces, boards, backgrounds, icons, buttons, characters,
  fruit, animals, hoops, ships) in code at the original's size, silhouette, shading style and colours so it reads the same.
  Use the decoded sprites as the visual reference you look at (render them into your scratch folder), but do NOT import,
  trace or copy their pixels into Assets: draw them yourself (procedural textures/meshes, `Art.*`, generated PNGs from
  your own drawing code). Same rule for fonts (use the app's existing font) and text (own wording, same meaning and length).
- **Animation:** decode DOTween/Animator/JTransition/particle data and match durations, easing, delays, scale/position
  keyframes, and ordering. Camera moves/zooms too.
- **Effects:** particle systems (count, colours, lifetime, speed, size curve, gravity), flashes, shakes, trails, score pops —
  match the decoded parameters.
- **Quality:** crisp at device resolution (CrispText via `Text()`, high-res generated textures, no blurry scaling, smooth
  edges/anti-aliasing, 60 fps without per-frame UI rebuilds).
- **Flow:** the same screens in the same order with the same timings (intro, turn changes, pauses, results).

## Method (per game)
1. Build an internal reference render of the original screen states from the decoded prefab tree + original sprites +
   colours (Python/UnityPy, in your NEW scratch folder only — never copied into the project). This is for comparison only.
2. Capture the current version of our game from the running web demo `http://127.0.0.1:4179/` with Playwright
   (`Demo/node_modules/playwright-core`, Edge at `C:/Program Files (x86)/Microsoft/Edge/Application/msedge.exe`;
   see `Tests/Test-SetupWeb.cjs` / `Tests/Capture-NutsHint.cjs` for how to open a game: launcher card → setup → PLAY).
   Note: the demo is the build BEFORE your pass-2 edits.
3. Make a side-by-side image (reference | ours) per state, list every difference, fix them in code.
4. Re-render a mock of the corrected layout from your code's numbers next to the reference so the lead can check before
   rebuilding. The lead rebuilds WebGL and captures the real result afterwards.

## Known bug to fix
- Archery: the "Hold, drag to aim, let go to shoot" hint is drawn behind the target board (z-order).

## Rules (unchanged)
Edit only your own game files; shared-file changes as snippets in your report. Keep model tests passing, save keys loadable,
UI names/log lines the tests use. C# 5 in `*Models.cs`. `UiMotion.Ensure<T>`. Respect `MotionInstant`. Compile with
`Tests\Compile-WithoutEditor.ps1`. Do NOT run Unity or builds. Never copy original source code. Label claims [D]/[I]/[?].

## Report
Per game: side-by-side PNG paths (reference | ours-before | ours-after mock), the difference list (fixed / not fixed + why),
changed files, snippets, compile + model test results.
