using System.Collections.Generic;

namespace PocketArcade
{
    // Reworded English setup-screen descriptions. Rules are unchanged; other
    // languages still use the translated originals in SetupScreenData.
    public sealed partial class PocketArcadeApp
    {
        private static readonly Dictionary<string, string> RewordedDescriptions = new Dictionary<string, string> {
            { "111_NUMBERSUMS", "Keep only the numbers that add up to the totals beside each row and column, and clear away the rest. Every puzzle has just one answer." },
            { "152_MATCHINGNUMBERS", "Pair up numbers that are identical or make 10 together. Cross off every pair you can and aim to empty the board." },
            { "49_MEMORY", "Turn over two cards at a time and hunt down the matching pairs." },
            { "60_SLIDINGPUZZLE", "A timeless slider: shift the tiles around until everything sits in the right order." },
            { "4_TRIS", "Red plays crosses, blue plays circles.\n\nLine up three to claim the win!" },
            { "44_CONNECT4", "Drop your discs and be first to line up four of your colour." },
            { "117_REVERSI", "Finish with more discs of your colour on the board than your rival to win!" },
            { "59_SUDOKU", "Solve Sudoku grids, give your brain a workout and top your best score." },
            { "80_MINESWEEPER", "Uncover every safe square without hitting a mine. Numbers show how many mines touch a square, and flags help you mark the ones you have found.\nEvery level can be solved by logic alone!" },
            { "73_2048", "Swipe to merge tiles with matching numbers and keep going until you build 2048!" },
            { "99_WATERSORT", "Pour between tubes until every tube holds a single colour!\n\nWater can only be poured onto water of the same colour." },
            { "118_RINGSORT", "Shift nuts from bolt to bolt until each bolt carries one colour only!\n\nA nut can only land on a nut of the same colour." },
            { "57_DOTSBOXES", "Take turns adding a line between dots. Draw the fourth side of a box to make it yours. Whoever owns the most boxes wins." },
            { "74_WORDLE", "You have six tries to find the hidden five-letter word. Green marks a letter in the right spot, yellow marks a letter that belongs somewhere else." },
            { "76_HANGMAN", "Work out the word one letter at a time before the drawing is complete!" },
            { "78_SIMON", "A classic memory challenge! Repeat the button sequence as it gets longer and see how far you can go." },
            { "141_ARROWS", "Tap an arrow to send it off the board once its way is clear. Arrows block each other, so pick the right order to clear the level." },
            { "125_AMAZE", "Swipe your way around and paint every square to finish the level!" },
            { "154_QUEENS", "Give every row, column and colour area exactly one pet. Pets are shy, so no two may touch!" },
            { "158_SHIKAKU", "Split the grid into rectangles with one number in each. The number is how many squares that rectangle must cover." },
            { "92_FLOW", "Drag a path between each pair of matching dots.\n\nJoin them all to beat the level!" },
            { "108_FILL", "Start on the marked square and draw one line that covers the whole board!" },
            { "108_FILL2", "Start from the marked squares and draw lines that cover the whole board!" },
            { "110_UNBLOCKME", "Slide the other cars aside and drive the red car off the board!" },
            { "81_CHESSPUZZLE", "Spot the strongest move in every chess position!" },
            { "115_NUMBERDROP", "Drop blocks onto matching numbers to merge them into bigger ones and score. Let the stack reach the top and the game ends!" },
            { "83_2248", "Drag through neighbouring numbers in any of eight directions. Begin with two equal numbers, then continue with the same value or its double." },
            { "62_BLOCKPUZZLE", "Fit blocks onto the 9x9 board. Complete a row, column or square to clear it." },
            { "116_BLOCKBLAST", "Set blocks anywhere on the grid. Fill a whole row or column to blast it away." },
            { "64_TAPMATCH", "Tap cards to collect them and clear them in sets of three. Your tray holds only seven, so choose wisely." },
            { "79_SNAKE2", "Gobble the food and dodge the walls and your own tail. Swipe to turn, and keep your finger down between swipes to steer faster!" },
            { "132_SLOPE", "Drag left and right to guide your ball. Dodge obstacles, stay on the track and last as long as you can!" },
            { "139_TOWER", "Tap at just the right moment to stack each block. How tall can your tower grow?" },
            { "58_SOLITAIRE", "The classic card patience. The difficulty you pick changes how many cards are drawn." },
            { "93_FREECELL", "A classic Solitaire twist with every card face up, so skill and logic decide each deal!" },
            { "109_SPIDERSOLITAIRE", "Our favourite Solitaire! Arrange runs from King down to Ace to send them off the table." },
            { "109_SPIDERETTE", "Spider Solitaire played with a single deck for a faster game!" },
            { "102_CARDPARTY", "In Color Cards, take turns playing a card that matches the top card by colour or number.\n\nNo match? Keep drawing from the deck until you can play." },
            { "98_HEARTS", "Dodge the hearts and the queen of spades, as fewest points wins. Everyone gets 13 cards and follows suit when able. Take every heart and the queen to \"shoot the moon\" and hand the penalty to your rivals." },
            { "134_SPADES", "Two teams of two. Bid how many tricks you will take and score by delivering. Spades trump every other suit." },
            { "1_PINGPONG", "Slide your finger to move the paddle and spin the ball. First to 7 points wins!" },
            { "67_MANCALA", "Sow your stones counterclockwise around the board and gather more than your opponent!" },
            { "105_DARTS", "Take turns at the board and race to 301 points. Your final dart must land the exact score." },
            { "107_DOMINO", "Match the ends and play out all your dominoes. Collect points round by round and be first to the target score!" },
            { "3_POOL", "A true classic! Pot every ball of your colour, then sink the black to win!" },
            { "87_BACKGAMMON", "Roll two dice and march your 15 pieces into your home quarter, then bear them off. Hit a lone enemy piece to send it to the centre and slow your rival down." },
            { "70_LUDO", "Roll a 6 to leave base, then race your pieces home. Land on a rival to send it back to the start." },
            { "71_YAZY", "Throw five dice, up to three rolls each turn, and fill your score sheet with the biggest total you can." },
            { "66_CHESS2", "Chess! Trap the rival king while keeping your own safe!" },
            { "23_DAMA", "Win by capturing every one of your opponent's pieces!" },
            { "82_SOCCERSTARS", "Flick your discs to strike the ball into the other goal. Three goals wins the match." },
            { "112_ARCHERY2", "Draw the bow, read the sway and wind, and release. Three rounds of three arrows, and the highest total wins." },
            { "75_WORDFINDER", "Swipe the letter wheel to form words and complete the crossword. Shuffle or take a hint if you get stuck." },
            { "95_WATERMELON", "Bump matching fruits together to grow bigger ones, all the way up to the mighty watermelon!" },
            { "72_FLAPPYDUNK", "Tap to flap the ball through each hoop. Clean shots build a bonus streak, and one missed hoop ends the run." },
            { "84_BATTLESHIP", "Hide your five ships, then trade shots across the sea. Score a hit to fire again, and sink the whole fleet to win." },
            { "121_SANDFALL", "Move the falling shape, tap to rotate and swipe down to drop. It turns to sand: join one colour from wall to wall to wash it away." },
            { "128_ANIMALTOWER", "Take turns stacking animals. Drag to aim, tap to rotate, then drop. Whoever lets an animal fall off the platform loses!" },
            { "136_SNAKES", "Guide your snake to food and grow. Don't crash into other snakes, and become the biggest of all!" },
            { "145_GUESS_THE_PERSON", "Ask yes-or-no questions to work out which character your opponent picked!" },
        };

        private static string RewordedDescription(string id)
        {
            string text;
            return RewordedDescriptions.TryGetValue(id, out text) ? text : null;
        }
    }
}
