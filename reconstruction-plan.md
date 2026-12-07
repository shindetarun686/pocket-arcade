# Full-application delivery agreement

The user confirmed this order on 17 November 2026:

1. Reconstruct the whole application, including all original games, rules, functions, and UI, with a different app identity.
2. Present a complete playable demo.
3. Proceed to user testing and Android APK generation only afterward.

The existing four-game browser demo is a prototype, not fulfillment of step 1. Do not replace missing games with launcher placeholders or present generic rule variants as verified original behavior.

## Reference-first implementation

Observing the original app during development is necessary to specify the requested reconstruction; it is not the final testing stage of our app. Inspect the supplied original package on a PC emulator, match its version to the metadata/resources, and record all reachable menus, modes, game flows and shared controls. Keep runtime observations distinct from static resource declarations and identifier-based inferences.

Use `original-app-parity.md` and `original-resource-inventory.md` as the reference ledgers. Use `reconstruction-progress.json` as the machine-readable completion record. It tracks 71 uniquely named GameInfo declarations, including the older 38-candidate metadata subset, twenty independent prototypes, and no verified original-app matches. Reconcile every candidate with the real launcher and add any additional observed games. Excluding a candidate requires scoped runtime evidence and an explicit reason. Names sharing a numeric prefix remain separate until their relationship is established.

The user requested that the reference emulator stop. It is stopped and must not be restarted without a later user request. Continue supported source implementation and static-evidence work; exact rendered UI and unobserved runtime behavior remain open rather than invented or certified from model tests. Screens/recordings supplied separately could establish reference states without using the emulator.

Code remains independently implemented. Do not copy original code, republish the original binary as if newly implemented, or silently replace the requested visual design with a new theme. Asset provenance and third-party service dependencies must be documented; unavailable services or unobserved features cannot be claimed equivalent.

## Completion means more than a game count

For every confirmed game: match setup/modes/instructions; legal and illegal actions; scoring/lives/resources; hints/undo/reset where present; AI or multiplayer where present; completion/failure; persistence; navigation; and all observed UI states. Explicitly record uncertain edge cases and unsupported dependencies.

For the shared app: match launcher ordering and filtering, settings, dialogs, transitions, responsive layout, offline states and navigation. Use equivalent screen dimensions/orientation, locale and starting state for comparisons. Development regression checks happen throughout; user acceptance testing remains after the full demo.

## Demo and APK gates

The planned full demo is a Windows Unity player built from the same runtime/game code used for Android, not a second independently approximated browser implementation. `Build-WindowsDemo.ps1` retains the completeness gate.

Later, the user explicitly requested a demo of the twenty games already implemented. That authorizes a separate, clearly labeled **partial development preview**, produced through `Build-WindowsPreview.ps1`, not a claim that the full-clone requirement is met. That Windows player is now built and its standalone startup is checked. Full-demo approval and APK-stage approval remain false. Do not treat this limited preview request as permission to restart the emulator or package the APK.

`Test-ReconstructionReadiness.ps1` reports separate full-demo and APK readiness. `Build-Android.ps1` refuses to generate the APK until reconstruction comparisons, full-demo approval and approval of the later APK stage are recorded. These are workflow guards, not evidence that a checked status is true: statuses may only advance from retained implementation and comparison evidence.

Do not claim an exact match or a completion percentage based solely on metadata, compilation, a passing prototype test suite, successful packaging, or the number of launcher entries.
