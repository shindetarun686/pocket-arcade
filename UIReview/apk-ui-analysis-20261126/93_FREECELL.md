# 93_FREECELL — original APK evidence (2026-11-26)

Labels: [D] decoded from the APK, [F] catalog flag, [I] inferred / independently designed, [?] unknown.
Sources: roots `resources.assets:93_FREECELL` (421 nodes), `93_FREECELL_SETTINGS` (68), `93_FREECELL_TUTORIAL` (436), `FreecellController` fields, IL2CPP member names, localisation table. No recording exists.

## Catalog [F]
title "Freecell"; description "This is a classic Solitaire variant in which all cards are shown, and thus all levels are logically solveable!"; hasTutorial 1 (5 pages); hasMinigameSettings 1; hasStatistics 1; **hasStreakAsScore 1** (streak header); isLevelBased 0; gameColor #075887.

## Tiers
- **4 tiers** [D/I]: the pile-size toast says "this rule is only enforced in extra hard difficulty" [D] → EASY, MEDIUM, HARD, EXTRA HARD exist. Three free-cell layouts are declared (`layoutWithFourFreeCells / Five / Six`) plus `addOneLockedFreePile = 1` [D].
- Mapping [I]: EASY 5 cells + 1 locked bonus (Six layout), MEDIUM 4 + 1 (Five), HARD 3 + 1 (Four), EXTRA HARD 3 + 1 (Four) + pile-size rule. (`ApplyDragPileSizeLimitInMedium` exists as a member — an alternative configuration; the shipped string says extra hard.)
- SetupScreenData should show 4 tiers; code clamps to 0..3.

## Layout [D] (camera 5.2 units wide)
- Camera colour #095888, dark #192C37 (Background quad #13873B is inactive).
- 8 game piles x -2.24 + 0.64 k at y 1.6 (layout-relative); verticalDistance 0.29; freePileDistance (0.54, 0.765); targetPileDistance (0.6, 0.85).
- Six layout: free piles (-1.96/-1.32/-0.68, 2.7) and (same x, 3.6); Five: three at 2.7 + (-1.64/-1.0, 3.6); Four: (-2.27/-1.63/-0.99/-0.35, 3.06). Targets: (0.18/0.82/1.46/2.1, 3.1) or (0.35/0.99/1.63/2.27, 3.06); suits hearts, diamonds, spades, clubs.
- Free pile placeholder #0000003F, aura #FFFC00; locked "POWER UP POSITION": #0000003F, LockIcon #065887, cyan #00C2F0 video badge with WatchAdIcon #424952, unlock effect BordoRounded #00C2F0, unlockSound "Win".
- unlimitedUndos 1; stillAutoFinishWhenNotAutoMoving 1; moveDuration 0.4; winAnimationDelay 1.1; reachGamePile 5 / reachTargetPile 10 (score not shown; streak header instead).
- Canvas: PowerButtonUndo (0, -222) scale 0.22 label "Undo"; PowerButtonCardSlot (inactive, label "Hint" placeholder).
- Settings [D]: "Behaviour — Automatically move cards to target pile" toggle; "Choose your style" Modern / Classic.
- Toast strings [D]: "Only Aces and then ascending numbered cards of the same suit can be placed on these four piles!", "Only one card can be placed in each of these {0}free-cells!", "All {0}free-cells are already occupied!", "To move a pile this large, you'd need more free-cells or empty columns to move the individual cards through! Note - this rule is only enforced in extra hard difficulty.", "To move a card onto a column, it needs to have a number one less than the card it is being placed on top of, and be of the opposite (red / black) colour!", "You can't move this pile, as the cards in it are not in the right order (descending with alternating red/black colours!", "You can't move a card to this free-cell, as it is locked. If you really want to use this bonus free-cell, then tap it to watch a video ad in order to unlock it!", "If you're stuck, try undoing some moves! You have unlimited free undos!", "Bonus free-pile unlocked for this game! Good luck!".
- Levels: `FreecellLevels`, `LoadLevelsIfNecessary`, `loadedLevelDiff`, `loadedLevelAceExposed` [D names]; content not decoded [?].

## Tutorial pages [D] (5 pages)
1. Win by moving all cards to the foundation in ascending order, starting with the Ace and ending with the King
2. You can move cards between columns if the card being moved is one number lower and has a different color
3. Use the free cells as temporary parking spots
4. The game helps you by letting you move multiple cards at once if you could have moved them through the free cells anyway
5. (Undo) You can undo as often as you want

## Implemented (PocketArcadeApp.ReferenceFreecell.cs)
Matches [D]: colours, three layouts, suit-fixed targets, locked bonus cell + offline unlock + toast, unlimited Undo (no badge), auto-move setting (`freecell.automove.v2`, default on [I]) + auto-finish, all refusal toasts, pile-size rule on EXTRA HARD only, streak header + restart-counts-as-loss strings, 1.1 s win delay.
Independent [I]: tier→cells mapping, safe auto-move rule, tap order (target pile, matching column, empty column, free cell), 60 solver-proven seeds per tier instead of the original level list.
