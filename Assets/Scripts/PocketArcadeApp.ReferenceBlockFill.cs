using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace PocketArcade
{
    // Block Fill (108_FILL) following the user's 2026-11-24 recording
    // (UIReview/specs-20261124/108_FILL.md) and the APK prefab sheet
    // (UIReview/apk-ui-analysis-20261124/108_FILL.md): flat slate page, separate
    // grey tiles (114 units at 125.4 pitch, centred on 360,766), start tile with
    // a darker disc, a 45-unit round-jointed line whose tip follows the finger,
    // a translucent finger halo, Restart greyed until a line is committed, a
    // pink Hint power button with a count badge, then star pop, start dot and a
    // white wave along the path before the shared level transition. The same
    // screen drives Multi-Color Fill (PocketArcadeApp.ReferenceMultiFill.cs).
    // Rules/generator: BlockFillRefModels.cs. All graphics are drawn here.
    public sealed partial class PocketArcadeApp
    {
        private FillRefBoard _blockFillRef, _multiFillRef;
        private Func<int[], bool> _fillRefDrag;
        private Func<int, int[]> _fillRefSolution;
        private const int FillHintsPerLevel = 2;
        private static readonly Color FillPage = Grape.C(0x221638);        // #28323B
        private static readonly Color FillEmpty = Grape.C(0x554278);       // #5E5C5F
        private static readonly Color FillWaveEdge = Grape.C(0xBE9BFF); // #8D8D85

        private sealed class FillColors
        {
            public Color Tile, Line, Dark, Wave, Flash;
        }

        private static Color FillHex(int rgb)
        {
            return new Color32((byte)((rgb >> 16) & 255), (byte)((rgb >> 8) & 255), (byte)(rgb & 255), 255);
        }

        private static FillColors FillSet(int tile, int line, int dark, int wave)
        {
            var set = new FillColors { Tile = FillHex(tile), Line = FillHex(line), Dark = FillHex(dark), Wave = FillHex(wave) };
            set.Flash = Color.Lerp(set.Tile, Color.white, .45f);
            return set;
        }

        // One colour per level. Pink (level 3) and orange (level 4) are the
        // recorded Medium colours; green comes from Multi-Color Fill; the
        // others and the order are our own.
        private static readonly FillColors[] BlockFillPalette = {
            FillSet(0x95C863, 0x6DA43C, 0x253312, 0xF0F49D),
            FillSet(0x7DB8F2, 0x4A8FD8, 0x14304D, 0xDDEEFF),
            FillSet(0xF393C0, 0xD26FA0, 0x432338, 0xFAE6FA),
            FillSet(0xFF834D, 0xE56B3C, 0x4A2213, 0xFFE3C4),
            FillSet(0xB792E6, 0x9068C9, 0x2E1B47, 0xEFE2FF),
            FillSet(0xF6D04D, 0xDCAE22, 0x4A3A08, 0xFFF7C9),
            FillSet(0x63D2C3, 0x34AE9D, 0x0F3A34, 0xD9FFF8)
        };

        // UI test path for Block Fill / Multi-Color Fill: presses the first
        // cell (row * columns + column), drags through the others and releases.
        // Returns true when any line changed.
        public bool ReferenceFillDrag(int[] cells)
        {
            return _fillRefDrag != null && cells != null && cells.Length > 0 && _fillRefDrag(cells);
        }

        // The generator's witness for one line (null when no fill screen).
        public int[] ReferenceFillSolution(int line)
        {
            return _fillRefSolution == null ? null : _fillRefSolution(line);
        }

        private void ShowReferenceBlockFill() { ShowReferenceFill(false); }

        private void ShowReferenceFill(bool multi)
        {
            int session = ++_screenSession;
            string id = multi ? "108_FILL2" : "108_FILL";
            string game = multi ? "MultiFill" : "BlockFill";
            string saveKey = multi ? "multifill.v2" : "blockfill.v2";
            int tier = Mathf.Clamp(ReferenceDifficultyFor(id), 0, FillRefBoard.Tiers - 1);
            int level = Level(id);
            var board = multi ? _multiFillRef : _blockFillRef;
            if (board == null || board.Tier != tier || board.Level != level)
            {
                board = null;
                var saved = SaveStore.Load<FillRefSave>(saveKey);
                if (saved != null && saved.tier == tier && saved.level == level && saved.multi == (multi ? 1 : 0))
                {
                    try { board = FillRefBoard.FromSave(saved); } catch (ArgumentException) { board = null; }
                }
                if (board == null) board = FillRefBoard.Create(LevelSeed(id, level) + tier * 101, tier, level, multi);
                if (multi) _multiFillRef = board; else _blockFillRef = board;
            }
            Action save = () => SaveStore.Write(saveKey, board.Save());
            save();
            string hintsKey = saveKey + ".hints", hintLevelKey = saveKey + ".hintlevel";
            if (SaveStore.GetInt(hintLevelKey, 0) != level * 10 + tier)
            {
                SaveStore.SetInt(hintLevelKey, level * 10 + tier); SaveStore.SetInt(hintsKey, FillHintsPerLevel);
            }
            Action nextLevel = () =>
            {
                SetLevel(id, Level(id) + 1);
                if (multi) _multiFillRef = null; else _blockFillRef = null;
                ShowReferenceFill(multi);
            };
            Func<int, FillColors> colors = l => multi ? MultiFillPalette[l % MultiFillPalette.Length]
                : BlockFillPalette[(level - 1) % BlockFillPalette.Length];

            // ---- Header (f00060): Back, pill + "Level N", Restart ----
            var page = ReviewPage(FillPage, "Reference." + game);
            _back = () => BackToLobby(id);
            ReviewCircle(page, game + ".Back", "chevron0", null, 18, 112, 96, Color.white, ReviewPink, _back);
            bool finished = board.IsSolved;
            var restart = ReviewCircle(page, game + ".Restart", "restart", null, 605, 112, 96, Color.white, ReviewPink, () =>
            {
                if (session != _screenSession) return;
                board.ClearAll(); save(); Play(Sfx.Tap); ShowReferenceFill(multi);
                AnalyticsRestart(id);
            });
            // Recorded: inactive (grey) until a line has been committed.
            restart.interactable = board.AnyLineDrawn;
            ShellLevelHeader(page, SortDifficultyNames[Mathf.Clamp(tier, 0, SortDifficultyNames.Length - 1)], "Level " + level, false);

            // ---- Board: fixed 114-unit tiles at 125.4 pitch, shrunk only to fit ----
            int cols = board.Columns, rows = board.Rows;
            float top = 250, bottom = Mathf.Max(top + 300, ReviewHeight - 290);
            float pitch = Mathf.Min(125.4f, Mathf.Min(712f / cols, (bottom - top) / rows));
            float k = pitch / 125.4f, tileSize = 114f * k, gap = pitch - tileSize;
            float boardW = cols * pitch - gap, boardH = rows * pitch - gap;
            float cy = Mathf.Clamp(766 + (ReviewHeight - 1612) * .5f, top + boardH / 2, Mathf.Max(top + boardH / 2, bottom - boardH / 2));
            float bx = (720 - boardW) / 2, by = cy - boardH / 2;
            GrapeTray(page, bx - 10, by - 8, boardW + 20, boardH + 24, Grape.C(0x150C2A), Grape.C(0x7B52C0), 14, 32);
            var area = Panel(page, new Color(1, 1, 1, 0)); area.name = game + ".Board";
            Place(area, bx, by, boardW, boardH);
            area.GetComponent<Image>().raycastTarget = true;
            Func<int, Vector2> centre = c => new Vector2(c % cols * pitch + tileSize / 2, c / cols * pitch + tileSize / 2);
            Func<Vector2, int> cellAt = p =>
            {
                int x = Mathf.FloorToInt((p.x + gap / 2) / pitch), y = Mathf.FloorToInt((p.y + gap / 2) / pitch);
                return x < 0 || y < 0 || x >= cols || y >= rows ? -1 : y * cols + x;
            };
            Func<string, RectTransform> layer = name =>
            {
                var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
                rect.SetParent(area, false); TopLeft(rect, boardW, boardH); return rect;
            };

            var tiles = new Image[cols * rows];
            var tileLayer = layer(game + ".Tiles");
            for (int c = 0; c < cols * rows; c++)
            {
                if (!board.IsTile(c)) continue;
                // Raised look: a darker lip under each tile (decoration only).
                var lip = Panel(tileLayer, Grape.C(0x32244E)); lip.name = game + ".Lip." + c;
                Place(lip, c % cols * pitch, c / cols * pitch + 8 * k, tileSize, tileSize); ReviewPlate(lip, Grape.C(0x32244E), 13 * k);
                lip.GetComponent<Image>().raycastTarget = false;
                var tile = Panel(tileLayer, FillEmpty); tile.name = game + ".Cell." + c;
                Place(tile, c % cols * pitch, c / cols * pitch, tileSize, tileSize); ReviewPlate(tile, FillEmpty, 13 * k);
                tiles[c] = tile.GetComponent<Image>(); tiles[c].raycastTarget = false;
                GrapeGloss(tile, 13 * k);
            }
            var hintLine = FillLine(layer(game + ".HintLayer"), game + ".HintLine", boardW, boardH, 45 * k, Color.clear);
            hintLine.gameObject.SetActive(false);
            var lineLayer = layer(game + ".Lines");
            var lines = new FillLineGraphic[board.Lines];
            for (int l = 0; l < board.Lines; l++) lines[l] = FillLine(lineLayer, game + ".Line." + l, boardW, boardH, 45 * k, colors(l).Line);
            var discLayer = layer(game + ".Discs");
            for (int l = 0; l < board.Lines; l++)
            {
                Vector2 s = centre(board.Start(l));
                Color startGlow = colors(l).Line; startGlow.a = .6f;
                GrapeGlow(discLayer, s.x - 95 * k, s.y - 95 * k, 190 * k, 190 * k, startGlow);
                NutsFxImage(discLayer, ReviewDisc(), Color.white, s.x, s.y, 102 * k, 102 * k).name = game + ".StartRim." + l;
                var disc = NutsFxImage(discLayer, ReviewDisc(), colors(l).Line, s.x, s.y, 94 * k, 94 * k);
                disc.name = game + ".Start." + l;
            }
            var fxLayer = layer(game + ".Fx");
            var halo = NutsFxImage(area, ReviewDisc(), Color.clear, 0, 0, 135 * k, 135 * k);
            halo.name = game + ".Halo"; halo.gameObject.SetActive(false);

            int active = -1;
            bool down = false;
            Vector2 finger = Vector2.zero;
            Action refresh = () =>
            {
                for (int c = 0; c < tiles.Length; c++)
                {
                    if (tiles[c] == null) continue;
                    int owner = board.Owner(c);
                    tiles[c].color = owner >= 0 ? colors(owner).Tile : FillEmpty;
                }
                for (int l = 0; l < board.Lines; l++)
                {
                    var points = new List<Vector2>();
                    foreach (int c in board.Path(l)) points.Add(centre(c));
                    if (l == active && down)
                    {
                        // The rounded tip follows the finger inside the current tile.
                        Vector2 tip = centre(board.Tip(l));
                        float reach = tileSize * .32f;
                        points.Add(new Vector2(Mathf.Clamp(finger.x, tip.x - reach, tip.x + reach), Mathf.Clamp(finger.y, tip.y - reach, tip.y + reach)));
                    }
                    lines[l].SetPoints(points);
                }
            };
            refresh();

            Action log = () =>
            {
                var map = new System.Text.StringBuilder();
                for (int c = 0; c < cols * rows; c++)
                {
                    if (c > 0 && c % cols == 0) map.Append('/');
                    int start = board.StartLine(c);
                    map.Append(!board.IsTile(c) ? '.' : start >= 0 ? (char)('0' + start) : '#');
                }
                Debug.Log("Reference" + game + " level=" + level + " tier=" + tier + " grid=" + cols + "x" + rows + " tiles=" + board.TileCount
                    + " filled=" + board.FilledCount + " lines=" + board.Lines + " drawn=" + board.AnyLineDrawn + " hints=" + SaveStore.GetInt(hintsKey, FillHintsPerLevel)
                    + " solved=" + board.IsSolved + " map=" + map + " geometry=" + Mathf.RoundToInt(bx) + "," + Mathf.RoundToInt(by) + "," + pitch.ToString("0.0"));
            };

            ShellPowerButton hint = null;
            Action complete = null;
            Action<int, int> flash = (cell, l) =>
            {
                // Recorded fill flash: a lighter inner square fading in ~0.25 s.
                if (MotionInstant || tiles[cell] == null) return;
                Vector2 p = centre(cell);
                var square = NutsFxImage(tileLayer, null, colors(l).Flash, p.x, p.y, tileSize * .72f, tileSize * .72f);
                ReviewPlate(square, colors(l).Flash, 5 * k);
                var fx = square.gameObject.AddComponent<NutsFxParticle>(); fx.Life = .28f; fx.FadeIn = .01f; fx.FadeOut = .24f;
            };
            Action<int> walk = target =>
            {
                for (int guard = 0; guard < 64 && !finished && active >= 0; guard++)
                {
                    int tip = board.Tip(active);
                    if (target == tip) return;
                    if (board.IndexInPath(active, target) >= 0)
                    {
                        // Dragging back pulls the line back; tiles turn grey again.
                        board.StepTo(active, target); Play(Sfx.Tap); return;
                    }
                    int dx = target % cols - tip % cols, dy = target / cols - tip / cols;
                    int horizontal = dx == 0 ? -1 : tip + Math.Sign(dx), vertical = dy == 0 ? -1 : tip + Math.Sign(dy) * cols;
                    int first = Mathf.Abs(dx) >= Mathf.Abs(dy) ? horizontal : vertical, second = first == horizontal ? vertical : horizontal;
                    int step = first >= 0 && board.CanAppend(active, first) ? first : second >= 0 && board.CanAppend(active, second) ? second : -1;
                    if (step < 0) return;
                    board.StepTo(active, step);
                    flash(step, active); Play(Sfx.Tap);
                    if (board.IsSolved) { complete(); return; }
                }
            };
            Action<Vector2> moveHalo = p => { halo.anchoredPosition = new Vector2(p.x, -p.y); };
            Action<Vector2> onDown = p =>
            {
                if (session != _screenSession || finished) return;
                hintLine.gameObject.SetActive(false);
                int cell = cellAt(p);
                if (cell < 0 || !board.IsTile(cell)) return;
                int line = board.Press(cell);
                if (line < 0) return;
                active = line; down = true; finger = p;
                var tint = colors(line).Line; tint.a = .38f;
                halo.GetComponent<Image>().color = tint; halo.gameObject.SetActive(true); halo.SetAsLastSibling(); moveHalo(p);
                Play(Sfx.Tap); refresh();
            };
            Action<Vector2> onMove = p =>
            {
                if (session != _screenSession || active < 0 || finished) return;
                finger = p; moveHalo(p);
                int cell = cellAt(p);
                if (cell >= 0 && board.IsTile(cell)) walk(cell);
                if (!finished) refresh();
            };
            Action<Vector2> onUp = p =>
            {
                if (session != _screenSession || active < 0) return;
                active = -1; down = false; halo.gameObject.SetActive(false);
                refresh(); save();
                restart.interactable = board.AnyLineDrawn;
                log();
            };

            complete = () =>
            {
                if (finished) return;
                finished = true; active = -1; down = false; halo.gameObject.SetActive(false);
                AnalyticsWin(id);
                refresh(); save(); log();
                // Recorded: Restart turns active the moment the last tile fills.
                restart.interactable = true;
                if (hint != null) hint.SetActive(false);
                Play(Sfx.Good);
                Action result = () => ShowResult(true, "Level " + level + " clear!", "Every tile is filled.", null, "NEXT LEVEL", nextLevel);
                if (MotionInstant) StartCoroutine(ResultAfter(session, .05f, result));
                else StartCoroutine(FillCompletion(session, board, discLayer, fxLayer, tiles, centre, colors, k, multi, result));
            };

            // ---- Hint: pink power button at (628, 1407), 100 units, count badge ----
            int hintsLeft = SaveStore.GetInt(hintsKey, FillHintsPerLevel);
            hint = ShellPower(page, game + ".Hint", "Hint", null, 628, ReviewHeight - 205, 100, ShellYellow, () =>
            {
                if (session != _screenSession || finished || active >= 0) return;
                int left = SaveStore.GetInt(hintsKey, FillHintsPerLevel);
                int line, keep;
                if (left <= 0 || !board.Hint(out line, out keep)) return;
                int[] stretch = board.ApplyHint(line, keep, 3);
                AnalyticsHint(id);
                SaveStore.SetInt(hintsKey, left - 1); save();
                refresh();
                // Suggested next moves drawn as a translucent line (APK HintLineRenderer).
                var points = new List<Vector2>();
                foreach (int c in stretch) points.Add(centre(c));
                var tint = colors(line).Line; tint.a = .55f;
                hintLine.color = tint; hintLine.SetPoints(points); hintLine.gameObject.SetActive(true);
                if (hint.BadgeText != null) hint.BadgeText.text = (left - 1).ToString();
                hint.SetActive(left - 1 > 0);
                restart.interactable = board.AnyLineDrawn;
                Play(Sfx.Pop); log();
            }, ShellBadge.Count, hintsLeft);
            hint.SetActive(hintsLeft > 0 && !finished);

            var input = area.gameObject.AddComponent<FillDragInput>();
            input.Down = onDown; input.Move = onMove; input.Up = onUp;

            _fillRefDrag = cells =>
            {
                if (session != _screenSession) return false;
                string before = string.Join(",", board.Save().pathData);
                onDown(centre(cells[0]));
                for (int i = 1; i < cells.Length; i++) onMove(centre(cells[i]));
                onUp(centre(cells[cells.Length - 1]));
                return before != string.Join(",", board.Save().pathData);
            };
            _fillRefSolution = l => session == _screenSession && l >= 0 && l < board.Lines ? board.Solution(l) : null;

            log();
            if (finished)
                StartCoroutine(ResultAfter(session, MotionInstant ? .05f : .3f,
                    () => ShowResult(true, "Level " + level + " clear!", "Every tile is filled.", null, "NEXT LEVEL", nextLevel)));
        }

        private FillLineGraphic FillLine(RectTransform parent, string name, float width, float height, float stroke, Color color)
        {
            var line = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(FillLineGraphic)).GetComponent<FillLineGraphic>();
            line.transform.SetParent(parent, false); TopLeft(line.rectTransform, width, height);
            line.raycastTarget = false; line.Width = stroke; line.color = color;
            return line;
        }

        // Recorded completion (6.84-8.68 s): end star pops in (~0.1 s), the
        // start dot grows with an overshoot, a white wave runs along each line
        // from its start (~0.07 s per tile, each tile light ~0.32 s), then a
        // short pause before the shared praise transition. Multi-Color Fill
        // (108_FILL2 9.76-11.76 s): the waves start 0.13 s after the last tile
        // and the pause is 0.87 s; Block Fill starts at once and pauses 0.67 s.
        private IEnumerator FillCompletion(int session, FillRefBoard board, RectTransform discLayer, RectTransform fxLayer, Image[] tiles,
            Func<int, Vector2> centre, Func<int, FillColors> colors, float k, bool multi, Action done)
        {
            var stars = new List<RectTransform>();
            var dots = new List<RectTransform>();
            var waves = new List<CanvasGroup>();
            var starts = new List<float>();
            float lastStart = 0, waveDelay = multi ? .13f : 0, pause = multi ? .87f : .67f;
            for (int l = 0; l < board.Lines; l++)
            {
                int[] path = board.Path(l);
                Vector2 s = centre(path[0]);
                var dot = NutsFxImage(fxLayer, ReviewDisc(), colors(l).Dark, s.x, s.y, 55 * k, 55 * k);
                dot.localScale = Vector3.zero; dots.Add(dot);
                if (path.Length > 1)
                {
                    Vector2 e = centre(path[path.Length - 1]);
                    NutsFxImage(discLayer, ReviewDisc(), colors(l).Line, e.x, e.y, 94 * k, 94 * k);
                    var star = new GameObject("Fill.Star", typeof(RectTransform), typeof(CanvasRenderer), typeof(FillStarGraphic)).GetComponent<FillStarGraphic>();
                    star.transform.SetParent(fxLayer, false); star.color = colors(l).Dark; star.raycastTarget = false;
                    PlaceCentered(star.rectTransform, e.x - 32 * k, e.y - 32 * k, 64 * k, 64 * k);
                    star.rectTransform.localScale = Vector3.one * .3f;
                    stars.Add(star.rectTransform);
                }
                for (int i = 0; i < path.Length; i++)
                {
                    var tile = tiles[path[i]];
                    if (tile == null) continue;
                    var group = new GameObject("Fill.Wave", typeof(RectTransform), typeof(CanvasGroup)).GetComponent<CanvasGroup>();
                    var rect = (RectTransform)group.transform; rect.SetParent(tile.transform, false); Stretch(rect);
                    var edge = Panel(rect, FillWaveEdge); Stretch(edge); ReviewPlate(edge, FillWaveEdge, 7 * k); edge.GetComponent<Image>().raycastTarget = false;
                    var light = Panel(rect, colors(l).Wave); Stretch(light); ReviewPlate(light, colors(l).Wave, 6 * k); light.GetComponent<Image>().raycastTarget = false;
                    light.offsetMin = new Vector2(3 * k, 3 * k); light.offsetMax = new Vector2(-3 * k, -3 * k);
                    group.alpha = 0; group.blocksRaycasts = false;
                    waves.Add(group); starts.Add(waveDelay + i * .072f);
                    lastStart = Mathf.Max(lastStart, waveDelay + i * .072f);
                }
            }
            float total = Mathf.Max(1.6f, lastStart + .46f + pause), time = 0;
            while (time < total)
            {
                if (session != _screenSession) yield break;
                time += Time.unscaledDeltaTime;
                float starScale = Mathf.Lerp(.3f, 1, Mathf.Clamp01(time / .1f));
                foreach (var star in stars) if (star != null) star.localScale = Vector3.one * starScale;
                float d = time - .2f, dotScale = d < 0 ? 0 : d < .08f ? Mathf.Lerp(0, 1.27f, d / .08f) : Mathf.Lerp(1.27f, 1, Mathf.SmoothStep(0, 1, (d - .08f) / .6f));
                foreach (var dot in dots) if (dot != null) dot.localScale = Vector3.one * dotScale;
                for (int i = 0; i < waves.Count; i++)
                {
                    if (waves[i] == null) continue;
                    float w = time - starts[i];
                    waves[i].alpha = w < 0 ? 0 : w < .32f ? 1 : 1 - Mathf.Clamp01((w - .32f) / .14f);
                }
                yield return null;
            }
            if (session == _screenSession) done();
        }

        // Thick polyline through board points (x right, y down) with round
        // joins and caps.
        private sealed class FillLineGraphic : MaskableGraphic
        {
            public float Width = 45;
            private readonly List<Vector2> _points = new List<Vector2>();

            public void SetPoints(List<Vector2> points)
            {
                _points.Clear(); _points.AddRange(points); SetVerticesDirty();
            }

            protected override void OnPopulateMesh(VertexHelper vh)
            {
                vh.Clear();
                float r = Width / 2;
                for (int i = 0; i < _points.Count; i++)
                {
                    var a = new Vector2(_points[i].x, -_points[i].y);
                    Disc(vh, a, r);
                    if (i == 0) continue;
                    var b = new Vector2(_points[i - 1].x, -_points[i - 1].y);
                    var d = a - b;
                    if (d.sqrMagnitude < .01f) continue;
                    var n = new Vector2(-d.y, d.x).normalized * r;
                    int at = vh.currentVertCount;
                    vh.AddVert(b + n, color, Vector2.zero); vh.AddVert(a + n, color, Vector2.zero);
                    vh.AddVert(a - n, color, Vector2.zero); vh.AddVert(b - n, color, Vector2.zero);
                    vh.AddTriangle(at, at + 1, at + 2); vh.AddTriangle(at, at + 2, at + 3);
                }
            }

            private void Disc(VertexHelper vh, Vector2 c, float r)
            {
                const int segments = 20;
                int at = vh.currentVertCount;
                vh.AddVert(c, color, Vector2.zero);
                for (int i = 0; i < segments; i++)
                {
                    float angle = i * Mathf.PI * 2 / segments;
                    vh.AddVert(c + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * r, color, Vector2.zero);
                }
                for (int i = 0; i < segments; i++) vh.AddTriangle(at, at + 1 + i, at + 1 + (i + 1) % segments);
            }
        }

        // Five-point star (end-of-line marker).
        private sealed class FillStarGraphic : MaskableGraphic
        {
            protected override void OnPopulateMesh(VertexHelper vh)
            {
                vh.Clear();
                var rect = rectTransform.rect;
                var c = rect.center;
                float outer = Mathf.Min(rect.width, rect.height) / 2, inner = outer * .45f;
                int at = vh.currentVertCount;
                vh.AddVert(c, color, Vector2.zero);
                for (int i = 0; i < 10; i++)
                {
                    float angle = Mathf.PI / 2 + i * Mathf.PI / 5, radius = i % 2 == 0 ? outer : inner;
                    vh.AddVert(c + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius, color, Vector2.zero);
                }
                for (int i = 0; i < 10; i++) vh.AddTriangle(at, at + 1 + i, at + 1 + (i + 1) % 10);
            }
        }

        // Press, drag and release on a board in board units (x right, y down).
        private sealed class FillDragInput : MonoBehaviour, IPointerDownHandler, IInitializePotentialDragHandler, IDragHandler, IPointerUpHandler
        {
            public Action<Vector2> Down, Move, Up;
            private int _pointer = int.MinValue;

            private bool Local(PointerEventData data, out Vector2 local)
            {
                Vector2 point;
                bool ok = RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)transform, data.position, data.pressEventCamera, out point);
                local = new Vector2(point.x, -point.y);
                return ok;
            }

            public void OnPointerDown(PointerEventData data)
            {
                if (_pointer != int.MinValue) return;
                Vector2 p;
                if (!Local(data, out p)) return;
                _pointer = data.pointerId;
                if (Down != null) Down(p);
            }

            public void OnInitializePotentialDrag(PointerEventData data) { data.useDragThreshold = false; }

            public void OnDrag(PointerEventData data)
            {
                if (data.pointerId != _pointer) return;
                Vector2 p;
                if (Local(data, out p) && Move != null) Move(p);
            }

            public void OnPointerUp(PointerEventData data)
            {
                if (data.pointerId != _pointer) return;
                _pointer = int.MinValue;
                Vector2 p;
                Local(data, out p);
                if (Up != null) Up(p);
            }

            private void OnDisable() { _pointer = int.MinValue; }
        }
    }
}
