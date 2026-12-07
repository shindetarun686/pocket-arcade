# 109_SPIDERETTE — original APK evidence (2026-11-26)

Labels: [D] decoded from the APK, [F] catalog flag, [I] inferred / independently designed, [?] unknown.
Sources: roots `resources.assets:109_SPIDERETTE` (240 nodes), `109_SPIDERETTE_TUTORIAL` (2080), card prefab `SpideretteCardVariant`; same controllers as Spider. No recording exists.

## Catalog [F]
title "Spiderette"; description "Like Spider Solitaire, but with just one deck for quicker games!"; hasTutorial 1 (8 pages, same texts as Spider Solitaire); hasStatistics 1; **hasStreakAsScore 1**; isLevelBased 0; gameColor #332B58.

## Tiers
**4 tiers** as Spider Solitaire (same tutorial: EXTRA HARD = two suits) [D/I]. Code clamps to 0..3.

## Layout [D] (camera 4.85 units wide)
- Camera colour #244E6D, dark #0D1E2B. `useSingleDeck = 1`.
- Tableau root x +1.0, scale 1.36: 7 columns at local x -2.2 / -1.72 / -1.23 / -0.74 / -0.25 / 0.25 / 0.74 (world -1.99 … 2.0), unlockable 8th at local 1.23.
- Stockpile root x -0.16 scale 1.18 (piles 1.41 + 0.15 k); Foundation root x -2.08 scale 1.18 (0.03 + 0.15 k); rows at y 3.2 / tableau 2.2.
- Card back (SpideretteCardVariant): white, inset #8045A4 at 0.89, `Spider` sprite #002140 + shadow #2B4E7D48.
- Powers, strings and rules as Spider Solitaire.

## Tutorial pages [D]
Identical to 109_SPIDERSOLITAIRE (8 pages).

## Implemented (PocketArcadeApp.ReferenceSpiderette.cs → shared RenderReferenceSpiderFamily)
Matches [D]: one deck, 7 + 1 unlockable columns at the measured positions/scales, colours, backs, powers, toasts.
Independent [I]: 28-card Klondike-shaped deal + 24 stock (3 rows of 7 + one of 3), unlocked layout scale 0.9 centred (x +0.594), deals to the 7 base columns only; deals not solver-proven [?].
