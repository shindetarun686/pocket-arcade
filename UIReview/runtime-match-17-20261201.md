# Live original-app comparison: 17 games

User scope: collect evidence from the original Offline Games installation in
BlueStacks, then match the existing seventeen Unity games. Web review precedes
any new APK. No additional games are requested.

## Verified starting point

- All seventeen catalog entries already route to full `ShowReference*` screens.
  Do not reactivate the superseded `FiveGameBatch.cs` or `FinalFive.cs` screens.
- The preserved pass-2 build is `Builds/SetupNutsReviewWeb`, finished
  `2026-12-01T05:31:42.6450235Z`, size 80,036,597 bytes, normally served on 4179.
- The newer evidence implementation build is `Builds/RuntimeEvidenceReviewWeb`,
  finished `2026-12-01T12:42:58.6310485Z`, size 80,045,109 bytes, served on
  `http://127.0.0.1:4181/`. It is a review build, not an exact-parity claim.
- `Builds/Setup60ReviewWeb-staging` on 4180 is older (November 30). It must not
  be presented as the December 1 visual pass.
- Existing comparison sheets use reconstructed prefab renders, **not screenshots
  of the original running app**. They do not certify runtime parity.
- BlueStacks App Player 5.22.296.1002 is installed and running (Pie64 instance).
  Its Android endpoint at `127.0.0.1:5555` responds to `getprop` as Android 9,
  model SM-S908E. Package, input and screenshot access now work through the
  workspace platform-tools on the isolated ADB server at port 5041.
- Initial configuration inspection reported local ADB disabled. The user then
  enabled and saved it; `bst.enable_adb_access="1"` is verified and package,
  display and screenshot access now work. Remote ADB access remains disabled.
- The original game was absent in this new instance. Installed the supplied
  `base.apk` plus `split_config.arm64_v8a.apk` successfully. Its verified version
  is 3.16.1, version code 3418. The running game rotates the 1600x900 display to
  900x1600 portrait. The first launch reaches its welcome/Terms screen.
- The user pressed Continue themselves and confirmed that the game menu is
  visible. No automated action accepted the original Terms or Privacy Policy.
- REA MCP ADB cannot currently select a binary from its own PATH. An installed
  REA 6.9.0 CLI exists in the npm cache; use `REA_ADB_PATH` with the existing
  workspace platform-tools for CLI evidence. Keep ordinary ADB observations
  distinct from REA Evidence records.

## Runtime evidence acquired on December 1, 2026

All images below are direct screenshots of the running original package. Their
hashes and acquisition timestamps are recorded in `acquisition.jsonl`.

- `menu-visible-2026-12-01T07-24-40-352Z.png`: launcher at its top position.
  Observed: two-column portrait cards, cream paper background, large custom
  poster art and badges such as Most Popular and New.
- `menu-edge-scroll-2026-12-01T07-25-56-645Z.png`: lower launcher position.
  Observed cards include Guess The Person, Fruit Merge, Escape, Ball Run,
  Multi-Color Fill and Tower.
- `menu-scroll-2-2026-12-01T07-25-14-563Z.png`: Shikaku setup screen reached
  while validating navigation. Observed common setup anatomy: illustrated
  instruction header, back/settings/favourite controls, expressive difficulty
  face, labelled difficulty slider, Play/level button and Help.
- `guess-person-setup-2026-12-01T07-26-15-918Z.png` and
  `guess-person-settings-2026-12-01T07-26-36-361Z.png`: first-run settings
  callout and unobstructed setup. Observed bot/friend entry buttons and the
  character-style difficulty control.
- `original-current-state-2026-12-01T07-30-24-558Z.png`: original character
  selection with 30 named portraits in a 5 x 6 board.
- `guess-person-board-2026-12-01T07-30-43-439Z.png`: selected portrait state and
  green Confirm control.
