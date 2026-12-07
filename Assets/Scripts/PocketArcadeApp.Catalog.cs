using System;
using UnityEngine;

namespace PocketArcade
{
    public sealed partial class PocketArcadeApp
    {
        private sealed class PlayableGame
        {
            public readonly string Id, Title, Summary, Icon;
            public readonly Color Accent;
            public readonly Action Open;
            public PlayableGame(string id, string title, string summary, string icon, Color accent, Action open)
            { Id = id; Title = title; Summary = summary; Icon = icon; Accent = accent; Open = open; }
        }

        // Only executable, independently implemented modules belong here.
        // Original GameInfo identities/titles: catalog-gameinfo-config.json.
        // A registration is NOT an original-app parity certification.
        private PlayableGame[] PlayableGames()
        {
            return new[]
            {
                new PlayableGame("111_NUMBERSUMS", "Cross Sums", "Build each row and column to its target.", "SUM", Purple, ShowNumberSums),
                new PlayableGame("152_MATCHINGNUMBERS", "Matching Numbers", "Clear equal pairs or pairs that total ten.", "10", Coral, ShowMatchingNumbers),
                new PlayableGame("49_MEMORY", "Memory", "Turn over cards and find matching pairs.", "?", Mint, ShowMemory),
                new PlayableGame("60_SLIDINGPUZZLE", "Sliding Puzzle", "Slide the tiles into numerical order.", "15", Ink, ShowSlidingPuzzle),
                new PlayableGame("4_TRIS", "Tic Tac Toe", "Place three marks in a straight line.", "XO", Purple, ShowTicTacToe),
                new PlayableGame("44_CONNECT4", "4 in a row", "Drop discs and connect four.", "4", Coral, ShowConnectFour),
                new PlayableGame("117_REVERSI", "Reversi", "Surround opposing discs and claim the board.", "O", Ink, ShowReversi),
                new PlayableGame("59_SUDOKU", "Sudoku", "Complete rows, columns and boxes with 1 to 9.", "9", Mint, ShowSudoku),
                new PlayableGame("80_MINESWEEPER", "Minesweeper", "Use the clues to uncover safe squares.", "*", Ink, ShowMinesweeper),
                new PlayableGame("73_2048", "Number Slide", "Slide and merge equal tiles to reach the target.", "2048", Coral, ShowNumberSlide),
                new PlayableGame("99_WATERSORT", "Water Sort", "Separate the colors into matching tubes.", "H2O", Purple, ShowWaterSort),
                new PlayableGame("118_RINGSORT", "Nuts and Bolts", "Sort colored nuts onto matching bolts.", "O", Mint, ShowNutsAndBolts),
                new PlayableGame("57_DOTSBOXES", "Dots and Boxes", "Connect dots to capture more boxes.", "[]", Ink, ShowDotsAndBoxes),
                new PlayableGame("74_WORDLE", "Word Guess", "Find the hidden five-letter word.", "WORD", Purple, ShowWordGuess),
                new PlayableGame("76_HANGMAN", "Hangman", "Find the hidden word one letter at a time.", "ABC", Coral, ShowHangman),
                new PlayableGame("78_SIMON", "Sound Memory", "Watch, listen and repeat the growing pattern.", "4", Mint, ShowSoundMemory),
                new PlayableGame("141_ARROWS", "Pointers", "Remove pointers in an unblocked order.", ">", Mint, ShowPointers),
                new PlayableGame("125_AMAZE", "Maze Paint", "Slide through the maze and paint every floor.", "O", Coral, ShowMazePaint),
                new PlayableGame("154_QUEENS", "Petdoku", "Place non-touching pets across colored regions.", "PET", Purple, ShowPetdoku),
                new PlayableGame("158_SHIKAKU", "Shikaku", "Cover the grid with clue-sized rectangles.", "[]", Ink, ShowShikaku),
                new PlayableGame("92_FLOW", "Color Connect", "Connect all dots of the same colour.", "FLOW", Purple, ShowColorConnect),
                new PlayableGame("108_FILL", "Block Fill", "Draw one line that fills every square.", "FILL", Coral, ShowBlockFill),
                new PlayableGame("108_FILL2", "Multi-Color Fill", "Draw lines of every colour to fill the board.", "COLOR", Mint, ShowMultiColorFill),
                new PlayableGame("110_UNBLOCKME", "Escape", "Slide the blocks and free the red piece.", "EXIT", Ink, ShowEscape),
                new PlayableGame("81_CHESSPUZZLE", "Chess Puzzles", "Find the winning move and deliver checkmate.", "MATE", Purple, ShowChessPuzzles),
                new PlayableGame("115_NUMBERDROP", "NUMBER MERGE", "Drop and merge matching number blocks.", "2X", Purple, ShowNumberDrop),
                new PlayableGame("83_2248", "NUMBER CONNECT", "Connect matching neighbours into larger numbers.", "2248", Mint, ShowNumberConnect),
                new PlayableGame("62_BLOCKPUZZLE", "Wooden Blocks", "Place pieces and clear complete lines.", "WOOD", Coral, ShowWoodenBlocks),
                new PlayableGame("116_BLOCKBLAST", "Color Blocks", "Clear connected colour groups.", "POP", Purple, ShowColorBlocks),
                new PlayableGame("64_TAPMATCH", "Tap Match", "Collect matching sets of three tiles.", "3", Mint, ShowTapMatch),
                new PlayableGame("79_SNAKE2", "Snake", "Eat food, grow longer and avoid collisions.", "S", Mint, ShowSnakeArcade),
                new PlayableGame("132_SLOPE", "Ball Run", "Steer across platforms and avoid obstacles.", "RUN", Coral, ShowBallRun),
                new PlayableGame("139_TOWER", "Tower", "Align moving blocks and build as high as possible.", "UP", Purple, ShowTowerArcade),
                new PlayableGame("58_SOLITAIRE", "Solitaire", "Build four foundations from ace to king.", "A", Mint, ShowSolitaire),
                new PlayableGame("93_FREECELL", "Freecell", "Use free cells to organise every suit.", "4", Coral, ShowFreecell),
                new PlayableGame("109_SPIDERSOLITAIRE", "Spider Solitaire", "Build complete descending suited runs.", "8", Purple, ShowSpiderSolitaire),
                new PlayableGame("109_SPIDERETTE", "Spiderette", "Play a compact seven-column Spider layout.", "7", Mint, ShowSpiderette),
                new PlayableGame("102_CARDPARTY", "Color Cards", "Match the colour or number before your rival.", "8", Coral, ShowColorCards),
                new PlayableGame("98_HEARTS", "HEARTS", "Avoid hearts and the queen of spades.", "H", Purple, ShowHearts),
                new PlayableGame("134_SPADES", "Spades", "Win tricks with your partner and make your bid.", "S", Ink, ShowSpades),
                new PlayableGame("1_PINGPONG", "Ping Pong", "Move the racket, spin the ball and score seven points.", "PP", Mint, ShowPingPong),
                new PlayableGame("67_MANCALA", "Mancala", "Collect more stones than your rival.", "O", Coral, ShowMancala),
                new PlayableGame("105_DARTS", "Darts", "Reach exactly zero from 301 points.", "301", Purple, ShowDarts),
                new PlayableGame("107_DOMINO", "Dominoes", "Match the ends and score multiples of five.", "D", Mint, ShowReferenceDomino),
                new PlayableGame("3_POOL", "Pool", "Pot your colour, then the black.", "8", Coral, ShowReferencePool),
                new PlayableGame("87_BACKGAMMON", "BACKGAMMON", "Race 15 checkers home with two dice.", "BG", Coral, ShowReferenceBackgammon),
                new PlayableGame("71_YAZY", "Yatzy", "Roll five dice and fill the score sheet.", "5", Purple, ShowReferenceYatzy),
                new PlayableGame("70_LUDO", "Ludo", "Roll a 6 to start and race your pieces home.", "6", Mint, ShowReferenceLudo),
                new PlayableGame("66_CHESS2", "Chess", "Checkmate the King in a full game of chess.", "K", Ink, ShowReferenceChess2),
                new PlayableGame("23_DAMA", "Checkers", "Jump over and capture every rival piece.", "C", Coral, ShowReferenceCheckers)
                ,new PlayableGame("82_SOCCERSTARS", "Soccer Pool", "Flick your discs and score three goals.", "GOAL", Mint, ShowReferenceSoccer)
                ,new PlayableGame("112_ARCHERY2", "Archery", "Aim through the wind and score on the target.", "AIM", Coral, ShowReferenceArchery)
                ,new PlayableGame("75_WORDFINDER", "Word Finder", "Join letters and find every crossword word.", "ABC", Purple, ShowReferenceWordFinder)
                ,new PlayableGame("95_WATERMELON", "Fruit merge", "Merge matching fruit into larger fruit.", "FRUIT", Mint, ShowReferenceFruitMerge)
                ,new PlayableGame("72_FLAPPYDUNK", "Flappy jump", "Tap to jump and fly through each hoop.", "JUMP", Coral, ShowReferenceFlappyDunk)
                ,new PlayableGame("84_BATTLESHIP", "SEA BATTLE", "Find and sink every enemy ship.", "SHIP", Ink, ShowReferenceSeaBattle)
                ,new PlayableGame("121_SANDFALL", "SAND FALL", "Drop coloured sand and clear matching rows.", "SAND", Coral, ShowReferenceSandFall)
                ,new PlayableGame("128_ANIMALTOWER", "Animal Stack", "Balance animals without toppling the tower.", "STACK", Purple, ShowReferenceAnimalStack)
                ,new PlayableGame("136_SNAKES", "Snakes", "Eat food, grow and survive the arena.", "S", Mint, ShowReferenceSnakes)
                ,new PlayableGame("145_GUESS_THE_PERSON", "Guess The Person", "Ask yes/no questions and identify the character.", "WHO", Coral, ShowReferenceGuessPerson)
            };
        }
    }
}
