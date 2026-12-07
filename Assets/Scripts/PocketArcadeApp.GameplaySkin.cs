using System;
using UnityEngine;
using UnityEngine.UI;

namespace PocketArcade
{
    public sealed partial class PocketArcadeApp
    {
        // Presentation-only Pocket Arcade skin. Each game tints the shared dark
        // theme with its own accent; no original-app palette is used.
        private sealed class GameSkin
        {
            public string Id;
            public Color Accent, Page, Header, Text, OnHeader, Primary, Secondary, Hint;
        }
        private static GameSkin _gameSkin;
        private static Sprite _gameRounded;
        private static Color Hex(uint value) { return new Color32((byte)(value >> 16), (byte)(value >> 8), (byte)value, 255); }
        private static Color GamePage { get { return _gameSkin == null ? Background : _gameSkin.Page; } }
        private static Color GameInk { get { return _gameSkin == null ? Ui.Text : _gameSkin.Text; } }
        private static Color GameAccent { get { return _gameSkin == null ? Ui.Accent : _gameSkin.Accent; } }

        private void GameplayScreen(string title, string id, string subtitle = null, Action restart = null)
        {
            Color accent = LauncherArtwork.BackgroundFor(id);
            _gameSkin = new GameSkin
            {
                Id = id, Accent = accent,
                Page = Color.Lerp(Ui.Bg, accent, .16f),
                Header = Color.Lerp(Ui.Bg, accent, .55f),
                Text = Ui.Text, OnHeader = Color.white,
                Primary = Ui.Primary,
                Secondary = Color.Lerp(Ui.SurfaceHi, accent, .18f),
                Hint = Ui.Accent
            };
            Clear();
            bool entering = _lastScreenId != id;
            _lastScreenId = id;
            var header = Panel(_root, _gameSkin.Header); header.name = "Gameplay.Header." + id;
            header.GetComponent<Image>().raycastTarget = false;
            Place(header, 0, -200, -0.01f, 370);
            var shade = Panel(header, new Color(0, 0, 0, .18f)); shade.GetComponent<Image>().raycastTarget = false;
            Place(shade, 0, 366, -0.01f, 4);
            TopBar(title, () => BackToLobby(id));
            var titleText = _root.Find("TopBar.Title").GetComponent<Text>();
            if (subtitle != null) { Place(titleText.rectTransform, 160, 22, -160, 76); HeaderSubtitle(subtitle); }
            string help = HelpFor(id);
            if (help != null) HeaderIcon("Gameplay.Help", null, "?", ScreenW - 134, () => ShowHelp("How to play", help, id));
            if (restart != null) HeaderIcon("Gameplay.Restart", "restart", "", ScreenW - 252, restart);
            if (entering)
            {
                var group = UiMotion.Ensure<CanvasGroup>(_root.gameObject);
                group.alpha = 1; ScreenEnter(1);
                if (SaveStore.GetInt("helpseen." + id, 0) == 0 && help != null && !SaveStore.UsesIsolatedTestStorage && !_capturing)
                {
                    SaveStore.SetInt("helpseen." + id, 1); SaveStore.Flush();
                    StartCoroutine(ShowHelpSoon(id, help));
                }
            }
        }

        private System.Collections.IEnumerator ShowHelpSoon(string id, string help)
        {
            int session = _screenSession;
            yield return null; yield return null;
            if (session == _screenSession && _gameSkin != null && _gameSkin.Id == id) ShowHelp("How to play", help, id);
        }

