using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PocketArcade
{
    // NUMBER CONNECT (83_2248) following the original APK prefab
    // (UIReview/apk-ui-analysis-20261125/83_2248.md) and the decoded poster:
    // page #325873, 5 columns x 8/7/6/5 rows by difficulty, rounded blocks in
    // the serialized palette with dark #424952 numbers and a soft bottom lip,
    // the gold #FFBF2F link line drawn between block centres, the merge preview
    // block above the grid, a labelled yellow Undo power button bottom-right
    // with a count badge, 0.16 s-per-square falls, and the original drag /
    // diagonal / doubling tip texts. Rules: NumberConnectRefBoard
    // (numberconnect.v2; old numberconnect.v1 untouched).
    public sealed partial class PocketArcadeApp
    {
        private NumberConnectRefBoard _numberConnectRef;

        private static readonly Color ConnectLine = new Color32(122, 31, 61, 255);   // burgundy link line
        private static readonly Color ConnectGold = new Color32(255, 197, 61, 255);   // ring and joint dots
        private static readonly Color ConnectTrayRim = Grape.C(0xC9A94B);
        private static readonly Color ConnectTrayFill = Grape.C(0x2B4A73);
        private static readonly Color ConnectTrayDeep = Grape.C(0x1B3354);

        private static Color ConnectTileColor(int power) { return DropTileColor(power); } // Z248Controller._types share the Number Merge colours
        // Dark ink on light blocks (cream, gold, amber ...), white on dark ones: never white on yellow / orange.
        private static Color ConnectTextColor(int power) { return NumGameTileInk(power); }
        private static Color ConnectLipColor(int power) { return NumGameShade(ConnectTileColor(power), .70f); }

        private void ShowReferenceNumberConnect()
        {
            int session = ++_screenSession;
            const string id = "83_2248";
            const string saveKey = "numberconnect.v2";
            int tier = Mathf.Clamp(ReferenceDifficultyFor(id), 0, 4);
            if (_numberConnectRef == null || _numberConnectRef.Tier != tier)
            {
                try { _numberConnectRef = NumberConnectRefBoard.FromSave(SaveStore.Load<NumberConnectRefSave>(saveKey)); if (_numberConnectRef.Tier != tier) throw new ArgumentException("tier"); }
                catch (ArgumentException) { _numberConnectRef = new NumberConnectRefBoard(Environment.TickCount, tier); }
            }
            var board = _numberConnectRef;
            board.Cancel();
            Action save = () => SaveStore.Write(saveKey, board.Save());
            Action newBoard = () => { _numberConnectRef = new NumberConnectRefBoard(Environment.TickCount, tier); SaveStore.Write(saveKey, _numberConnectRef.Save()); };
            Action fresh = () => { newBoard(); ShowReferenceNumberConnect(); };
            bool busy = false, finished = false, sparkled = false;
            int bestAtStart = Mathf.Max(0, Best(id + ".score")), sessionMerges = 0, diagonalLinks = 0, doubleLinks = 0;
            bool diagonalTipShown = SaveStore.GetInt("numberconnect.tip.diagonal", 0) != 0, doubleTipShown = SaveStore.GetInt("numberconnect.tip.double", 0) != 0;
            float H = ReviewHeight, k = H / 1869.59f;

            // ---- Page and shell header ----
            var page = NumGamePage("Reference.NumberConnect");
            _back = () => BackToLobby(id);
            NumGameHeaderButtons(page, "NumberConnect.Back", () => BackToLobby(id), "NumberConnect.Restart",
                () => { if (!busy) Confirm("New game?", "Start a new board? Your best score is kept.", () => { fresh(); AnalyticsRestart(id); }); });
            var pills = NumGameStatPlate(page, PaperT(SortDifficultyNames[tier] + " mode", SortDifficultyNames[tier] + " MODE"), board.Score.ToString(),
                PaperT("All time", "ALL TIME"), Mathf.Max(board.Score, bestAtStart).ToString());

            // ---- Undo: bold paper tool, bottom centre ----
            float powerSize = 104;
            float undoTop = H - 190;
            float undoCy = undoTop + powerSize / 2;
            Action undo = null;
            var undoView = NumGameTool(page, "NumberConnect.Undo", "Undo", "Undo", 308, undoTop, () => undo());
            NumGameCountDot(undoView.Button.transform, board.UndosLeft, powerSize, out undoView.Badge, out undoView.BadgeText);

            // ---- GameView (aspect 0.75, fit) with preview band (118.8 units) above the grid ----
            float containerTop = Mathf.Max(160 * k, 222), containerBottom = undoCy - powerSize / 2 - 38;
            float gvW = Mathf.Min(720, (containerBottom - containerTop) * .75f), gvH = gvW / .75f;
            float gvTop = containerTop + Mathf.Max(0, (containerBottom - containerTop - gvH) / 2), gvX = (720 - gvW) / 2;
            float previewBand = 118.8f * k;
            float gridAreaH = gvH - previewBand;
            float cell = Mathf.Min(gvW / NumberConnectRefBoard.Columns, gridAreaH / board.Rows);
            float gridW = cell * NumberConnectRefBoard.Columns, gridH = cell * board.Rows;
            float gridX = gvX + (gvW - gridW) / 2, gridY = gvTop + previewBand + (gridAreaH - gridH) / 2;
            float tileSize = cell * .86f; // Node scale 0.86
            float trayW = Mathf.Min(720, gridW + 20);
            NumberConnectTray(page, gridX + (gridW - trayW) / 2, gridY - 8, trayW, gridH + 22);
            var grid = Panel(page, new Color(0, 0, 0, 0)); grid.name = "NumberConnect.Board"; Place(grid, gridX, gridY, gridW, gridH);
            var lineLayer = new GameObject("NumberConnect.Line", typeof(RectTransform)).GetComponent<RectTransform>();
            lineLayer.SetParent(grid, false); Place(lineLayer, 0, 0, gridW, gridH);
            var tileLayer = new GameObject("NumberConnect.Tiles", typeof(RectTransform), typeof(RectMask2D)).GetComponent<RectTransform>();
            tileLayer.SetParent(grid, false); Place(tileLayer, -cell * .2f, -cell * .1f, gridW + cell * .4f, gridH + cell * .3f);
            var fx = new GameObject("NumberConnect.Fx", typeof(RectTransform)).GetComponent<RectTransform>();
            fx.SetParent(grid, false); Place(fx, 0, 0, gridW, gridH);
            float layerShift = cell * .2f; // tileLayer is wider than the grid so pops are not clipped at the sides
            Func<int, Vector2> cellPos = i => new Vector2((i % NumberConnectRefBoard.Columns + .5f) * cell, -(i / NumberConnectRefBoard.Columns + .5f) * cell);
            Func<int, Vector2> tilePos = i => cellPos(i) + new Vector2(layerShift, -cell * .1f);
            float previewCy = gvTop + previewBand * .5f;
            RectTransform previewTile = null;

            var tiles = new RectTransform[board.Cells.Length];
            Func<int, RectTransform> makeTile = power => NumbersTile(tileLayer, power, tileSize, ConnectTileColor(power), ConnectTextColor(power), false, ConnectLipColor(power));
            Action rebuild = () =>
            {
                for (int i = 0; i < tiles.Length; i++) { if (tiles[i] != null) Destroy(tiles[i].gameObject); tiles[i] = null; }
                for (int i = 0; i < tiles.Length; i++)
                {
                    tiles[i] = makeTile(board.Cells[i]); tiles[i].name = "NumberConnect.Tile." + i; tiles[i].anchoredPosition = tilePos(i);
                }
            };

            // Selection: white border on chained blocks (Block.border), gold line, preview block of the merge result.
            var lineParts = new List<GameObject>();
            // Sunken box behind the merge preview; shown only while the preview is.
            var previewBox = Panel(page, PaperHair); previewBox.name = "Grape.PreviewBox"; previewBox.GetComponent<Image>().raycastTarget = false;
            Place(previewBox, 360 - tileSize * .65f, previewCy - tileSize * .55f, tileSize * 1.3f, tileSize * 1.1f);
            ReviewPlate(previewBox, PaperHair, tileSize * .2f);
            previewBox.gameObject.SetActive(false);
            Action drawPath = () =>
            {
                foreach (var g in lineParts) if (g != null) Destroy(g);
                lineParts.Clear();
                float thick = Mathf.Max(18 * k, cell * .15f);
                // Soft glow under the whole link, drawn first so the line stays on top.
                Color glowTint = ConnectLine; glowTint.a = .3f;
                for (int n = 1; n < board.Path.Count; n++)
                {
                    Vector2 a = cellPos(board.Path[n]), b = cellPos(board.Path[n - 1]);
                    var halo = NumbersImage(lineLayer, null, glowTint); halo.name = "NumberConnect.Glow";
                    var hr = halo.rectTransform; hr.anchorMin = hr.anchorMax = new Vector2(0, 1); hr.pivot = new Vector2(.5f, .5f);
                    hr.anchoredPosition = (a + b) / 2; hr.sizeDelta = new Vector2((a - b).magnitude, thick * 2.1f);
                    hr.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(a.y - b.y, a.x - b.x) * Mathf.Rad2Deg);
                    lineParts.Add(halo.gameObject);
                }
                for (int n = 0; n < board.Path.Count; n++)
                {
                    Vector2 a = cellPos(board.Path[n]);
                    var dot = NumbersImage(lineLayer, ReviewDisc(), n == 0 ? ConnectGold : ConnectLine); dot.name = "NumberConnect.Joint";
                    var dr = dot.rectTransform; dr.anchorMin = dr.anchorMax = new Vector2(0, 1); dr.pivot = new Vector2(.5f, .5f);
                    dr.anchoredPosition = a; dr.sizeDelta = new Vector2(thick, thick); lineParts.Add(dot.gameObject);
                    if (n == 0) continue;
                    Vector2 b = cellPos(board.Path[n - 1]);
                    var seg = NumbersImage(lineLayer, null, ConnectLine); seg.name = "NumberConnect.Segment";
                    var sr = seg.rectTransform; sr.anchorMin = sr.anchorMax = new Vector2(0, 1); sr.pivot = new Vector2(.5f, .5f);
                    sr.anchoredPosition = (a + b) / 2; sr.sizeDelta = new Vector2((a - b).magnitude, thick);
                    sr.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(a.y - b.y, a.x - b.x) * Mathf.Rad2Deg);
                    lineParts.Add(seg.gameObject);
                }
                for (int i = 0; i < tiles.Length; i++)
                {
                    if (tiles[i] == null) continue;
                    bool on = board.Path.Contains(i);
                    var border = tiles[i].Find("Border");
                    if (on && border == null)
                    {
                        var ring = Panel(tiles[i], ConnectGold); ring.name = "Border"; ring.GetComponent<Image>().raycastTarget = false;
                        Place(ring, -tileSize * .05f, -tileSize * .05f, tileSize * 1.1f, tileSize * 1.16f); ReviewPlate(ring, ConnectGold, tileSize * .24f);
                        ring.SetAsFirstSibling();
                        tiles[i].localScale = Vector3.one * 1.06f;
                    }
                    else if (!on && border != null) { Destroy(border.gameObject); tiles[i].localScale = Vector3.one; }
                }
                if (previewTile != null) { Destroy(previewTile.gameObject); previewTile = null; }
                int preview = board.PreviewPower;
                previewBox.gameObject.SetActive(preview > 0);
                if (preview > 0)
                {
                    previewTile = NumbersTile(page, preview, tileSize * .8f, ConnectTileColor(preview), ConnectTextColor(preview), false, ConnectLipColor(preview));
                    previewTile.name = "NumberConnect.Preview"; previewTile.anchoredPosition = new Vector2(360, -previewCy);
                }
            };

            Func<bool> alive = () => session == _screenSession && page != null;
            Action log = () =>
            {
                Debug.Log("ReferenceNumberConnect tier=" + tier + " rows=" + board.Rows + " score=" + board.Score + " best=" + Mathf.Max(0, Best(id + ".score"))
                    + " undos=" + board.UndosLeft + " merges=" + board.Merges + " path=" + string.Join("-", board.Path.ConvertAll(i => i.ToString()).ToArray())
                    + " preview=" + NumberConnectRefBoard.Value(board.PreviewPower) + " min=" + NumberConnectRefBoard.Value(board.MinPower)
                    + " high=" + NumberConnectRefBoard.Value(board.HighPower) + " moves=" + board.HasMoves
                    + " cells=" + string.Join(",", Array.ConvertAll(board.Cells, p => NumberConnectRefBoard.Value(p).ToString())));
            };
            Action updateScores = () =>
            {
                if (board.Score > Best(id + ".score")) RecordBest(id + ".score", board.Score, false);
                pills[0].text = board.Score.ToString();
                pills[1].text = Mathf.Max(0, Best(id + ".score")).ToString();
                if (!sparkled && board.Score > bestAtStart && bestAtStart > 0)
                {
                    sparkled = true;
                    if (!MotionInstant) NumbersSparkle(page, 447, 124, PaperAccent);
                }
                NumGameToolActive(undoView, board.CanUndo && !finished);
                if (undoView.BadgeText != null) undoView.BadgeText.text = board.UndosLeft.ToString();
            };
            Action showGameOver = () =>
            {
                finished = true; busy = false;
                int score = board.Score, best = Mathf.Max(0, Best(id + ".score"));
                NumGameToolActive(undoView, false);
                Debug.Log("ReferenceNumberConnect gameover score=" + score + " best=" + best);
                StartCoroutine(ResultAfter(session, MotionInstant ? 0 : .9f, () => NumbersGameOver("NumberConnect", tier, score, best, score > 0 && score >= best && score > bestAtStart,
                    () => { fresh(); AnalyticsNextLevel(id); }, () => { newBoard(); BackToLobby(id); })));
            };
            Action afterMove = () =>
            {
                rebuild(); drawPath(); busy = false;
                updateScores(); save(); log();
                AnalyticsScore(id, board.Score);
                if (!board.HasMoves) { AnalyticsLoss(id, board.Score); showGameOver(); return; }
                // Original tips (canSwipeDiagonallyToast / canDoubleNumberToast); trigger counts are our design.
                if (!MotionInstant && !diagonalTipShown && sessionMerges >= 6 && diagonalLinks == 0)
                {
                    diagonalTipShown = true; SaveStore.SetInt("numberconnect.tip.diagonal", 1);
                    ShellToast(page, "Remember that you can also connect blocks diagonally!", "diagonally", 3.6f);
                }
                else if (!MotionInstant && !doubleTipShown && sessionMerges >= 10 && doubleLinks == 0)
                {
                    doubleTipShown = true; SaveStore.SetInt("numberconnect.tip.double", 1);
                    ShellToast(page, "Note that after the first two blocks in a sequence, for each following block you can use either the same number as the previous block, or double the previous block's number.\ne.g.: 2-2-4-8-8.", "double", 5f);
                    NumbersFitToast(page);
                }
            };

            Action commit = () =>
            {
                if (busy || finished) return;
                if (board.Path.Count < 2) { board.Cancel(); drawPath(); return; }
                var path = board.Path.ToArray();
                for (int n = 1; n < path.Length; n++)
                {
                    int a = path[n - 1], b = path[n];
                    if (a % NumberConnectRefBoard.Columns != b % NumberConnectRefBoard.Columns && a / NumberConnectRefBoard.Columns != b / NumberConnectRefBoard.Columns) diagonalLinks++;
                    if (board.Cells[b] == board.Cells[a] + 1) doubleLinks++;
                }
                var result = board.Commit();
                if (result == null) { drawPath(); return; }
                sessionMerges++;
                if (MotionInstant) { Play(Sfx.Merge); afterMove(); return; }
                busy = true;
                foreach (var g in lineParts) if (g != null) Destroy(g);
                lineParts.Clear();
                if (previewTile != null) { Destroy(previewTile.gameObject); previewTile = null; }
                previewBox.gameObject.SetActive(false);
                StartCoroutine(NumberConnectPlay(alive, result, tiles, tileLayer, fx, makeTile, tilePos, cellPos, cell, tileSize, page, afterMove));
            };

            Action<int> tapCell = i =>
            {
                if (session != _screenSession || busy || finished || _root.Find("ConfirmationOverlay") != null) return;
                if (board.Path.Count == 0) { if (board.Begin(i)) Play(Sfx.Tap); }
                else if (i == board.Last && board.Path.Count >= 2) { commit(); return; }
                else if (board.Extend(i)) Play(Sfx.Tap);
                else if (board.Begin(i)) Play(Sfx.Tap);
                drawPath(); log();
            };

            // Cell buttons for tests (pointer input goes to the drag handler on the board).
            for (int i = 0; i < board.Cells.Length; i++)
            {
                int index = i;
                var b = ReviewButton(grid, "NumberConnect.Cell." + i, "", new Color(0, 0, 0, 0), () => tapCell(index),
                    (i % NumberConnectRefBoard.Columns) * cell, (i / NumberConnectRefBoard.Columns) * cell, cell, cell);
                foreach (var g in b.GetComponentsInChildren<Graphic>()) g.raycastTarget = false;
            }
            grid.GetComponent<Image>().raycastTarget = true;

            // Drag across neighbours (8 directions). A cell is entered only near its centre so diagonals are easy.
            Func<Vector2, bool, int> hit = (p, strict) =>
            {
                int c = Mathf.FloorToInt(p.x / cell), r = Mathf.FloorToInt(p.y / cell);
                if (c < 0 || r < 0 || c >= NumberConnectRefBoard.Columns || r >= board.Rows) return -1;
                int i = r * NumberConnectRefBoard.Columns + c;
                if (strict)
                {
                    Vector2 centre = new Vector2((c + .5f) * cell, (r + .5f) * cell);
                    if ((p - centre).magnitude > cell * .42f) return -1;
                }
                return i;
            };
            var input = UiMotion.Ensure<NumbersDragInput>(grid.gameObject);
            input.Down = p =>
            {
                if (busy || finished || _root.Find("ConfirmationOverlay") != null) return;
                int i = hit(p, false);
                if (i >= 0 && board.Begin(i)) { Play(Sfx.Tap); drawPath(); }
            };
            input.Move = p =>
            {
                if (busy || finished || board.Path.Count == 0) return;
                int i = hit(p, true);
                if (i < 0 || i == board.Last) return;
                if (board.Extend(i)) { Play(Sfx.Tap); drawPath(); } // pianoSound per link
            };
            input.Up = p =>
            {
                if (busy || finished) return;
                if (board.Path.Count >= 2) commit();
                else { board.Cancel(); drawPath(); }
                log();
            };

            undo = () =>
            {
                if (session != _screenSession || busy || finished || !board.CanUndo) return;
                if (!board.Undo()) return;
                Play(Sfx.Tap); // undoSound Terra_1
                rebuild(); drawPath(); updateScores(); save(); log();
                AnalyticsScore(id, board.Score);
            };

            rebuild(); drawPath(); updateScores();
            // First-play tip: the original drag instruction text.
            bool freshBoard = board.Merges == 0 && board.Score == 0;
            if (freshBoard && !MotionInstant)
                StartCoroutine(ResultAfter(session, 2.5f, () =>
                {
                    if (board.Merges == 0 && !finished && board.Path.Count == 0)
                        ShellToast(page, "DRAG your finger over neighbouring blocks to form a sequence of blocks, starting with a matching pair, and then matching or doubling with each additional number.", "DRAG", 5f);
                    NumbersFitToast(page);
                }));
            save(); log();
            if (!board.HasMoves) showGameOver();
        }

        // Navy board with a gold rim, a soft shadow and a darker sunken surface (decoration only).
        private void NumberConnectTray(Transform parent, float x, float y, float w, float h)
        {
            var root = new GameObject("NumberConnect.Tray", typeof(RectTransform)).GetComponent<RectTransform>();
            root.SetParent(parent, false); Place(root, x - 14, y - 14, w + 28, h + 28);
            float rw = w + 28, rh = h + 28;
            var shadow = Panel(root, new Color(.14f, .1f, .15f, ReferenceDarkMode ? 0f : .22f)); Place(shadow, 0, 10, rw, rh);
            ReviewPlate(shadow, shadow.GetComponent<Image>().color, 40); shadow.GetComponent<Image>().raycastTarget = false;
            var rim = Panel(root, ConnectTrayRim); Place(rim, 0, 0, rw, rh); ReviewPlate(rim, ConnectTrayRim, 40); rim.GetComponent<Image>().raycastTarget = false;
            var body = Panel(root, ConnectTrayFill); Place(body, 5, 5, rw - 10, rh - 10); ReviewPlate(body, ConnectTrayFill, 36); body.GetComponent<Image>().raycastTarget = false;
            var deep = Panel(root, ConnectTrayDeep); Place(deep, 14, 14, rw - 28, rh - 28); ReviewPlate(deep, ConnectTrayDeep, 28); deep.GetComponent<Image>().raycastTarget = false;
        }

        // Chain blocks fly into the last block, which pops with the merged
        // value; then eliminations, gravity (fallTimePerSq 0.16) and new blocks.
        private IEnumerator NumberConnectPlay(Func<bool> alive, NumberConnectRefResult result, RectTransform[] tiles, RectTransform tileLayer, RectTransform fx,
            Func<int, RectTransform> makeTile, Func<int, Vector2> tilePos, Func<int, Vector2> cellPos, float cell, float tileSize, RectTransform page, Action done)
        {
            int end = result.ResultCell;
            Vector2 target = tilePos(end);
            var flying = new List<RectTransform>(); var starts = new List<Vector2>();
            foreach (int i in result.Path) if (i != end && tiles[i] != null) { flying.Add(tiles[i]); starts.Add(tiles[i].anchoredPosition); tiles[i].SetAsLastSibling(); }
            Play(Sfx.Pop);
            yield return NumbersTween(alive, .16f, t =>
            {
                float e = t * t;
                for (int n = 0; n < flying.Count; n++) if (flying[n] != null) { flying[n].anchoredPosition = Vector2.Lerp(starts[n], target, e); flying[n].localScale = Vector3.one * Mathf.Lerp(1, .7f, e); }
            });
            foreach (int i in result.Path) { if (tiles[i] != null) Destroy(tiles[i].gameObject); tiles[i] = null; }
            var merged = makeTile(result.ResultPower); merged.name = "NumberConnect.Tile." + end; merged.anchoredPosition = target; tiles[end] = merged;
            Play(Sfx.Merge);
            Vector2 fxAt = cellPos(end);
            var glow = NutsFxImage(fx, Art.Glow, new Color(1, 1, 1, .85f), fxAt.x, -fxAt.y, tileSize * 1.6f, tileSize * 1.6f);
            var gp = glow.gameObject.AddComponent<NutsFxParticle>(); gp.Life = .4f; gp.FadeIn = .04f; gp.FadeOut = .28f; gp.Grow = .4f;
            for (int n = 0; n < 8; n++)
            {
                float a = n * Mathf.PI / 4 + .2f;
                var star = NutsFxStar(fx, n % 2 == 0 ? ConnectGold : ConnectLine, fxAt.x + Mathf.Cos(a) * tileSize * .3f, -fxAt.y - Mathf.Sin(a) * tileSize * .3f, 10 + n % 3 * 4);
                var p = star.gameObject.AddComponent<NutsFxParticle>();
                p.Velocity = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * cell * 2; p.Life = .5f; p.FadeOut = .3f; p.Spin = 180;
            }
            NumbersFlyText(fx, "+" + result.Points, fxAt + new Vector2(0, cell * .3f), Color.white, Mathf.RoundToInt(cell * .3f));
            yield return NumbersTween(alive, .22f, t => { if (merged != null) merged.localScale = Vector3.one * (t < .45f ? Mathf.Lerp(.8f, 1.18f, t / .45f) : Mathf.Lerp(1.18f, 1, (t - .45f) / .55f)); });
            if (result.NewHigh && result.ResultPower >= 7)
            {
                Play(Sfx.Good); // newHighSound "Success"
                NumbersRing(fx, fxAt, tileSize * 1.2f, Color.white);
            }
            if (result.Reached2048) NumberConnect2048(page);
            if (result.Eliminated.Length > 0)
            {
                Play(Sfx.Win); // eliminationSound "Win"
                foreach (int i in result.Eliminated)
                {
                    if (tiles[i] == null) continue;
                    Vector2 at = cellPos(i);
                    NumbersRing(fx, at, tileSize, Color.white);
                    var beam = NutsFxImage(fx, Art.Glow, new Color(1, 1, 1, .7f), at.x, -at.y, tileSize * .5f, cell * 3);
                    var bp = beam.gameObject.AddComponent<NutsFxParticle>(); bp.Life = .5f; bp.FadeOut = .35f;
                }
                var gone = new List<RectTransform>();
                foreach (int i in result.Eliminated) if (tiles[i] != null) { gone.Add(tiles[i]); tiles[i] = null; }
                yield return NumbersTween(alive, .3f, t => { foreach (var g in gone) if (g != null) g.localScale = Vector3.one * (1 - t); });
                foreach (var g in gone) if (g != null) Destroy(g.gameObject);
            }
            // Gravity and refill: everything falls together, 0.16 s per square (capped).
            var movers = new List<RectTransform>(); var from = new List<Vector2>(); var to = new List<Vector2>(); var durations = new List<float>();
            var next = new RectTransform[tiles.Length];
            for (int n = 0; n < result.FallFrom.Length; n++)
            {
                var t = tiles[result.FallFrom[n]];
                if (t == null) continue;
                movers.Add(t); from.Add(t.anchoredPosition); to.Add(tilePos(result.FallTo[n]));
                durations.Add(Mathf.Min(.16f * Mathf.Abs(result.FallTo[n] / NumberConnectRefBoard.Columns - result.FallFrom[n] / NumberConnectRefBoard.Columns), .64f));
                next[result.FallTo[n]] = t; t.name = "NumberConnect.Tile." + result.FallTo[n];
            }
            for (int i = 0; i < tiles.Length; i++)
            {
                bool movedAway = Array.IndexOf(result.FallFrom, i) >= 0;
                if (tiles[i] != null && !movedAway && next[i] == null) next[i] = tiles[i];
            }
            // New blocks enter from above the grid, stacked per column.
            var spawnCount = new int[NumberConnectRefBoard.Columns];
            foreach (int i in result.Spawned) spawnCount[i % NumberConnectRefBoard.Columns]++;
            var board = _numberConnectRef;
            foreach (int i in result.Spawned)
            {
                if (board == null) break;
                int c = i % NumberConnectRefBoard.Columns, r = i / NumberConnectRefBoard.Columns;
                var t = makeTile(board.Cells[i]); t.name = "NumberConnect.Tile." + i;
                Vector2 dest = tilePos(i), start = dest + new Vector2(0, spawnCount[c] * cell);
                t.anchoredPosition = start;
                movers.Add(t); from.Add(start); to.Add(dest); durations.Add(Mathf.Min(.16f * spawnCount[c], .64f)); next[i] = t;
            }
            Array.Copy(next, tiles, tiles.Length);
            float longest = 0; foreach (float d in durations) longest = Mathf.Max(longest, d);
            if (movers.Count > 0)
                yield return NumbersTween(alive, longest, t =>
                {
                    for (int n = 0; n < movers.Count; n++)
                    {
                        if (movers[n] == null) continue;
                        float u = Mathf.Clamp01(t * longest / Mathf.Max(.01f, durations[n]));
                        movers[n].anchoredPosition = Vector2.Lerp(from[n], to[n], u * u);
                    }
                });
            if (movers.Count > 0) Play(Sfx.Place);
            yield return new WaitForSeconds(.05f);
            if (alive()) done();
        }

        // Long original tip texts: let the shared toast label shrink to fit its box.
        private static void NumbersFitToast(RectTransform page)
        {
            for (int i = page.childCount - 1; i >= 0; i--)
            {
                var child = page.GetChild(i);
                if (child.name != "Shell.Toast") continue;
                foreach (var label in child.GetComponentsInChildren<Text>())
                {
                    label.resizeTextForBestFit = true; label.resizeTextMinSize = 18; label.resizeTextMaxSize = label.fontSize;
                }
                return;
            }
        }

        // First 2048 block (winScore 2048): large white digits pop over the page,
        // like the APK 2048Success digits; play continues.
        private void NumberConnect2048(RectTransform page)
        {
            Play(Sfx.Win);
            var layer = new GameObject("NumberConnect.2048", typeof(RectTransform), typeof(CanvasGroup)).GetComponent<RectTransform>();
            layer.SetParent(page, false); Place(layer, 0, ReviewHeight * .38f, 720, 220);
            const string text = "2048";
            for (int n = 0; n < text.Length; n++)
            {
                var digit = ReviewText(layer, text[n].ToString(), 120 + n * 120, 0, 120, 220, 170, PaperAccent); digit.alignment = TextAnchor.MiddleCenter;
                NumbersOutline(digit, 4);
                if (!MotionInstant) UiMotion.Pop(digit, n * .08f, .3f);
            }
            if (MotionInstant) { Destroy(layer.gameObject, .1f); return; }
            for (int n = 0; n < 14; n++)
            {
                float a = n * Mathf.PI * 2 / 14;
                var star = NutsFxStar(layer, n % 2 == 0 ? ConnectGold : ConnectLine, 360 + Mathf.Cos(a) * 120, 110 - Mathf.Sin(a) * 60, 16);
                var p = star.gameObject.AddComponent<NutsFxParticle>(); p.Delay = .25f;
                p.Velocity = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 260; p.Life = .8f; p.FadeOut = .4f; p.Spin = 180;
            }
            StartCoroutine(ShellFadeAway(layer.GetComponent<CanvasGroup>(), 1.9f, .4f));
        }
    }
}
