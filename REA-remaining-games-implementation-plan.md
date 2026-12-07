# REA-backed remaining-games implementation plan

Date: 2026-11-24  
Status: approved direction requested; implementation has not started under this plan

## Outcome

Keep the twenty existing playable Pocket Arcade games working, then independently reconstruct the remaining games that are confirmed to belong to the original app's released runtime. REA supplies evidence; Unity/C# supplies the new implementation. No original source code is to be copied.

The current static inventory contains 71 `GameInfo` declarations. Sixty have `includeInRelease=1`; twenty of those already map to current prototypes, leaving **40 release-enabled pending candidates**. Eleven release-disabled declarations stay out of scope unless the user explicitly adds them. Static declarations do not prove that a game is visible, reachable, or behaviorally complete in the installed original app.

## Evidence rules

Every finding and acceptance report must use one of these labels:

- **Observed:** directly visible in a supplied recording or a captured original-app runtime session.
- **Static evidence:** decoded APK declaration, serialized asset, resource link, IL2CPP type, field, or method signature.
- **Inferred:** a conclusion supported by evidence but not directly observed.
- **Independent design:** behavior needed for a working clone where the original is unknown.
- **Unknown:** not established; never silently promoted to fact.

REA method/type names may guide investigation, but they do not establish runtime behavior. Exact animation, balance, AI, scoring, progression, and reachability require original-runtime evidence. Preserve hashes and evidence IDs for every extracted artifact.

## Baseline that must not regress

- 20 playable Unity routes.
- Five working setup tiers per existing route.
- Latest WebGL build succeeded with Unity `6000.3.28f1`, size `57,317,050` bytes.
- Browser smoke test passed 20 routes, 100 setup states, and representative Water Sort, Nuts and Bolts, and Maze Paint interactions.
- Model suites passed `1,637,520` assertions.
- `originalParityVerified` remains `false`.

Before and after each implementation batch run:

```powershell
./Tests/Compile-WithoutEditor.ps1
./Tests/Test-AllModels.ps1
node ./Tests/check-module-inventory.cjs
./Tests/Test-UnityUI.ps1
```

Run the relevant WebGL build and browser playtest after the Unity/model tests. Do not run the compile-only check concurrently with Unity.

## Phase 0 — freeze and reconcile the catalog

1. Preserve the current build summaries, test reports, recording manifests, and resource manifests as the baseline.
2. Join each `GameInfo` declaration to its banner, icon, static configuration, metadata namespace/type candidates, and existing implementation status.
3. Use the original app in BlueStacks to capture the launcher from top to bottom, including category/filter/search behavior, ordering, hidden/locked entries, and each game's entry path.
4. Write `analysis-input/reference/runtime/original-runtime-catalog.json` with one row per declaration and these fields: declaration ID, displayed title, release flag, visible, reachable, order, category, entry capture, runtime version, evidence, and unknowns.
5. Reconcile the static 60 with the live launcher. Only `reachable=true` games proceed automatically. Disagreements remain blocked for evidence rather than guessed.

**Gate:** the live catalog, ordering, and actual remaining count are documented. If BlueStacks cannot be captured, implementation may proceed only as an explicitly labelled independent candidate—not as an exact original match.

## Phase 1 — make one evidence packet per game

Create `PocketArcadeOffline/Evidence/<DECLARATION_ID>/` containing:

- `evidence.md`: observed flows, static findings, inferences, unknowns, and evidence paths/IDs.
- `runtime/`: launcher, setup, tutorial, gameplay, pause, win, lose, replay, and settings captures where reachable.
- `assets.json`: icon/poster/sprite/font/audio/object references and provenance.
- `behavior.md`: rules, legal/illegal input, scoring, AI, modes, difficulty effects, progression, save/resume, and navigation.
- `acceptance.md`: measurable visuals, interaction fixtures, test cases, and unresolved differences.

Use targeted REA queries after checking existing `rea-report.md` and resource inventories. If native method bodies are needed, analyze the matching `global-metadata.dat` and `libil2cpp.so` pair. Do not describe behavior solely from a class or method name.

## Phase 2 — shared implementation foundations

Build reusable systems before duplicating them across games:

1. Runtime-backed game catalog and launcher ordering.
2. Shared setup/tutorial/interstitial/pause/result flows.
3. Difficulty profile and per-game progress/save schema.
4. Card engine: deck, pile, drag/drop, legal-move animation, dealing, undo, and save.
5. Turn-board engine: player/bot state, score plaques, turn animation, undo, and AI boundary.
6. Grid/path engine: drag paths, cell overlays, level loading, hints, undo, and completion.
7. Physics/arcade shell: deterministic state boundary, input mapping, pause, restart, score, and replay.
8. Evidence-driven motion primitives and accessibility-safe reduced-motion behavior.

