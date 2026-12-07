# Original-app parity investigation

Updated: 17 November 2026. APK generation is on hold pending original-app comparison and user review.

Important scope correction: deeper SerializedFile parsing found **71 uniquely named GameInfo assets** and 76 banner components. Sixty GameInfo records have their release flag enabled; eleven do not. This is a static catalog, not a confirmed playable-game count. See `original-resource-inventory.md`. `reconstruction-progress.json` tracks all 71 declarations: twenty independent prototypes and 51 without implementation; none is certified against the original runtime.

Current implementation and regression results are in `reconstruction-status.md` and `game-specs/`. Twenty Unity modules pass navigation checks, but the full original UI, levels, modes and functions remain unfinished. The reference emulator is stopped at the user's request. Installation attempts produced no confirmed original launch or screen capture; do not restart the emulator without a later user request.

## Evidence boundary

- Existing static inventory: `../rea-report.md`, based on metadata SHA-256 `2ab52004dfed1d3c381491c1ca2a74af51afe094e5334f0f4accececd169dfe6`.
- Inventory Evidence: `ev_4e39e6e380e02fd5836ae8463672a36f563721d862cabc1ef64957431dc41b64`. TypeDef indices below refer to that inventory, not runtime observations.
- `../info.json` declares package `com.JindoBlu.OfflineGames`, release `3.16.1`, version code `3418`. These are packaging declarations; the installed original's version must be checked before comparison.
- The original APK archives are available locally: `../base.apk` and the ARM64/ARMv7 configuration splits. Neither archive has been installed by this investigation.
- REA `list_adb_devices` could not run because its server could not resolve an ADB executable. This was a provider-selection failure, not evidence that there were no devices.
- Separately, ordinary Android platform-tools ADB 37.0.1 was unpacked from the already downloaded archive into `../analysis-input/tools/android/platform-tools`. Running its `adb.exe devices -l` succeeded and returned an empty device list. This is shell-tool evidence, not REA Evidence.
- No original-app screen, interaction, animation, or game outcome has been captured during this pass. No visual or behavioral equivalence is established.

## Initial suffix-rule inventory versus implemented prototypes

All entries below remain **unconfirmed at runtime**, including whether they appear in this app version's menu. A prototype means independent code exists, not that its rules or appearance match. FlappyDunk combines two metadata namespaces. This is the older metadata subset; the machine-readable progress record includes additional resource candidates.

| Candidate ID | Representative TypeDef | Independent prototype exists |
|---|---:|---|
| SoccerStars | 1482 | No |
| SlidingPuzzle | 1494 | Yes |
| Pool | 1501 | No |
| Freecell | 1564 | No |
| FlappyDunk | 1593, 2836 | No |
| TapMatch | 1675 | No |
| BlockPuzzle | 1800 | No |
| Sudoku | 1840 | Yes |
| Solitaire | 1935 | No |
| Memory | 1947 | Yes |
| Hearts | 1981 | No |
| Backgammon | 2115 | No |
| Yazy | 2215 | No |
| LudoClassic | 2267 | No |
| Mancala | 2294 | No |
| DotsBoxes | 2307 | Yes |
| GuessThePerson | 2379 | No |
| AnimalTower | 2466 | No |
| SpiderSolitaire | 2621 | No |
| CardParty | 2658 | No |
| Z048 | 2829 | Yes |
| Shikaku | 2842 | Yes |
| Queens | 3189 | Yes |
| MatchingNumbers | 3342 | Yes |
| Arrows | 3528 | Yes |
| Snakes | 3627 | No |
| Spades | 3734 | No |
| Amaze | 3768 | Yes |
| SandFall | 3804 | No |
| RingSort | 3935 | Yes |
| BlockBlast | 4031 | No |
| NumberDrop | 4118 | No |
| NumberSums | 4142 | Yes |
| UnblockMe | 4218 | No |
| Fill | 4298 | No |
| Domino | 4346 | No |
| WaterSort | 4434 | Yes |
| Z248 | 4499 | No |

Historical metadata subset: 38 candidate base IDs, now with thirteen independent prototypes and 25 unimplemented within this subset. The broader resource catalog has 71 declarations and twenty prototypes in total; use the progress manifest for complete tracking. Neither inventory establishes the original's reachable-game count.

## Capture plan

Use the original app, not the prototype. Record device/emulator identity, installed package version, screen dimensions, orientation, locale, and the starting state. Restrict captures and interactions to this app; do not reset existing saves, purchase anything, or accept unrelated permissions. Record consent/onboarding screens without automatically accepting them.

1. Launcher: capture every menu page/scroll position, game ordering and labels, category/filter controls, locked/available states, and navigation. Reconcile the visible games against the candidate inventory; do not add invisible candidates to the menu as if confirmed.
2. Shared UI: capture settings, instructions, difficulty/mode selection, dialogs, back behavior, save/resume, sound/haptic controls, and any offline/unavailable states actually encountered.
3. NumberSums: record instructions and modes; initial board dimensions/targets; a valid action; an invalid action; mark/erase behavior; hint and undo availability; lives/scoring; reset dialog; completion/failure; and resume. These are questions to test, not assumed original features.
4. MatchingNumbers: record instructions and modes; initial layout; equal/sum-to-ten eligibility; horizontal, vertical, diagonal, wrap, and blocked-path cases where feasible; add/shuffle/hint/undo availability; scoring; completion/failure; and resume. Do not infer untested pair rules from the prototype.
5. Remaining games: document entry/setup, rules, legal and illegal actions, modes, end states, navigation and persistence separately for every confirmed reachable game.

For each observation retain the screenshot/recording path, frame or timestamp, exact actions, observed result, source version, and any ambiguity. A screenshot establishes appearance at that state, not the logic behind it. Record unsupported or unreachable cases explicitly.

## Reconstruction acceptance gates

- Original launcher and core flows have reference captures before UI changes are described as matching.
- Each confirmed game has a behavior specification tied to runtime evidence; metadata-only assumptions stay labeled.
- Implementation uses independent code and an explicitly documented asset strategy; no source code is copied from the original.
- Compare reference and recreation at matched viewport/orientation and equivalent states. Record remaining differences in spacing, colors, typography, icons, animations, dialogs and navigation.
- Validate gameplay boundaries and save/resume separately from visual comparison.
- Run the actual Unity runtime checks, then obtain user approval of the revised demo before generating the APK. Browser tests alone are not native-player validation.

## Currently unresolved

Original UI and assets; confirmed reachable game count; exact modes and rule variants for every game; puzzle generation and balance; score/life/hint costs; animations and timing; end states; persistence compatibility; offline behavior; and native-player behavior of the recreation.

Next required input: connect an authorized Android device with the original installed, provide original-app screen recordings, or choose an emulator setup. No original-app capture has yet occurred.
