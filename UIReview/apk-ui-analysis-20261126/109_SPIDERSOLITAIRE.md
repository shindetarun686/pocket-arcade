# 109_SPIDERSOLITAIRE — original APK evidence (2026-11-26)

Labels: [D] decoded from the APK, [F] catalog flag, [I] inferred / independently designed, [?] unknown.
Sources: roots `resources.assets:109_SPIDERSOLITAIRE` (244 nodes), `109_SPIDERSOLITAIRE_TUTORIAL` (2220), card prefab `SpiderCardVariant`, `SpiderGameController` / `SpiderOfflineController` / `SpiderRuleSet` / `SpiderSeeds` member names, localisation table. No recording exists.

## Catalog [F]
title "Spider Solitaire"; description "Have fun" (localisation also has "Our most popular form of Solitaire! Build sequences of cards from King to Ace to move them to the top."); hasTutorial 1 (8 pages); hasMinigameSettings 0; hasStatistics 1; **hasStreakAsScore 1**; isLevelBased 0; gameColor #0D0A13. Shares the poster with Spiderette.

## Tiers
- **4 tiers** [D/I]: tutorial "In Extra Hard mode, you get two suits! You can only move piles and complete sequences of the same suit" → EXTRA HARD = 2 suits [D]; EASY/MEDIUM/HARD one suit, differing by seed difficulty (`DiffBaseMedium`, `DiffBaseHard`, `DiffRange`, `StartEasier`, `SpiderSeeds`) [D names, values not decoded].
- Our mapping [I]: E/M/H pick the most open / middle / least open of six candidate deals; EH two suits (spades + hearts). Code clamps to 0..3.

## Layout [D] (camera 4.85 units wide)
- Camera colour #00743A, dark #2B1519.
- Tableau 10 columns x -2.16 + 0.48 k at y 2.2; 11th "unlockable" column at 2.64; tableauUnlockedScale 0.9, tableauUnlockedXPos -0.26; placeholder #00000019.
- Stockpile piles at x 1.56 + 0.15 k, y 3.2 (fanned deals); Foundation (completed runs) at x -2.16 + 0.15 k, y 3.2.
- ClassicCardLayout: faceDownCardOffset 0.12, minFaceUpCardOffset 0.23, maxTopSequenceCardOffset 0.27, dealStaggerSeconds 0.02; dragStartDistanceInch 0.09; gameOverPauseSeconds 1.0; newColumnSound "Win" + NewColumnEffect particles; useSingleDeck 0 (two decks).
- Card back (SpiderCardVariant): white, inset #FF5F57 at 0.89, `Spider` sprite #7D2F2B (alpha D4) + shadow #7D2F2B48; faces identical to the shared card kit.
- Canvas powers (scale 0.18, y -222): Undo (-97), Redo (-33), Add Column (+97); `numUnlocksRemaining`, `alreadyUnlockedToast`, `noMoreUndosToast`, `noMoreRedosToast` [D].
- Strings [D]: "No moves to undo!", "No moves to redo! Use this button to redo moves you've undone!", "You've already added the extra column!".
- Rules members [D]: `FindBestMove` (tap), `DealFromStockpile`, `CheckForCompleteSequences`, `MoveToFoundationIfTopSequenceComplete`, `AddColumn`, undo/redo stacks, `initialCardsDealtTwoDecks`, `nSuits`, `nDecks`.

## Tutorial pages [D] (8 pages)
1. Tap and drag cards to create descending sequences (e.g., 3♠ onto 4♠)
2. A move can be made only if the cards being moved are in a descending sequence
3. When you have an empty column, any card or sequence can be moved onto it
4. If you are out of moves, tap a pile on the top right to deal a new row of cards
5. You can undo as many moves as you want
6. Build full descending sequences of the same suit (from King to Ace) to remove them from the board and win the game
7. If you're really stuck, use the 'Add Column' button to give you an extra column to work with! — Note that all levels are guaranteed to be solvable without needing this extra column!
8. In Extra Hard mode, you get two suits! You can only move piles and complete sequences of the same suit — However, you can move cards of any suit onto other cards as normal

## Implemented (PocketArcadeApp.ReferenceSpider.cs)
Matches [D]: colours, column/stock/foundation geometry, unlock scale/offset, card backs, offsets, Undo/Redo/Add Column buttons and toasts, 2-suit EXTRA HARD, tap = best move, drag of same-suit runs, completed runs fly to the top-left, streak header, 1 s pause before the praise.
Independent [I]: 54 + 5×10 deal (standard), deals only to the 10 base columns and need them filled ("Fill every empty column before dealing a new row of cards!" is our string), Add Column once per game via offline grant, stuck tip reuses the tutorial line, tier seed selection. Deals are **not solver-proven** (the original guarantees solvable seeds) [?].