- `guess-person-play-board-2026-12-01T07-30-59-002Z.png`: active gameplay with
  the full portrait board plus Gender, Eye Color, Hair, Hair Color, Skin Tone,
  Accessories and Facial Hair category controls.
- `snakes-direct-test-2026-12-01T07-38-00-873Z.png`: Snakes setup. Observed a
  purple illustrated header and the common Medium difficulty control.
- `snakes-replay-cycle-2026-12-01T07-40-41-437Z.mp4`: 40-second original
  replay cycle including active movement and the death flow. ADB steering
  raised the score from 30 to 103 before collision.
- `snakes-gameplay-ready-2026-12-01T07-39-46-045Z.png` and
  `snakes-result-2026-12-01T07-40-23-797Z.png`: Save Me/No Thanks overlay and
  the original results panel with score, difficulty, three record rows, Home
  and Play Again controls.
- `chess-setup-2026-12-01T07-49-00-220Z.png` and
  `chess-gameplay-2026-12-01T07-50-38-481Z.png`: original setup and first board.
  Observed a peach field, centered 8 x 8 board with thick black surround,
  outlined pieces, 16-versus-16 top panel, restart and one-use Undo.
- `checkers-setup-2026-12-01T07-55-40-600Z.png` and
  `checkers-gameplay-2026-12-01T07-58-16-123Z.png`: matching setup anatomy and
  an 8 x 8 board using cream/tan cells, outlined circular pieces, 12-versus-12
  top panel, restart and Undo.
- `pool-setup-2026-12-01T08-01-43-639Z.png` and
  `pool-gameplay-2026-12-01T08-02-58-794Z.png`: original green illustrated
  setup and tall table. Observed six oversized black pockets, brown rails,
  compact racked balls, cue ball target halo and 0-versus-0 score panel.
- `backgammon-setup-2026-12-01T08-13-41-718Z.png` and
  `backgammon-gameplay-2026-12-01T08-15-10-357Z.png`: original setup and board.
  Observed a centered board with bold black frame, cream/coral points, outlined
  black/white checkers, translucent upper/lower trays and the coral Roll bar.
- `fruit-merge-setup-2026-12-01T08-30-36-175Z.png`,
  `animal-stack-setup-2026-12-01T08-32-44-858Z.png`, and
  `dominoes-setup-2026-12-01T08-34-53-994Z.png`: verified setup-only evidence.
- `sand-fall-setup-2026-12-01T08-37-56-036Z.png`: setup evidence acquired, but
  the frame is rotated during an orientation transition and needs recapture.
- `catalog-map-1` through `catalog-map-10` screenshots establish the runtime
  card order and poster art for all seventeen targets. They also show that the
  original posters are bespoke illustrations rather than reusable generic
  cards.

Third-party interstitial-ad captures were encountered while returning from
games. They are retained only as acquisition diagnostics and are explicitly
excluded from UI/gameplay parity decisions.

The original Unity process was then restarted without clearing app data because
its in-game Exit control did not respond to injected coordinates. Android logs
show a normal Unity 2022.3.62f3 IL2CPP/arm64 startup and no crash, but the new
surface is temporarily black while BlueStacks finishes initialization. Black
startup frames are diagnostic only and are not visual-reference evidence.

## Evidence implementation pass

Changes made only from the runtime frames above:

- Guess The Person now exposes the observed settings gear and its first-use
  “Tap here to change the game settings!” pointer.
- Chess and Snakes setup screens expose the three difficulty stops visible in
  the captured app. Their deeper model data is retained; it is not presented as
  an extra visible stop in this observed build.
- Guess The Person, Snakes, Chess, Checkers, Pool and Backgammon use the exact
  observed English setup descriptions instead of earlier paraphrases.
- Dominoes, Fruit Merge and Animal Stack also use their observed setup wording.
  Animal Stack's original setup visibly offers Solo, Bot and Friend; the current
  independent gameplay model supports Bot and Friend only, so this pass does
  not add a misleading Solo button that launches the wrong rules.
