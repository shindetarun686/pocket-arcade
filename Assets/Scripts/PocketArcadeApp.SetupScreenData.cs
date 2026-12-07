using System.Collections.Generic;
using UnityEngine;

namespace PocketArcade
{
    // Per-game data for the shared setup screen (ShowReferenceLobby).
    // Evidence labels: [O] observed in a recording frame
    // (UIReview/specs-20261124/frames/<id>/*setup*), [F] GameInfo flag
    // (analysis-input/reference/resources/catalog-gameinfo-config.json),
    // [D] other serialized APK data, [I] inferred where neither exists.
    // Descriptions are the original English GameInfo.description strings
    // (Escape uses the recorded "cars" variant, localisation entry 867596).
    // Band colours are GameInfo.gameColor values. No original code is used.
    public sealed partial class PocketArcadeApp
    {
        private sealed class SetupScreenInfo
        {
            public readonly int Tiers;          // 3 Easy..Hard, 4 +Extra Hard, 5 +Ultra Hard
            public readonly bool Versus;        // GameModeAndDifficulty layout (PLAY VS. BOT / FRIEND)
            public readonly bool Gear;          // mini-game settings button top right
            public readonly bool Help;          // "?" (GameInfo.hasTutorial)
            public readonly bool LevelLine;     // "Level N" under PLAY (GameInfo.isLevelBased)
            public readonly Color Band;         // GameInfo.gameColor
            public readonly string Description;
            public readonly string Evidence;
            public SetupScreenInfo(int tiers, bool versus, bool gear, bool help, bool levelLine, string band, string description, string evidence)
            {
                Tiers = tiers; Versus = versus; Gear = gear; Help = help; LevelLine = levelLine;
                Color parsed; Band = ColorUtility.TryParseHtmlString(band, out parsed) ? parsed : (Color)ReviewPlum;
                Description = description; Evidence = evidence;
            }
        }

        private static Dictionary<string, SetupScreenInfo> _setupScreenInfo;

