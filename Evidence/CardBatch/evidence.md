# Card batch evidence — games 34–40

## Scope

This batch adds independent playable implementations of Solitaire (`58_SOLITAIRE`), Freecell (`93_FREECELL`), Spider Solitaire (`109_SPIDERSOLITAIRE`), Spiderette (`109_SPIDERETTE`), Color Cards (`102_CARDPARTY`), HEARTS (`98_HEARTS`) and Spades (`134_SPADES`). No original source code was copied.

## Static APK observations

- Original metadata: `global-metadata.dat`, SHA-256 `2ab52004dfed1d3c381491c1ca2a74af51afe094e5334f0f4accececd169dfe6`, metadata version 31.
- Main controller identification: REA `ev_5c02a9cea2cc020b5d6ac9fbd7f3645d7f83e4a0bef51d4fd2801e8c80139e7c`.
- Complete selected namespace type inventory: REA `ev_49db0ae7186c54c5c91e5023ae345151a3e177a3209da2316c55ed1458f180e8`.
- Selected controller/rule/model methods: REA `ev_48c3cab8932b372a887913e80d3605753f6e6911083a65ca7bff0b239bb0a435`.
- Selected controller/model fields: REA `ev_954abff6e9757c2da5a6ba2c863cecf87baaa79acf820844b31ad92838a0b6a4`.
- Solitaire and Freecell statically declare tableau/game piles, target piles, stock/free cells, legal-move support, undo, state save/load and win effects.
- Spider statically declares tableau columns, stock deals, complete-sequence checks, foundation moves, undo/redo and one-/two-deck rule configuration. Spiderette is a separate release catalog declaration sharing the Spider poster identity; the precise runtime ruleset selection is not established by metadata alone.
- Color Cards statically declares draw, keep/discard, suit selection, last-card handling, CPU turns, checkpoints and game-over events.
- Hearts statically declares card passing, tricks, following turns, round/game completion and moon-shot presentation.
- Spades statically declares bidding, teams, tricks, trump breaking, nil and sandbag scoring, difficulty AIs, save/load and round results.
- Forty original 624×800 poster mappings were exported from validated `GameInfo.gameIcon` pointers to `analysis-input/reference/resources/original-posters-20261126-cardbatch`. Spider Solitaire and Spiderette share the same validated sprite pointer; the manifest records both IDs explicitly.

## Independent implementation

- A deterministic shared card representation and shuffled-deck generator.
- Solitaire and Freecell tableau/foundation/free-cell interactions with restart and per-difficulty saves.
- Spider and Spiderette descending-stack play, stock deals and suited run completion.
- Color Cards matching, draw and rival-turn loop.
- Hearts and Spades four-hand trick play with follow-suit validation and deterministic difficulty-based bot choices.
- Five selectable profiles are provided in the reconstruction because the user requested them. Where the original tier mapping is not observed, those profiles are independent rather than parity claims.
- UI/UX Pro Max guidance applied: large card hit areas, at least 8-unit gaps, visible disabled/selected states, immediate press feedback, button alternatives to drag-only actions, predictable back/restart routes and reduced reliance on colour alone through card labels.

## Unknown and unverified

- Original runtime reachability, exact deals/seeds, hidden-card behavior, multi-card dragging, Freecell move-capacity formula, Spider suit profiles, scoring, power economy and progression are not established.
- Color Cards' complete special-card rules and multiplayer behavior are unknown.
- Hearts passing direction, AI strategy, shoot-the-moon scoring details and exact target score are not runtime verified.
- Spades bid UI, nil/blind-nil rules, sandbag thresholds, AI strategy and extended-points mode are not runtime verified.
- No original runtime recording has been supplied for these seven games. Their gameplay screens, timing, animation, audio and results are not exact-parity certifications.
- `uiVerified`, `rulesVerified` and `functionsVerified` remain false until same-state original/current runtime comparisons support them.
