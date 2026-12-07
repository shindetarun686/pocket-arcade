using UnityEngine;
using UnityEngine.UI;

namespace PocketArcade
{
    // Independent, code-native illustrations for menu cards only. These shapes never
    // read/write a model, represent a saved board, or use original APK image pixels.
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class LauncherArtwork : MaskableGraphic
    {
        private string _game;
        private VertexHelper _mesh;
        private static readonly Color Paper = new Color32(248, 251, 252, 255);
        private static readonly Color Dark = new Color32(45, 52, 62, 255);
        private static readonly Color Cyan = new Color32(76, 141, 255, 255);
        private static readonly Color Gold = new Color32(255, 197, 48, 255);
        private static readonly Color Red = new Color32(238, 63, 85, 255);
        private static readonly Color Green = new Color32(62, 204, 115, 255);
        public void SetGame(string id) { _game = id; raycastTarget = false; SetVerticesDirty(); }
        public static Color BackgroundFor(string id)
        {
            switch (id)
            {
                case "111_NUMBERSUMS": return new Color32(62, 108, 214, 255);
                case "152_MATCHINGNUMBERS": return new Color32(32, 150, 128, 255);
                case "59_SUDOKU": return new Color32(86, 96, 210, 255);
                case "49_MEMORY": return new Color32(78, 52, 66, 255);
                case "99_WATERSORT": return new Color32(88, 65, 108, 255);
                case "118_RINGSORT": return new Color32(42, 32, 58, 255);
                case "60_SLIDINGPUZZLE": return new Color32(25, 104, 113, 255);
                case "4_TRIS": return new Color32(102, 70, 159, 255);
                case "44_CONNECT4": return new Color32(29, 97, 174, 255);
                case "117_REVERSI": return new Color32(37, 106, 86, 255);
                case "80_MINESWEEPER": return new Color32(60, 77, 96, 255);
                case "73_2048": return new Color32(141, 72, 45, 255);
                case "57_DOTSBOXES": return new Color32(55, 82, 130, 255);
                case "74_WORDLE": return new Color32(40, 102, 73, 255);
                case "76_HANGMAN": return new Color32(87, 59, 116, 255);
                case "78_SIMON": return new Color32(33, 41, 63, 255);
                case "141_ARROWS": return new Color32(126, 64, 49, 255);
                case "125_AMAZE": return new Color32(24, 114, 152, 255);
                case "154_QUEENS": return new Color32(82, 70, 135, 255);
                // Board-game cards added 2026-11-27 (independent palette; title
                // inks in VideoReview LauncherBannerInk were contrast-checked >= 4.5:1).
                case "66_CHESS2": return new Color32(91, 79, 166, 255);      // #5B4FA6 violet
                case "23_DAMA": return new Color32(224, 90, 71, 255);        // #E05A47 coral
                case "87_BACKGAMMON": return new Color32(43, 111, 74, 255);  // #2B6F4A felt green
                case "70_LUDO": return new Color32(46, 78, 154, 255);        // #2E4E9A royal blue
                case "71_YAZY": return new Color32(242, 169, 59, 255);       // #F2A93B amber
                case "107_DOMINO": return new Color32(23, 118, 126, 255);    // #17767E teal
                case "3_POOL": return new Color32(36, 59, 99, 255);          // #243B63 navy
                case "82_SOCCERSTARS": return new Color32(31, 138, 79, 255);
                case "112_ARCHERY2": return new Color32(102, 166, 199, 255);
                case "75_WORDFINDER": return new Color32(246, 190, 54, 255);
                case "95_WATERMELON": return new Color32(255, 225, 171, 255);
                case "72_FLAPPYDUNK": return new Color32(89, 184, 218, 255);
                case "84_BATTLESHIP": return new Color32(33, 116, 169, 255);
                case "121_SANDFALL": return new Color32(224, 90, 71, 255);
                case "128_ANIMALTOWER": return new Color32(112, 91, 188, 255);
                case "136_SNAKES": return new Color32(46, 174, 103, 255);
                case "145_GUESS_THE_PERSON": return new Color32(80, 129, 178, 255);
                default: return new Color32(53, 105, 117, 255);
            }
        }
        public static Color TitleFor(string id)
        { return Paper; }

        protected override void OnPopulateMesh(VertexHelper helper)
        {
            helper.Clear(); _mesh = helper; Tilt(0, 0, 0);
            if (string.IsNullOrEmpty(_game)) return;
            switch (_game)
            {
                case "SETTINGS": Gear(); break;
                case "111_NUMBERSUMS": case "152_MATCHINGNUMBERS": case "59_SUDOKU":
                case "60_SLIDINGPUZZLE": case "73_2048": NumberBoard(); break;
                case "49_MEMORY": Memory(); break;
                case "4_TRIS": TicTacToe(); break;
                case "44_CONNECT4": Discs(false); break;
                case "117_REVERSI": Discs(true); break;
                case "80_MINESWEEPER": Mines(); break;
                case "99_WATERSORT": Tubes(); break;
                case "118_RINGSORT": Bolts(); break;
                case "57_DOTSBOXES": Dots(); break;
                case "74_WORDLE": WordTiles(); break;
                case "76_HANGMAN": Hangman(); break;
                case "78_SIMON": SoundPads(); break;
                case "141_ARROWS": Pointers(); break;
                case "125_AMAZE": Maze(); break;
                case "154_QUEENS": Pets(); break;
                case "66_CHESS2": Chess(); break;
                case "23_DAMA": Checkers(); break;
                case "87_BACKGAMMON": Backgammon(); break;
                case "70_LUDO": Ludo(); break;
                case "71_YAZY": Yatzy(); break;
                case "107_DOMINO": Dominoes(); break;
                case "3_POOL": Pool(); break;
                case "82_SOCCERSTARS": SoccerPool(); break;
                case "112_ARCHERY2": Archery(); break;
                case "75_WORDFINDER": WordFinderArt(); break;
                case "95_WATERMELON": FruitMergeArt(); break;
                case "72_FLAPPYDUNK": FlappyArt(); break;
                case "84_BATTLESHIP": SeaBattleArt(); break;
                case "121_SANDFALL": SandFallArt(); break;
                case "128_ANIMALTOWER": AnimalStackArt(); break;
                case "136_SNAKES": SnakesArt(); break;
                case "145_GUESS_THE_PERSON": GuessPersonArt(); break;
                default: Rectangles(); break;
            }
            Tilt(0, 0, 0);
        }

        // Optional rigid rotation (degrees, clockwise on screen) about a pivot in
        // card-normalised coordinates. Rotation is applied in pixel space so
        // circles and squares stay true on the non-square card.
        private float _tilt;
        private Vector2 _pivot;
        private void Tilt(float degrees, float pivotX, float pivotY)
        { _tilt = degrees * Mathf.Deg2Rad; _pivot = new Vector2(pivotX, pivotY); }
        private Vector2 Point(float x, float y)
        {
            var r = rectTransform.rect;
            float px = x * r.width, py = y * r.height;
            if (_tilt != 0)
            {
                float ox = _pivot.x * r.width, oy = _pivot.y * r.height, dx = px - ox, dy = py - oy;
                float c = Mathf.Cos(_tilt), s = Mathf.Sin(_tilt);
                px = ox + dx * c - dy * s; py = oy + dx * s + dy * c;
            }
            return new Vector2(r.xMin + px, r.yMax - py);
        }
        private void Polygon(Color color, params Vector2[] points)
        {
            int first = _mesh.currentVertCount;
            foreach (var p in points) _mesh.AddVert(Point(p.x, p.y), color, Vector2.zero);
            for (int index = 1; index < points.Length - 1; index++) _mesh.AddTriangle(first, first + index, first + index + 1);
        }
        private void Box(float x, float y, float w, float h, Color color)
        { Polygon(color, new Vector2(x, y), new Vector2(x + w, y), new Vector2(x + w, y + h), new Vector2(x, y + h)); }
        private void Disk(float cx, float cy, float rx, float ry, Color color)
        {
            int start = _mesh.currentVertCount;
            _mesh.AddVert(Point(cx, cy), color, Vector2.zero);
            const int segments = 28;
            for (int index = 0; index <= segments; index++)
            {
                float a = index * Mathf.PI * 2 / segments;
                _mesh.AddVert(Point(cx + Mathf.Cos(a) * rx, cy + Mathf.Sin(a) * ry), color, Vector2.zero);
                if (index > 0) _mesh.AddTriangle(start, start + index, start + index + 1);
            }
        }
        private void Line(float x1, float y1, float x2, float y2, float thickness, Color color)
        {
            var direction = new Vector2(x2 - x1, y2 - y1).normalized;
            var normal = new Vector2(-direction.y, direction.x) * thickness * .5f;
            Polygon(color, new Vector2(x1, y1) + normal, new Vector2(x2, y2) + normal,
                new Vector2(x2, y2) - normal, new Vector2(x1, y1) - normal);
        }
        private void Ring(float x, float y, float r, Color color, Color center)
        { Disk(x, y, r, r * .78f, color); Disk(x, y, r * .62f, r * .48f, center); }
        private void Arrow(float x, float y, float dx, float dy, Color color)
        {
            Line(x, y, x + dx, y + dy, .028f, color);
            var back = new Vector2(dx, dy).normalized * .07f;
            var side = new Vector2(-back.y, back.x) * .7f;
            Polygon(color, new Vector2(x + dx, y + dy), new Vector2(x + dx, y + dy) - back + side,
                new Vector2(x + dx, y + dy) - back - side);
        }
        private void SoccerPool()
        {
            Box(.08f,.09f,.84f,.82f,new Color32(35,160,87,255)); Line(.5f,.1f,.5f,.9f,.012f,Paper);
            Box(.34f,.075f,.32f,.035f,Paper); Box(.34f,.89f,.32f,.035f,Paper);
            Disk(.50f,.51f,.065f,.05f,Paper); Disk(.50f,.51f,.028f,.022f,Dark);
            Disk(.27f,.70f,.065f,.05f,Gold); Disk(.73f,.30f,.065f,.05f,Red);
        }
        private void Archery()
        {
            Disk(.55f,.50f,.31f,.24f,Paper); Disk(.55f,.50f,.24f,.185f,Cyan); Disk(.55f,.50f,.16f,.125f,Red); Disk(.55f,.50f,.075f,.058f,Gold);
            Line(.12f,.79f,.64f,.40f,.024f,Dark); Arrow(.12f,.79f,.52f,-.39f,Paper);
        }
        private void WordFinderArt()
        {
            for(int i=0;i<4;i++) { Box(.16f+i*.17f,.34f,.14f,.13f,Paper); Box(.33f,.18f+i*.13f,.14f,.11f,i%2==0?Green:Paper); }
            Line(.23f,.67f,.78f,.67f,.018f,Dark); Disk(.23f,.67f,.06f,.046f,Paper); Disk(.50f,.67f,.06f,.046f,Paper); Disk(.78f,.67f,.06f,.046f,Paper);
        }
        private void FruitMergeArt()
        {
            Box(.13f,.28f,.74f,.59f,new Color32(228,169,94,255));
            Color[] c={Red,Gold,Green,Cyan,new Color32(151,94,183,255)};
            for(int i=0;i<8;i++){float r=.065f+(i%3)*.012f;Disk(.24f+(i%4)*.17f,.72f-(i/4)*.17f,r,r*.8f,c[i%c.Length]);}
        }
        private void FlappyArt()
        {
            Disk(.25f,.43f,.12f,.095f,Gold); Box(.16f,.35f,.04f,.18f,Paper); Box(.30f,.35f,.04f,.18f,Paper);
            Ring(.72f,.55f,.17f,Red,BackgroundFor(_game)); Line(.72f,.68f,.72f,.88f,.025f,Red); Arrow(.29f,.48f,.28f,.03f,Paper);
        }
        private void Gear()
        {
            for (int index = 0; index < 8; index++)
            {
                float a = index * Mathf.PI / 4;
                Line(.5f + .29f * Mathf.Cos(a), .5f + .29f * Mathf.Sin(a),
                    .5f + .46f * Mathf.Cos(a), .5f + .46f * Mathf.Sin(a), .10f, Paper);
            }
            Disk(.5f, .5f, .34f, .34f, Paper);
            Disk(.5f, .5f, .23f, .23f, LauncherTheme.Background);
            Disk(.5f, .5f, .10f, .10f, Paper);
        }
        private void NumberBoard()
        {
            int size = _game == "59_SUDOKU" || _game == "60_SLIDINGPUZZLE" ? 4 : 3;
            Box(.05f, .285f, .90f, .65f, new Color32(193, 218, 225, 255));
            for (int row = 0; row < size; row++)
            for (int col = 0; col < size; col++)
            {
                Color fill = Paper;
                if (_game == "73_2048") fill = (row + col) % 2 == 0 ? new Color32(255, 220, 151, 255) : new Color32(246, 176, 113, 255);
                else if (_game == "59_SUDOKU" && (row / 2 + col / 2) % 2 == 0) fill = new Color32(201, 242, 250, 255);
                else if (_game == "152_MATCHINGNUMBERS" && (row == col || row + col == 2)) fill = new Color32(153, 231, 249, 255);
                else if (_game == "60_SLIDINGPUZZLE") fill = new Color32(227, 245, 229, 255);
                if (_game == "60_SLIDINGPUZZLE" && row == size - 1 && col == size - 1) fill = BackgroundFor(_game);
                Box(.07f + col * .86f / size, .30f + row * .62f / size, .86f / size - .01f, .62f / size - .01f, fill);
            }
            if (_game == "111_NUMBERSUMS") Ring(.20f, .40f, .11f, Dark, Paper);
            if (_game == "152_MATCHINGNUMBERS") Line(.20f, .40f, .78f, .81f, .025f, Cyan);
        }
        private void Memory()
        {
            for (int row = 0; row < 3; row++)
            for (int col = 0; col < 3; col++)
            {
                float x = .07f + col * .30f, y = .30f + row * .21f;
                Box(x + .014f, y + .014f, .25f, .18f, new Color32(52, 34, 47, 255));
                Box(x, y, .25f, .18f, Paper);
                Box(x + .02f, y + .016f, .21f, .148f, row == 0 && col == 1 ? Green : Gold);
                if (row == 0 && col == 1)
                { Disk(x + .125f, y + .09f, .06f, .048f, Dark); Disk(x + .125f, y + .09f, .025f, .020f, Gold); }
            }
        }
        private void TicTacToe()
        {
            for (int i = 1; i < 3; i++)
            { Line(.10f + i * .27f, .29f, .10f + i * .27f, .91f, .018f, Paper); Line(.10f, .29f + i * .207f, .91f, .29f + i * .207f, .018f, Paper); }
            for (int i = 0; i < 3; i++)
            {
                float x = .23f + i * .27f, y = .39f + i * .207f;
                Line(x - .065f, y - .06f, x + .065f, y + .06f, .034f, Gold);
                Line(x - .065f, y + .06f, x + .065f, y - .06f, .034f, Gold);
            }
            Ring(.77f, .39f, .085f, Paper, BackgroundFor(_game));
            Ring(.23f, .80f, .085f, Paper, BackgroundFor(_game));
        }
        private void Discs(bool reversi)
        {
            Box(.055f, .28f, .89f, .65f, reversi ? new Color32(25, 77, 64, 255) : new Color32(33, 69, 131, 255));
            for (int row = 0; row < 5; row++)
            for (int col = 0; col < 5; col++)
            {
                Color c = reversi ? ((row + col) % 3 == 0 ? Paper : Dark) : row < 2 ? BackgroundFor(_game) : (row + col) % 2 == 0 ? Gold : Red;
                Disk(.15f + col * .175f, .36f + row * .125f, .065f, .051f, c);
            }
        }
        private void Mines()
        {
            for (int row = 0; row < 5; row++)
            for (int col = 0; col < 5; col++)
                Box(.065f + col * .176f, .30f + row * .124f, .16f, .11f,
                    (row + col) % 3 == 0 ? new Color32(147, 181, 204, 255) : Paper);
            Disk(.50f, .61f, .075f, .058f, Dark);
            Line(.50f, .51f, .50f, .71f, .025f, Dark); Line(.38f, .61f, .62f, .61f, .025f, Dark);
            Line(.77f, .39f, .77f, .53f, .018f, Dark);
            Polygon(Red, new Vector2(.77f, .39f), new Vector2(.64f, .43f), new Vector2(.77f, .47f));
        }
        private void Tubes()
        {
            Color[] colors = { Cyan, Red, Gold, Green };
            for (int tube = 0; tube < 3; tube++)
            {
                float x = .095f + tube * .30f;
                Disk(x + .105f, .82f, .105f, .082f, new Color32(222, 211, 237, 255));
                Box(x, .33f, .21f, .49f, new Color32(222, 211, 237, 255));
                Disk(x + .105f, .82f, .081f, .062f, colors[tube]);
                Box(x + .025f, .35f, .16f, .47f, BackgroundFor(_game));
                for (int layer = 0; layer < 3; layer++) Box(x + .025f, .49f + layer * .11f, .16f, .11f, colors[(tube + layer) % colors.Length]);
                Box(x - .012f, .32f, .234f, .024f, new Color32(239, 228, 249, 255));
            }
            Disk(.48f, .27f, .024f, .019f, Gold);
        }
        private void Bolts()
        {
            Color[] colors = { Green, Gold, Red, Cyan };
            for (int bolt = 0; bolt < 3; bolt++)
            {
                float x = .19f + bolt * .31f;
                Disk(x, .88f, .14f, .038f, new Color32(198, 210, 222, 255));
                Box(x - .04f, .34f, .08f, .53f, new Color32(208, 219, 227, 255));
                for (int ridge = 0; ridge < 8; ridge++) Line(x - .04f, .37f + ridge * .06f, x + .04f, .36f + ridge * .06f, .012f, new Color32(143, 163, 182, 255));
                for (int layer = 0; layer < 3; layer++)
                {
                    float y = .79f - layer * .14f;
                    Color c = colors[(bolt + layer) % colors.Length];
                    Polygon(c, new Vector2(x - .13f, y - .035f), new Vector2(x, y - .095f), new Vector2(x + .13f, y - .035f),
                        new Vector2(x + .13f, y + .045f), new Vector2(x, y + .09f), new Vector2(x - .13f, y + .045f));
                    Line(x - .12f, y - .03f, x, y + .025f, .016f, new Color(c.r * .72f, c.g * .72f, c.b * .72f));
                    Disk(x, y - .035f, .048f, .023f, Dark);
                    Disk(x, y - .035f, .027f, .012f, new Color32(175, 193, 209, 255));
                }
            }
        }
        private void Dots()
        {
            Box(.13f, .32f, .24f, .18f, Cyan); Box(.39f, .52f, .24f, .18f, Red); Box(.65f, .72f, .24f, .18f, Gold);
            for (int row = 0; row < 4; row++)
            for (int col = 0; col < 4; col++)
            {
                float x = .13f + col * .255f, y = .32f + row * .19f;
                if (col < 3) Line(x, y, x + .255f, y, .012f, Paper);
                if (row < 3) Line(x, y, x, y + .19f, .012f, Paper);
                Disk(x, y, .024f, .019f, Paper);
            }
        }
        private void WordTiles()
        {
            for (int row = 0; row < 5; row++)
            for (int col = 0; col < 5; col++)
            {
                Color c = row == 4 ? Green : col == row || col == 4 - row ? Gold : new Color32(127, 149, 142, 255);
                Box(.07f + col * .176f, .30f + row * .123f, .15f, .105f, c);
                // Simple carved strokes imply letter tiles without font-dependent icons.
                Line(.11f + col * .176f, .327f + row * .123f, .11f + col * .176f, .378f + row * .123f, .012f, Paper);
                Line(.11f + col * .176f, .327f + row * .123f, .175f + col * .176f, .327f + row * .123f, .012f, Paper);
            }
        }
        private void Hangman()
        {
            Line(.14f, .86f, .76f, .86f, .028f, Paper); Line(.26f, .86f, .26f, .31f, .028f, Paper);
            Line(.26f, .31f, .69f, .31f, .028f, Paper); Line(.69f, .31f, .69f, .40f, .020f, Paper);
            Ring(.69f, .46f, .075f, Gold, BackgroundFor(_game));
            Line(.69f, .52f, .69f, .68f, .024f, Gold);
            Line(.69f, .56f, .55f, .62f, .024f, Gold); Line(.69f, .56f, .82f, .62f, .024f, Gold);
            Line(.69f, .68f, .59f, .78f, .024f, Gold); Line(.69f, .68f, .79f, .78f, .024f, Gold);
        }
        private void SoundPads()
        {
            Box(.08f, .31f, .39f, .27f, Green); Box(.53f, .31f, .39f, .27f, Red);
            Box(.08f, .63f, .39f, .27f, Gold); Box(.53f, .63f, .39f, .27f, Cyan);
            Disk(.50f, .60f, .14f, .11f, BackgroundFor(_game));
            Disk(.50f, .60f, .055f, .043f, Paper);
        }
        private void Pointers()
        {
            for (int row = 0; row < 4; row++)
            {
                float y = .35f + row * .15f;
                Arrow(.16f, y, .58f, 0, row % 2 == 0 ? Gold : Paper);
            }
            Arrow(.85f, .84f, 0, -.50f, Cyan);
        }
        private void Maze()
        {
            Box(.07f, .28f, .86f, .65f, Paper);
            for (int index = 0; index < 4; index++)
                Box(.19f + index * .17f, index % 2 == 0 ? .39f : .29f, .055f, .48f, BackgroundFor(_game));
            Line(.12f, .34f, .12f, .87f, .055f, Gold);
            Line(.12f, .87f, .34f, .87f, .055f, Gold); Line(.34f, .87f, .34f, .34f, .055f, Gold);
            Line(.34f, .34f, .51f, .34f, .055f, Gold); Line(.51f, .34f, .51f, .87f, .055f, Gold);
            Disk(.51f, .87f, .05f, .039f, Red);
        }
        private void Pets()
        {
            Color[] colors = { new Color32(188, 176, 240, 255), new Color32(249, 193, 133, 255), new Color32(154, 221, 205, 255), new Color32(245, 171, 192, 255) };
            for (int row = 0; row < 4; row++)
            for (int col = 0; col < 4; col++) Box(.07f + col * .218f, .30f + row * .157f, .21f, .15f, colors[(row / 2 * 2 + col / 2) % 4]);
            for (int i = 0; i < 3; i++)
            {
                float x = .18f + (i == 1 ? .65f : i == 2 ? .22f : 0), y = .39f + i * .22f;
                Disk(x, y, .068f, .05f, Dark);
                Polygon(Dark, new Vector2(x - .06f, y), new Vector2(x - .06f, y - .075f), new Vector2(x, y - .04f));
                Polygon(Dark, new Vector2(x + .06f, y), new Vector2(x + .06f, y - .075f), new Vector2(x, y - .04f));
                Disk(x - .025f, y, .009f, .007f, Paper); Disk(x + .025f, y, .009f, .007f, Paper);
            }
        }
        // ---- Board-game cards (2026-11-27) ----------------------------------
        // Flat, ink-outlined, independently drawn illustrations. Art keeps clear
        // of the top ~28 % of the card, where the banner title and underline sit.
        private static readonly Color Ink = new Color32(34, 39, 43, 255);
        private static readonly Color DropShadow = new Color(0, 0, 0, .22f);
        private const float Stroke = .012f;
        private float Aspect { get { var r = rectTransform.rect; return r.height > 1 ? r.width / r.height : .78f; } }
        private static Color Mix(Color a, Color b, float t) { return Color.Lerp(a, b, t); }

        private void Circle(float cx, float cy, float r, Color color) { Disk(cx, cy, r, r * Aspect, color); }
        private void InkCircle(float cx, float cy, float r, Color fill)
        { Circle(cx, cy, r + Stroke, Ink); Circle(cx, cy, r, fill); }
        private void RoundBox(float x, float y, float w, float h, float radius, Color color)
        {
            float ry = radius * Aspect;
            Box(x + radius, y, w - 2 * radius, h, color);
            Box(x, y + ry, w, h - 2 * ry, color);
            if (radius <= 0) return;
            Circle(x + radius, y + ry, radius, color); Circle(x + w - radius, y + ry, radius, color);
            Circle(x + radius, y + h - ry, radius, color); Circle(x + w - radius, y + h - ry, radius, color);
        }
        private void InkBox(float x, float y, float w, float h, float radius, Color fill)
        {
            float k = Aspect;
            RoundBox(x - Stroke, y - Stroke * k, w + 2 * Stroke, h + 2 * Stroke * k, radius + Stroke, Ink);
            RoundBox(x, y, w, h, radius, fill);
        }
        private void InkPolygon(Color fill, params Vector2[] points)
        { Polygon(Ink, Inflate(points, Stroke)); Polygon(fill, points); }
        // Offsets a convex polygon outward by `amount` (fraction of card width),
        // measured in pixels so the outline has an even weight on every edge.
        private Vector2[] Inflate(Vector2[] points, float amount)
        {
            var r = rectTransform.rect; float w = Mathf.Max(1, r.width), h = Mathf.Max(1, r.height);
            int n = points.Length; var pixels = new Vector2[n]; var result = new Vector2[n];
            Vector2 centre = Vector2.zero;
            for (int i = 0; i < n; i++) { pixels[i] = new Vector2(points[i].x * w, points[i].y * h); centre += pixels[i]; }
            centre = centre * (1f / n);
            for (int i = 0; i < n; i++)
            {
                Vector2 prev = pixels[(i + n - 1) % n], here = pixels[i], next = pixels[(i + 1) % n];
                Vector2 a = Outward(prev, here, centre), b = Outward(here, next, centre);
                Vector2 bisector = (a + b).normalized;
                float cos = Mathf.Max(.35f, Vector2.Dot(bisector, a));
                Vector2 moved = here + bisector * (amount * w / cos);
                result[i] = new Vector2(moved.x / w, moved.y / h);
            }
            return result;
        }
        private static Vector2 Outward(Vector2 from, Vector2 to, Vector2 centre)
        {
            Vector2 edge = (to - from).normalized, normal = new Vector2(edge.y, -edge.x);
            if (Vector2.Dot(normal, (from + to) * .5f - centre) < 0) normal = -normal;
            return normal;
        }
        // Tapered bar between two points; widths are fractions of card width.
        private Vector2[] Taper(float x1, float y1, float w1, float x2, float y2, float w2)
        {
            var r = rectTransform.rect; float k = Aspect;
            var dir = new Vector2((x2 - x1) * Mathf.Max(1, r.width), (y2 - y1) * Mathf.Max(1, r.height)).normalized;
            var n = new Vector2(-dir.y, dir.x);
            return new[] { new Vector2(x1 + n.x * w1 * .5f, y1 + n.y * w1 * .5f * k), new Vector2(x2 + n.x * w2 * .5f, y2 + n.y * w2 * .5f * k),
                new Vector2(x2 - n.x * w2 * .5f, y2 - n.y * w2 * .5f * k), new Vector2(x1 - n.x * w1 * .5f, y1 - n.y * w1 * .5f * k) };
        }
        // Upright-piece frame: u across and v up from the base, one unit = s of card width.
        private Vector2 Local(float cx, float by, float s, float u, float v) { return new Vector2(cx + u * s, by - v * s * Aspect); }
        private Vector2[] Trapezoid(float cx, float by, float s, float v0, float half0, float v1, float half1)
        {
            return new[] { Local(cx, by, s, -half0, v0), Local(cx, by, s, half0, v0), Local(cx, by, s, half1, v1), Local(cx, by, s, -half1, v1) };
        }
        private void Ground(float cx, float by, float halfWidth) { Disk(cx + .01f, by + .004f, halfWidth, halfWidth * .30f * Aspect, DropShadow); }

        private void Pips(float cx, float cy, float size, int face, Color pip)
        {
            float d = size * .27f, r = size * .085f, k = Aspect;
            bool corners = face >= 2, diagonal = face >= 4, centre = face % 2 == 1;
            if (centre) Circle(cx, cy, r, pip);
            if (corners) { Circle(cx - d, cy - d * k, r, pip); Circle(cx + d, cy + d * k, r, pip); }
            if (diagonal) { Circle(cx + d, cy - d * k, r, pip); Circle(cx - d, cy + d * k, r, pip); }
            if (face == 6) { Circle(cx - d, cy, r, pip); Circle(cx + d, cy, r, pip); }
        }
        private void Die(float cx, float cy, float size, float degrees, int face, Color body, Color pip)
        {
            float k = Aspect, half = size * .5f, radius = size * .2f, depth = size * .09f;
            Tilt(degrees, cx, cy);
            RoundBox(cx - half + .012f, cy - half * k + depth + .012f, size, size * k, radius, DropShadow);
            InkBox(cx - half, cy - half * k + depth, size, size * k, radius, Mix(body, Ink, .28f));
            InkBox(cx - half, cy - half * k, size, size * k, radius, body);
            RoundBox(cx - half + size * .07f, cy - half * k + size * .05f * k, size * .86f, size * .16f * k, size * .08f, Mix(body, Color.white, .35f));
            Pips(cx, cy, size, face, pip);
            Tilt(0, 0, 0);
        }
        private void Crown(float cx, float cy, float size, Color fill)
        {
            float k = Aspect;
            var band = new[] { new Vector2(cx - size * .5f, cy), new Vector2(cx + size * .5f, cy),
                new Vector2(cx + size * .5f, cy + size * .28f * k), new Vector2(cx - size * .5f, cy + size * .28f * k) };
            var spikes = new Vector2[3][];
            for (int i = 0; i < 3; i++)
            {
                float x = cx + (i - 1) * size * .36f, tip = i == 1 ? .62f : .50f;
                spikes[i] = new[] { new Vector2(x - size * .19f, cy + .001f), new Vector2(x + size * .19f, cy + .001f), new Vector2(x, cy - size * tip * k) };
            }
            Polygon(Ink, Inflate(band, Stroke * .8f));
            foreach (var spike in spikes) Polygon(Ink, Inflate(spike, Stroke * .8f));
            foreach (var spike in spikes) Polygon(fill, spike);
            Polygon(fill, band);
            for (int i = 0; i < 3; i++) Circle(cx + (i - 1) * size * .36f, cy - size * (i == 1 ? .62f : .50f) * k, size * .07f, fill);
        }

        private void ChessPiece(int kind, float cx, float by, float s, bool white)
        {
            Color fill = white ? Paper : (Color)new Color32(62, 66, 82, 255);
            Color shade = white ? (Color)new Color32(205, 211, 228, 255) : (Color)new Color32(44, 47, 60, 255);
            Ground(cx, by, s * .62f);
            if (kind == 0)
            {
                InkPolygon(fill, Trapezoid(cx, by, s, 0, .42f, .22f, .42f));
                InkPolygon(fill, Trapezoid(cx, by, s, .22f, .27f, .80f, .13f));
                Polygon(shade, Trapezoid(cx + .10f * s, by, s, .24f, .07f, .78f, .03f));
                InkPolygon(fill, Trapezoid(cx, by, s, .80f, .26f, .93f, .26f));
                var head = Local(cx, by, s, 0, 1.17f);
                InkCircle(head.x, head.y, .25f * s, fill);
                Circle(head.x + .08f * s, head.y + .04f * s * Aspect, .12f * s, shade);
                Circle(head.x - .03f * s, head.y - .02f * s * Aspect, .17f * s, fill);
                return;
            }
            InkPolygon(fill, Trapezoid(cx, by, s, 0, .52f, .22f, .52f));
            InkPolygon(fill, Trapezoid(cx, by, s, .22f, .40f, .35f, .40f));
            InkPolygon(fill, Trapezoid(cx, by, s, .35f, .31f, 1.22f, .17f));
            Polygon(shade, Trapezoid(cx + .17f * s, by, s, .37f, .10f, 1.20f, .03f));
            InkPolygon(fill, Trapezoid(cx, by, s, 1.22f, .32f, 1.36f, .32f));
            if (kind == 1)
            {
                InkPolygon(fill, Trapezoid(cx, by, s, 1.36f, .21f, 1.72f, .33f));
                var upright = Trapezoid(cx, by, s, 1.71f, .075f, 2.16f, .075f);
                var bar = Trapezoid(cx, by, s, 1.86f, .20f, 1.99f, .20f);
                Polygon(Ink, Inflate(upright, Stroke)); Polygon(Ink, Inflate(bar, Stroke));
                Polygon(fill, upright); Polygon(fill, bar);
            }
            else if (kind == 2)
            {
                var top = Local(cx, by, s, 0, 1.36f);
                Crown(top.x, top.y - .24f * s * Aspect, .78f * s, fill);
            }
            else
            {
                InkPolygon(fill, Trapezoid(cx, by, s, 1.36f, .30f, 1.70f, .34f));
                for (int i = -1; i <= 1; i++)
                {
                    float u = i * .25f;
                    InkPolygon(fill, Local(cx, by, s, u - .085f, 1.69f), Local(cx, by, s, u + .085f, 1.69f),
                        Local(cx, by, s, u + .085f, 1.88f), Local(cx, by, s, u - .085f, 1.88f));
                }
            }
        }
        private void Chess()
        {
            float k = Aspect, square = .28f, x0 = -.08f, y0 = .43f;
            Tilt(-9, .5f, .78f);
            InkBox(x0, y0, square * 5, square * k * 4, .02f, new Color32(236, 240, 248, 255));
            for (int row = 0; row < 4; row++)
            for (int col = 0; col < 5; col++)
                if ((row + col) % 2 == 1) Box(x0 + col * square, y0 + row * square * k, square, square * k, new Color32(141, 152, 204, 255));
            Tilt(0, 0, 0);
            ChessPiece(2, .78f, .84f, .22f, false);
            ChessPiece(0, .11f, 1.0f, .19f, false);
            ChessPiece(1, .43f, .97f, .29f, true);
        }

        private void CheckerPiece(float cx, float cy, float r, Color fill, bool king)
        {
            float lift = r * .32f * Aspect;
            Color rim = Mix(fill, Ink, .35f);
            Circle(cx + .01f, cy + lift + .01f, r + Stroke, DropShadow);
            InkCircle(cx, cy + lift, r, rim);
            if (king) { InkCircle(cx, cy, r, rim); cy -= lift; }
            InkCircle(cx, cy, r, fill);
            Circle(cx, cy, r * .72f, rim);
            Circle(cx, cy, r * .60f, fill);
            if (king) Crown(cx, cy + r * .26f * Aspect, r * .92f, Gold);
        }
        private void Checkers()
        {
            float k = Aspect, square = .19f, x0 = -.08f, y0 = .37f;
            Color red = new Color32(232, 64, 72, 255), black = new Color32(52, 56, 66, 255);
            Tilt(10, .5f, .75f);
            InkBox(x0, y0, square * 7, square * k * 6, .02f, new Color32(250, 232, 200, 255));
            for (int row = 0; row < 6; row++)
            for (int col = 0; col < 7; col++)
                if ((row + col) % 2 == 1) Box(x0 + col * square, y0 + row * square * k, square, square * k, new Color32(150, 92, 62, 255));
            for (int row = 0; row < 6; row++)
            for (int col = 0; col < 7; col++)
            {
                if ((row + col) % 2 == 0 || row == 2 || (row == 3 && col >= 3) || (row == 1 && col == 2) || (row == 4 && col == 4)) continue;
                CheckerPiece(x0 + (col + .5f) * square, y0 + (row + .5f) * square * k, square * .37f, row < 2 ? black : red, false);
            }
            Tilt(0, 0, 0);
            CheckerPiece(.68f, .80f, .15f, red, true);
        }

        private void Backgammon()
        {
            float k = Aspect, top = .38f, height = .70f, rail = .06f * k;
            Color felt = new Color32(247, 232, 201, 255), wood = new Color32(150, 94, 58, 255);
            Color[] points = { new Color32(226, 86, 72, 255), new Color32(52, 64, 84, 255) };
            Color light = Paper, dark = new Color32(58, 62, 74, 255);
            Tilt(-7, .5f, .72f);
            InkBox(-.04f, top, 1.16f, height, .03f, wood);
            float feltTop = top + rail, feltBottom = top + height - rail;
            Box(.02f, feltTop, .45f, feltBottom - feltTop, felt);
            Box(.53f, feltTop, .55f, feltBottom - feltTop, felt);
            for (int i = 0; i < 7; i++)
            {
                float x = i < 3 ? .02f + i * .15f : .53f + (i - 3) * .15f;
                Polygon(points[i % 2], new Vector2(x, feltTop), new Vector2(x + .15f, feltTop), new Vector2(x + .075f, feltTop + .25f));
                Polygon(points[(i + 1) % 2], new Vector2(x, feltBottom), new Vector2(x + .075f, feltBottom - .25f), new Vector2(x + .15f, feltBottom));
            }
            float r = .062f;
            int[] topStacks = { 3, 0, 0, 2, 0, 0, 1 }, bottomStacks = { 0, 2, 0, 0, 0, 4, 0 };
            for (int i = 0; i < 7; i++)
            {
                float x = (i < 3 ? .02f + i * .15f : .53f + (i - 3) * .15f) + .075f;
                for (int j = 0; j < topStacks[i]; j++) CheckerStone(x, feltTop + r * k * (1 + 2 * j), r, i == 0 || i == 6 ? light : dark);
                for (int j = 0; j < bottomStacks[i]; j++) CheckerStone(x, feltBottom - r * k * (1 + 2 * j), r, i == 5 ? light : dark);
            }
            Tilt(0, 0, 0);
            Die(.38f, .84f, .23f, -16, 5, Paper, Ink);
            Die(.70f, .90f, .23f, 14, 3, Paper, Ink);
        }
        private void CheckerStone(float cx, float cy, float r, Color fill)
        {
            InkCircle(cx, cy, r, fill);
            Circle(cx, cy, r * .62f, Mix(fill, Ink, .18f));
            Circle(cx, cy, r * .50f, fill);
        }

        private void LudoPawn(float cx, float by, float s, Color fill)
        {
            Color shade = Mix(fill, Ink, .25f);
            Ground(cx, by, s * .55f);
            InkPolygon(fill, Trapezoid(cx, by, s, 0, .46f, .20f, .46f));
            InkPolygon(fill, Trapezoid(cx, by, s, .20f, .33f, .98f, .12f));
            Polygon(shade, Trapezoid(cx + .14f * s, by, s, .22f, .08f, .94f, .02f));
            var head = Local(cx, by, s, 0, 1.20f);
            InkCircle(head.x, head.y, .29f * s, fill);
            Circle(head.x - .09f * s, head.y - .09f * s * Aspect, .09f * s, Mix(fill, Color.white, .55f));
        }
        private void Ludo()
        {
            float k = Aspect, size = 1.04f, cx = .54f, cy = .82f, x0 = cx - size * .5f, y0 = cy - size * k * .5f, c = size / 15f;
            Color red = new Color32(236, 72, 80, 255), green = new Color32(46, 190, 108, 255);
            Color yellow = new Color32(255, 196, 44, 255), blue = new Color32(58, 160, 245, 255), line = new Color32(208, 216, 228, 255);
            Tilt(-8, .5f, .78f);
            InkBox(x0, y0, size, size * k, .02f, Paper);
            for (int i = 1; i < 15; i++)
            {
                Line(x0 + i * c, y0, x0 + i * c, y0 + size * k, .004f, line);
                Line(x0, y0 + i * c * k, x0 + size, y0 + i * c * k, .004f, line);
            }
            Color[] homes = { red, green, yellow, blue };
            int[] homeCol = { 0, 9, 9, 0 }, homeRow = { 0, 0, 9, 9 };
            for (int h = 0; h < 4; h++)
            {
                float hx = x0 + homeCol[h] * c, hy = y0 + homeRow[h] * c * k;
                Box(hx, hy, 6 * c, 6 * c * k, homes[h]);
                RoundBox(hx + c, hy + c * k, 4 * c, 4 * c * k, c * .5f, Paper);
                for (int t = 0; t < 4; t++) InkCircle(hx + (t % 2 == 0 ? 2 : 4) * c, hy + (t < 2 ? 2 : 4) * c * k, c * .55f, homes[h]);
            }
            float inset = .003f;
            for (int i = 1; i <= 5; i++)
            {
                Box(x0 + 7 * c + inset, y0 + i * c * k + inset * k, c - 2 * inset, (c - 2 * inset) * k, green);
                Box(x0 + (14 - i) * c + inset, y0 + 7 * c * k + inset * k, c - 2 * inset, (c - 2 * inset) * k, yellow);
                Box(x0 + 7 * c + inset, y0 + (14 - i) * c * k + inset * k, c - 2 * inset, (c - 2 * inset) * k, blue);
                Box(x0 + i * c + inset, y0 + 7 * c * k + inset * k, c - 2 * inset, (c - 2 * inset) * k, red);
            }
            Box(x0 + 8 * c + inset, y0 + c * k + inset * k, c - 2 * inset, (c - 2 * inset) * k, green);
            Box(x0 + 13 * c + inset, y0 + 8 * c * k + inset * k, c - 2 * inset, (c - 2 * inset) * k, yellow);
            Box(x0 + 6 * c + inset, y0 + 13 * c * k + inset * k, c - 2 * inset, (c - 2 * inset) * k, blue);
            Box(x0 + c + inset, y0 + 6 * c * k + inset * k, c - 2 * inset, (c - 2 * inset) * k, red);
            Vector2 a = new Vector2(x0 + 6 * c, y0 + 6 * c * k), b = new Vector2(x0 + 9 * c, y0 + 6 * c * k);
            Vector2 d = new Vector2(x0 + 6 * c, y0 + 9 * c * k), e = new Vector2(x0 + 9 * c, y0 + 9 * c * k), mid = new Vector2(cx, cy);
            Polygon(green, a, b, mid); Polygon(yellow, b, e, mid); Polygon(blue, e, d, mid); Polygon(red, d, a, mid);
            Tilt(0, 0, 0);
            LudoPawn(.27f, .95f, .19f, red);
            LudoPawn(.80f, .86f, .16f, yellow);
        }

        private void Yatzy()
        {
            Color red = new Color32(232, 64, 72, 255);
            Die(.25f, .51f, .23f, -14, 3, Paper, Ink);
            Die(.73f, .47f, .23f, 12, 5, Paper, Ink);
            Die(.20f, .84f, .24f, 10, 2, Paper, Ink);
            Die(.86f, .87f, .23f, -18, 4, Paper, Ink);
            Die(.55f, .74f, .29f, -6, 6, red, Paper);
        }

        private void Domino(float cx, float cy, float w, float degrees, int upper, int lower)
        {
            float k = Aspect, h = w * 2 * k, radius = w * .16f, depth = w * .08f;
            Color ivory = new Color32(253, 249, 240, 255);
            Tilt(degrees, cx, cy);
            RoundBox(cx - w * .5f + .012f, cy - h * .5f + depth + .014f, w, h, radius, DropShadow);
            InkBox(cx - w * .5f, cy - h * .5f + depth, w, h, radius, new Color32(212, 203, 186, 255));
            InkBox(cx - w * .5f, cy - h * .5f, w, h, radius, ivory);
            Line(cx - w * .36f, cy, cx + w * .36f, cy, .012f, Ink);
            Circle(cx, cy, w * .06f, Gold);
            Pips(cx, cy - h * .25f, w, upper, Ink);
            Pips(cx, cy + h * .25f, w, lower, Ink);
            Tilt(0, 0, 0);
        }
        private void Dominoes()
        {
            Domino(.25f, .66f, .25f, -20, 6, 3);
            Domino(.51f, .61f, .25f, 0, 5, 5);
            Domino(.77f, .66f, .25f, 20, 2, 4);
            Domino(.50f, .93f, .24f, -84, 1, 6);
        }

        private void PoolBall(float cx, float cy, float r, Color fill)
        {
            float k = Aspect;
            Circle(cx + .012f, cy + .012f, r + Stroke, DropShadow);
            InkCircle(cx, cy, r, fill);
            if (fill != Paper) Circle(cx, cy - r * .08f * k, r * .44f, Paper);
            Circle(cx - r * .42f, cy - r * .45f * k, r * .17f, new Color(1, 1, 1, .75f));
        }
        private void Pool()
        {
            float k = Aspect, rail = .075f, left = .02f, top = .36f;
            Color wood = new Color32(132, 76, 44, 255), cushion = new Color32(24, 122, 66, 255), felt = new Color32(46, 172, 94, 255);
            Tilt(-12, .5f, .72f);
            InkBox(left, top, 1.30f, .92f, .05f, wood);
            float fx = left + rail, fy = top + rail * k;
            Box(fx, fy, 1.30f - 2 * rail, .92f - 2 * rail * k, cushion);
            Box(fx + .02f, fy + .02f * k, 1.30f - 2 * rail - .02f, .92f - 2 * rail * k - .02f * k, felt);
            foreach (float x in new[] { .36f, .60f, .84f }) Polygon(Paper, new Vector2(x, top + rail * k * .5f - .012f * k), new Vector2(x + .012f, top + rail * k * .5f),
                new Vector2(x, top + rail * k * .5f + .012f * k), new Vector2(x - .012f, top + rail * k * .5f));
            foreach (float y in new[] { .62f, .84f }) Polygon(Paper, new Vector2(left + rail * .5f, y - .012f * k), new Vector2(left + rail * .5f + .012f, y),
                new Vector2(left + rail * .5f, y + .012f * k), new Vector2(left + rail * .5f - .012f, y));
            InkCircle(fx + .004f, fy + .004f * k, .058f, new Color32(16, 18, 22, 255));
            InkCircle(.72f, top + rail * k * .55f, .052f, new Color32(16, 18, 22, 255));
            float r = .066f, gap = .004f;
            Color[] colors = { new Color32(255, 200, 44, 255), new Color32(52, 120, 232, 255), new Color32(232, 64, 72, 255),
                new Color32(140, 82, 200, 255), new Color32(30, 32, 38, 255), new Color32(255, 132, 40, 255) };
            int index = 0;
            for (int row = 0; row < 3; row++)
            for (int j = 0; j <= row; j++)
                PoolBall(.56f + row * (2 * r + gap) * .866f, .79f + (j - row * .5f) * (2 * r + gap) * k, r, colors[index++]);
            PoolBall(.31f, .67f, r, Paper);
            var shaft = Taper(.25f, .73f, .020f, -.18f, 1.18f, .050f);
            Polygon(Ink, Inflate(shaft, Stroke));
            Polygon(new Color32(240, 204, 140, 255), shaft);
            Polygon(new Color32(122, 62, 36, 255), Taper(.02f, .97f, .036f, -.18f, 1.18f, .050f));
            Polygon(Paper, Taper(.25f, .73f, .020f, .225f, .756f, .022f));
            Polygon(new Color32(70, 128, 214, 255), Taper(.255f, .725f, .019f, .245f, .735f, .020f));
            Tilt(0, 0, 0);
        }

        private void SeaBattleArt()
        {
            for(int r=0;r<5;r++)for(int c=0;c<5;c++){Color x=(r==1&&c>0&&c<4)?Red:(r==3&&c<2?Gold:new Color(1,1,1,.22f));Box(.12f+c*.15f,.30f+r*.13f,.12f,.10f,x);}
            Line(.18f,.89f,.82f,.89f,.025f,Paper);Disk(.34f,.86f,.12f,.055f,Dark);Disk(.66f,.86f,.16f,.06f,Paper);
        }
        private void SandFallArt()
        {
            Color[] a={Gold,Red,Green,Cyan};for(int i=0;i<48;i++){float x=.10f+(i%8)*.105f,y=.34f+(i/8)*.105f+(i%3)*.012f;Disk(x,y,.038f,.032f,a[(i+i/8)%4]);}
        }
        private void AnimalStackArt()
        {
            Line(.18f,.91f,.82f,.91f,.035f,Dark);Color[] a={Gold,Red,Green,Cyan};for(int i=0;i<5;i++){float x=.5f+(i%2==0?-.025f:.025f),y=.82f-i*.115f;Disk(x,y,.16f-i*.012f,.055f,a[i%4]);Disk(x-.045f,y-.005f,.013f,.013f,Dark);Disk(x+.045f,y-.005f,.013f,.013f,Dark);}
        }
        private void SnakesArt()
        {
            Vector2[] p={new Vector2(.17f,.82f),new Vector2(.30f,.73f),new Vector2(.43f,.78f),new Vector2(.55f,.64f),new Vector2(.68f,.52f),new Vector2(.78f,.38f)};for(int i=0;i<p.Length-1;i++)Line(p[i].x,p[i].y,p[i+1].x,p[i+1].y,.10f,Green);Disk(.78f,.38f,.09f,.07f,Green);Disk(.81f,.36f,.014f,.014f,Paper);Disk(.22f,.42f,.055f,.055f,Red);Disk(.36f,.35f,.035f,.035f,Gold);
        }
        private void GuessPersonArt()
        {
            Color[] a={Gold,Red,Green,Cyan,Paper,new Color32(184,120,220,255)};for(int i=0;i<6;i++){float x=.20f+(i%3)*.30f,y=.42f+(i/3)*.30f;Disk(x,y,.105f,.09f,a[i]);Disk(x-.035f,y-.01f,.012f,.012f,Dark);Disk(x+.035f,y-.01f,.012f,.012f,Dark);Line(x-.04f,y+.035f,x+.04f,y+.035f,.012f,Dark);}
        }

        private void Rectangles()
        {
            Box(.07f, .30f, .86f, .62f, Paper);
            Box(.085f, .31f, .41f, .29f, new Color32(158, 229, 233, 255));
            Box(.51f, .31f, .40f, .14f, new Color32(249, 209, 126, 255));
            Box(.51f, .47f, .40f, .43f, new Color32(189, 174, 236, 255));
            Box(.085f, .62f, .41f, .28f, new Color32(241, 167, 186, 255));
            for (int i = 1; i < 4; i++)
            { Line(.07f + i * .215f, .30f, .07f + i * .215f, .92f, .006f, Paper); Line(.07f, .30f + i * .155f, .93f, .30f + i * .155f, .006f, Paper); }
        }
    }
}
