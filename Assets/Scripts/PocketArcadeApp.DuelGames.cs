using System;
using System.Linq;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace PocketArcade
{
    // Tic Tac Toe, 4 in a Row and Reversi.
    public sealed partial class PocketArcadeApp
    {
        private static Sprite _duelDisc;
        private static readonly string[] StrengthNames = { "EASY", "MEDIUM", "HARD", "EXTRA HARD", "ULTRA HARD" };

        private void ShowTicTacToe() { if (Art.HasReferenceArtwork || VideoReviewEnabled) { ShowReferenceTicTacToe(); return; } ShowDuel(0); }
        private void ShowConnectFour() { if (Art.HasReferenceArtwork || VideoReviewEnabled) { ShowReferenceConnectFour(); return; } ShowDuel(1); }
        private void ShowReversi() { if (Art.HasReferenceArtwork || VideoReviewEnabled) { ShowReferenceReversi(); return; } ShowDuel(2); }

        private void ShowDuel(int kind)
        {
            int session = ++_screenSession;
            string prefix = kind == 0 ? "TicTacToe" : kind == 1 ? "ConnectFour" : "Reversi";
            string title = kind == 0 ? "Tic Tac Toe" : kind == 1 ? "4 in a row" : "Reversi";
            string id = kind == 0 ? "4_TRIS" : kind == 1 ? "44_CONNECT4" : "117_REVERSI";
            string key = "duel." + prefix + ".v1";
            DuelBoard board = kind == 0 ? (DuelBoard)new TicTacToeBoard() : kind == 1 ? (DuelBoard)new ConnectFourBoard() : new ReversiBoard();
            DuelSave save = SaveStore.Load<DuelSave>(key) ?? new DuelSave();
            if (save.version != 1) save = new DuelSave();
            save.strength = ReferenceDifficultyFor(id);
            save.humanPlayer = save.humanPlayer == 2 ? 2 : 1;
            save.playerOneWins = Mathf.Max(0, save.playerOneWins);
            save.playerTwoWins = Mathf.Max(0, save.playerTwoWins);
            save.draws = Mathf.Max(0, save.draws);
            try { if (save.moves != null) board.RestoreMoves(save.moves); }
            catch (ArgumentException) { board.Reset(); save.gameCounted = false; }
            if (board.Result == 0) save.gameCounted = false;
            bool thinking = false, reported = board.Result != 0;
            int ticket = 0, lastMove = -1;
            int[] before = null;
            var random = new System.Random();
            Action<string> render = null;
            Color red = new Color32(240, 84, 96, 255), yellow = new Color32(255, 196, 64, 255), blue = new Color32(76, 141, 255, 255);
            string one = kind == 0 ? "X" : kind == 2 ? "Black" : "Red";
            string two = kind == 0 ? "O" : kind == 2 ? "White" : "Yellow";

            Action uncount = () =>
            {
                if (!save.gameCounted) return;
                if (board.Result == 1) save.playerOneWins = Mathf.Max(0, save.playerOneWins - 1);
                if (board.Result == 2) save.playerTwoWins = Mathf.Max(0, save.playerTwoWins - 1);
                if (board.Result == 3) save.draws = Mathf.Max(0, save.draws - 1);
                save.gameCounted = false;
            };

            Action<int> play = move =>
            {
                int previous = board.CurrentPlayer;
                var cells = board.Cells;
                if (!board.Move(move)) return;
                before = cells;
                lastMove = -1; for (int i = 0; i < cells.Length; i++) if (cells[i] == 0 && board.Cell(i) != 0) lastMove = i;
                Play(kind == 2 ? Sfx.Flip : Sfx.Place);
                string message = kind == 2 && board.Result == 0 && previous == board.CurrentPlayer ? (previous == 1 ? two : one) + " has no move: turn passes" : null;
                render(message);
            };

            Action reset = () => { ticket++; thinking = false; board.Reset(); save.gameCounted = false; reported = false; lastMove = -1; before = null; render(null); };

            render = message =>
            {
                if (_screenSession != session) return;
                string subtitle = save.vsComputer ? "VS COMPUTER  ·  " + StrengthNames[save.strength] +
                    (board.AllowsUndoForStrength(save.strength) ? "" : "  ·  NO UNDO") : "TWO PLAYERS";
                GameplayScreen(title, id, subtitle, () => Confirm("Start new game?", "Replace the current board? Match totals are kept.", reset));
                if (board.Result != 0 && !save.gameCounted)
                {
                    if (board.Result == 1) save.playerOneWins++;
                    if (board.Result == 2) save.playerTwoWins++;
                    if (board.Result == 3) save.draws++;
                    save.gameCounted = true;
                }
                save.moves = board.ExportMoves();
                SaveStore.Write(key, save);
                bool computerTurn = save.vsComputer && board.CurrentPlayer != save.humanPlayer && board.Result == 0;
                string nameOne = save.vsComputer ? (save.humanPlayer == 1 ? "You" : "CPU") : one;
                string nameTwo = save.vsComputer ? (save.humanPlayer == 2 ? "You" : "CPU") : two;
                Hud(nameOne + " (" + one + ")", save.playerOneWins.ToString(), "Draws", save.draws.ToString(), nameTwo + " (" + two + ")", save.playerTwoWins.ToString());

                // Turn banner.
                Color pieceOne = kind == 0 ? red : kind == 2 ? (Color)new Color32(30, 34, 42, 255) : red;
                Color pieceTwo = kind == 0 ? blue : kind == 2 ? Ui.Paper : yellow;
                string state = board.Result == 3 ? "It's a draw" : board.Result != 0 ? ((board.Result == 1 ? nameOne : nameTwo) == "You" ? "You win!" : (board.Result == 1 ? nameOne : nameTwo) + " wins") :
                    computerTurn ? "Computer is thinking…" : save.vsComputer ? "Your move" : (board.CurrentPlayer == 1 ? one : two) + " to play";
                if (kind == 2 && board.Result == 0) state += "   ·   " + board.Count(1) + " – " + board.Count(2);
                var banner = Panel(_root, new Color(1, 1, 1, .08f)); banner.name = prefix + ".StatusBar"; banner.GetComponent<Image>().raycastTarget = false;
                Place(banner, 140, ContentTop, ScreenW - 280, 84); RoundSurface(banner, new Color(1, 1, 1, .08f));
                var dot = Panel(banner, board.Result != 0 && board.Result != 3 ? (board.Result == 1 ? pieceOne : pieceTwo) : board.CurrentPlayer == 1 ? pieceOne : pieceTwo);
                dot.GetComponent<Image>().sprite = DuelDisc(); dot.GetComponent<Image>().raycastTarget = false; Place(dot, 22, 18, 48, 48);
                var status = Text(banner, state, 34, FontStyle.Bold, Ui.Text); status.name = prefix + ".Status"; status.color = Color.white;
                status.alignment = TextAnchor.MiddleCenter; Place(status.rectTransform, 70, 0, ScreenW - 280 - 90, 84);
                if (computerTurn) UiMotion.Pulse(dot);

                int[] legal = board.LegalMoves();
                int[] winning = board.WinningCells;
                float aspect = (float)board.Rows / board.Columns;
                Color frame = kind == 2 ? (Color)new Color32(28, 110, 82, 255) : kind == 1 ? (Color)new Color32(48, 92, 200, 255) : Ui.Paper;
                float side;
                var surround = BoardArea(ContentTop + 108, 2, 1000, frame, out side, aspect);
                surround.name = prefix + ".Board";
                float pad = side * .025f, cell = (side - pad * 2) / board.Columns;
                for (int row = 0; row < board.Rows; row++) for (int column = 0; column < board.Columns; column++)
                {
                    int index = row * board.Columns + column;
                    int move = kind == 1 ? column : index;
                    int capturedMove = move;
                    int value = board.Cell(index);
                    bool available = Array.IndexOf(legal, move) >= 0 && !computerTurn && board.Result == 0;
                    bool win = Array.IndexOf(winning, index) >= 0;
                    Color tileColor = kind == 2 ? (Color)new Color32(46, 140, 104, 255) : kind == 1 ? (Color)new Color32(40, 80, 180, 255) : Ui.Paper;
                    if (win) tileColor = kind == 0 ? new Color32(255, 236, 170, 255) : Color.Lerp(tileColor, Ui.Gold, .45f);
                    var tile = Button(surround, "", tileColor, () => play(capturedMove));
                    tile.name = prefix + ".Cell." + row + "." + column;
                    tile.interactable = available;
                    Place(tile.GetComponent<RectTransform>(), pad + column * cell + (kind == 0 ? 6 : 2), pad + row * cell + (kind == 0 ? 6 : 2), cell - (kind == 0 ? 12 : 4), cell - (kind == 0 ? 12 : 4));
                    BoardTile(tile, tileColor, Ui.PaperInk, kind == 0);
                    var colors = tile.colors; colors.disabledColor = Color.white; tile.colors = colors;
                    if (kind == 0)
                    {
                        if (value != 0)
                        {
                            var mark = Glyph(tile.transform, value == 1 ? "cross" : "ring", value == 1 ? red : blue, cell * .18f, cell * .18f, cell * .58f, cell * .58f); mark.Weight = cell * .07f;
                            if (index == lastMove) UiMotion.Pop(mark, 0, .24f);
                        }
                        continue;
                    }
                    float inset = cell * .1f;
                    if (value == 0 && kind == 2 && !available) continue;
                    var disc = new GameObject("Disc", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                    disc.transform.SetParent(tile.transform, false);
                    disc.sprite = DuelDisc(); disc.raycastTarget = false;
                    if (value == 0)
                    {
                        disc.color = kind == 2 ? new Color(1, 1, 1, .32f) : new Color(0, 0, 0, .28f);
                        float hole = kind == 2 ? cell * .36f : inset;
                        PlaceCentered(disc.rectTransform, hole, hole, cell - 4 - hole * 2, cell - 4 - hole * 2);
                        continue;
                    }
                    disc.color = value == 1 ? pieceOne : pieceTwo;
                    PlaceCentered(disc.rectTransform, inset, inset, cell - 4 - inset * 2, cell - 4 - inset * 2);
                    var shine = Glyph(disc.transform, "disc", new Color(1, 1, 1, .18f), (cell - 4 - inset * 2) * .16f, (cell - 4 - inset * 2) * .12f, (cell - 4 - inset * 2) * .5f, (cell - 4 - inset * 2) * .5f);
                    if (index == lastMove)
                    {
                        Glyph(disc.transform, "disc", value == 1 && kind == 2 ? new Color(1, 1, 1, .7f) : new Color(0, 0, 0, .35f), (cell - 4 - inset * 2) * .4f, (cell - 4 - inset * 2) * .4f, (cell - 4 - inset * 2) * .2f, (cell - 4 - inset * 2) * .2f);
                        if (kind == 1) UiMotion.Bounce(disc, new Vector2(0, (row + 1) * cell + pad), .3f + row * .04f);
                        else UiMotion.Pop(disc, 0, .2f);
                    }
                    else if (kind == 2 && before != null && before[index] != 0 && before[index] != value)
                    {
                        // Captured discs flip in a ripple outward from the placed disc.
                        int distance = lastMove < 0 ? 0 : Mathf.Max(Mathf.Abs(row - lastMove / board.Columns), Mathf.Abs(column - lastMove % board.Columns));
                        UiMotion.Flip(disc, .06f + distance * .07f, .2f);
                    }
                }
                before = null;
                // Winning line sweeps across the winning pieces.
                if (winning.Length >= 2 && kind != 2)
                {
                    int a = winning[0], b = winning[0];
                    foreach (var w in winning) { if (w < a) a = w; if (w > b) b = w; }
                    if (kind == 0 && winning.Length == 3) { a = winning[0]; b = winning[2]; }
                    Vector2 Center(int i) { return new Vector2(pad + i % board.Columns * cell + cell / 2, -(pad + i / board.Columns * cell + cell / 2)); }
                    Vector2 p1 = Center(a), p2 = Center(b);
                    if (kind == 1) { p1 = Center(winning.OrderBy(i => i % board.Columns * 100 + i / board.Columns).First()); p2 = Center(winning.OrderBy(i => i % board.Columns * 100 + i / board.Columns).Last()); }
                    var line = Panel(surround, kind == 0 ? new Color32(255, 196, 64, 235) : new Color(1, 1, 1, .9f)); line.name = prefix + ".WinLine";
                    line.GetComponent<Image>().raycastTarget = false; line.GetComponent<Image>().sprite = DuelDisc(); line.GetComponent<Image>().type = Image.Type.Simple;
                    line.anchorMin = line.anchorMax = new Vector2(0, 1); line.pivot = new Vector2(0, .5f);
                    Vector2 delta = p2 - p1; float extend = cell * .35f;
                    line.anchoredPosition = p1 - delta.normalized * extend; line.sizeDelta = new Vector2(delta.magnitude + extend * 2, cell * .14f);
                    line.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg);
                    UiMotion.GrowX(line, .35f, .1f);
                }

                ActionRow(BottomRow(1),
                    new Act(prefix + ".Mode", save.vsComputer ? "VS CPU" : "2 PLAYERS", null, 1,
                        () => Confirm("Change mode?", "Start a fresh board " + (save.vsComputer ? "for two players" : "against the computer") + "? Match totals are kept.", () => { save.vsComputer = !save.vsComputer; reset(); }), !computerTurn),
                    new Act(prefix + ".HumanSide", save.vsComputer ? "YOU: " + (save.humanPlayer == 1 ? one : two).ToUpperInvariant() : "LOCAL", null, 1,
                        () => Confirm("Change side?", "Start a fresh board playing " + (save.humanPlayer == 1 ? two : one) + "?", () => { save.humanPlayer = 3 - save.humanPlayer; reset(); }), save.vsComputer && !computerTurn),
                    new Act(prefix + ".Difficulty", "CPU: " + StrengthNames[save.strength], null, 1,
                        () =>
                        {
                            ticket++; thinking = false;
                            save.moves = board.ExportMoves(); SaveStore.Write(key, save);
                            SetReferenceDifficulty(id, (save.strength + 1) % 5);
                            // A new closure reloads the selected save profile.
                            // Never render the outgoing board into another tier.
                            ShowDuel(kind);
                        }, save.vsComputer));
                ActionRow(BottomRow(0),
                    new Act(prefix + ".Undo", "UNDO", "undo", 1, () =>
                    {
                        ticket++; thinking = false;
                        uncount();
                        board.Undo();
                        if (save.vsComputer) while (board.CanUndo && board.CurrentPlayer != save.humanPlayer) board.Undo();
                        reported = false; lastMove = -1;
                        render("Move taken back");
                    }, board.CanUndo && (!save.vsComputer || board.AllowsUndoForStrength(save.strength))),
                    new Act(prefix + ".Restart", board.Result == 0 ? "NEW GAME" : "PLAY AGAIN", "restart", 0,
                        () => { if (board.Result != 0) reset(); else Confirm("Start new game?", "Replace the current board? Match totals are kept.", reset); }, !computerTurn));
                if (message != null) Toast(message);

                if (board.Result != 0 && !reported)
                {
                    reported = true;
                    string winner = board.Result == 1 ? nameOne : nameTwo;
                    bool humanWon = !save.vsComputer || winner == "You";
                    string heading = board.Result == 3 ? "Draw" : save.vsComputer ? (winner == "You" ? "You win!" : "Computer wins") : winner + " wins!";
                    StartCoroutine(ResultAfter(session, .6f, () => ShowResult(board.Result != 3 && humanWon, heading,
                        kind == 2 ? "Final discs " + board.Count(1) + " – " + board.Count(2) : save.vsComputer ? "Against the " + StrengthNames[save.strength].ToLowerInvariant() + " computer." : "Good game!",
                        new[] { new Stat(nameOne + " wins", save.playerOneWins.ToString()), new Stat("Draws", save.draws.ToString()), new Stat(nameTwo + " wins", save.playerTwoWins.ToString()) },
                        "PLAY AGAIN", reset)));
                }

                if (computerTurn && !thinking)
                {
                    thinking = true;
                    int scheduledTicket = ++ticket;
                    StartCoroutine(DuelThink(session, () =>
                    {
                        if (scheduledTicket != ticket) return;
                        thinking = false;
                        int choice = board.ChooseMove(save.strength, random);
                        if (choice >= 0) play(choice);
                    }));
                }
            };
            render(null);
        }

        private IEnumerator DuelThink(int session, Action act)
        {
            yield return new WaitForSeconds(.5f);
            if (_screenSession == session) act();
        }

        private static Sprite DuelDisc()
        {
            // Glossy lit marble for discs, dots, badges and balls.
            if (Art.Sphere != null) return Art.Sphere;
            if (_duelDisc != null) return _duelDisc;
            const int size = 64;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            texture.name = "Independent procedural disc";
            var pixels = new Color[size * size];
            for (int y = 0; y < size; y++) for (int x = 0; x < size; x++)
            {
                float distance = Mathf.Sqrt((x - 31.5f) * (x - 31.5f) + (y - 31.5f) * (y - 31.5f));
                pixels[y * size + x] = new Color(1, 1, 1, Mathf.Clamp01(31.5f - distance));
            }
            texture.SetPixels(pixels); texture.Apply(false, true);
            _duelDisc = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(.5f, .5f), size);
            return _duelDisc;
        }
    }
}