- Setup headers without a distributable poster bitmap now render their existing
  game-specific code-native illustration rather than a blank flat colour.
- The invented Checkers rule-status chip below the board was removed because it
  is absent from the original gameplay capture. The setting and rule remain.
- Snakes now follows the observed death branch: dimmed Game Over overlay,
  No Thanks and Save Me controls, and an offline extra-life continuation that
  preserves score and restores the protected player in the arena. No ad art or
  ad network behavior is reproduced.

Reconstruction checks and frames are under
`UIReview/runtime-evidence-pass-20261201/`. `capture-log.json` records six live
WebGL frames and verifies that Save Me returns to a non-dead running state.
These are clearly labeled reconstruction output, not original evidence.

## Capture checklist

For each game acquire the same mode, difficulty, orientation and state in the
original and the current Unity player. Capture setup; first playable frame;
one deliberate interaction; movement/turn/scoring animation; pause or restart;
and a naturally reached result. Missing states stay explicitly unverified.
Record source app version, display size, actions, timestamps and file hashes.
Never clear original saves to obtain a screenshot.

| Game | Primary runtime questions |
| --- | --- |
| Dominoes | Turn marker, draw pile and result animation, target score variant |
| Pool | Classic controls, cue/power and shot scale, ball-in-hand, rolling balls |
| Backgammon | Board orientation, dice/checker/tray motion, turn controls |
| Yatzy | Bot-turn rotation/shift, dice collection, scoring previews |
| Ludo | Starting players, arrows/locks, dice, capture and home effects |
| Chess | Entry/result flow, move/check indicators, layout on short screens |
| Checkers | Forced-capture marker, crown and slide timing, rules/result flow |
| Soccer Pool | Pitch framing, team dimming, aiming and goal/reset timing |
| Archery | Camera/target scale, bow placement, aim and arrow flight |
| Word Finder | Actual crossword/wheel layout, letter selection and reveal |
| Fruit merge | Fruit shapes, preview, merge timing, powers and overflow flow |
| Flappy jump | Camera framing, hoops/hazards, score combos and extra life |
| Sea Battle | Placement-to-play flow, board visibility, shot/splash/smoke |
| Sand Fall | Initial power states, grain settling, line clear effects |
| Animal Stack | Solo/bot backgrounds, animals, platform and camera changes |
| Snakes | Body width, camera scale, controls, food/bots and extra life |
| Guess The Person | Portraits, own-person card, categories, settings and result |

## Acquisition tools

`analysis-input/tools/Capture-OriginalAndroid.cjs` records original-app runtime
observations and hashes under `UIReview/original-bluestacks-20261201/`.
It targets only the selected BlueStacks endpoint and package. Examples:

```powershell
node analysis-input/tools/Capture-OriginalAndroid.cjs inspect original-identity
node analysis-input/tools/Capture-OriginalAndroid.cjs start
node analysis-input/tools/Capture-OriginalAndroid.cjs capture launcher
node analysis-input/tools/Capture-OriginalAndroid.cjs record archery-aim-flight 20
```

Window/debugging diagnostics are under `Evidence/BlueStacks-20261201/`.
These are BlueStacks setup diagnostics, not original-game evidence.

## Current limitations

Package identity, successful installation and launcher presentation are
established. Full original setup/gameplay evidence exists for Guess The Person,
Snakes, Chess, Checkers, Pool and Backgammon. Setup-only evidence exists for
Dominoes, Fruit Merge, Animal Stack and Sand Fall; Sand Fall needs a clean
orientation recapture. Original setup/gameplay evidence is still pending for
Yatzy, Ludo, Soccer Pool, Archery, Word Finder, Flappy Jump and Sea Battle.
Movement/result coverage remains incomplete outside the recorded Snakes cycle,
and six-game pixel-difference scoring has not yet been completed. No
original-match claim follows from build success or model test counts.
