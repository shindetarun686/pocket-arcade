# Original-video parity implementation plan — 2026-11-24 reference set

## Decision gate

This document is an evidence-backed implementation plan only. No gameplay or UI implementation was changed while preparing it. Work should begin only after approval.

Goal: visually and behaviorally align the existing twenty Pocket Arcade games with the recorded original application, without adding games or replacing working rules with mockups.

## Analysis method and evidence integrity

All eight recordings were decoded sequentially, frame by frame. Adjacent-frame luminance change was measured for every decoded frame; full-resolution evidence frames were retained every 0.25 seconds. Each recording has a SHA-256 hash, media metadata, motion-event index, sampled frames, and contact sheets in [`new-reference-set`](original-recordings-20261124/new-reference-set/).

| Recording | Duration | Decoded frames | Directly observed content |
|---|---:|---:|---|
| `152114` | 168.882 s | 4,019 | Launcher; 4 in a Row; Tic Tac Toe; Hangman; Sound Memory; Dots and Boxes; Minesweeper; Reversi; Color Connect |
| `151334` | 37.093 s | 888 | Pointers |
| `151829` | 24.843 s | 582 | Petdoku |
| `151914` | 24.669 s | 588 | Maze Paint |
| `152006` | 22.588 s | 530 | Matching Numbers |
| `151941` | 21.301 s | 510 | Shikaku |
| `113945~2` | 22.274 s | 527 | Water Sort, including setup-mode animation and completion |
| `115226` | 31.061 s | 745 | Nuts and Bolts, multiple levels and completions |
| **Total** | **352.710 s** | **8,389** | **14 of the existing 20 games, plus one out-of-scope original game** |

The exact hashes and strongest frame-change timestamps are in [`index.json`](original-recordings-20261124/new-reference-set/index.json) and each recording's `manifest.json`.

### Evidence labels

- **Observed** means visible in one or more supplied recordings.
- **Current delta** means a difference found by comparing the recording with the current Unity implementation and its UI-building scripts.
- **Unknown** means the recordings do not prove the detail. Unknowns must not be silently invented.

## What the recordings establish

### Shared application language

**Observed**

- The launcher uses a dense two-column poster grid with rounded cards, an off-white page, a compact fixed top bar, and game-specific illustrated posters.
- Opening a game shows a game-specific setup panel, then a brief white `OFFLINE GAMES / NO WIFI GAMES` interstitial before gameplay.
- Gameplay is portrait-first at the recorded 720 × 1612 aspect. The top navigation is intentionally small; the board/object area receives most of the screen.
- Puzzle games generally use warm cream or pale cyan backgrounds. Sort games use a deep purple background. Versus games tint the whole scene blue or coral to communicate whose turn it is.
- Back is a white circular control with a pink chevron. Restart is a matching white circular control with a pink reset arrow.
- Level/difficulty appears in a small centered header. Score, streak, or player-versus-bot plaques sit immediately below or beside it.
- Hint, undo, and add actions are round yellow controls with white pictograms and small count badges. Disabled actions become dark and low contrast.
- Success uses a dark translucent purple overlay, large yellow praise text, particles/confetti, and contextual next/home controls. Failure uses a similar modal layer with explicit recovery choices.
- Feedback is staged: input highlight, object motion, settle/flip, score update, then celebration. It is not a single immediate state swap.

**Current delta**

- The current Unity shell is more uniform and card-like than the original. It uses shared generic headers/action bars where the recording uses small floating controls and game-specific composition.
- Several boards use flat procedural rectangles or glyphs. The original depends on bevels, outlines, shadows, material highlights, and layered motion.
- Existing `UiMotion` effects cover simple pulse/slide feedback but not the original's multi-stage pours, falling discs, flips, continuous maze travel, pointer exits, turn-color wipes, or completion choreography.
- Current launcher posters and gameplay styling are not consistently sourced from the same original visual system.

### Setup difficulty selector

**Observed**

- The difficulty face changes expression with the mode, and the title/accent color, slider thumb, play button, and level label transition together.
- The change is a short blended state transition: the old label fades/moves away while the next appears; the face reacts rather than simply changing a static icon.
- Water Sort visibly demonstrates Easy and Medium in this batch. Earlier supplied evidence established the complete five-tier sequence through Ultra Hard.

**Required change**

- Keep the five working difficulty levels already implemented.
- Replace remaining generic face details with the evidence-derived eye, mouth, brow/horn, color, and timing profiles.
- Use one shared interruptible transition controller so rapid slider changes blend from the current state instead of restarting or snapping.

## Game-by-game implementation plan

### 1. Water Sort — high-priority reference target

**Observed**

