# 58_SOLITAIRE — original APK evidence (2026-11-26)

Labels: [D] decoded from the APK, [F] catalog flag, [I] inferred / independently designed, [?] unknown.
Sources: `data.unity3d` roots `resources.assets:58_SOLITAIRE` (133 nodes), `58_SOLITAIRE_SETTINGS` (51), `58_SOLITAIRE_TUTORIAL` (437), card prefab `Card` (`CardBaseProperties`), IL2CPP metadata member names (`analysis-input/reference/card-batch-rea-evidence-20261126.json`), localisation table. Probe outputs: scratchpad `cards-probe/`. No recording exists.

## Catalog [F]
title "Solitaire"; description "This is a classic Solitaire game. Depending on the selected difficulty, different numbers of cards are revealed."; hasTutorial 1 (6 pages); hasMinigameSettings 1; hasStatistics 0; hasStreakAsScore 0; isLevelBased 0; soloModeUsesDifficulty 1; gameColor #12873B.

## Tiers
- **3 tiers** [D tutorial]: "The game difficulty determines the number of cards dealt at a time: 1 card in EASY mode / 2 cards in MEDIUM mode / 3 cards in HARD mode". Controller difficulty intervals easy/medium/hard [D]. No extra-hard evidence. → SetupScreenData should show 3 tiers; code clamps to 0..2.
- `resetBigPile = [-100, -50, 0]` [D] — mapped to EASY / MEDIUM / HARD recycle penalty [I mapping].

## Layout [D] (SolitaireController + prefab, camera 4.46 units wide)
- Camera colour (DarkModeToggler) #087904, dark #1B2E1B. (Background quad #087904 inactive.)
- Target piles (4, suit-fixed) top-left at x -1.89 / -1.25 / -0.61 / 0.03, y 2.33; suits hearts, diamonds, spades, clubs; placeholder #0000003F + border #0000003F + suit icon (Solitaire_<Suit>) #0000002F; aura #FFFC00 (highlight #FFFC0018).
- Big pile ("Pile Button") at x 1.89, y 2.33; empty state = two green rings #347E4D + dots (restart). Window ("Pile/Position 0..2") at x 1.25, 1.03, 0.81.
- 7 game piles at x -1.89 + 0.63 k, y 1.25; placeholder #00000019, highlight #D6D4363D.
- verticalDistance 0.28 (face-up), hiddenDistance 0.12 (face-down), horizontalDistance 0.57, targetPileDistance (0.6, 0.85), maxSpaceAtTopOfScreen 0.9, AdjustYOffset (compresses).
- moveDuration 0.4, bigPileDuration 0.3, bigPileReturnDuration 0.2, accelerationCurve keys (0,0) (0.368,0.434) (1,1); winAnimationDelay 2.0; Win_Effect stars.
- Scoring: reachGamePile 5, reachTargetPile 10, revealCard 0.
- Canvas: one PowerButtonUndo at canvas (0, -222), scale 0.22, yellow #FFBF2F, label "Undo", count badge "3" placeholder, AddWithVideo green #31B743 badge; `numUndosRemaining` [D member]; "Unlocks at level 12" tooltip (generic prefab).
- Toasts [D members + strings]: onlyAcesToast "Only Aces can be placed on an empty top square!", onlyKingsToast "Only Kings can be placed in empty columns!", moveAcesToTarget "Move Aces to the top squares (and then follow with 2,3,4,etc of the same suit). Win by getting all the cards to the top!", cantMoveCard "This card can't be moved anywhere!".
- Settings [D]: "Choose your style" Modern (default, option 1) / Classic card faces (see `UIReview/card-kit-ready.md`).
- Levels: `LoadRandomLevel`, `SolitaireLevels`, `loadedLevelSuccessRate`, `levelsSinceSuccess` [D names] — the original deals from rated level data (contents not decoded) [?].

## Tutorial pages [D] (6 pages, English)
1. Win by moving all cards to the foundation in ascending order, starting with the Ace and ending with the King
2. You can move cards between columns if the card being moved is one number lower and has the opposite (red/black) color
3. Move top cards to reveal face-down card from each pile
4. If there are no more moves with the cards on the tableau, turn over the top card from the draw pile
5. The game difficulty determines the number of cards dealt at a time: 3 cards in HARD mode / 2 cards in MEDIUM mode / 1 card in EASY mode (one page, three variants)
6. You can move multiple cards in a pile at once — Tap Undo to undo your last move

## Implemented (PocketArcadeApp.ReferenceSolitaire.cs, PatienceRefModels.cs)
Matches [D]: colours, pile positions/spacing, card faces/backs, draw count per tier, recycle ring, window of 3, score values, Undo power + video badge at 0, refusal toasts, 0.4 s moves with the original curve, 2.0 s win delay.
Independent [I]: undo count 3 per deal (offline grant +1 at 0), foundation→tableau −10, tap-to-move order (target pile first), drag hit radius, column compression formula, "No more moves!" stuck tip, seed lists proven winnable by our bounded solver (60/tier) instead of the original level data, waste fan direction (newest at window position 0).
Unknown [?]: exact undo count, hint/auto-complete (none declared), whether recycling is limited.
