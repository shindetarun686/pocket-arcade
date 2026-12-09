using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PocketArcade
{
    // Color Connect (92_FLOW) following the user's recording
    // Screen_Recording_20261124_152114 (UIReview/specs-20261124/92_FLOW.md) and
    // the APK sheet: flat slate page, Medium 6 x 6 board of dark cells (107 at
    // 118 pitch, x 12-708) straight on the page, flat 87-unit dots in six
    // colours, 34-unit round-jointed paths, a 140-unit translucent halo at the
    // finger, tinted cells and a 0.42 s end-dot pulse when a pair is connected,
    // and a yellow Hint power button with a count badge. The level-complete
    // effect is not recorded: dots pulse in turn, then the shared praise
    // transition runs. Rules/generator: ColorConnectRefModels.cs.
    public sealed partial class PocketArcadeApp
    {
        private ColorConnectRefBoard _colorConnectRef;
        private Func<int[], bool> _colorConnectDrag;
        private Func<int, int[]> _colorConnectSolution;
        private const int ColorConnectHintsPerLevel = 2;
        // Paper theme: slate-navy board and cells on the cream page, muted dot colours.
        private static readonly Color ColorConnectCell = Grape.C(0x343E56);
        private static readonly Color ColorConnectCellEdge = Grape.C(0x485270);
        private static readonly Color ColorConnectBoardRim = Grape.C(0x4A5370);
        private static readonly Color ColorConnectBoardFill = Grape.C(0x293045);
        private static readonly Color[] ColorConnectDots = {
            Grape.C(0xB04458), Grape.C(0x8E96CC), Grape.C(0xC9A24A),
            Grape.C(0x4F9A7A), Grape.C(0x4E86BC), Grape.C(0xC4689E),
            Grape.C(0x4FA3A8), Grape.C(0xD2804F), Grape.C(0x9A7456)
        };

        // UI test path: presses the first cell (row * size + column), drags
        // through the others and releases. Returns true when any path changed.
        public bool ColorConnectDrag(int[] cells)
        {
            return _colorConnectDrag != null && cells != null && cells.Length > 0 && _colorConnectDrag(cells);
        }

        // The generator's witness path for one colour (null when not shown).
        public int[] ColorConnectSolution(int color)
        {
            return _colorConnectSolution == null ? null : _colorConnectSolution(color);
        }

        private void ShowReferenceColorConnect()
        {
            int session = ++_screenSession;
            const string id = "92_FLOW";
            const string saveKey = "colorconnect.v2";
            int tier = Mathf.Clamp(ReferenceDifficultyFor(id), 0, ColorConnectRefBoard.TierSize.Length - 1);
            int level = Level(id);
            var board = _colorConnectRef;
            if (board == null || board.Tier != tier || board.Level != level)
            {
                board = null;
                var saved = SaveStore.Load<ColorConnectRefSave>(saveKey);
                if (saved != null && saved.tier == tier && saved.level == level)
                {
                    try { board = ColorConnectRefBoard.FromSave(saved); } catch (ArgumentException) { board = null; }
                }
                if (board == null) board = ColorConnectRefBoard.Create(LevelSeed(id, level) + tier * 101, tier, level);
                _colorConnectRef = board;
            }
            Action save = () => SaveStore.Write(saveKey, board.Save());
            save();
            const string hintsKey = saveKey + ".hints", hintLevelKey = saveKey + ".hintlevel";
            if (SaveStore.GetInt(hintLevelKey, 0) != level * 10 + tier)
            {
                SaveStore.SetInt(hintLevelKey, level * 10 + tier); SaveStore.SetInt(hintsKey, ColorConnectHintsPerLevel);
            }
            Action nextLevel = () => { SetLevel(id, Level(id) + 1); _colorConnectRef = null; ShowReferenceColorConnect(); };
            Func<int, Color> dotColor = c => ColorConnectDots[c % ColorConnectDots.Length];

            // ---- Header: Back, small difficulty over "Level N", Restart (always active) ----
            // The page is built under a plain name so no dark backdrop pattern is drawn, then renamed.
            var page = ReviewPage(PaperPage, "Reference.ColorConnect.Paper");
            page.name = "Reference.ColorConnect";
            _back = () => BackToLobby(id);
            PaperGameIconButton(page, "ColorConnect.Back", "PaperBack", 15, 71, 80, 44, PaperText2, _back);
            bool finished = board.IsSolved;
            PaperGameIconButton(page, "ColorConnect.Restart", "PaperReset", 625, 71, 80, 44, PaperText, () =>
            {
                if (session != _screenSession || finished) return;
                board.ClearAll(); save(); Play(Sfx.Tap); ShowReferenceColorConnect();
                AnalyticsRestart(id);
            });
            ColorConnectHeader(page, SortDifficultyNames[Mathf.Clamp(tier, 0, SortDifficultyNames.Length - 1)], "Level " + level);

            // ---- Board: 107-unit cells at 118 pitch (Medium 6 x 6 spans x 12-708) ----
            int n = board.Size;
            float top = 250, bottom = Mathf.Max(top + 300, ReviewHeight - 290);
            float pitch = Mathf.Min(108f, Mathf.Min(640f / n, (bottom - top) / n));
            float k = pitch / 118f, cellSize = 107f * k, gap = pitch - cellSize, side = n * pitch - gap;
            float cy = Mathf.Clamp(766 + (ReviewHeight - 1612) * .5f, top + side / 2, Mathf.Max(top + side / 2, bottom - side / 2));
            float bx = (720 - side) / 2, by = cy - side / 2;
            ColorConnectBoardPlate(page, bx - 9, by - 9, side + 18, side + 18);
            var area = Panel(page, new Color(1, 1, 1, 0)); area.name = "ColorConnect.Board";
            Place(area, bx, by, side, side);
            area.GetComponent<Image>().raycastTarget = true;
            Func<int, Vector2> centre = c => new Vector2(c % n * pitch + cellSize / 2, c / n * pitch + cellSize / 2);
            Func<Vector2, int> cellAt = p =>
            {
                int x = Mathf.FloorToInt((p.x + gap / 2) / pitch), y = Mathf.FloorToInt((p.y + gap / 2) / pitch);
                return x < 0 || y < 0 || x >= n || y >= n ? -1 : y * n + x;
            };
            Func<string, RectTransform> layer = name =>
            {
                var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
                rect.SetParent(area, false); TopLeft(rect, side, side); return rect;
            };

            var cells = new Image[n * n];
            var cellLayer = layer("ColorConnect.Cells");
            for (int c = 0; c < n * n; c++)
            {
                var cellEdge = Panel(cellLayer, ColorConnectCellEdge); cellEdge.name = "ColorConnect.CellEdge." + c;
                Place(cellEdge, c % n * pitch - 1.5f * k, c / n * pitch - 1.5f * k, cellSize + 3 * k, cellSize + 3 * k);
                ReviewPlate(cellEdge, ColorConnectCellEdge, 17.5f * k); cellEdge.GetComponent<Image>().raycastTarget = false;
                var cell = Panel(cellLayer, ColorConnectCell); cell.name = "ColorConnect.Cell." + c;
                Place(cell, c % n * pitch, c / n * pitch, cellSize, cellSize); ReviewPlate(cell, ColorConnectCell, 16 * k); GrapeGloss(cell, 16 * k);
                cells[c] = cell.GetComponent<Image>(); cells[c].raycastTarget = false;
            }
            var lineLayer = layer("ColorConnect.Lines");
            var glows = new FillLineGraphic[board.Pairs];   // soft translucent band behind each path
            for (int c = 0; c < board.Pairs; c++)
            {
                var glowTint = dotColor(c); glowTint.a = .24f;
                glows[c] = FillLine(lineLayer, "ColorConnect.PathGlow." + c, side, side, 88 * k, glowTint);
            }
            var paths = new FillLineGraphic[board.Pairs];
            for (int c = 0; c < board.Pairs; c++) paths[c] = FillLine(lineLayer, "ColorConnect.Path." + c, side, side, 40 * k, dotColor(c));
            var stripes = new FillLineGraphic[board.Pairs];   // highlight along each path
            for (int c = 0; c < board.Pairs; c++) stripes[c] = FillLine(lineLayer, "ColorConnect.Stripe." + c, side, side, 10 * k, new Color(1, 1, 1, 1));
            for (int c = 0; c < board.Pairs; c++)
            {
                var stripeTint = Color.Lerp(dotColor(c), Color.white, .45f); stripeTint.a = .6f;
                stripes[c].color = stripeTint;
            }
            var dotLayer = layer("ColorConnect.Dots");
            var rings = new RectTransform[board.Pairs * 2];
            var dots = new RectTransform[board.Pairs * 2];
            for (int c = 0; c < board.Pairs; c++)
                for (int e = 0; e < 2; e++)
                {
                    Vector2 at = centre(e == 0 ? board.EndA(c) : board.EndB(c));
                    Color tint = dotColor(c);
                    // Connected dots keep a translucent ring (recording f3860-f3870:
                    // dot colour at ~22% over the tinted cell, ~120 units across).
                    var ring = NutsFxImage(dotLayer, ReviewDisc(), new Color(tint.r, tint.g, tint.b, .22f), at.x, at.y, 120 * k, 120 * k);
                    ring.name = "ColorConnect.Ring." + c + "." + e;
                    // The dot disc itself is the light rim; the coloured body and the shine are children.
                    var dot = NutsFxImage(dotLayer, ReviewDisc(), Color.Lerp(tint, Color.white, .55f), at.x, at.y, 87 * k, 87 * k);
                    dot.name = "ColorConnect.Dot." + c + "." + e;
                    GrapeDrop(dot.GetComponent<Image>(), 7 * k);
                    var body = GrapeImage(dot, "Body", ReviewDisc(), tint);
                    Place(body.rectTransform, 3.5f * k, 3.5f * k, 80 * k, 80 * k); body.raycastTarget = false;
                    var shine = GrapeImage(dot, "Shine", ReviewDisc(), new Color(1, 1, 1, .6f));
                    Place(shine.rectTransform, 87 * k * .22f, 87 * k * .15f, 87 * k * .22f, 87 * k * .16f); shine.raycastTarget = false;
                    rings[c * 2 + e] = ring; dots[c * 2 + e] = dot;
                }
            var halo = NutsFxImage(area, ReviewDisc(), Color.clear, 0, 0, 140 * k, 140 * k);
            halo.name = "ColorConnect.Halo"; halo.gameObject.SetActive(false);

            int active = -1;
            bool down = false;
            var wasConnected = new bool[board.Pairs];
            Action refresh = () =>
            {
                for (int c = 0; c < cells.Length; c++)
                {
                    int owner = board.Owner(c);
                    bool tinted = owner >= 0 && board.IsConnected(owner) && !(owner == active && down);
                    // Recorded blue tint #283352: a lightened dot colour at ~20%.
                    cells[c].color = tinted ? Color.Lerp(ColorConnectCell, Color.Lerp(dotColor(owner), Color.white, .22f), .2f) : ColorConnectCell;
                }
                for (int c = 0; c < board.Pairs; c++)
                {
                    var points = new List<Vector2>();
                    foreach (int cell in board.Path(c)) points.Add(centre(cell));
                    paths[c].SetPoints(points);
                    glows[c].SetPoints(points); glows[c].gameObject.SetActive(points.Count > 1);
                    var raised = new List<Vector2>();
                    foreach (var point in points) raised.Add(point - new Vector2(7 * k, 7 * k));
                    stripes[c].SetPoints(raised);
                    bool connected = board.IsConnected(c) && !(c == active && down);
                    rings[c * 2].gameObject.SetActive(connected); rings[c * 2 + 1].gameObject.SetActive(connected);
                }
            };
            refresh();

            Action log = () => Debug.Log("ReferenceColorConnect level=" + level + " tier=" + tier + " size=" + n + " pairs=" + board.Pairs
                + " connected=" + board.ConnectedCount + " filled=" + board.FilledCount + "/" + board.Cells
                + " hints=" + SaveStore.GetInt(hintsKey, ColorConnectHintsPerLevel) + " solved=" + board.IsSolved
                + " geometry=" + Mathf.RoundToInt(bx) + "," + Mathf.RoundToInt(by) + "," + pitch.ToString("0.0"));

            Action<int, float> pulse = (color, delay) =>
            {
                if (MotionInstant) return;
                StartCoroutine(ColorConnectPulse(dots[color * 2], session, delay, 1.26f, .16f, .33f));
                StartCoroutine(ColorConnectPulse(dots[color * 2 + 1], session, delay, 1.26f, .16f, .33f));
                // The ring spreads a little later and wider, then settles.
                StartCoroutine(ColorConnectPulse(rings[color * 2], session, delay, 1.08f, .3f, .55f));
                StartCoroutine(ColorConnectPulse(rings[color * 2 + 1], session, delay, 1.08f, .3f, .55f));
            };
            ShellPowerButton hint = null;
            Action complete = () =>
            {
                if (finished) return;
                finished = true; active = -1; down = false; halo.gameObject.SetActive(false);
                AnalyticsWin(id);
                refresh(); save(); log();
                if (hint != null) hint.SetActive(false);
                Play(Sfx.Good);
                // Not recorded: every pair pulses in turn before the shared transition.
                for (int c = 0; c < board.Pairs; c++) pulse(c, .45f + c * .06f);
                StartCoroutine(ResultAfter(session, MotionInstant ? .05f : 1.25f + board.Pairs * .06f,
                    () => ShowResult(true, "Level " + level + " clear!", "Every pair is connected.", null, "NEXT LEVEL", nextLevel)));
            };
            Action<int> walk = target =>
            {
                for (int guard = 0; guard < 64 && active >= 0; guard++)
                {
                    int tip = board.Tip(active);
                    if (target == tip) return;
                    if (new List<int>(board.Path(active)).IndexOf(target) >= 0) { board.StepTo(active, target); Play(Sfx.Tap); return; }
                    int dx = target % n - tip % n, dy = target / n - tip / n;
                    int horizontal = dx == 0 ? -1 : tip + Math.Sign(dx), vertical = dy == 0 ? -1 : tip + Math.Sign(dy) * n;
                    int first = Mathf.Abs(dx) >= Mathf.Abs(dy) ? horizontal : vertical, second = first == horizontal ? vertical : horizontal;
                    int step = first >= 0 && board.CanStep(active, first) ? first : second >= 0 && board.CanStep(active, second) ? second : -1;
                    if (step < 0) return;
                    int result = board.StepTo(active, step);
                    Play(Sfx.Tap);
                    if (result == 2) return;
                }
            };
            Action<Vector2> onDown = p =>
            {
                if (session != _screenSession || finished) return;
                int cell = cellAt(p);
                if (cell < 0) return;
                for (int c = 0; c < board.Pairs; c++) wasConnected[c] = board.IsConnected(c);
                int color = board.Press(cell);
                if (color < 0) return;
                active = color; down = true;
                var tint = dotColor(color); tint.a = .5f;
                halo.GetComponent<Image>().color = tint; halo.gameObject.SetActive(true); halo.SetAsLastSibling();
                halo.anchoredPosition = new Vector2(p.x, -p.y);
                Play(Sfx.Tap); refresh();
            };
            Action<Vector2> onMove = p =>
            {
                if (session != _screenSession || active < 0 || finished) return;
                halo.anchoredPosition = new Vector2(p.x, -p.y);
                int cell = cellAt(p);
                if (cell >= 0) walk(cell);
                refresh();
            };
            Action<Vector2> onUp = p =>
            {
                if (session != _screenSession || active < 0) return;
                active = -1; down = false; halo.gameObject.SetActive(false);
                refresh(); save();
                // Recorded: on release over the matching dot both dots pulse.
                for (int c = 0; c < board.Pairs; c++)
                    if (board.IsConnected(c) && !wasConnected[c]) { pulse(c, 0); Play(Sfx.Place); }
                log();
                if (board.IsSolved) complete();
            };

            // ---- Hint: yellow power button bottom right (x 575-675, y 1358-1457) ----
            int hintsLeft = SaveStore.GetInt(hintsKey, ColorConnectHintsPerLevel);
            hint = ColorConnectTool(page, "ColorConnect.Hint", 0, "Hint", 360, ReviewHeight - 175, 100, () =>
            {
                if (session != _screenSession || finished || active >= 0) return;
                int left = SaveStore.GetInt(hintsKey, ColorConnectHintsPerLevel);
                int color = board.Hint();
                if (left <= 0 || color < 0) return;
                // Not recorded: a hint lays one pair's full path (independent).
                board.ApplyHint(color);
                AnalyticsHint(id);
                SaveStore.SetInt(hintsKey, left - 1); save();
                refresh(); pulse(color, 0);
                if (hint.BadgeText != null) hint.BadgeText.text = (left - 1).ToString();
                hint.SetActive(left - 1 > 0);
                Play(Sfx.Pop); log();
                if (board.IsSolved) complete();
            }, ShellBadge.Count, hintsLeft);
            hint.SetActive(hintsLeft > 0 && !finished);

            var input = area.gameObject.AddComponent<FillDragInput>();
            input.Down = onDown; input.Move = onMove; input.Up = onUp;

            _colorConnectDrag = list =>
            {
                if (session != _screenSession) return false;
                string before = string.Join(",", board.Save().pathData);
                onDown(centre(list[0]));
                for (int i = 1; i < list.Length; i++) onMove(centre(list[i]));
                onUp(centre(list[list.Length - 1]));
                return before != string.Join(",", board.Save().pathData);
            };
            _colorConnectSolution = c => session == _screenSession && c >= 0 && c < board.Pairs ? board.Solution(c) : null;

            log();
            if (finished)
                StartCoroutine(ResultAfter(session, MotionInstant ? .05f : .3f,
                    () => ShowResult(true, "Level " + level + " clear!", "Every pair is connected.", null, "NEXT LEVEL", nextLevel)));
        }

        // ---- Paper look: header, board plate, tool button and line icons (decoration only) ----

        private Text ColorConnectHeader(RectTransform page, string tier, string level)
        {
            PaperGameStatPlate(page, 210, 60, 300, 100);
            var small = ReviewText(page, PaperMeSentence(Loc.T((tier ?? "").ToUpperInvariant())), 160, 70, 400, 40, 24, PaperText2, false);
            small.name = "Shell.Tier"; small.alignment = TextAnchor.MiddleCenter; small.raycastTarget = false;
            var big = ReviewText(page, Loc.T(level), 130, 92, 460, 70, 46, PaperText);
            big.name = "Shell.Level"; big.alignment = TextAnchor.MiddleCenter; big.raycastTarget = false;
            return big;
        }

        private static void ColorConnectBoardPlate(Transform parent, float x, float y, float w, float h)
        {
            var rim = Panel(parent, ColorConnectBoardRim); rim.name = "ColorConnect.BoardRim";
            Place(rim, x, y, w, h); ReviewPlate(rim, ColorConnectBoardRim, 30); rim.GetComponent<Image>().raycastTarget = false;
            GrapeDrop(rim.GetComponent<Image>(), 4);
            var fill = Panel(parent, ColorConnectBoardFill); fill.name = "ColorConnect.BoardFill";
            Place(fill, x + 3, y + 3, w - 6, h - 6); ReviewPlate(fill, ColorConnectBoardFill, 27); fill.GetComponent<Image>().raycastTarget = false;
        }

        // Bold paper tool button with a tinted line icon, a caption underneath and an optional count dot.
        // Returns a ShellPowerButton so SetActive / BadgeText keep working; dimming is done here.
        // glyph 0 = light bulb, 1 = undo arrow.
        private ShellPowerButton ColorConnectTool(Transform parent, string name, int glyph, string caption, float cx, float cy, float size,
            Action action, ShellBadge badge = ShellBadge.None, int count = 0)
        {
            var view = new ShellPowerButton { Fill = Color.clear, CaptionInk = PaperText2 };
            var button = ReviewButton(parent, name, "", Color.clear, action, cx - size / 2, cy - size / 2, size, size);
            var oldText = button.GetComponentInChildren<Text>();
            if (oldText != null) UnityEngine.Object.Destroy(oldText.gameObject);
            PaperGameToolFace(button.transform, 0, 0, size);
            var icon = new GameObject(name + ".Glyph", typeof(RectTransform), typeof(CanvasRenderer), typeof(ColorConnectGlyphGraphic)).GetComponent<ColorConnectGlyphGraphic>();
            icon.transform.SetParent(button.transform, false); icon.raycastTarget = false; icon.color = PaperGameToolInk; icon.Kind = glyph;
            Place(icon.rectTransform, size * .27f, size * .27f, size * .46f, size * .46f);
            // ShellPowerButton.SetActive recolours Circle; keep that on an invisible stand-in.
            var state = new GameObject(name + ".State", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            state.transform.SetParent(button.transform, false); state.raycastTarget = false; state.enabled = false;
            view.Button = button; view.Circle = state;
            UiMotion.Ensure<CanvasGroup>(button.gameObject);
            button.gameObject.AddComponent<ColorConnectToolDim>().Button = button;
            PaperGameToolCaption(button.transform, Loc.T(caption), 0, size + 8, size);
            if (badge == ShellBadge.Count)
            {
                const float d = 38;
                view.Badge = PaperDisc(button.transform, size - 10 - d / 2, 8 - d / 2, d, PaperAccent); view.Badge.name = name + ".Badge";
                view.BadgeText = ReviewText(view.Badge, count.ToString(), 0, -1, d, d, 24, PaperOnAccent, false);
                view.BadgeText.alignment = TextAnchor.MiddleCenter; view.BadgeText.raycastTarget = false;
                if (Art.BadgeNumberFont != null) { view.BadgeText.font = Art.BadgeNumberFont; view.BadgeText.fontStyle = FontStyle.Normal; }
            }
            else if (badge == ShellBadge.Video)
            {
                const float d = 38;
                view.Badge = PaperDisc(button.transform, size - 10 - d / 2, 8 - d / 2, d, new Color32(49, 183, 67, 255)); view.Badge.name = name + ".Video";
                var clap = Art.ReferenceIcon("WatchAdIcon");
                if (clap != null)
                {
                    var img = new GameObject("WatchAd", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                    img.transform.SetParent(view.Badge, false); img.sprite = clap; img.preserveAspect = true; img.raycastTarget = false;
                    Place(img.rectTransform, d * .2f, d * .2f, d * .6f, d * .6f);
                }
                MarkRewardedButton(button.gameObject);
            }
            return view;
        }

        // Greys a tool button while it is not interactable.
        private sealed class ColorConnectToolDim : MonoBehaviour
        {
            public Button Button;
            private CanvasGroup _group;
            private void Awake() { _group = GetComponent<CanvasGroup>(); }
            private void Update()
            {
                if (Button == null || _group == null) return;
                float alpha = Button.interactable ? 1f : .4f;
                if (_group.alpha != alpha) _group.alpha = alpha;
            }
        }

        // Light bulb (0) and undo arrow (1) drawn as round-capped strokes in a square rect.
        private sealed class ColorConnectGlyphGraphic : MaskableGraphic
        {
            public int Kind;
            private void Stroke(VertexHelper vh, Rect r, List<Vector2> points, float radius)
            {
                for (int i = 1; i < points.Count; i++) SceMesh.Capsule(vh, r, points[i - 1], points[i], radius, color);
            }
            protected override void OnPopulateMesh(VertexHelper vh)
            {
                vh.Clear();
                var r = rectTransform.rect;
                const float s = .08f;
                var pts = new List<Vector2>();
                if (Kind == 0)
                {
                    for (int i = 0; i <= 16; i++)
                    {
                        float a = (-45f + 270f * i / 16f) * Mathf.Deg2Rad;
                        pts.Add(new Vector2(.5f + Mathf.Cos(a) * .27f, .62f + Mathf.Sin(a) * .27f));
                    }
                    // The arc ends at the lower left; the neck runs from there to the lower right end.
                    pts.Add(new Vector2(.40f, .28f)); pts.Add(new Vector2(.60f, .28f)); pts.Add(new Vector2(.69f, .43f));
                    Stroke(vh, r, pts, s);
                    Stroke(vh, r, new List<Vector2> { new Vector2(.42f, .17f), new Vector2(.58f, .17f) }, s);
                    Stroke(vh, r, new List<Vector2> { new Vector2(.46f, .07f), new Vector2(.54f, .07f) }, s);
                }
                else
                {
                    pts.Add(new Vector2(.30f, .22f)); pts.Add(new Vector2(.55f, .22f));
                    for (int i = 1; i <= 12; i++)
                    {
                        float a = (-90f + 180f * i / 12f) * Mathf.Deg2Rad;
                        pts.Add(new Vector2(.55f + Mathf.Cos(a) * .2f, .42f + Mathf.Sin(a) * .2f));
                    }
                    pts.Add(new Vector2(.25f, .62f));
                    Stroke(vh, r, pts, s);
                    Stroke(vh, r, new List<Vector2> { new Vector2(.38f, .75f), new Vector2(.25f, .62f), new Vector2(.38f, .49f) }, s);
                }
            }
        }

        // Recorded end-dot pulse (re-measured 2026-11-27 on the pure dot colour):
        // radius 43 -> 55 (1.26x) at +0.16 s, back to 43 by +0.33 s.
        private IEnumerator ColorConnectPulse(RectTransform target, int session, float delay, float peak, float up, float total)
        {
            float time = -delay;
            while (target != null && session == _screenSession && time < total)
            {
                time += Time.unscaledDeltaTime;
                float t = Mathf.Max(0, time);
                float scale = t < up ? Mathf.Lerp(1, peak, Mathf.Sin(t / up * Mathf.PI / 2)) : Mathf.Lerp(peak, 1, Mathf.SmoothStep(0, 1, (t - up) / (total - up)));
                target.localScale = Vector3.one * scale;
                yield return null;
            }
            if (target != null) target.localScale = Vector3.one;
        }
    }
}