- Deep purple playfield; thin translucent test-tube outlines; glossy layered liquid with clear horizontal color boundaries.
- Selecting a tube raises it. Pouring consists of lift, travel, tilt, a narrow continuous stream, target fill growth, source depletion, return, and settle.
- The source tilt and target stream endpoint adapt to tube position. Invalid or unavailable actions do not fake a transfer.
- Completed tubes trigger glow/spark effects. Whole-level completion produces confetti and a darkened `CONGRATS!` overlay.
- Controls are bottom-aligned: undo on the left, hint on the right, with badges and a temporary/add-tube slot near the board.

**Current delta / change**

- Retain the working transfer model. Replace the current presentation with a state-driven tube renderer and a single pour animation timeline bound to the actual transfer result.
- Add glass rim, outline, liquid mask, surface highlight, selected elevation, stream geometry, target splash, settle easing, and per-tube completion effects.
- Match recorded board spacing and the 3-over-2 Easy layout before scaling layouts for other difficulties.

### 2. Nuts and Bolts — high-priority reference target

**Observed**

- Deep purple playfield; silver threaded bolts on elliptical bases; chunky colored nuts with cylindrical/hex-like depth, center holes, bevel highlights, and soft shadows.
- A selected nut lifts vertically above its source, travels horizontally, descends over the target bolt, and settles with a small bounce.
- Completed monochrome stacks glow, emit sparks, then participate in a larger confetti/firework completion sequence.
- Layout can include ghost/locked bolt positions. Bottom actions are undo, hint, and add, with count badges.

**Current delta / change**

- The existing custom nut and bolt graphics are a strong base, but dimensions, material shading, bolt pitch, nut elevation, shadow softness, spacing, and choreography must be tuned against these frames.
- Bind motion to explicit phases: pick-up, clear-stack rise, horizontal travel, aligned drop, bounce, stack-complete pulse, level-complete sequence.
- Prevent board rebuilds during motion; animate existing visual objects and commit the model state at the correct phase boundary.

### 3. Matching Numbers

**Observed**

- White 9-column ruled grid with numbers occupying the upper rows and empty ruled space below.
- Compact top plaques show current mode and all-time value; `Stage 1` appears immediately above the grid.
- Selected matching/sum-to-ten numbers highlight orange; a blue orthogonal connection trace and `+1` animate before the pair disappears and the remaining board compacts.
- A blue `Well Spotted!` message with a smiling face appears below the active number rows.
- Hint and Add use yellow circular controls; a bottom banner occupies reserved space in the recording.

**Current delta / change**

- Preserve current pair validation and compaction. Redesign the board as a ruled paper surface and add selection, path-trace, score-pop, removal, and compaction phases.
- Match original nine-column density, type weight, empty-row treatment, and feedback placement.

### 4. Shikaku

**Observed**

- Warm peach background; white rounded grid cells with sparse black clue numbers.
- Dragging/selecting creates a tall or wide translucent colored rectangle with rounded corners and a subtle shadow. Different completed regions receive different muted colors.
- The active row/selection band briefly highlights in pale yellow or pink.
- Top shows difficulty, level, and restart; bottom shows undo and hint.

**Current delta / change**

- Keep current rectangle legality and puzzle model. Replace per-cell fill emphasis with a region overlay layer that spans the exact selected rectangle.
- Add drag-preview, valid/invalid release feedback, region settle, and undo dissolve while retaining touchable cells beneath.

### 5. Maze Paint

**Observed**

- Warm cream page; compact beveled dark-gray maze tiles arranged as a freeform shape rather than a boxed board.
- A glossy white/silver ball slides continuously until blocked. Its path fills bright magenta tile by tile and leaves a sparkle trail.
- Cornering and long runs use smooth, continuous travel; the ball does not teleport between cells.
- Completion dims the scene and displays `AMAZING!`; the next level restores a clean unpainted maze.

**Current delta / change**

- Preserve the current generated maze and legal slide result. Use the model's returned path to animate the ball continuously through every traversed cell, painting beneath it at timed checkpoints.
- Add beveled maze edges, inner grid lines, ball highlight/shadow, trail particles, and completion overlay.

### 6. Petdoku

**Observed**

- Six-by-six board with thick, rounded colored region tiles: predominantly green with purple, blue, and red regions.
- Empty excluded cells show a bold white X. Placed pets use a cat-face illustration. The top shows pet count (`1/6` in the recording), three hearts, and a compact rule legend.
- Touches change cell state with a quick mark animation. Invalid progress can trigger a dark explanatory modal over the board.
- Undo and hint are bottom yellow controls.

**Current delta / change**

- Keep placement validation and marking rules. Replace generic marks with evidence-matched X and cat visual states, rounded region tiles, rule legend, heart/life feedback, and modal treatment.
- Add mark scale/fade, invalid-cell shake, heart loss, hint pulse, and modal entrance/exit.

### 7. Pointers

**Observed**

