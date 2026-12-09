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
        // Paper mock-up: cream page, steel-blue board, cream tiles, green line.
        private static Color FillPage { get { return PaperPage; } }
        private static readonly Color FillEmpty = Grape.C(0xF4ECDB);
        private static readonly Color FillWaveEdge = Grape.C(0xFFFFFF);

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
            FillSet(0xF3DFA3, 0xD1A02E, 0x5A400E, 0xFFF3CC),
            FillSet(0xBCD6EE, 0x4A86BE, 0x1B3F63, 0xE3F0FB),
            FillSet(0xEDC0CF, 0xC0527A, 0x5A1E36, 0xFBE3EB),
            FillSet(0xF3C9B0, 0xD9703F, 0x5E2A12, 0xFFE9DA),
            FillSet(0xD2C4EB, 0x7D5BB5, 0x33205C, 0xEEE6FA),
            FillSet(0xB9DDC8, 0x3F9A6C, 0x25664A, 0xE4F6EC),
            FillSet(0xB5DEDB, 0x2E9490, 0x17504D, 0xDFF5F3)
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
            FillPaperPage(page);
            _back = () => BackToLobby(id);
            bool finished = board.IsSolved;
            Action restartAction = () =>
            {
                if (session != _screenSession) return;
                board.ClearAll(); save(); Play(Sfx.Tap); ShowReferenceFill(multi);
                AnalyticsRestart(id);
            };
            string tierName = SortDifficultyNames[Mathf.Clamp(tier, 0, SortDifficultyNames.Length - 1)];
            Button restart = FillPaperHeader(page, game + ".Back", tierName, "Level " + level, _back, game + ".Restart", restartAction);
            Action<bool> setRestart = on => FillPaperRestartState(restart, on);
            // Recorded: inactive (grey) until a line has been committed.
            setRestart(board.AnyLineDrawn);

            // ---- Board: fixed 114-unit tiles at 125.4 pitch, shrunk only to fit ----
            int cols = board.Columns, rows = board.Rows;
            float top = multi ? 250 : 214, bottom = Mathf.Max(top + 300, ReviewHeight - (multi ? 290 : 262));
            float pitch = Mathf.Min(125.4f, Mathf.Min((multi ? 712f : 616f) / cols, (bottom - top) / rows));
            float k = pitch / 125.4f, tileSize = 114f * k, gap = pitch - tileSize;
            float boardW = cols * pitch - gap, boardH = rows * pitch - gap;
            float cy = multi ? Mathf.Clamp(766 + (ReviewHeight - 1612) * .5f, top + boardH / 2, Mathf.Max(top + boardH / 2, bottom - boardH / 2)) : (top + bottom) / 2;
            float bx = (720 - boardW) / 2, by = cy - boardH / 2;
            // Multi-Color Fill draws its own leather board in MultiFillSkin (it hides this frame).
            FillPaperFrame(page, bx - 20, by - 20, boardW + 40, boardH + 40);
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
                var lipColor = multi ? Grape.C(0x32244E) : new Color(.1f, .17f, .26f, .55f);
                var lip = Panel(tileLayer, lipColor); lip.name = game + ".Lip." + c;
                Place(lip, c % cols * pitch, c / cols * pitch + (multi ? 8 : 7) * k, tileSize, tileSize); ReviewPlate(lip, lipColor, 13 * k);
                lip.GetComponent<Image>().raycastTarget = false;
                var tile = Panel(tileLayer, FillEmpty); tile.name = game + ".Cell." + c;
                Place(tile, c % cols * pitch, c / cols * pitch, tileSize, tileSize); ReviewPlate(tile, FillEmpty, 13 * k);
                tiles[c] = tile.GetComponent<Image>(); tiles[c].raycastTarget = false;
                if (!multi)
                {
                    var gloss = Panel(tile, new Color(1, 1, 1, .8f)); gloss.name = game + ".Gloss." + c;
                    Place(gloss, tileSize * .16f, tileSize * .09f, tileSize * .5f, Mathf.Max(3, tileSize * .04f));
                    ReviewPlate(gloss, new Color(1, 1, 1, .8f), 3); gloss.GetComponent<Image>().raycastTarget = false;
                }
            }
            var hintLine = FillLine(layer(game + ".HintLayer"), game + ".HintLine", boardW, boardH, 45 * k, Color.clear);
            hintLine.gameObject.SetActive(false);
            var lineLayer = layer(game + ".Lines");
            var lines = new FillLineGraphic[board.Lines];
            for (int l = 0; l < board.Lines; l++) { lines[l] = FillLine(lineLayer, game + ".Line." + l, boardW, boardH, 45 * k, colors(l).Line); lines[l].Tube = !multi; }
            var discLayer = layer(game + ".Discs");
            for (int l = 0; l < board.Lines; l++)
            {
                Vector2 s = centre(board.Start(l));
                if (multi)
                {
                    Color startGlow = colors(l).Line; startGlow.a = .6f;
                    GrapeGlow(discLayer, s.x - 95 * k, s.y - 95 * k, 190 * k, 190 * k, startGlow);
                }
                NutsFxImage(discLayer, ReviewDisc(), Color.white, s.x, s.y, 102 * k, 102 * k).name = game + ".StartRim." + l;
                var disc = NutsFxImage(discLayer, ReviewDisc(), colors(l).Line, s.x, s.y, 94 * k, 94 * k);
                disc.name = game + ".Start." + l;
                if (!multi) NutsFxImage(discLayer, ReviewDisc(), Color.white, s.x, s.y, 30 * k, 30 * k).name = game + ".StartDot." + l;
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
            if (multi) MultiFillSkin(page, area, tileLayer, lineLayer, discLayer, lines, tiles, colors, board.Lines, pitch, tileSize, k, game, bx, by, boardW, boardH);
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
            Action<bool> hintActive = on => FillToolActive(hint, on);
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
                setRestart(board.AnyLineDrawn);
                log();
            };

            complete = () =>
            {
                if (finished) return;
                finished = true; active = -1; down = false; halo.gameObject.SetActive(false);
                AnalyticsWin(id);
                refresh(); save(); log();
                // Recorded: Restart turns active the moment the last tile fills.
                setRestart(true);
                if (hint != null) hintActive(false);
                Play(Sfx.Good);
                Action result = () => ShowResult(true, "Level " + level + " clear!", "Every tile is filled.", null, "NEXT LEVEL", nextLevel);
                if (MotionInstant) StartCoroutine(ResultAfter(session, .05f, result));
                else StartCoroutine(FillCompletion(session, board, discLayer, fxLayer, tiles, centre, colors, k, multi, result));
            };

            // ---- Hint: pink power button at (628, 1407), 100 units, count badge ----
            int hintsLeft = SaveStore.GetInt(hintsKey, FillHintsPerLevel);
            Action hintTap = () =>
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
                hintActive(left - 1 > 0);
                setRestart(board.AnyLineDrawn);
                Play(Sfx.Pop); log();
            };
            hint = FillPaperTool(page, game + ".Hint", "Hint", "Hint", 360, ReviewHeight - 170, 104, hintTap, ShellBadge.Count, hintsLeft);
            hintActive(hintsLeft > 0 && !finished);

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

        // ---- Paper mock-up pieces shared by Block Fill and Maze Paint (presentation only) ----

        // The page registry draws a dark patterned backdrop for these page names; the paper mock-ups are flat cream.
        private void FillPaperPage(RectTransform page)
        {
            var backdrop = page.Find("Grape.Backdrop");
            if (backdrop != null) { backdrop.gameObject.SetActive(false); Destroy(backdrop.gameObject); }
            _grapeDarkPage = false;
        }

        // Back arrow (left), optional restart (right), difficulty over "Level N" in the middle. The level label keeps
        // its name "Shell.Level" (the level transition reads it). Returns the restart button (null without one).
        private Button FillPaperHeader(RectTransform page, string backName, string tier, string level, Action back, string restartName, Action restart)
        {
            PaperGameIconButton(page, backName, "PaperBack", 7, 64, 96, 44, PaperText2, back);
            Button restartButton = null;
            if (restart != null) restartButton = PaperGameIconButton(page, restartName, "PaperReset", 617, 64, 96, 44, PaperText2, restart);
            PaperGameStatPlate(page, 190, 62, 340, 96);
            var tierText = ReviewText(page, PaperMeSentence(Loc.T(tier ?? "")), 160, 72, 400, 34, 26, PaperText2, false);
            tierText.name = "Shell.Tier"; tierText.alignment = TextAnchor.MiddleCenter; tierText.raycastTarget = false;
            var levelText = ReviewText(page, Loc.T(level), 160, 100, 400, 56, 46, PaperText);
            levelText.name = "Shell.Level"; levelText.alignment = TextAnchor.MiddleCenter; levelText.raycastTarget = false;
            return restartButton;
        }

        // Greyed icon while the button is not usable.
        private static void FillPaperRestartState(Button button, bool active)
        {
            if (button == null) return;
            button.interactable = active;
            var ink = PaperText2; ink.a = active ? 1f : .35f;
            foreach (var image in button.GetComponentsInChildren<Image>(true)) if (image != button.image) image.color = ink;
        }

        // Bold paper tool button: face with accent ring, tinted line icon, caption below, optional burgundy count dot at the top right.
        // Returns the same view type as ShellPower so callers keep Button / BadgeText.
        private ShellPowerButton FillPaperTool(Transform parent, string name, string icon, string label, float cx, float cy, float size,
            Action action, ShellBadge badge, int count)
        {
            var view = new ShellPowerButton { Fill = PaperSurface, CaptionInk = PaperText };
            float x = cx - size / 2, y = cy - size / 2;
            view.Button = ReviewButton(parent, name, "", Color.clear, action, x, y, size, size);
            var old = view.Button.GetComponentInChildren<Text>();
            if (old != null) UnityEngine.Object.Destroy(old.gameObject);
            if (view.Button.GetComponent<CanvasGroup>() == null) view.Button.gameObject.AddComponent<CanvasGroup>();
            view.Circle = view.Button.image;
            PaperGameToolFace(view.Button.transform, 0, 0, size);
            view.Icon = PaperIcon(view.Button.transform, icon, size * .27f, size * .27f, size * .46f, PaperGameToolInk);
            if (label != null) view.Label = PaperGameToolCaption(view.Button.transform, Loc.T(label), 0, size + 8, size);
            if (badge == ShellBadge.Count)
            {
                const float d = 36;
                view.Badge = Panel(view.Button.transform, PaperAccent); view.Badge.name = name + ".Badge";
                view.Badge.GetComponent<Image>().sprite = ReviewDisc(); view.Badge.GetComponent<Image>().raycastTarget = false;
                Place(view.Badge, size / 2 + 42 - d / 2, size / 2 - 41 - d / 2, d, d);
                view.BadgeText = ReviewText(view.Badge, count.ToString(), 0, -1, d, d, 24, Color.white);
                view.BadgeText.alignment = TextAnchor.MiddleCenter; view.BadgeText.raycastTarget = false;
                if (Art.BadgeNumberFont != null) { view.BadgeText.font = Art.BadgeNumberFont; view.BadgeText.fontStyle = FontStyle.Normal; }
            }
            return view;
        }

        private static void FillToolActive(ShellPowerButton view, bool active)
        {
            if (view == null || view.Button == null) return;
            view.Button.interactable = active;
            var group = view.Button.GetComponent<CanvasGroup>();
            if (group != null) group.alpha = active ? 1f : .45f;
        }

        // PoolHintBadge, then the white count badge restyled as the burgundy dot of FillPaperTool.
        private void FillPaperPoolBadge(Transform button, string name, float size, int hints)
        {
            PoolHintBadge(button, name, size, hints);
            if (hints <= 0) return;
            // The replaced badge is only destroyed at the end of the frame, so take the newest active one.
            Transform badge = null;
            for (int i = button.childCount - 1; i >= 0 && badge == null; i--)
            {
                var child = button.GetChild(i);
                if (child.name == name + ".Badge" && child.gameObject.activeSelf) badge = child;
            }
            if (badge == null) return;
            var ring = badge.GetComponent<Image>(); if (ring != null) ring.color = PaperSurface;
            Place((RectTransform)badge, size / 2 + 42 - 20, size / 2 - 41 - 20, 40, 40);
            foreach (var image in badge.GetComponentsInChildren<Image>(true)) if (image.transform != badge) image.color = PaperAccent;
            foreach (var text in badge.GetComponentsInChildren<Text>(true)) text.color = Color.white;
        }

        // Steel-blue board frame with a darker outline, a light rim and a darker lower half.
        private void FillPaperFrame(Transform parent, float x, float y, float w, float h)
        {
            var shadow = Panel(parent, new Color(.1f, .12f, .18f, .16f)); shadow.name = "Fill.FrameShadow";
            Place(shadow, x, y + 7, w, h); ReviewPlate(shadow, new Color(.1f, .12f, .18f, .16f), 28); shadow.GetComponent<Image>().raycastTarget = false;
            var outline = Panel(parent, Grape.C(0x2B3342)); outline.name = "Fill.FrameOutline";
            Place(outline, x - 2, y - 2, w + 4, h + 4); ReviewPlate(outline, Grape.C(0x2B3342), 30); outline.GetComponent<Image>().raycastTarget = false;
            var rim = Panel(parent, Grape.C(0x8CA1B5)); rim.name = "Fill.FrameRim";
            Place(rim, x, y, w, h); ReviewPlate(rim, Grape.C(0x8CA1B5), 28); rim.GetComponent<Image>().raycastTarget = false;
            var body = Panel(parent, Grape.C(0x3E6784)); body.name = "Fill.Frame";
            Place(body, x + 2, y + 2, w - 4, h - 4); ReviewPlate(body, Grape.C(0x3E6784), 26); body.GetComponent<Image>().raycastTarget = false;
            body.gameObject.AddComponent<Mask>().showMaskGraphic = true;
            var shade = GrapeImage(body, "Fill.FrameShade", FillRampSprite(), new Color(.1f, .2f, .3f, .7f));
            Stretch(shade.rectTransform);
        }

        private static Sprite _fillRamp, _fillDashedRing;

        // 1 x 64 vertical ramp: transparent at the top, opaque at the bottom (tinted by the Image colour).
        private static Sprite FillRampSprite()
        {
            if (_fillRamp != null) return _fillRamp;
            const int height = 64;
            var texture = new Texture2D(1, height, TextureFormat.RGBA32, false);
            texture.wrapMode = TextureWrapMode.Clamp; texture.filterMode = FilterMode.Bilinear;
            var pixels = new Color32[height];
            for (int i = 0; i < height; i++) pixels[i] = new Color32(255, 255, 255, (byte)(255 * i / (height - 1)));
            texture.SetPixels32(pixels); texture.Apply(false, true);
            return _fillRamp = Sprite.Create(texture, new Rect(0, 0, 1, height), new Vector2(.5f, .5f), 100);
        }

        // Dashed ring (the hint end marker), white artwork tinted by the Image colour.
        private static Sprite FillDashedRing()
        {
            if (_fillDashedRing != null) return _fillDashedRing;
            const int size = 128;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            texture.wrapMode = TextureWrapMode.Clamp; texture.filterMode = FilterMode.Bilinear;
            var pixels = new Color32[size * size];
            for (int py = 0; py < size; py++) for (int px = 0; px < size; px++)
            {
                float dx = px + .5f - size / 2f, dy = py + .5f - size / 2f;
                float distance = Mathf.Sqrt(dx * dx + dy * dy);
                float angle = Mathf.Atan2(dy, dx) / (Mathf.PI * 2) + .5f;
                bool dash = ((int)(angle * 28)) % 2 == 0;
                float alpha = dash ? Mathf.Clamp01(5.5f - Mathf.Abs(distance - 56)) : 0;
                pixels[py * size + px] = new Color32(255, 255, 255, (byte)(255 * alpha));
            }
            texture.SetPixels32(pixels); texture.Apply(false, true);
            return _fillDashedRing = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(.5f, .5f), 100);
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
            public bool Tube;   // Block Fill: lighter outline under the line colour
            public FillLineGraphic Echo; // optional second line that mirrors this one (Multi-Color Fill centre stripe)
            private readonly List<Vector2> _points = new List<Vector2>();

            public void SetPoints(List<Vector2> points)
            {
                _points.Clear(); _points.AddRange(points); SetVerticesDirty();
                if (Echo != null) Echo.SetPoints(points);
            }

            // Opaque lines are drawn as a tube: a lighter outline under the line colour.
            protected override void OnPopulateMesh(VertexHelper vh)
            {
                vh.Clear();
                if (!Tube || color.a < .99f) { Pass(vh, Width, color); return; }
                Pass(vh, Width, Color.Lerp(color, Color.white, .5f));
                Pass(vh, Width * .74f, color);
            }

            private void Pass(VertexHelper vh, float width, Color tint)
            {
                float r = width / 2;
                for (int i = 0; i < _points.Count; i++)
                {
                    var a = new Vector2(_points[i].x, -_points[i].y);
                    Disc(vh, a, r, tint);
                    if (i == 0) continue;
                    var b = new Vector2(_points[i - 1].x, -_points[i - 1].y);
                    var d = a - b;
                    if (d.sqrMagnitude < .01f) continue;
                    var n = new Vector2(-d.y, d.x).normalized * r;
                    int at = vh.currentVertCount;
                    vh.AddVert(b + n, tint, Vector2.zero); vh.AddVert(a + n, tint, Vector2.zero);
                    vh.AddVert(a - n, tint, Vector2.zero); vh.AddVert(b - n, tint, Vector2.zero);
                    vh.AddTriangle(at, at + 1, at + 2); vh.AddTriangle(at, at + 2, at + 3);
                }
            }

            private static void Disc(VertexHelper vh, Vector2 c, float r, Color tint)
            {
                const int segments = 20;
                int at = vh.currentVertCount;
                vh.AddVert(c, tint, Vector2.zero);
                for (int i = 0; i < segments; i++)
                {
                    float angle = i * Mathf.PI * 2 / segments;
                    vh.AddVert(c + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * r, tint, Vector2.zero);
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