        private static string HelpFor(string id)
        {
            switch (id)
            {
                case "111_NUMBERSUMS": return "Every row and column shows a target sum. Some numbers belong to the answer and some don't.\n\nChoose KEEP and tap numbers that belong, or choose ERASE and tap numbers that don't. A wrong choice costs one heart, and you have three.\n\nCompleted lines clear their leftover numbers automatically except on Extra Hard, where you mark them yourself. Solve every line to win.";
                case "152_MATCHINGNUMBERS": return "Tap two numbers that are equal or that add up to 10.\n\nThey must sit in the same row or column with only empty cells between them. A row you clear completely disappears for a bonus.\n\nStuck? Use HINT, SHUFFLE, or ADD to copy the remaining numbers below. Clear the whole board to win.";
                case "49_MEMORY": return "Turn over two cards each turn. Matching symbols stay face up; other pairs flip back.\n\nRemember where everything is and find every pair in as few turns as possible. Harder levels contain more pairs.";
                case "60_SLIDINGPUZZLE": return "Put the tiles in order from 1 to 15, leaving the gap in the bottom-right corner.\n\nTap any tile in the same row or column as the gap. Every tile between them slides along together.";
                case "4_TRIS": return "Take turns placing X and O. X goes first.\n\nThree in a row, column or diagonal wins. A full board with no line is a draw.";
                case "44_CONNECT4": return "Tap a column to drop a disc. It falls to the lowest free space.\n\nConnect four of your discs horizontally, vertically or diagonally to win.";
                case "117_REVERSI": return "Place a disc so that it traps a straight line of your opponent's discs between it and one of yours. Every trapped disc flips to your colour.\n\nGlowing dots show legal moves. With no legal move, your turn passes. The player with the most discs at the end wins.";
                case "59_SUDOKU": return "Fill every row, column and 3x3 box with the digits 1 to 9, each used once.\n\nSelect a cell, then tap a digit. NOTES adds small pencil marks. A wrong digit costs a mistake, and three mistakes end the game. HINT fills a cell for you.";
                case "80_MINESWEEPER": return "Uncover every square that doesn't hide a mine. Your first tap is always safe.\n\nNumbers count the mines touching that square. Press and hold, or switch to FLAG mode, to mark a mine. Tap a number whose mines are all flagged to open its neighbours.";
                case "73_2048": return "Swipe to slide every tile. Two equal tiles that touch merge into one with double the value.\n\nA new tile appears after every move. Reach the displayed goal to win, then keep going for a high score.";
                case "99_WATERSORT": return "Tap a tube, then tap where to pour. Liquid can only go onto the same colour or into an empty tube, and as much as fits pours at once.\n\nSort each colour into its own tube. Each level adds harder mixes. Use the extra tube when you're stuck.";
                case "118_RINGSORT": return "Tap a bolt, then tap another bolt to move its top nut.\n\nA nut can only go onto the same colour or onto an empty bolt. Gather each colour onto its own bolt. Each level adds more colours.";
                case "57_DOTSBOXES": return "Take turns drawing one line between two neighbouring dots.\n\nComplete the fourth side of a box to claim it and take another turn. When every line is drawn, the player with the most boxes wins.";
                case "74_WORDLE": return "Guess the hidden five-letter word before your attempts run out. Harder levels allow fewer attempts.\n\nGreen: right letter in the right spot. Amber: the letter is in the word but in another spot. Gray: not in the word.\n\nHINT reveals one letter.";
                case "76_HANGMAN": return "Guess letters to reveal the hidden word.\n\nEvery wrong letter adds a part to the drawing. Use up the displayed wrong-guess allowance and the round is lost. HINT reveals one letter.";
                case "78_SIMON": return "Watch the pads light up, then repeat the pattern in the same order.\n\nEach round adds one more step and plays a little faster. One wrong pad ends the game.";
                case "141_ARROWS": return "Each pointer slides out head first, in the direction its arrow points.\n\nTap a pointer whose way to the edge is clear. A blocked pointer turns red and costs a heart, and you have three. Clear every pointer to finish the level.";
                case "125_AMAZE": return "Swipe to roll the ball. It keeps rolling until it hits a wall, painting every floor tile it crosses.\n\nPaint the whole maze to finish the level.";
                case "154_QUEENS": return "Place exactly one pet in every row, every column and every coloured region.\n\nPets can't touch each other, not even diagonally. Tap once for a pet, twice for an X marker, three times to clear. With AUTO X on, a placed pet crosses out every square it rules out.";
                case "158_SHIKAKU": return "Divide the grid into rectangles. Each rectangle holds exactly one number, and that number equals its area.\n\nDrag from corner to corner to draw a rectangle. Tap a rectangle to remove it.";
                case "92_FLOW": return "Connect dots of the same colour by drawing lines between them.\n\nPaths move horizontally or vertically and cannot cross. Connect every pair and fill every tile to complete the level.";
                case "108_FILL": return "Place the current block into empty squares. Every piece must fit completely inside the board and cannot overlap another piece.\n\nFill every square to complete the level. Use HINT to reveal a valid starting square.";
                case "108_FILL2": return "Choose a colour to flood the connected group beginning at the top-left tile.\n\nKeep changing that group until the whole board is one colour. Try to finish within the move target.";
                case "110_UNBLOCKME": return "Select a block, then move it forward or backward along its long side. Blocks cannot overlap.\n\nClear the middle lane and slide the red EXIT block all the way to the right.";
                case "81_CHESSPUZZLE": return "White moves first. Select the white queen, then select its destination.\n\nFind the move that checkmates the black king. HINT highlights the winning destination.";
                case "115_NUMBERDROP": return "Tap a column to drop the next number block. Equal touching blocks merge into a larger value.\n\nKeep merging and score as high as possible before the top row fills.";
                case "83_2248": return "Tap a number, then tap adjacent equal numbers to build a chain. Choose MERGE to combine the chain into a larger number.\n\nChains move horizontally or vertically and cannot reuse a tile.";
                case "62_BLOCKPUZZLE": return "Place the displayed wooden piece into empty cells. Complete an entire row or column to clear it and earn a bonus.\n\nThe whole piece must fit inside the board.";
                case "116_BLOCKBLAST": return "Tap a connected group of two or more blocks of the same colour to clear it. Larger groups earn more points.\n\nHAMMER removes a single difficult block.";
                case "64_TAPMATCH": return "Tap tiles to move them into the seven-slot tray. Three tiles with the same symbol disappear automatically.\n\nClear every tile before the tray fills.";
                case "79_SNAKE2": return "Guide the snake around the board and eat the red food to grow.\n\nUse the four direction buttons. You cannot reverse directly into the snake. Touching a wall or your own body ends the run.";
                case "132_SLOPE": return "Guide the ball forward across the platforms.\n\nUse LEFT or RIGHT while advancing to change lanes, or RUN to stay in the current lane. Avoid the red obstacles and keep travelling for a higher score.";
                case "139_TOWER": return "Move the floating block left or right, then tap DROP.\n\nOnly the overlapping part remains. A close alignment counts as perfect; a complete miss ends the tower.";
                case "58_SOLITAIRE": return "Build the four foundations from ace to king.\n\nOn the table, place cards in descending order with alternating red and black colours. Empty columns accept kings. Draw from the deck when no table move is available.";
                case "93_FREECELL": return "Move every card to the four suit foundations from ace to king.\n\nTable columns build downward in alternating colours. Each free cell can hold one card temporarily; empty columns accept kings.";
                case "109_SPIDERSOLITAIRE": return "Build descending card sequences. Complete a same-suit sequence from king through ace to remove it.\n\nClear eight sequences to win. A new deal adds one card to every non-empty column.";
                case "109_SPIDERETTE": return "Spiderette uses seven compact columns. Build downward and complete same-suit king-to-ace sequences.\n\nUse the deck only after planning the available table moves.";
                case "102_CARDPARTY": return "Play a card that matches the current colour or number. Eights can be played as wild cards.\n\nIf you cannot play, draw a card. Empty your hand before your rival.";
                case "98_HEARTS": return "Follow the suit that was led whenever possible. Avoid winning hearts and the queen of spades.\n\nHearts are worth one penalty point and the queen of spades is worth thirteen. The lowest score wins.";
                case "134_SPADES": return "Follow the suit that was led whenever possible. Spades are the trump suit.\n\nWin tricks together with your partner and try to meet the team's bid.";
                case "1_PINGPONG": return "Move your racket left or right, then serve or advance the rally. Angle the return by meeting the ball away from the racket's centre.\n\nThe first player to score seven points wins.";
                case "67_MANCALA": return "Choose one of the six pits on your side. Every stone is placed counterclockwise, one per pit. Skip your rival's store.\n\nEnd in your store to play again. End in an empty pit on your side to capture the opposite stones. Collect the most stones to win.";
                case "105_DARTS": return "Move the aim marker, then throw. Singles, doubles, triples and the bull score different points.\n\nBoth players begin at 301. Reach exactly zero; a throw that goes below zero busts the turn.";
                case "107_DOMINO": return "Drag a domino onto a gold square whose end matches (or tap it, then the square). Every total of the open ends that is a multiple of five scores.\n\nNo match means drawing from the draw pile. First to 150 points wins.";
                case "3_POOL": return "Pull back from the white ball to aim and set the power, then let go. Pot all of your colour, then the black.\n\nHitting the wrong colour first or potting the white is a foul.";
                case "87_BACKGAMMON": return "Roll two dice and move your checkers toward your home corner. Hit lone rival checkers to send them to the bar.\n\nWhen all 15 are home, bear them off. First to clear the board wins.";
                case "70_LUDO": return "Roll a 6 to bring a piece out, then race it around the board. Landing on a rival sends it back to its base.\n\nEnter the centre with an exact roll to win.";
                case "71_YAZY": return "Roll five dice up to three times, keeping the ones you want, then score them in an empty box.\n\nFill all 13 boxes; the highest total wins.";
                case "66_CHESS2": return "Tap a piece, then a highlighted square. Rings mark captures. Checkmate the King to win.";
                case "23_DAMA": return "Tap a piece, then a dot. Gold rings mark pieces that must capture.";
                case "82_SOCCERSTARS": return "Press one of your discs, pull back and let go to flick it at the ball. Players take turns, one flick each.\n\nFirst to three goals wins. Use the boards for bank shots.";
                case "112_ARCHERY2": return "Hold to draw the bow, drag to aim and let go to shoot. Allow for the wind shown at the top.\n\nThree rounds of three arrows each; the highest total wins.";
                case "75_WORDFINDER": return "Swipe across the letters to spell words; each word you find fills its place in the crossword.\n\nShuffle and hints help when you are stuck.";
                case "95_WATERMELON": return "Drag along the box to aim, then let go. Two matching fruits that touch merge into the next size.\n\nKeep the pile under the dashed line; Undo and Sweep help when it gets tight.";
                case "72_FLAPPYDUNK": return "Tap anywhere to flap and fly the ball through every hoop, from above or below. Clean passes build a Perfect streak; missing a hoop ends the run.\n\nShields save you once. Blue hoops must be entered from below; bladed rims and closing walls are deadly.";
                case "84_BATTLESHIP": return "Place your fleet, then fire at the enemy waters. A hit earns another shot; a miss passes the turn.\n\nSink all five enemy ships first.";
                case "121_SANDFALL": return "Drag to steer the falling shape, tap to turn it, swipe down to drop. It crumbles into sand.\n\nJoin one colour from wall to wall to clear it before the sand reaches the limit bar.";
                case "128_ANIMALTOWER": return "Drag to move the animal, tap to turn it, then press DROP.\n\nTake turns with the bot or a friend; whoever knocks an animal off the platform loses.";
                case "136_SNAKES": return "Drag to steer and hold BOOST to speed up. Eat glowing food to grow.\n\nTouching another snake's body or the arena edge ends the run; crashed snakes turn into food.";
                case "145_GUESS_THE_PERSON": return "Ask one yes-or-no question each turn and turn down the cards that no longer fit.\n\nGuess your rival's person first to win; a wrong guess loses.";
                default: return null;
            }
        }

