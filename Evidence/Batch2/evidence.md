# Batch 2 evidence — games 26–30

## Scope

This batch independently implements five playable candidates: Number Merge (`115_NUMBERDROP`), NUMBER CONNECT (`83_2248`), Wooden Blocks (`62_BLOCKPUZZLE`), Color Blocks (`116_BLOCKBLAST`) and Tap Match (`64_TAPMATCH`). No original source code was copied.

## Static observations

- Original metadata: `global-metadata.dat`, SHA-256 `2ab52004dfed1d3c381491c1ca2a74af51afe094e5334f0f4accececd169dfe6`, metadata version 31.
- Controller type evidence: REA `ev_2528752229a1a07e68dc11da0000acb53fb2a91df9cea4552f1253d517ecfdc4`.
- Controller method evidence: REA `ev_423453446e3cad2c71a8261b17e50507d83a869a7ebbbffa575e462c96415a49`.
- Static controller names: `NumberDropController`, `Z248Controller`, `BlockPuzzleController`, `BlockBlastController`, and `TapMatchController`.
- Static method names support broad concepts such as number drops/merges, connected selection, block placement and line clearing, scores, undo, hints, power controls, state saving and level completion.

## Independent implementation

- Number Merge: five-column number drops, equal vertical merges, scoring, undo, restart and persisted state.
- NUMBER CONNECT: orthogonally adjacent equal-number paths, merge action, scoring, cancel, undo and persisted state.
- Wooden Blocks: horizontal pieces, legal placement, complete row/column clearing, scoring, undo and persisted state.
- Color Blocks: connected-group clearing, gravity, hammer power, scoring, undo and persisted state.
- Tap Match: tile-to-tray collection, automatic triples, seven-slot loss condition, undo and persisted state.

## Unknown and unverified

- Runtime reachability, exact rules, level generation, difficulty formulas, scores, power economies, animations, sound, haptics and visual layout are not established by metadata.
- No original-runtime recording has been supplied for these five games.
- These routes are playable prototypes, not exact parity certifications. `uiVerified`, `rulesVerified` and `functionsVerified` remain false.