- Pale cyan field containing a dense freeform maze of thin gray pointer tracks; arrows are integrated into those tracks rather than displayed as a conventional square tile grid.
- Top shows difficulty, level, and three hearts. Hint sits at bottom right; the recording reserves a bottom strip beneath gameplay.
- A valid pointer travels along its indicated open path and exits the play area. Invalid interaction is associated with life/heart feedback.
- Removed paths leave clean negative space; some active/hinted paths use blue emphasis.

**Current delta / change**

- Keep current solvability/order model, but render connected pointer paths as thin rounded strokes with arrowheads and animate valid pointers through the complete exit route.
- Add invalid pulse/shake and heart-loss sequence. Board generation must expose path geometry to the renderer instead of only cell identity.

### 8. 4 in a Row

**Observed**

- Dark charcoal board with round sockets. Player discs are coral and bot discs cyan.
- A disc appears above its selected column, falls through the column, and settles into the lowest free socket.
- The whole background changes between coral and cyan turns. A large semicircular `Your turn` indicator rises at the bottom; bot turns show a dark `Bot thinking` pill near the top.
- The compact top plaque shows player versus bot score.

**Current delta / change**

- Preserve board/AI rules. Add a column-preview disc, gravity drop with settle, win-line emphasis, bot-think delay, full-background turn tween, and interruptible turn banners.

### 9. Tic Tac Toe

**Observed**

- Large black three-by-three grid floating directly on a blue/coral turn-colored background.
- Coral X and cyan O marks draw/scale into place. The same `Your turn`/`Bot thinking` and score-plaque system used by 4 in a Row is reused.

**Current delta / change**

- Preserve rules and AI. Replace boxed cells with the floating line grid, animate stroke drawing, and share the recorded versus-turn system with 4 in a Row, Dots and Boxes, and Reversi.

### 10. Dots and Boxes

**Observed**

- White board slab with black dot lattice. Player and bot edges appear coral and cyan; completed structure remains black/colored according to state.
- The full-page background changes with the active turn and uses the same score plaque and turn banners as other versus games.
- Edge placement is animated rather than instantly replaced.

**Current delta / change**

- Preserve capture/extra-turn logic. Animate each edge from one dot to the other, add box-fill/capture feedback, and integrate the shared versus-turn controller.

### 11. Reversi

**Observed**

- Bright green board with a thick dark outer frame and subtle square grid.
- Discs are glossy black and white. New placements appear at legal cells and captured discs flip between colors.
- Blue/coral turn backgrounds, score plaque, bot-thinking pill, and bottom `Your turn` treatment match the other versus games.

**Current delta / change**

- Preserve move legality, passes, and AI. Add legal-move cue, placement pop, staggered 3D-like disc flip, score update after the last flip, and shared turn feedback.

### 12. Sound Memory

**Observed**

- A circular four-segment console with cyan, green, red, and yellow quadrants, a heavy black rim, glossy highlights, and a center `SCORE` disc.
- Playback flashes one quadrant toward cream/white and pairs the visual flash with a tone. The sequence grows and user input is locked while playback runs.
- Top plaques show mode score and all-time score.

**Current delta / change**

- Preserve sequence rules and input locking. Replace flat controls with the circular segmented console; add press depth, highlight bloom, timed tone envelopes, incorrect-sequence feedback, and score pulse.

### 13. Hangman

**Observed**

- Dark blue background framing a cream hanging-paper board with a purple outer shadow/frame.
- Red/orange gallows and a black stick figure build one segment per error. The word appears as purple underscores/letters; a compact on-board alphabet marks used letters.
- Top plaques track current and all-time streak, with a language flag at top right.
- Success uses the shared dark overlay and `YEAH, YOU DID IT` result treatment.

**Current delta / change**

- Preserve vocabulary and letter rules. Recompose gameplay as the hanging board, animate each gallows/body stroke, add used-letter strike/fade, word-letter reveal, streak plaques, language affordance, and shared result overlay.

### 14. Minesweeper

**Observed**

- Dark gray field with a large grid of raised white square tiles; revealed numbers are cyan/green and mines use black/red graphics.
- Bottom controls include mine count, a highlighted dig tool, flag tool, and hint.
- Triggering a mine produces a rapid mine-reveal/explosion cascade across the board, then a dark `Level Failed` modal with `No Thanks` and `Save Me` actions.

**Current delta / change**

- Preserve safe generation, reveal, flag, and chord behavior. Add raised-tile material, tool-mode state, reveal wave, flag placement, mine-trigger shake/flash, cascading failure reveal, and recovery modal.

### Out-of-scope observation: Color Connect

The end of `152114` shows Color Connect: colored endpoints on a dark square grid joined by orthogonal swipe paths. It is not one of the agreed existing twenty modules. It should not be added during this parity pass.

