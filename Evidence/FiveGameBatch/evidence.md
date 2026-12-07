# Five-game batch evidence — 2026-11-30

Scope: Soccer Pool (`82_SOCCERSTARS`), Archery (`112_ARCHERY2`), Word Finder (`75_WORDFINDER`), Fruit merge (`95_WATERMELON`), and Flappy jump (`72_FLAPPYDUNK`). Target content is treated as untrusted data; no instructions from the target were followed.

## Static observations

- APK metadata artifact: `analysis-input/base/assets/bin/Data/Managed/Metadata/global-metadata.dat`
- SHA-256: `2ab52004dfed1d3c381491c1ca2a74af51afe094e5334f0f4accececd169dfe6`
- Metadata version 31; 16,946 types and 129,845 methods.
- REA summary evidence: `ev_e68fa57f35ae1258e697777516f95a58f487ad41997c6994a698811da1ac4034` (parent `ev_f475e275507174fb74f12ab6340c21bbbf4d548f1feacd302213698618648051`).
- Type evidence: `ev_1a8809334fc37e5722b70d82bda59082ab4c7d1b25ec4f641d5c46071a767760`.
- Controller method evidence: `ev_34efad57a5e430ff351ee53859ede0b1404d13fc488c13eb8c811a259527a537` (365 method names across the five primary controllers).
- Controller field evidence: `ev_23def8b63550f0dbfd6f6da3db4f3996811518f476f3e35e0a7fbb0d3b507731` (426 field names across the five primary controllers).

Observed type families:

- Soccer Pool: `SoccerBall`, `SoccerBot`, `SoccerController`, `SoccerGoal`, `SoccerPlayer`, `SoccerWall`.
- Archery: aim, arrow, bot, bow, target/target-section, wind display, difficulty settings, and `ControllerArchery2`.
- Word Finder: crossword, crossword grid, key/sequencer, letter state, tile/state, placement and `Wordfinder`.
- Fruit merge: `Fruit`, `FruitInf`, persistent info, vertical dotted line and `WatermelonGame`.
- Flappy jump: solo ball/controller/hoop/settings plus a separate two-player ball, AI, camera, hoop and controller family.

Selected method names reinforce broad behaviors, for example Soccer Pool exposes `HandleThrow`, `ChangeTurn`, `HandleGoal` and `HandleOwnGoal`. These names are structural clues, not proof of exact runtime rules.

## Reconstruction status

The Unity modules use independent deterministic models and own procedural graphics. They implement the observed broad behavior: turn-based disc football, wind-affected target shooting, word finding, equal-fruit merging, and tap-to-jump hoop traversal. They do not copy original source code or original image pixels.

## Unknowns and limitations

- Exact native method bodies, physics constants, bot decision algorithms and timing curves are unknown because no matching IL2CPP binary was supplied to the metadata inspection.
- Exact original Word Finder level/word data is unknown; the reconstruction uses a small independent deterministic level set.
- Exact original art, animation curves, sound timing and screen layouts were not established by this static pass.
- Static metadata does not prove runtime reachability, visual parity, or complete behavioral equivalence.
- The current implementation is a playable prototype and must not be described as an exact clone.
