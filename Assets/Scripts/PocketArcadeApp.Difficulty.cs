namespace PocketArcade
{
    public sealed partial class PocketArcadeApp
    {
        partial void OnReferenceDifficultyChanged(string id, int difficulty)
        {
            // The setup page persisted the old clock before changing its profile.
            // Drop cached views/models, not saved data, so the new track restores
            // its own board and switching back can resume the previous track.
            _clocks.Remove(id);
            switch (id)
            {
                case "111_NUMBERSUMS": _sums = null; _lives = 3; _sumsMistakes = 0; break;
                case "152_MATCHINGNUMBERS": _matching = null; break;
                case "49_MEMORY": _memory = null; break;
                case "60_SLIDINGPUZZLE": _sliding = null; break;
                case "59_SUDOKU": _sudoku = null; break;
                case "80_MINESWEEPER": _minesweeper = null; break;
                case "73_2048": _numberSlide = null; break;
                case "99_WATERSORT": _waterSortBoard = null; break;
                case "118_RINGSORT": _nutsSortBoard = null; break;
                case "57_DOTSBOXES": _dotsBoxesBoard = null; break;
                case "74_WORDLE": _wordGuess = null; break;
                case "76_HANGMAN": _hangman = null; break;
                case "78_SIMON": _soundMemory = null; break;
                case "141_ARROWS": _pointers = null; _pointerPaths = null; break;
                case "125_AMAZE": _mazePaint = null; break;
                case "154_QUEENS": _petdoku = null; _petdokuRef = null; break;
                case "158_SHIKAKU": _shikaku = null; break;
                case "92_FLOW": _flow = null; break;
                case "108_FILL": _blockFill = null; break;
                case "108_FILL2": _multiFill = null; break;
                case "110_UNBLOCKME": _escape = null; break;
                case "81_CHESSPUZZLE": _chessPuzzle = null; break;
                case "115_NUMBERDROP": _numberDrop = null; break;
                case "83_2248": _numberConnect = null; break;
                case "62_BLOCKPUZZLE": _woodBlocks = null; break;
                case "116_BLOCKBLAST": _colorBlocks = null; break;
                case "64_TAPMATCH": _tapMatch = null; break;
                case "79_SNAKE2": _snakeArcade = null; break;
                case "132_SLOPE": _ballRun = null; break;
                case "139_TOWER": _towerArcade = null; break;
                case "58_SOLITAIRE": _solitaireCards = null; break;
                case "93_FREECELL": _freecellCards = null; break;
                case "109_SPIDERSOLITAIRE": _spiderCards = null; break;
                case "109_SPIDERETTE": _spideretteCards = null; break;
                case "102_CARDPARTY": _colorCards = null; _colorCardsRef = null; break;
                case "98_HEARTS": _heartsCards = null; break;
                case "134_SPADES": _spadesCards = null; break;
                case "1_PINGPONG": _pingPong = null; _pingPongRef = null; break;
                case "67_MANCALA": _mancala = null; break;
                case "105_DARTS": _darts = null; break;
                case "107_DOMINO": _dominoRef = null; break;
                case "3_POOL": _poolRef = null; break;
                case "95_WATERMELON": _fruitMerge = null; _fruitMergeRef = null; break;
                case "121_SANDFALL": _sandFall = null; _sandFallRef = null; break;
                case "128_ANIMALTOWER": _animalStack = null; _animalStackRef = null; break;
                case "72_FLAPPYDUNK": _flappyJump = null; _flappyDunkRef = null; break;
                case "136_SNAKES": _snakesArena = null; _snakesRef = null; break;
                case "75_WORDFINDER": _wordFinder = null; _wordFinderRef = null; break;
                case "84_BATTLESHIP": _seaBattle = null; _seaBattleRef = null; break;
                case "145_GUESS_THE_PERSON": _guessPerson = null; _guessPersonRef = null; break;
                case "82_SOCCERSTARS": _soccerPool = null; _soccerRef = null; break;
                case "112_ARCHERY2": _archery = null; _archeryRef = null; break;
                case "87_BACKGAMMON": _backgammonRef = null; break;
                case "70_LUDO": _ludoRef = null; break;
                case "71_YAZY": _yatzyRef = null; break;
                case "66_CHESS2": _chess2Ref = null; break;
                case "23_DAMA": _checkersRef = null; break;
            }
        }
    }
}