        private static Color ReadableOn(Color background)
        {
            float luminance = .2126f * Mathf.GammaToLinearSpace(background.r) + .7152f * Mathf.GammaToLinearSpace(background.g) + .0722f * Mathf.GammaToLinearSpace(background.b);
            return luminance > .18f ? Hex(0x19343c) : Color.white;
        }

        private static Sprite GameRounded()
        {
            // HD bevelled tile shared by every tile, button and board.
            if (Art.Bevel != null) return Art.Bevel;
            if (_gameRounded != null) return _gameRounded;
            const int size = 64, radius = 18;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            texture.name = "Independent gameplay corner"; texture.wrapMode = TextureWrapMode.Clamp;
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++) for (int x = 0; x < size; x++)
            {
                float dx = Mathf.Max(radius - x - .5f, x + .5f - (size - radius));
                float dy = Mathf.Max(radius - y - .5f, y + .5f - (size - radius));
                float distance = new Vector2(Mathf.Max(0, dx), Mathf.Max(0, dy)).magnitude;
                pixels[y * size + x] = new Color32(255, 255, 255, (byte)(255 * Mathf.Clamp01(radius + .5f - distance)));
            }
            texture.SetPixels32(pixels); texture.Apply(false, true);
            _gameRounded = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(.5f, .5f), 100, 0, SpriteMeshType.FullRect, new Vector4(radius, radius, radius, radius));
            return _gameRounded;
        }

        private static void RoundSurface(RectTransform rect, Color color, bool shadow = false)
        {
            var image = rect.GetComponent<Image>();
            if (image == null) return;
            image.color = color; image.sprite = GameRounded(); image.type = Image.Type.Sliced;
            if (shadow)
            {
                var effect = UiMotion.Ensure<Shadow>(rect.gameObject.gameObject);
                effect.effectColor = new Color(0, 0, 0, .32f); effect.effectDistance = new Vector2(0, -7); effect.useGraphicAlpha = true;
            }
        }

        private static void BoardTile(Button button, Color color, Color textColor, bool rounded = false)
        {
            button.image.color = color;
            button.image.sprite = rounded ? GameRounded() : null;
            button.image.type = rounded ? Image.Type.Sliced : Image.Type.Simple;
            var colors = button.colors;
            // An occupied/readonly square is still a fully visible game object.
            colors.normalColor = Color.white; colors.disabledColor = Color.white;
            colors.highlightedColor = new Color(.94f, .97f, 1); colors.pressedColor = new Color(.81f, .87f, .92f);
            colors.selectedColor = Color.white; colors.fadeDuration = .09f; button.colors = colors;
            button.GetComponentInChildren<Text>().color = textColor;
        }

        private static GameplayGlyph Glyph(Transform parent, string kind, Color color, float x, float y, float width, float height)
        {
            var go = new GameObject("Visual." + kind, typeof(RectTransform), typeof(CanvasRenderer), typeof(GameplayGlyph));
            go.transform.SetParent(parent, false);
            var graphic = go.GetComponent<GameplayGlyph>(); graphic.Kind = kind; graphic.color = color; graphic.raycastTarget = false;
            Place(graphic.rectTransform, x, y, width, height);
            return graphic;
        }

        private static void TargetBadge(Text label)
        {
            label.color = Hex(0x19343c);
            var source = label.rectTransform;
            var plate = Panel(label.transform.parent, Hex(0xc5eff8));
            plate.anchorMin = source.anchorMin; plate.anchorMax = source.anchorMax; plate.pivot = source.pivot;
            plate.anchoredPosition = source.anchoredPosition; plate.sizeDelta = source.sizeDelta;
            RoundSurface(plate, Hex(0xc5eff8)); plate.GetComponent<Image>().raycastTarget = false;
            plate.SetSiblingIndex(label.transform.GetSiblingIndex());
        }

        private static void TileBorder(Transform parent, Color color, float thickness = 2)
        {
            var outline = Glyph(parent, "border", color, 0, 0, 1, 1);
            Stretch(outline.rectTransform); outline.Weight = thickness;
        }

        private static void RegionEdges(Transform parent, float size, bool top, bool bottom, bool left, bool right, Color color)
        {
            void Edge(float x, float y, float width, float height)
            {
                var edge = Panel(parent, color); edge.name = "Region.Boundary";
                edge.GetComponent<Image>().raycastTarget = false; Place(edge, x, y, width, height);
            }
            if (top) Edge(0, 0, size, 3);
            if (bottom) Edge(0, size - 3, size, 3);
            if (left) Edge(0, 0, 3, size);
            if (right) Edge(size - 3, 0, 3, size);
        }

        private static void ExpandEdgeHitArea(Button button)
        {
            var rect = button.GetComponent<RectTransform>();
            var size = rect.sizeDelta; var fill = button.image.color;
            var extra = size.x < size.y ? new Vector2(50, 0) : new Vector2(0, 50);
            rect.anchoredPosition += new Vector2(-extra.x * .5f, extra.y * .5f);
            rect.sizeDelta += extra;
            var bar = Panel(rect, fill); bar.name = "Edge.Visual";
            bar.anchorMin = bar.anchorMax = new Vector2(.5f, .5f); bar.pivot = new Vector2(.5f, .5f);
            bar.anchoredPosition = Vector2.zero; bar.sizeDelta = size;
            RoundSurface(bar, fill); bar.GetComponent<Image>().raycastTarget = false;
            button.GetComponent<Image>().color = Color.clear;
            button.targetGraphic = bar.GetComponent<Image>();
        }

        private RectTransform SortVessel(Button button, bool nuts, bool selected, int index)
        {
            var rect = button.GetComponent<RectTransform>();
            BoardTile(button, Color.clear, Color.white);
            var label = button.GetComponentInChildren<Text>(); label.color = Color.white;
            Place(label.rectTransform, 0, 353, 250, 48); label.fontSize = 23;
            label.text = (nuts ? "BOLT " : "TUBE ") + (index + 1) + (selected ? "  *" : "");
            if (nuts)
            {
                var spindle = Panel(rect, Hex(0xa9adb8)); spindle.name = "Bolt.Spindle";
                button.targetGraphic = spindle.GetComponent<Image>();
                spindle.GetComponent<Image>().raycastTarget = false; Place(spindle, 113, 34, 24, 305);
                for (int y = 40; y < 335; y += 13)
                {
                    var thread = Panel(spindle, Hex(0x74788c)); thread.GetComponent<Image>().raycastTarget = false;
                    Place(thread, 0, y - 34, 24, 3);
                }
                if (selected) Glyph(rect, "border", Hex(0xffdf86), 20, 25, 210, 320).Weight = 4;
                return rect;
            }
            var fluid = new GameObject("Tube.FluidMask", typeof(RectTransform), typeof(CanvasRenderer), typeof(GameplayGlyph), typeof(Mask)).GetComponent<RectTransform>();
            fluid.SetParent(rect, false); Place(fluid, 58, 35, 134, 305);
            fluid.GetComponent<GameplayGlyph>().Kind = "tube-fill"; fluid.GetComponent<GameplayGlyph>().raycastTarget = false;
            fluid.GetComponent<Mask>().showMaskGraphic = false;
            var glass = Glyph(rect, "tube-glass", Hex(0xdfd6e9), 58, 35, 134, 305);
            button.targetGraphic = glass;
            if (selected) Glyph(rect, "border", Hex(0xffdf86), 39, 18, 172, 329).Weight = 4;
            return fluid;
        }

        private void HangmanDrawing(int mistakes)
        {
            var color = Hex(0x574164);
            Place(Panel(_root, color), 270, 730, 500, 12);
            Place(Panel(_root, color), 310, 355, 12, 380);
            Place(Panel(_root, color), 310, 355, 370, 12);
            Place(Panel(_root, color), 665, 355, 12, 65);
            if (mistakes >= 1) Glyph(_root, "ring", color, 624, 416, 94, 94).Weight = 6;
            if (mistakes >= 2) Place(Panel(_root, color), 665, 510, 12, 110);
            if (mistakes >= 3) { var arm = Panel(_root, color); Place(arm, 600, 535, 70, 12); arm.localRotation = Quaternion.Euler(0, 0, 25); }
            if (mistakes >= 4) { var arm = Panel(_root, color); Place(arm, 671, 535, 70, 12); arm.localRotation = Quaternion.Euler(0, 0, -25); }
            if (mistakes >= 5) { var leg = Panel(_root, color); Place(leg, 630, 610, 12, 90); leg.localRotation = Quaternion.Euler(0, 0, -28); }
            if (mistakes >= 6) { var leg = Panel(_root, color); Place(leg, 700, 610, 12, 90); leg.localRotation = Quaternion.Euler(0, 0, 28); }
        }
    }
}
