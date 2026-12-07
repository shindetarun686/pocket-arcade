using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PocketArcade
{
    // Cross Sums, Matching Numbers, Sliding Puzzle and Memory screens.
    public sealed partial class PocketArcadeApp
    {
        private static readonly Color[] SymbolColors =
        {
            new Color32(255, 98, 112, 255), new Color32(76, 141, 255, 255), new Color32(84, 214, 132, 255), new Color32(255, 183, 64, 255),
            new Color32(178, 120, 255, 255), new Color32(56, 214, 185, 255), new Color32(255, 140, 66, 255), new Color32(240, 98, 196, 255)
        };
        private static readonly string[] SymbolKinds = { "star", "disc", "ring", "cross", "pet", "flag", "bulb", "plus", "mine", "arrow1" };

        // ---------------- Cross Sums ----------------
        private bool _sumsKeepTool = true;
        private int _sumsMistakes;

        private void ShowNumberSums()
        {
            if (Art.HasReferenceArtwork || VideoReviewEnabled) { ShowReferenceCrossSums(); return; }
            int session = ++_screenSession;
            const string id = "111_NUMBERSUMS";
            int difficulty = ReferenceDifficultyFor(id);
            if (_sums == null)
            {
                var saved = SaveStore.Load<SumsSave>("sums.v1");
                bool valid = saved != null && saved.version == 1 && saved.marks != null && saved.marks.Length == 25;
                _sums = new NumberSumsPuzzle(valid ? saved.seed : Environment.TickCount, difficulty);
                _lives = valid ? Mathf.Clamp(saved.lives, 0, 3) : 3;
                _sumsMistakes = valid ? 3 - _lives : 0;
                if (valid) _sums.RestoreMarks(saved.marks);
            }
            var puzzle = _sums;
            var clock = ClockFor(id);
            int lastCell = -1; bool lastWrong = false; var justCompleted = new List<int>(); var autoFilled = new HashSet<int>();
            bool reported = puzzle.IsSolved() || _lives <= 0;

            Action newPuzzle = () => { _sums = new NumberSumsPuzzle(Environment.TickCount, difficulty); _lives = 3; _sumsMistakes = 0; ResetClock(id); SetLevel(id, Level(id) + 1); ShowNumberSums(); };
            Action retry = () => { puzzle.RestoreMarks(new int[25]); _lives = 3; _sumsMistakes = 0; ResetClock(id); ShowNumberSums(); };

            Action render = null;
            render = () =>
            {
                if (session != _screenSession) return;
                GameplayScreen("Cross Sums", id, DifficultyNames[difficulty].ToUpperInvariant() + " / PUZZLE " + Level(id), () => Confirm("Restart puzzle?", "Clear your progress on this puzzle?", retry));
                SaveStore.Write("sums.v1", new SumsSave { seed = puzzle.Seed, lives = _lives, marks = puzzle.ExportMarks() });
                bool solved = puzzle.IsSolved(); bool out_ = _lives <= 0 && !solved;
                var hud = Hud("Lives", _lives + " / 3", "Time", "0:00", "Mistakes", _sumsMistakes.ToString());
                BindClock(hud[1].Value, clock, !solved && !out_);
                if (lastWrong) { hud[0].Value.color = Ui.Danger; UiMotion.Shake(hud[0].Rect); }

                float side;
                var board = BoardArea(ContentTop + 6, 3, 1000, Ui.Paper, out side);
                float cell = side / 6f, pad = cell * .06f;
                for (int line = 0; line < 5; line++)
                {
                    for (int axis = 0; axis < 2; axis++)
                    {
                        bool done = axis == 0 ? puzzle.IsRowComplete(line) : puzzle.IsColumnComplete(line);
                        int target = axis == 0 ? puzzle.RowTargets[line] : puzzle.ColumnTargets[line];
                        var badge = Panel(board, done ? Ui.Success : new Color32(226, 232, 242, 255)); badge.GetComponent<Image>().raycastTarget = false;
                        badge.name = (axis == 0 ? "CrossSums.RowTarget." : "CrossSums.ColumnTarget.") + line;
                        if (axis == 0) Place(badge, pad, cell * (line + 1) + pad, cell - pad * 2, cell - pad * 2);
                        else Place(badge, cell * (line + 1) + pad, pad, cell - pad * 2, cell - pad * 2);
                        RoundSurface(badge, done ? Ui.Success : (Color)new Color32(226, 232, 242, 255));
                        var label = Text(badge, target.ToString(), Mathf.RoundToInt(cell * .34f), FontStyle.Bold, Ui.PaperInk);
                        label.color = done ? Color.white : Ui.PaperInk; label.alignment = TextAnchor.MiddleCenter; Stretch(label.rectTransform);
                        if (justCompleted.Contains(axis * 10 + line)) UiMotion.Pulse(badge, .05f);
                    }
                }
                for (int row = 0; row < 5; row++)
                for (int column = 0; column < 5; column++)
                {
                    int r = row, c = column, index = row * 5 + column, mark = puzzle.Marks[row, column];
                    Color face = mark == 1 ? Color.Lerp(Ui.Paper, GameAccent, .18f) : Ui.Paper;
                    var tile = Button(board, puzzle.Values[row, column].ToString(), face, () =>
                    {
                        if (_lives <= 0 || puzzle.IsSolved()) return;
                        var before = new List<int>(); for (int i = 0; i < 5; i++) { if (puzzle.IsRowComplete(i)) before.Add(i); if (puzzle.IsColumnComplete(i)) before.Add(10 + i); }
                        var marks = puzzle.ExportMarks();
                        var result = puzzle.Choose(r, c, _sumsKeepTool);
                        lastCell = index; lastWrong = result == NumberSumsPuzzle.ChoiceResult.Wrong; justCompleted.Clear(); autoFilled.Clear();
                        if (result == NumberSumsPuzzle.ChoiceResult.Ignored) { lastCell = -1; return; }
                        if (lastWrong) { _lives--; _sumsMistakes++; Play(Sfx.Bad); }
                        else
                        {
                            for (int i = 0; i < 5; i++) { if (puzzle.IsRowComplete(i) && !before.Contains(i)) justCompleted.Add(i); if (puzzle.IsColumnComplete(i) && !before.Contains(10 + i)) justCompleted.Add(10 + i); }
                            var now = puzzle.ExportMarks(); for (int i = 0; i < 25; i++) if (i != index && now[i] != marks[i]) autoFilled.Add(i);
                            Play(justCompleted.Count > 0 ? Sfx.Good : Sfx.Place);
                        }
                        render();
                        if (lastWrong) Toast(_lives > 0 ? (_sumsKeepTool ? "That number doesn't belong" : "That number is needed") : "Out of hearts", Ui.Danger);
                        lastWrong = false;
                    });
                    tile.name = "CrossSums.Cell." + row + "." + column;
                    BoardTile(tile, face, Ui.PaperInk, true);
                    var text = tile.GetComponentInChildren<Text>(); text.fontSize = Mathf.RoundToInt(cell * .42f);
                    if (mark == 2) text.color = new Color(Ui.PaperInk.r, Ui.PaperInk.g, Ui.PaperInk.b, .18f);
                    Place(tile.GetComponent<RectTransform>(), cell * (column + 1) + pad, cell * (row + 1) + pad, cell - pad * 2, cell - pad * 2);
                    tile.interactable = mark == 0 && _lives > 0 && !solved;
                    if (mark == 1) Glyph(tile.transform, "ring", GameAccent, cell * .08f, cell * .08f, cell * .72f, cell * .72f).Weight = Mathf.Max(4, cell * .05f);
                    if (index == lastCell) { if (lastWrong) { tile.image.color = new Color32(255, 214, 218, 255); UiMotion.Shake(tile); } else UiMotion.Pop(tile); }
                    else if (autoFilled.Contains(index)) UiMotion.Pop(tile, .05f + (index % 5) * .03f);
                    if (justCompleted.Contains(row) || justCompleted.Contains(10 + column))
                        UiMotion.Pulse(tile, .08f + (justCompleted.Contains(row) ? column : row) * .05f);
                }

                float toolY = BottomRow(2);
                var tools = ActionRow(toolY,
                    new Act("CrossSums.Keep", "KEEP", "ring", _sumsKeepTool ? 2 : 1, () => { _sumsKeepTool = true; lastCell = -1; render(); }),
                    new Act("CrossSums.Erase", "ERASE", "cross", !_sumsKeepTool ? 2 : 1, () => { _sumsKeepTool = false; lastCell = -1; render(); }));
                foreach (var t in tools) t.interactable = !solved && _lives > 0;
                ActionRow(BottomRow(1),
                    new Act("CrossSums.Hint", "HINT", "bulb", 1, () =>
                    {
                        if (_lives <= 0 || puzzle.IsSolved()) return;
                        var marks = puzzle.ExportMarks(); puzzle.RevealHint();
                        var now = puzzle.ExportMarks(); lastCell = -1; autoFilled.Clear(); for (int i = 0; i < 25; i++) if (now[i] != marks[i]) autoFilled.Add(i);
                        Play(Sfx.Pop); render();
                    }, !solved && _lives > 0),
                    new Act("CrossSums.Undo", "UNDO", "undo", 1, () => { puzzle.Undo(); lastCell = -1; autoFilled.Clear(); render(); }, puzzle.CanUndo && !solved));
                ActionRow(BottomRow(0),
                    new Act("CrossSums.New", "NEW PUZZLE", "plus", 0, () => Confirm("New puzzle?", "This replaces your saved Cross Sums puzzle.", newPuzzle)));

                if (solved && !reported)
                {
                    reported = true;
                    int seconds = Mathf.FloorToInt(clock.Seconds); bool best = RecordBest(id + ".time", seconds, true);
                    ShowResult(true, "Solved!", "Every row and column adds up.", new[] { new Stat("Time", FormatTime(seconds), best), new Stat("Mistakes", _sumsMistakes.ToString()), new Stat("Best time", FormatTime(Best(id + ".time"))) },
                        "NEXT PUZZLE", newPuzzle);
                }
                else if (out_ && !reported)
                {
                    reported = true;
                    ShowResult(false, "Out of hearts", "Three wrong choices. Try this puzzle again or start a fresh one.", null, "TRY AGAIN", retry, "NEW PUZZLE", newPuzzle);
                }
            };
            render();
        }

        // ---------------- Matching Numbers ----------------
        private void ShowMatchingNumbers()
        {
            if (Art.HasReferenceArtwork || VideoReviewEnabled) { ShowReferenceMatching(); return; }
            int session = ++_screenSession;
            const string id = "152_MATCHINGNUMBERS";
            int difficulty = ReferenceDifficultyFor(id);
            int initialPairs = new[] { 9, 18, 24, 30, 36 }[difficulty];
            if (_matching == null)
            {
                _matching = new MatchingNumbersBoard(Environment.TickCount, initialPairs);
                var saved = SaveStore.Load<MatchingSave>("matching.v1");
                if (saved != null && saved.version == 1)
                    try { _matching.Restore(saved.cells, saved.score); }
                    catch (ArgumentException error) { Debug.LogWarning("Ignoring invalid Matching Numbers save: " + error.Message); }
            }
            var board = _matching;
            var random = new System.Random(Environment.TickCount);
            var selected = -1; _hintSecond = -1;
            ScrollRect activeScroll = null; float cell = 150;
            int popA = -1, popB = -1, gained = 0, shakeA = -1, shakeB = -1; bool reported = false;
            Action fresh = () => { _matching = new MatchingNumbersBoard(Environment.TickCount, initialPairs); _hintSecond = -1; ResetClock(id); ShowMatchingNumbers(); };

            IEnumerator Vanish(int[] cells)
            {
                var rects = new System.Collections.Generic.List<Transform>();
                foreach (var i in cells) { var cell = activeScroll != null ? activeScroll.content.Find("MatchingNumbers.Cell." + i) : null; if (cell != null) rects.Add(cell); }
                float time = 0, duration = .16f;
                while (time < duration)
                {
                    time += Time.unscaledDeltaTime; float t = Mathf.Clamp01(time / duration);
                    foreach (var r in rects) if (r != null) { r.localScale = Vector3.one * (1 + .15f * Mathf.Sin(t * Mathf.PI) - t * .9f); }
                    yield return null;
                }
            }
            Action<string> render = null;
            render = message =>
            {
                if (session != _screenSession) return;
                var offset = activeScroll != null ? activeScroll.content.anchoredPosition.y : 0f;
                GameplayScreen("Matching Numbers", id, DifficultyNames[difficulty].ToUpperInvariant(), () => Confirm("New game?", "This replaces your saved Matching Numbers game.", fresh));
                SaveStore.Write("matching.v1", new MatchingSave { score = board.Score, cells = board.Cells.ToArray() });
                int best = Mathf.Max(Best(id + ".score"), board.Score);
                var hud = Hud("Score", board.Score.ToString(), "Best", Mathf.Max(0, best).ToString(), "Left", board.Remaining.ToString());
                if (gained > 0) UiMotion.Pulse(hud[0].Rect);

                float top = ContentTop + 6, height = BottomRow(1) - 30 - top;
                float width = Mathf.Min(ScreenW - 60, 960); cell = width / MatchingNumbersBoard.Columns;
                var viewport = Panel(_root, new Color(0, 0, 0, .18f)); viewport.name = "MatchingNumbers.Viewport";
                Place(viewport, (ScreenW - width) / 2, top, width, height); RoundSurface(viewport, new Color(0, 0, 0, .18f));
                viewport.gameObject.AddComponent<RectMask2D>();
                var scroll = viewport.gameObject.AddComponent<ScrollRect>();
                var content = new GameObject("Number grid", typeof(RectTransform)).GetComponent<RectTransform>();
                content.SetParent(viewport, false);
                int rows = Mathf.CeilToInt(board.Cells.Count / (float)MatchingNumbersBoard.Columns);
                Place(content, 0, 0, width, Mathf.Max(height, rows * cell + 20));
                scroll.viewport = viewport; scroll.content = content; scroll.horizontal = false;
                scroll.movementType = ScrollRect.MovementType.Clamped; scroll.scrollSensitivity = 60;
                activeScroll = scroll;
                content.anchoredPosition = new Vector2(0, Mathf.Clamp(offset, 0, Mathf.Max(0, rows * cell + 20 - height)));
                for (var index = 0; index < board.Cells.Count; index++)
                {
                    var captured = index; var value = board.Cells[index];
                    bool chosen = index == selected || index == _hintSecond;
                    Color face = value == 0 ? new Color(1, 1, 1, .05f) : chosen ? Color.Lerp(Ui.Paper, Ui.Primary, .55f) : Ui.Paper;
                    var tile = Button(content, value == 0 ? "" : value.ToString(), face, () =>
                    {
                        if (board.Cells[captured] == 0) return;
                        if (selected < 0) { selected = captured; Play(Sfx.Tap); render(null); return; }
                        if (selected == captured) { selected = -1; render(null); return; }
                        int a = selected, b = captured, scoreBefore = board.Score;
                        var success = board.TryMatch(a, b);
                        selected = -1; _hintSecond = -1;
                        if (success)
                        {
                            int rowsGone = board.RemoveClearedRows();
                            popA = a; popB = b; gained = board.Score - scoreBefore; shakeA = shakeB = -1;
                            Play(rowsGone > 0 ? Sfx.Good : Sfx.Merge);
                            string note = rowsGone > 0 ? (rowsGone == 1 ? "Row cleared! +10" : rowsGone + " rows cleared!") : board.FindHint() == null && !board.IsCleared ? "No pairs left. Tap ADD for more numbers" : null;
                            Sequence(Vanish(new[] { a, b }), () => render(note));
                        }
                        else { shakeA = a; shakeB = b; Play(Sfx.Bad); render("Those two can't be paired"); }
                    });
                    tile.interactable = value != 0;
                    BoardTile(tile, face, Ui.PaperInk, true);
                    tile.name = "MatchingNumbers.Cell." + index;
                    var text = tile.GetComponentInChildren<Text>(); text.fontSize = Mathf.RoundToInt(cell * .42f);
                    text.color = SymbolColors[(value + 1) % SymbolColors.Length] * .75f + Ui.PaperInk * .25f; text.color = new Color(text.color.r, text.color.g, text.color.b, 1);
                    Place(tile.GetComponent<RectTransform>(), 6 + index % MatchingNumbersBoard.Columns * cell, 10 + index / MatchingNumbersBoard.Columns * cell, cell - 12, cell - 12);
                    if (chosen) TileBorder(tile.transform, Ui.Primary, 5);
                    if (chosen && _hintSecond >= 0) UiMotion.Wobble(tile, index == _hintSecond ? .2f : 0);
                    if (index == shakeA || index == shakeB) UiMotion.Shake(tile);
                }
                if (gained > 0 && popA >= 0 && popA < board.Cells.Count)
                    FloatText(content, "+" + gained, 6 + popA % MatchingNumbersBoard.Columns * cell + cell / 2, 10 + popA / MatchingNumbersBoard.Columns * cell + cell / 2, Ui.Primary);
                popA = popB = -1; gained = 0; shakeA = shakeB = -1;

                ActionRow(BottomRow(0),
                    new Act("MatchingNumbers.Hint", "HINT", "bulb", 1, () =>
                    {
                        var pair = board.FindHint();
                        selected = pair != null ? pair.Item1 : -1; _hintSecond = pair != null ? pair.Item2 : -1;
                        if (pair != null && activeScroll != null)
                            activeScroll.content.anchoredPosition = new Vector2(0, Mathf.Max(0, pair.Item1 / MatchingNumbersBoard.Columns * cell - 150));
                        Play(Sfx.Pop); render(pair != null ? "Try " + board.Cells[pair.Item1] + " with " + board.Cells[pair.Item2] : "No pairs. Tap ADD or SHUFFLE");
                    }, !board.IsCleared),
                    new Act("MatchingNumbers.Shuffle", "SHUFFLE", "restart", 1, () => { board.Shuffle(random); selected = -1; _hintSecond = -1; Play(Sfx.Flip); render("Numbers shuffled"); }, !board.IsCleared),
                    new Act("MatchingNumbers.Add", "ADD", "plus", 0, () =>
                    {
                        var added = board.AddRemaining(); selected = -1; _hintSecond = -1;
                        Play(added ? Sfx.Pop : Sfx.Bad); render(added ? "Numbers added below" : "Board is full. Match or shuffle");
                        if (added && activeScroll != null) activeScroll.verticalNormalizedPosition = 0;
                    }, !board.IsCleared),
                    new Act("MatchingNumbers.Undo", "UNDO", "undo", 1, () => { var undone = board.Undo(); selected = -1; _hintSecond = -1; render(undone ? null : "Nothing to undo"); }, board.CanUndo));
                if (message != null) Toast(message);

                if (board.IsCleared && !reported)
                {
                    reported = true;
                    bool newBest = RecordBest(id + ".score", board.Score, false);
                    ShowResult(true, "Board cleared!", "Every number found its partner.", new[] { new Stat("Score", board.Score.ToString(), newBest), new Stat("Best", Best(id + ".score").ToString()) }, "NEW GAME", fresh);
                }
            };
            render(null);
        }

        // ---------------- Sliding Puzzle ----------------
        private void ShowSlidingPuzzle()
        {
            if (Art.HasReferenceArtwork || VideoReviewEnabled) { ShowReferenceSliding(); return; }
            int session = ++_screenSession;
            const string id = "60_SLIDINGPUZZLE";
            int difficulty = ReferenceDifficultyFor(id);
            int scramble = new[] { 12, 48, 180, 360, 720 }[difficulty];
            if (_sliding == null)
            {
                _sliding = new SlidingPuzzleBoard(Environment.TickCount, scramble);
                var saved = SaveStore.Load<SlidingSave>("sliding.v1");
                if (saved != null && saved.version == 1)
                    try { _sliding.Restore(saved.tiles, saved.moves); }
                    catch (ArgumentException error) { Debug.LogWarning("Ignoring invalid Sliding Puzzle save: " + error.Message); }
            }
            var board = _sliding;
            var clock = ClockFor(id);
            int[] previous = null; bool reported = board.IsSolved;
            Action fresh = () => { _sliding = new SlidingPuzzleBoard(Environment.TickCount, scramble); ResetClock(id); ShowSlidingPuzzle(); };
            Action render = null;
            render = () =>
            {
                if (session != _screenSession) return;
                GameplayScreen("Sliding Puzzle", id, DifficultyNames[difficulty].ToUpperInvariant(), () => Confirm("New puzzle?", "Replace your current Sliding Puzzle?", fresh));
                SaveStore.Write("sliding.v1", new SlidingSave { tiles = (int[])board.Tiles.Clone(), moves = board.Moves });
                int best = Best(id + ".moves");
                var hud = Hud("Moves", board.Moves.ToString(), "Time", "0:00", "Best", best < 0 ? "-" : best.ToString());
                BindClock(hud[1].Value, clock, !board.IsSolved);
                float side;
                var surface = BoardArea(ContentTop + 10, 1, 980, Color.Lerp(Ui.Bg, GameAccent, .35f), out side);
                float pad = side * .025f, cell = (side - pad * 2) / 4;
                for (var index = 0; index < board.Tiles.Length; index++)
                {
                    var captured = index; var value = board.Tiles[index];
                    if (value == 0) continue;
                    bool home = value == index + 1;
                    Color face = home ? Color.Lerp(Ui.Paper, Ui.Success, .35f) : Ui.Paper;
                    var tile = Button(surface, value.ToString(), face, () =>
                    {
                        if (board.IsSolved) return;
                        previous = (int[])board.Tiles.Clone();
                        if (board.SlideLine(captured) > 0) { Play(Sfx.Place); render(); }
                        else { previous = null; Play(Sfx.Bad); }
                    });
                    tile.name = "SlidingPuzzle.Tile." + value;
                    BoardTile(tile, face, Ui.PaperInk, true);
                    RoundSurface(tile.GetComponent<RectTransform>(), face, true);
                    tile.GetComponentInChildren<Text>().fontSize = Mathf.RoundToInt(cell * .4f);
                    Place(tile.GetComponent<RectTransform>(), pad + index % 4 * cell + 6, pad + index / 4 * cell + 6, cell - 12, cell - 12);
                    tile.interactable = !board.IsSolved;
                    if (previous != null)
                    {
                        int old = Array.IndexOf(previous, value);
                        if (old != index) UiMotion.Slide(tile, new Vector2((old % 4 - index % 4) * cell, -(old / 4 - index / 4) * cell), .12f);
                    }
                }
                previous = null;
                ActionRow(BottomRow(0),
                    new Act("SlidingPuzzle.Undo", "UNDO", "undo", 1, () => { board.Undo(); render(); }, board.CanUndo && !board.IsSolved),
                    new Act("SlidingPuzzle.New", "NEW PUZZLE", "plus", 0, () => Confirm("New puzzle?", "Replace your current Sliding Puzzle?", fresh)));
                if (board.IsSolved && !reported)
                {
                    reported = true;
                    int seconds = Mathf.FloorToInt(clock.Seconds);
                    bool bestMoves = RecordBest(id + ".moves", board.Moves, true); bool bestTime = RecordBest(id + ".time", seconds, true);
                    ShowResult(true, "In order!", "Every tile is home.", new[] { new Stat("Moves", board.Moves.ToString(), bestMoves), new Stat("Time", FormatTime(seconds), bestTime) }, "NEW PUZZLE", fresh);
                }
            };
            render();
        }

        // ---------------- Memory ----------------
        private void ShowMemory()
        {
            if (Art.HasReferenceArtwork || VideoReviewEnabled) { ShowReferenceMemory(); return; }
            var screen = ++_screenSession;
            const string id = "49_MEMORY";
            int difficulty = ReferenceDifficultyFor(id);
            int pairs = new[] { 4, 6, 8, 10, 12 }[difficulty];
            if (_memory == null)
            {
                _memory = new MemoryBoard(Environment.TickCount, pairs);
                var saved = SaveStore.Load<MemorySave>("memory.v1");
                if (saved != null && saved.version == 1)
                    try { _memory.Restore(saved.cards, saved.matched, saved.turns); }
                    catch (ArgumentException error) { Debug.LogWarning("Ignoring invalid Memory save: " + error.Message); }
            }
            var board = _memory;
            board.ResolveMismatch();
            var clock = ClockFor(id);
            var shown = new bool[board.Cards.Length]; for (int i = 0; i < shown.Length; i++) shown[i] = board.IsVisible(i);
            bool reported = board.IsSolved;
            Action fresh = () => { _memory = new MemoryBoard(Environment.TickCount, pairs); ResetClock(id); ShowMemory(); };
            Action render = null;
            render = () =>
            {
                if (screen != _screenSession) return;
                GameplayScreen("Memory", id, DifficultyNames[difficulty].ToUpperInvariant(), () => Confirm("New game?", "Replace your current Memory game?", fresh));
                SaveStore.Write("memory.v1", new MemorySave { cards = (int[])board.Cards.Clone(), matched = (bool[])board.Matched.Clone(), turns = board.Turns });
                int best = Best(id + ".turns");
                var hud = Hud("Pairs", board.Pairs + " / " + board.PairCount, "Turns", board.Turns.ToString(), "Time", "0:00");
                BindClock(hud[2].Value, clock, !board.IsSolved);
                float side;
                var area = BoardArea(ContentTop + 10, 1, 1000, new Color(0, 0, 0, 0), out side);
                int rows = (board.Cards.Length + 3) / 4;
                float cell = side / Mathf.Max(4, rows), startX = (side - 4 * cell) / 2, startY = (side - rows * cell) / 2;
                for (var index = 0; index < board.Cards.Length; index++)
                {
                    var captured = index; var visible = board.IsVisible(index); int value = board.Cards[index];
                    Color face = visible ? (board.Matched[index] ? Color.Lerp(Ui.Paper, Ui.Success, .18f) : Ui.Paper) : (Color)new Color32(124, 96, 236, 255);
                    var tile = Button(area, visible ? value.ToString() : "?", face, () =>
                    {
                        if (!board.Reveal(captured)) return;
                        Play(Sfx.Flip);
                        Sequence(FlipClosed(new[] { captured }), () =>
                        {
                            render();
                            if (board.PendingMismatch) StartCoroutine(HideMismatch());
                            else if (board.First < 0 && board.Matched[captured])
                            {
                                Play(Sfx.Good);
                                for (int i = 0; i < board.Cards.Length; i++) if (board.Matched[i] && board.Cards[i] == board.Cards[captured]) { var card = _root.Find("Board/Memory.Card." + i); if (card != null) UiMotion.Pulse(card, .18f); }
                            }
                        });
                    });
                    tile.name = "Memory.Card." + index;
                    tile.interactable = !board.Matched[index] && !board.PendingMismatch && board.First != index;
                    BoardTile(tile, face, Color.clear, true);
                    var rect = tile.GetComponent<RectTransform>();
                    PlaceCentered(rect, startX + index % 4 * cell + 8, startY + index / 4 * cell + 8, cell - 16, cell - 16);
                    RoundSurface(rect, face, true);
                    if (visible)
                    {
                        int symbol = (value - 1) % SymbolKinds.Length;
                        var glyph = Glyph(tile.transform, SymbolKinds[symbol], SymbolColors[symbol % SymbolColors.Length], cell * .2f, cell * .2f, cell * .56f, cell * .56f); glyph.Weight = Mathf.Max(6, cell * .06f);
                        if (board.Matched[index]) Glyph(tile.transform, "check", Ui.Success, cell * .66f, cell * .06f, cell * .22f, cell * .22f).Weight = 5;
                    }
                    else
                    {
                        Glyph(tile.transform, "ring", new Color(1, 1, 1, .35f), cell * .22f, cell * .22f, cell * .52f, cell * .52f).Weight = 6;
                        Glyph(tile.transform, "star", new Color(1, 1, 1, .5f), cell * .36f, cell * .36f, cell * .24f, cell * .24f);
                    }
                    if (visible != shown[index]) UiMotion.Flip(tile);
                    shown[index] = visible;
                }
                ActionRow(BottomRow(0), new Act("Memory.New", "NEW GAME", "plus", 0, () => Confirm("New game?", "Replace your current Memory game?", fresh), !board.PendingMismatch));
                if (board.IsSolved && !reported)
                {
                    reported = true;
                    int seconds = Mathf.FloorToInt(clock.Seconds); bool bestTurns = RecordBest(id + ".turns", board.Turns, true);
                    ShowResult(true, "All pairs found!", "A sharp memory.", new[] { new Stat("Turns", board.Turns.ToString(), bestTurns), new Stat("Time", FormatTime(seconds)), new Stat("Best", Best(id + ".turns") + " turns") }, "PLAY AGAIN", fresh);
                }
            };
            IEnumerator FlipClosed(int[] cards)
            {
                var rects = new System.Collections.Generic.List<Transform>();
                foreach (var i in cards) { var card = _root.Find("Board/Memory.Card." + i); if (card != null) rects.Add(card); }
                float time = 0, duration = .1f;
                while (time < duration)
                {
                    time += Time.unscaledDeltaTime; float t = Mathf.Clamp01(time / duration);
                    foreach (var r in rects) if (r != null) r.localScale = new Vector3(Mathf.Max(.02f, 1 - t * t), 1, 1);
                    yield return null;
                }
            }
            IEnumerator HideMismatch()
            {
                yield return new WaitForSeconds(0.8f);
                if (screen != _screenSession) yield break;
                int a = board.First, b = board.Second;
                for (int i = 0; i < board.Cards.Length; i++) if (i == a || i == b) { var card = _root.Find("Board/Memory.Card." + i); if (card != null) UiMotion.Shake(card); }
                yield return new WaitForSeconds(MotionInstant ? 0 : .3f);
                if (screen != _screenSession) yield break;
                board.ResolveMismatch(); Play(Sfx.Flip);
                Sequence(FlipClosed(new[] { a, b }), render);
            }
            render();
        }
    }
}