        private static SetupScreenInfo SetupInfoFor(string id)
        {
            if (_setupScreenInfo == null)
            {
                var d = new Dictionary<string, SetupScreenInfo>();
                d["111_NUMBERSUMS"] = new SetupScreenInfo(4, false, true, true, true, "#02C1EF",
                    "Mark the numbers so that the sums in each row and column match the numbers on the side of the board. Remove the ones that don't match. Each puzzle has a unique solution.", "O tiers/gear/level");
                d["152_MATCHINGNUMBERS"] = new SetupScreenInfo(3, false, false, true, false, "#1F4F8C",
                    "Find and match pairs of numbers that are the same or add up to 10. Clear all the possible pairs from the board and try to remove every number.", "O");
                d["49_MEMORY"] = new SetupScreenInfo(3, true, false, true, false, "#4E343C",
                    "Flip 2 cards and find pairs.", "O versus, 3 tiers");
                d["60_SLIDINGPUZZLE"] = new SetupScreenInfo(3, false, false, true, false, "#325873",
                    "This is a classic Sliding Puzzle game. Move the boxes into the correct order.", "O");
                d["4_TRIS"] = new SetupScreenInfo(3, true, false, true, false, "#10A8CF",
                    "Red is cross, blue is circle!\n\nGet three in a row to win!", "O versus, 3 tiers");
                d["44_CONNECT4"] = new SetupScreenInfo(3, true, false, true, false, "#325873",
                    "Connect 4 of the same colored discs in a row to win.", "O versus, 3 tiers");
                d["117_REVERSI"] = new SetupScreenInfo(3, true, false, true, false, "#325873",
                    "Fill the board with more pieces of your color than the opponents to win!", "O versus, 3 tiers");
                d["59_SUDOKU"] = new SetupScreenInfo(5, false, true, true, false, "#17A3EF",
                    "Play Sudoku, train your brain and beat your highscore", "O 5 tiers (magenta end), gear");
                d["80_MINESWEEPER"] = new SetupScreenInfo(3, false, false, true, false, "#424952",
                    "Find all the mines by clearing all the squares that are not mines. The numbers tell you how many adjacent squares are mines, and use flags to mark to yourself that a square has a mine.\nEach level is always fully solveable using logic!", "O");
                d["73_2048"] = new SetupScreenInfo(3, false, false, true, false, "#7D5360",
                    "Swipe to combine tiles containing the same numbers, until you reach the number 2048!", "O");
                d["99_WATERSORT"] = new SetupScreenInfo(4, false, true, true, true, "#483452",
                    "Pour water between the tubes until each tube contains only one colour!\n\nYou can only pour water of the same color onto water already in a tube.", "O 4 tiers, gear (recorded)");
                d["118_RINGSORT"] = new SetupScreenInfo(5, false, true, true, true, "#3B2562",
                    "Move nuts between the bolts until all the nuts on each bolt are the same colour!\n\nYou can only move nuts onto other nuts of the same colour.", "O 5 tiers (Ultra Hard recorded), gear");
                d["57_DOTSBOXES"] = new SetupScreenInfo(3, true, true, true, false, "#935B97",
                    "Take turns tapping horizontal or vertical lines to connect the boxes. The last line that completes a box turns it into the line color. Own the most boxes to win.", "O versus, gear, 3 tiers");
                d["74_WORDLE"] = new SetupScreenInfo(3, false, false, true, false, "#FFBF2F",
                    "Guess the five-letter word in six tries by entering words and receiving feedback on the letters that match the target word in the correct position (green) or are included but in the wrong position! (yellow).", "I tiers (score family); F flags");
                d["76_HANGMAN"] = new SetupScreenInfo(3, false, false, true, false, "#E1310D",
                    "Guess all the letters that make up the word before you hang!", "O");
                d["78_SIMON"] = new SetupScreenInfo(3, false, false, false, false, "#325873",
                    "Classic memory game! See how long you can repeat the sequence of button presses as it grows.", "O no help");
                d["141_ARROWS"] = new SetupScreenInfo(4, false, true, true, true, "#0F5E66",
                    "Tap the pointers to move them off the board, but make sure their path is clear. Some pointers block others, choose the right order to clear every level.", "O 4 tiers, gear");
                d["125_AMAZE"] = new SetupScreenInfo(4, false, true, true, true, "#8C1D4C",
                    "Swipe to paint all squares to complete each level!", "O 4 tiers, gear");
                d["154_QUEENS"] = new SetupScreenInfo(5, false, true, true, true, "#6B3FA8",
                    "Solve the puzzle by working out how to place one pet per column and row, and one pet per color, without any pets touching.", "O 5 tiers, gear");
                d["158_SHIKAKU"] = new SetupScreenInfo(5, false, true, true, true, "#4B3478",
                    "Divide the grid into rectangles, each containing exactly one number. That number tells you how many squares the rectangle should cover.", "O 5 tiers, gear");
                d["92_FLOW"] = new SetupScreenInfo(4, false, false, true, true, "#594064",
                    "Connect dots of the same color by dragging lines between them.\n\nConnect all dots to complete the level!", "O 4 tiers, gear (recorded)");
                d["108_FILL"] = new SetupScreenInfo(4, false, true, true, true, "#2C3337",
                    "Draw a line from the starting square that fills all of the squares on the board in order to complete each level!", "O 4 tiers, gear");
                d["108_FILL2"] = new SetupScreenInfo(4, false, true, true, true, "#2C3337",
                    "Draw lines from the starting squares that fill all of the squares on the board in order to complete each level!", "O 4 tiers, gear");
                d["110_UNBLOCKME"] = new SetupScreenInfo(5, false, true, true, true, "#A95A3F",
                    "Slide the cars to clear a path and move the red car out of the board!", "O 5 tiers, gear, recorded text");
                d["81_CHESSPUZZLE"] = new SetupScreenInfo(3, false, false, false, true, "#315872",
                    "Find the best move in each chess position!", "O no help, level line");
                d["115_NUMBERDROP"] = new SetupScreenInfo(3, false, false, true, false, "#315872",
                    "Score points by dropping blocks onto other blocks with the same number to combine them into bigger numbers. The game is over when the blocks reach the top!", "I tiers (easy/medium/hard intervals); F gear");
                d["83_2248"] = new SetupScreenInfo(4, false, false, true, false, "#315872",
                    "Slide the number up, down, left, right, diagonally in one of the eight directions. Find and connect two identical numbers as a start. The next connected number can be the same or multiplied by 2.", "D easy/medium/hard/extraHard settings");
                d["62_BLOCKPUZZLE"] = new SetupScreenInfo(3, false, false, true, false, "#7D5360",
                    "Place blocks in the 9x9 board and fill rows, columns or squares to clear them from the game.", "D Easy/Medium/Hard elements only");
                d["116_BLOCKBLAST"] = new SetupScreenInfo(3, false, false, true, false, "#2A1B49",
                    "Place blocks anywhere on the grid. If you fill a line vertically or horizontally, the line is destroyed.", "D/I three group distributions");
                d["64_TAPMATCH"] = new SetupScreenInfo(3, false, false, false, false, "#EB5E58",
                    "Tap to collect cards. Complete sets of 3 to clear cards. You can hold up to 7 cards in your stack, so collect strategically.", "I tiers (easy/medium/hard intervals)");
                d["79_SNAKE2"] = new SetupScreenInfo(3, false, false, false, false, "#FFC578",
                    "Eat food, while avoiding walls and your own tail. Swipe left / right / up / down to change direction. Keep your finger down between swipes for faster swiping!", "I tiers; F no tutorial");
                d["132_SLOPE"] = new SetupScreenInfo(3, false, false, true, false, "#5D0F4A",
                    "Steer your ball by dragging your finger left and right. Avoid obstacles and stay on the track. Survive as long as you can!", "I tiers");
                d["139_TOWER"] = new SetupScreenInfo(3, false, false, true, false, "#B372C4",
                    "Time your taps to stack blocks. Build the tallest tower you can!", "I tiers");
                d["58_SOLITAIRE"] = new SetupScreenInfo(3, false, true, true, false, "#12873B",
                    "This is a classic Solitaire game. Depending on the selected difficulty, different numbers of cards are revealed.", "D tutorial: 1/2/3 cards EASY/MEDIUM/HARD; F gameColor");
                d["93_FREECELL"] = new SetupScreenInfo(4, false, true, true, false, "#075887",
                    "This is a classic Solitaire variant in which all cards are shown, and thus all levels are logically solveable!", "D extra-hard pile rule toast + 4/5/6-cell layouts; F gameColor");
                d["109_SPIDERSOLITAIRE"] = new SetupScreenInfo(4, false, false, true, false, "#0D0A13",
                    "Our most popular form of Solitaire! Build sequences of cards from King to Ace to move them to the top.", "D tutorial Extra Hard two suits; F gameColor; description from localisation");
                d["109_SPIDERETTE"] = new SetupScreenInfo(4, false, false, true, false, "#332B58",
                    "Like Spider Solitaire, but with just one deck for quicker games!", "D as Spider; F gameColor");
                d["102_CARDPARTY"] = new SetupScreenInfo(3, false, false, true, false, "#934A32",
                    "In Color Cards, players take turns matching a card in their hand with the current card shown on top of the deck by either color or number. \n\nIf a player has no matching card, they must draw from the central deck until they find a playable card.", "D 3 difficulty ranges (CardPartyOfflineController), F gameColor/no settings/canPlayVsHuman");
                d["98_HEARTS"] = new SetupScreenInfo(3, false, false, true, false, "#FE5F57",
                    "Avoid collecting hearts and the queen of spades to win. Players start with 13 cards, aiming to minimize points. Play cards in tricks, following suit if possible. \"Shooting the moon\" is collecting all hearts and the queen of spades for no points, penalizing opponents.", "D HeartsDifficultyContent Easy/Medium/Hard; F gameColor, no settings");
                d["134_SPADES"] = new SetupScreenInfo(3, false, true, true, false, "#317A3B",
                    "4 players in 2 teams. Earn points each round by correctly bidding the number of tricks you will win. Spades beat all other suits.", "D SpadesDifficultyLabelController Easy/Medium/Hard; F gameColor, gear = Points to win 250/500 (game settings popup)");
                d["1_PINGPONG"] = new SetupScreenInfo(3, true, false, true, false, "#FFBF2F",
                    "Use your finger to move the racket and to spin the ball. Get 7 points to win!", "D 3 ControllerPingPong difficulty intervals; F isTwoPlayer/canPlayVsHuman, no minigame settings, 3 tutorial pages");
                d["67_MANCALA"] = new SetupScreenInfo(3, true, false, true, false, "#325873",
                    "Move your stones counterclockwise across the board and try to collect more stones than your opponent!", "D difficulty intervals Easy/Medium/Hard; F isTwoPlayer/canPlayVsHuman/gameColor, no settings");
                d["105_DARTS"] = new SetupScreenInfo(3, true, false, true, false, "#6C4124",
                    "Take turns throwing darts and be the first to score 301 points. The last dart must hit the exact score.", "D Easy/Medium/Hard bot accuracy ranges; F canPlayVsHuman/gameColor, no minigame settings");
                // 2026-11-27 new games (rules/settings from APK data; own wording).
                d["107_DOMINO"] = new SetupScreenInfo(3, false, false, true, false, "#016E59",
                    "Clear your hand by placing dominoes with matching end values. Score points across multiple rounds, and reach the target score first!", "O BlueStacks 2026-12-01 setup; D 3 difficulty intervals + Easy/Medium/Hard labels; F canPlayVsHuman 0, no settings, 8 tutorial pages");
                d["3_POOL"] = new SetupScreenInfo(3, true, true, true, false, "#31B743",
                    "A classic! Sink all the balls of your colour, then finish with the black to win!", "O BlueStacks 2026-12-01 setup; D 3 ControllerPool intervals; F canPlayVsHuman 1, minigame settings (guide/split/cue left), 7 tutorial pages");
                d["87_BACKGAMMON"] = new SetupScreenInfo(3, true, false, true, false, "#325873",
                    "Move your 15 pieces according to the roll of two dice. The objective is to move all pieces into your home quadrant, after which you can remove them from the board. You can also land on a single opponent's piece to send it to the center, delaying their progress.", "O BlueStacks 2026-12-01 setup; D intervals Easy/Medium/Hard; F canPlayVsHuman/gameColor, no settings");
                d["70_LUDO"] = new SetupScreenInfo(3, true, true, true, false, "#325873",
                    "Roll the die, bring your pieces out with a 6 and race them home. Land on a rival to send it back to its base.", "D intervals Easy/Medium/Hard; F canPlayVsHuman/hasMinigameSettings/gameColor");
                d["71_YAZY"] = new SetupScreenInfo(3, true, true, true, false, "#A3563F",
                    "Roll five dice up to three times a turn and fill every box on your score sheet for the highest total.", "D easy/medium/hard curves; F canPlayVsHuman/supportsSoloMode/hasMinigameSettings/gameColor");
                d["66_CHESS2"] = new SetupScreenInfo(3, true, false, true, false, "#A95A40",
                    "Chess! Capture your opponent's king and keep yours alive!", "O BlueStacks 2026-12-01 setup shows Easy/Medium/Hard; D fourth interval exists but is not exposed in this observed build; F gameColor/canPlayVsHuman, no minigame settings, 12 tutorial pages");
                d["23_DAMA"] = new SetupScreenInfo(3, true, true, true, false, "#7D5360",
                    "Capture all your opponent's pieces to win!", "O BlueStacks 2026-12-01 setup; D Easy/Medium/Hard intervals + clever-move chances; F gameColor/canPlayVsHuman, gear = compulsory-capture rule, 6 tutorial pages");
                d["82_SOCCERSTARS"] = new SetupScreenInfo(3, true, false, true, false, "#336013",
                    "Flick your discs into the ball and knock it into the rival net. First to three goals wins.", "D SoccerBot angle ranges 8/4/0, goalsToWin 3, Rigidbody2D/PhysicsMaterial2D values; F canPlayVsHuman 1, no minigame settings, 6 tutorial pages");
                d["112_ARCHERY2"] = new SetupScreenInfo(3, true, false, true, false, "#0A7800",
                    "Draw, aim through the sway and the wind, and let fly. Three rounds of three arrows: the highest total wins.", "D 3 Archery2 difficulty settings (distances, wind, aim speed) + bot intervals; F canPlayVsHuman 1, no minigame settings, 5 tutorial pages");
                d["75_WORDFINDER"] = new SetupScreenInfo(3, false, false, true, true, "#935B97",
                    "Swipe across the letter circle to spell words and fill in the crossword. Use shuffle and hints when you get stuck.", "D 3 level sets + per-tier hint settings; F isTwoPlayer 0, isLevelBased 1, 3 tutorial pages");
                d["95_WATERMELON"] = new SetupScreenInfo(3, false, false, true, false, "#FC5D51",
                    "Touch matching fruits together to create bigger fruits. Try to reach the largest fruit - the watermelon!", "O BlueStacks 2026-12-01 setup; D 3 WatermelonGame settings (top line 6.7/6.4/6.1, next fruits 3/2/1); F single-player high score, no settings, 8 tutorial pages");
                d["72_FLAPPYDUNK"] = new SetupScreenInfo(3, false, false, true, false, "#FFBC30",
                    "Tap to flap and fly the ball through every hoop. Clean passes build a bonus streak; miss a hoop and the run is over.", "D 3 FlappyDunkController difficultyConfigs + ballConfigs/physics; F isTwoPlayer 0, no minigame settings, 7 tutorial pages");
                d["84_BATTLESHIP"] = new SetupScreenInfo(3, true, false, true, false, "#1AA3EF",
                    "Hide your five ships on your grid, then take turns firing at the enemy waters. A hit earns another shot; sink the whole fleet to win.", "D 3 bot intervals, 9x7 board, fleet 2-3-3-4-5; F canPlayVsHuman, closeNeedsConfirmation, 6 tutorial pages");
                d["121_SANDFALL"] = new SetupScreenInfo(3, false, false, true, false, "#2C375E",
                    "Steer the falling shape, tap to turn it and swipe down to drop it. It crumbles into sand: link one colour from wall to wall to wash it away.", "D 3 AutoFall settings (colours 3-4/4-5/5-6, fall 0.2/0.3/0.4 rising per line); F single-player high score, no settings, 6 tutorial pages");
                d["128_ANIMALTOWER"] = new SetupScreenInfo(3, true, false, true, false, "#00C2F0",
                    "Take turns dropping animals. First player to drop an animal off the platform loses, so take care to drag left & right, and tap to rotate before you drop.", "O BlueStacks 2026-12-01 setup; observed Play Solo / Play vs Bot / Play vs Friend; D 3 tiers and bot settings; current reconstructed model supports bot/friend only, so Solo is not yet exposed as a fake mode");
                d["136_SNAKES"] = new SetupScreenInfo(3, false, true, true, false, "#6402AC",
                    "Steer your snake and eat food to grow bigger. Avoid crashing into other snakes. Survive, eat, and become the biggest!", "O BlueStacks 2026-12-01 setup shows Easy/Medium/Hard; D 4 simulator windows remain internal; F isTwoPlayer 0, forceDarkMode, minigame settings (controls/handedness), 6 tutorial pages");
                d["145_GUESS_THE_PERSON"] = new SetupScreenInfo(3, true, true, true, false, "#935B98",
                    "Ask yes/no questions to narrow down the character the other player chose!", "O BlueStacks 2026-12-01 setup including settings gear and onboarding pointer; D 3 botDifficultySettings, 30 cards, 24 questions; F canPlayVsHuman, 4 tutorial pages");
                _setupScreenInfo = d;
            }
            SetupScreenInfo info;
            return _setupScreenInfo.TryGetValue(id, out info) ? info : null;
        }

        // Number of difficulty stops the original setup slider shows (3-5).
        private static int ReferenceTierCount(string id)
        {
            var info = SetupInfoFor(id);
            return info != null ? info.Tiers : 5;
        }
    }
}
