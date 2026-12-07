# Screens and states

From code reading; **none has been opened or checked** (no Unity editor, no AVD).

## Shared

| screen / state | how to reach |
|---|---|
| Launcher (scrolling grid, NEW/Popular badges, favourites) | app start |
| Settings (light and dark) | Launcher > settings |
| Language picker | Settings > Language |
| Additional Settings popup (+ Privacy options in EEA/UK) | Settings > Additional Settings |
| Setup / lobby (difficulty tiers or versus) | tap a game |
| Game settings popup | setup > gear |
| How-to-play pages | setup > help; first entry in some games |
| Confirm popup (restart, quit, new game, use token) | restart / back in a game |
| Level praise (GREAT / CONGRATS) | win a level |
| Level failed, SAVE ME stage and final stage | lose all lives |
| Result card (win, loss, draw) | finish a game |
| Pause overlay [inferred, per arcade game] | arcade games |
| Toast (e.g. no video available) | rewarded button offline |
| White fade transition | setup > PLAY |
| Rewarded / interstitial ad, consent form (Google UI, not restyled) | AdMob builds only |
| Loading, error, empty states | none found beyond the above [inferred] |

## Games (60)

Each: setup, in play, win, lose/draw where the rules allow, help, settings.

| # | id | title | entry point |
|---|---|---|---|
| 1 | 111_NUMBERSUMS | Cross Sums | ShowNumberSums |
| 2 | 152_MATCHINGNUMBERS | Matching Numbers | ShowMatchingNumbers |
| 3 | 49_MEMORY | Memory | ShowMemory |
| 4 | 60_SLIDINGPUZZLE | Sliding Puzzle | ShowSlidingPuzzle |
| 5 | 4_TRIS | Tic Tac Toe | ShowTicTacToe |
| 6 | 44_CONNECT4 | 4 in a row | ShowConnectFour |
| 7 | 117_REVERSI | Reversi | ShowReversi |
| 8 | 59_SUDOKU | Sudoku | ShowSudoku |
| 9 | 80_MINESWEEPER | Minesweeper | ShowMinesweeper |
| 10 | 73_2048 | Number Slide | ShowNumberSlide |
| 11 | 99_WATERSORT | Water Sort | ShowWaterSort |
| 12 | 118_RINGSORT | Nuts and Bolts | ShowNutsAndBolts |
| 13 | 57_DOTSBOXES | Dots and Boxes | ShowDotsAndBoxes |
| 14 | 74_WORDLE | Word Guess | ShowWordGuess |
| 15 | 76_HANGMAN | Hangman | ShowHangman |
| 16 | 78_SIMON | Sound Memory | ShowSoundMemory |
| 17 | 141_ARROWS | Pointers | ShowPointers |
| 18 | 125_AMAZE | Maze Paint | ShowMazePaint |
| 19 | 154_QUEENS | Petdoku | ShowPetdoku |
| 20 | 158_SHIKAKU | Shikaku | ShowShikaku |
| 21 | 92_FLOW | Color Connect | ShowColorConnect |
| 22 | 108_FILL | Block Fill | ShowBlockFill |
| 23 | 108_FILL2 | Multi-Color Fill | ShowMultiColorFill |
| 24 | 110_UNBLOCKME | Escape | ShowEscape |
| 25 | 81_CHESSPUZZLE | Chess Puzzles | ShowChessPuzzles |
| 26 | 115_NUMBERDROP | NUMBER MERGE | ShowNumberDrop |
| 27 | 83_2248 | NUMBER CONNECT | ShowNumberConnect |
| 28 | 62_BLOCKPUZZLE | Wooden Blocks | ShowWoodenBlocks |
| 29 | 116_BLOCKBLAST | Color Blocks | ShowColorBlocks |
| 30 | 64_TAPMATCH | Tap Match | ShowTapMatch |
| 31 | 79_SNAKE2 | Snake | ShowSnakeArcade |
| 32 | 132_SLOPE | Ball Run | ShowBallRun |
| 33 | 139_TOWER | Tower | ShowTowerArcade |
| 34 | 58_SOLITAIRE | Solitaire | ShowSolitaire |
| 35 | 93_FREECELL | Freecell | ShowFreecell |
| 36 | 109_SPIDERSOLITAIRE | Spider Solitaire | ShowSpiderSolitaire |
| 37 | 109_SPIDERETTE | Spiderette | ShowSpiderette |
| 38 | 102_CARDPARTY | Color Cards | ShowColorCards |
| 39 | 98_HEARTS | HEARTS | ShowHearts |
| 40 | 134_SPADES | Spades | ShowSpades |
| 41 | 1_PINGPONG | Ping Pong | ShowPingPong |
| 42 | 67_MANCALA | Mancala | ShowMancala |
| 43 | 105_DARTS | Darts | ShowDarts |
| 44 | 107_DOMINO | Dominoes | ShowReferenceDomino |
| 45 | 3_POOL | Pool | ShowReferencePool |
| 46 | 87_BACKGAMMON | BACKGAMMON | ShowReferenceBackgammon |
| 47 | 71_YAZY | Yatzy | ShowReferenceYatzy |
| 48 | 70_LUDO | Ludo | ShowReferenceLudo |
| 49 | 66_CHESS2 | Chess | ShowReferenceChess2 |
| 50 | 23_DAMA | Checkers | ShowReferenceCheckers |
| 51 | 82_SOCCERSTARS | Soccer Pool | ShowReferenceSoccer |
| 52 | 112_ARCHERY2 | Archery | ShowReferenceArchery |
| 53 | 75_WORDFINDER | Word Finder | ShowReferenceWordFinder |
| 54 | 95_WATERMELON | Fruit merge | ShowReferenceFruitMerge |
| 55 | 72_FLAPPYDUNK | Flappy jump | ShowReferenceFlappyDunk |
| 56 | 84_BATTLESHIP | SEA BATTLE | ShowReferenceSeaBattle |
| 57 | 121_SANDFALL | SAND FALL | ShowReferenceSandFall |
| 58 | 128_ANIMALTOWER | Animal Stack | ShowReferenceAnimalStack |
| 59 | 136_SNAKES | Snakes | ShowReferenceSnakes |
| 60 | 145_GUESS_THE_PERSON | Guess The Person | ShowReferenceGuessPerson |