## Existing games not visually proven by this batch

The following six current modules have no gameplay footage in these eight recordings:

- Cross Sums / Number Sums
- Memory
- Sliding Puzzle
- Sudoku
- Number Slide / 2048
- Word Guess / Wordle

They should retain their working logic and current UI until direct reference footage is available. Shared shell improvements may be applied to them only where the evidence is truly common: navigation controls, level header, action buttons, transition overlay, typography, safe area, and result framework. Their board art and game-specific motion should not be claimed as exact yet.

## Implementation sequence

### Phase 0 — lock evidence and visual metrics

1. Keep the recording hashes/manifests as immutable evidence.
2. Build a measurement sheet for the 720 × 1612 reference: safe-area offsets, board bounds, control diameters, text baselines, colors, corner radii, shadows, and transition durations.
3. Create named frame bookmarks for setup entry, first interaction, turn change, invalid action, success, and failure where observed.

**Acceptance:** every implemented visual value points to a measured frame or is explicitly marked as an approximation.

### Phase 1 — shared Unity presentation systems

Implement these once, then reuse them:

1. `OriginalGameShell`: compact back/restart/header/score layout with per-game background profile.
2. `OriginalActionControl`: yellow circular hint/undo/add controls with badges and disabled state.
3. `OriginalTransition`: setup-to-white-logo-to-gameplay fade.
4. `VersusTurnPresenter`: coral/blue background tween, `Your turn`, `Bot thinking`, and score plaque.
5. `OriginalResultOverlay`: success/failure dimmer, praise title, particles, buttons, and navigation.
6. Motion primitives: lift/travel/drop/settle, line draw, path travel, disc flip, object flash, staggered reveal, confetti/sparks.

**Acceptance:** shared components are interruptible, use unscaled time where appropriate, avoid layout rebuild during active motion, and remain touch-safe at phone aspect ratios.

### Phase 2 — two approval references

Implement full parity passes for:

1. **Water Sort** — validates dark sort-game shell, layered object rendering, complex transfer animation, controls, and completion.
2. **Maze Paint** — validates light puzzle shell, generated board mapping, continuous path motion, progressive fill, and result overlay.

Produce side-by-side screenshots and short matching interaction captures at the same timestamps/board states as the original.

**Acceptance:** user approves these two before the remaining twelve recorded games are changed.

### Phase 3 — remaining recorded games in system groups

1. **Sort-object system:** Nuts and Bolts.
2. **Versus system:** Tic Tac Toe, 4 in a Row, Dots and Boxes, Reversi.
3. **Light puzzle system:** Pointers, Petdoku, Shikaku, Matching Numbers.
4. **Special boards:** Sound Memory, Hangman, Minesweeper.

Each game is migrated independently. Its model tests must pass before and after the visual change.

### Phase 4 — launcher poster and navigation parity

1. Match two-column poster proportions, padding, card radius, title placement, illustrated art crop, and fixed top bar.
2. Use the original evidence inventory for posters where an extracted original asset is legally and technically available; otherwise recreate an original-looking but independently produced illustration from the measured composition.
3. Keep only the existing twenty Pocket Arcade routes.

### Phase 5 — verification

1. Add deterministic board seeds or recorded state fixtures for every compared scene.
2. Capture Unity output at the reference resolution and identical interaction checkpoints.
3. Generate original/current overlays and pixel-difference heatmaps, ignoring OS status bars and third-party ad regions.
4. Run model suites, twenty-route navigation tests, small-phone/safe-area tests, and WebGL input tests.
5. Deliver a web demo for approval. Do not generate the APK until that approval.

## What will not be copied

- No decompiled source code will be copied.
- Third-party advertisement artwork and ad-network behavior will not be reproduced. The gameplay layout may retain an equivalent safe-area/reserved-space treatment where necessary.
- The out-of-scope Color Connect game will not be added.

## Unknowns and evidence still needed

- Exact game-specific UI for the six unrecorded current modules.
- Exact visual/layout changes for all five difficulties in every game; most recordings show Easy or Medium only.
- Complete rules, generation parameters, AI timing, progression, and balance across every difficulty. The recordings show examples, not the full data set.
- Exact audio samples, pitch envelopes, haptic patterns, and device-specific latency.
- Pause behavior is not demonstrated. Some games show success or failure, but not both outcomes for every module.
- Landscape/tablet composition, not shown in the portrait recordings.
- Some bottom regions contain live advertisements. Their graphics and dynamic behavior are external and should be excluded from parity scoring.

## Recommended approval

Approve Phases 0–2 first. Water Sort and Maze Paint exercise the two most different visual families and the most demanding animation types. Once their side-by-side reference captures are accepted, the shared systems can be safely applied to the other twelve evidenced games without a blind twenty-game rewrite.