The game model must own rules and state; the presenter must render model results. Never make animation timing decide legality.

## Phase 3 — eight reviewable batches

The batch order maximizes shared-system reuse. The titles below are the 40 static release-enabled pending candidates; final membership depends on Phase 0 runtime confirmation.

| Batch | Shared system | Candidate games |
|---|---|---|
| 1 | Grid paths and fills | Color Connect (`92_FLOW`), Block Fill (`108_FILL`), Multi-Color Fill (`108_FILL2`), Escape (`110_UNBLOCKME`), Chess Puzzles (`81_CHESSPUZZLE`) |
| 2 | Blocks and number tiles | Number Merge (`115_NUMBERDROP`), NUMBER CONNECT (`83_2248`), Wooden Blocks (`62_BLOCKPUZZLE`), Color Blocks (`116_BLOCKBLAST`), Tap Match (`64_TAPMATCH`) |
| 3 | Solitaire/card foundation | Solitaire (`58_SOLITAIRE`), Freecell (`93_FREECELL`), Spider Solitaire (`109_SPIDERSOLITAIRE`), Spiderette (`109_SPIDERETTE`), Color Cards (`102_CARDPARTY`) |
| 4 | Card/dice/table games | Hearts (`98_HEARTS`), Spades (`134_SPADES`), Yatzy (`71_YAZY`), Dominoes (`107_DOMINO`), Backgammon (`87_BACKGAMMON`) |
| 5 | Strategy boards | Chess (`66_CHESS2`), Checkers (`23_DAMA`), Mancala (`67_MANCALA`), Ludo (`70_LUDO`), SEA BATTLE (`84_BATTLESHIP`) |
| 6 | Sports and aiming | Ping Pong (`1_PINGPONG`), Pool (`3_POOL`), Soccer Pool (`82_SOCCERSTARS`), Darts (`105_DARTS`), Archery (`112_ARCHERY2`) |
| 7 | Arcade physics | Flappy jump (`72_FLAPPYDUNK`), Ball Run (`132_SLOPE`), Tower (`139_TOWER`), Animal Stack (`128_ANIMALTOWER`), Fruit merge (`95_WATERMELON`) |
| 8 | Special mechanics | Snake (`79_SNAKE2`), Snakes (`136_SNAKES`), SAND FALL (`121_SANDFALL`), Word Finder (`75_WORDFINDER`), Guess The Person (`145_GUESS_THE_PERSON`) |

For each game within a batch:

1. Complete its evidence packet.
2. Write a pure model and deterministic tests before the Unity screen.
3. Implement the real playable route, not a mockup.
4. Implement only observed modes/difficulties as original behavior; label additional profiles as independent where necessary.
5. Add save/resume, reset, pause, back handling, tutorial, results, and navigation.
6. Add Unity integration tests and a browser interaction smoke test.
7. Produce same-state original/current comparison images and a short interaction capture.
8. Update `reconstruction-progress.json` truthfully. `prototype` is not `verified`; parity flags stay false until evidence proves them.

**Batch gate:** publish a localhost WebGL review and wait for user approval before applying the batch's visual language more broadly or starting the next batch.

## Definition of done

A game is implementation-complete only when:

- Its runtime presence and route are evidence-backed, or it is clearly labelled an independent candidate.
- Rules, input, win/lose, scoring, modes, AI, progression, and save behavior have tests.
- Unity gameplay is functional through pointer/touch input and survives pause/resume/back/restart.
- No current game or save schema regresses.
- WebGL route and representative interaction smoke tests pass.
- Original/current comparison artifacts exist and all differences/unknowns are listed.
- The user approves the review batch.

“Exact parity” requires direct original/current comparisons for the relevant flow. Passing tests alone establishes functionality, not visual or behavioral identity.

## Final integration and APK gate

After all approved runtime-confirmed batches:

1. Run full model, inventory, Unity UI, save-migration, WebGL, and Android build checks.
2. Crawl every route from the launcher and validate return navigation.
3. Test representative low-, mid-, and high-end Android screen sizes and safe areas.
4. Perform a physical Android install/play test, offline test, upgrade/save-retention test, and clean-install test.
5. Generate a parity matrix listing observed matches, known deviations, independent behavior, and unknowns.
6. Build a signed APK only after explicit user approval. Asset/font/audio redistribution rights must be reviewed separately from technical parity.

## Estimated sequence, not a time promise

The work is gated by evidence and approval rather than a single blind build: catalog reconciliation, shared foundations, eight five-game batches, full integration, then APK. If runtime evidence is missing for a candidate, mark it blocked and continue with the next evidenced candidate instead of inventing an “exact” version.
