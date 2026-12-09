using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace PocketArcade
{
    // Shikaku presentation following the user's recording
    // Screen_Recording_20261124_151941 (UIReview/specs-20261124/158_SHIKAKU.md):
    // peach page, white rounded cells, sparse large clues, drag-drawn pale
    // previews, lifted solid blocks with a darker lip for valid rectangles and
    // pale per-cell tiles over a darker backing for invalid ones. Every shape is
    // drawn with our own rounded-rectangle primitive; no original art is used.
    public sealed partial class PocketArcadeApp
    {
        private ShikakuRefBoard _shikakuRef;
        private int _shikakuRefTier = -1;
        private int _shikakuRefColor = -1;
        private Func<int, int, int, int, bool> _shikakuTry;
        private static readonly System.Random ShikakuColorRandom = new System.Random();
        // One free hint per level (white count badge), then the green video
        // badge: a rewarded ad in AdMob builds, granted directly where there
        // are no ads (audit 2026-11-25; ads 2026-12-04).
        private const int ShikakuHintsPerLevel = 1;
        private static Color ShikakuCard { get { return PaperSurface; } }
        private static Color ShikakuCardTitle { get { return PaperAccent; } }
        private static Color ShikakuCardBody { get { return PaperText; } }
        private static readonly Color ShikakuHintMark = Grape.C(0xE08A00);

        private static Color ShikakuPageColor { get { return PaperPage; } }
        private static Color ShikakuEmpty { get { return ReferenceDarkMode ? Grape.C(0x3A3140) : Grape.C(0xFBF8F1); } }
        private static Color ShikakuClue { get { return PaperText; } }
        private static readonly Color ShikakuClueSolid = Color.white;
        // Clue digits that sit on pale tiles (wrong rectangle, drag preview) keep a fixed dark ink in both modes.
        private static readonly Color ShikakuClueOnPale = Grape.C(0x2B2230);
        private static Color ShikakuTitle { get { return PaperText; } }
        private static Color ShikakuSubtitle { get { return PaperText2; } }
        private static Color ShikakuIcon { get { return PaperAccent; } }
        private const float ShikakuPreviewAlpha = .9f;
        // Block colours (paper palette: green, gold, blue, burgundy, teal, copper, plum, slate, olive). Pale tones
        // for previews and wrong rectangles are the solid colour washed towards paper; lips are the solid x0.72.
        private static readonly Color[] ShikakuSolid = {
            new Color32(0x3A, 0x84, 0x61, 255), new Color32(0xB0, 0x8A, 0x2E, 255), new Color32(0x33, 0x68, 0x9B, 255),
            new Color32(0x8F, 0x33, 0x45, 255), new Color32(0x2F, 0x83, 0x7F, 255), new Color32(0xB0, 0x6A, 0x33, 255),
            new Color32(0x7A, 0x4A, 0x8C, 255), new Color32(0x4F, 0x6A, 0x7A, 255), new Color32(0x6F, 0x7F, 0x34, 255)
        };
        private static readonly Color[] ShikakuPale = BuildShikakuPale();

        private static Color[] BuildShikakuPale()
        {
            var pale = new Color[ShikakuSolid.Length];
            for (int i = 0; i < pale.Length; i++) pale[i] = Color.Lerp(ShikakuSolid[i], new Color(.98f, .93f, .93f, 1), .74f);
            return pale;
        }

        private static Color ShikakuLip(int color) { var c = ShikakuSolid[color]; return new Color(c.r * .72f, c.g * .72f, c.b * .72f, 1); }
        private static Color ShikakuBacking(int color) { var c = ShikakuPale[color]; return new Color(c.r * .985f, c.g * .915f, c.b * .87f, 1); }

        // UI test path: applies a finished drag between two corner cells.
        // Returns false when nothing was drawn (tap, off-board or other screen).
        public bool ShikakuTryRectangle(int x0, int y0, int x1, int y1)
        {
            return _shikakuTry != null && _shikakuTry(x0, y0, x1, y1);
        }

        private ShikakuRefBoard CreateShikakuRef(int level, int tier)
        {
            return ShikakuRefBoard.Create(LevelSeed("158_SHIKAKU", level) + tier * 101, tier, level);
        }

        private int NextShikakuColor()
        {
            int last = _shikakuRefColor, color;
            if (last < 0 || last >= ShikakuRefBoard.Colors) color = ShikakuColorRandom.Next(ShikakuRefBoard.Colors);
            else { color = ShikakuColorRandom.Next(ShikakuRefBoard.Colors - 1); if (color >= last) color++; }
            return _shikakuRefColor = color;
        }

        private void ShowReferenceShikaku()
        {
            int session = ++_screenSession;
            const string id = "158_SHIKAKU";
            int tier = Mathf.Clamp(ReferenceDifficultyFor(id), 0, ShikakuRefBoard.TierColumns.Length - 1);
            int level = Level(id);
            if (_shikakuRef == null || _shikakuRefTier != tier || _shikakuRef.Level != level)
            {
                ShikakuRefBoard loaded = null;
                var saved = SaveStore.Load<ShikakuRefSave>("shikaku.v2");
                if (saved != null && saved.tier == tier && saved.level == level)
                {
                    try { loaded = ShikakuRefBoard.FromSave(saved); } catch (ArgumentException) { loaded = null; }
                }
                _shikakuRef = loaded ?? CreateShikakuRef(level, tier);
                _shikakuRefTier = tier;
            }
            var board = _shikakuRef;
            SaveStore.Write("shikaku.v2", board.Save());
            if (SaveStore.GetInt("shikaku.hintlevel", 0) != level)
            {
                SaveStore.SetInt("shikaku.hintlevel", level); SaveStore.SetInt("shikaku.hints", ShikakuHintsPerLevel);
            }
            else if (SaveStore.GetInt("shikaku.hints", ShikakuHintsPerLevel) > ShikakuHintsPerLevel)
                SaveStore.SetInt("shikaku.hints", ShikakuHintsPerLevel); // older builds granted 3 per level
            bool reported = false;
            Action nextLevel = () =>
            {
                int next = Level(id) + 1; SetLevel(id, next);
                SaveStore.SetInt("shikaku.hintlevel", next); SaveStore.SetInt("shikaku.hints", ShikakuHintsPerLevel);
                _shikakuRef = CreateShikakuRef(next, tier); _shikakuRefTier = tier;
                SaveStore.Write("shikaku.v2", _shikakuRef.Save());
                ShowReferenceShikaku();
            };

            // ---- Header (recording f0082) ----
            var page = ReviewPage(ShikakuPageColor, "Reference.Shikaku");
            PzClearBackdrop(page);
            _back = () => BackToLobby(id);
            PzHeaderBack(page, "Shikaku.Back", _back);
            PzHeaderRestart(page, "Shikaku.Restart",
                () => Confirm("Restart level?", "Remove every rectangle?", () =>
                {
                    if (session != _screenSession) return;
                    board.Clear(); SaveStore.Write("shikaku.v2", board.Save()); ShowReferenceShikaku();
                    AnalyticsRestart(id);
                }));
            var tierText = ReviewText(page, PzTitleCase(SortDifficultyNames[Mathf.Clamp(tier, 0, SortDifficultyNames.Length - 1)]), 160, 66, 400, 32, 26, PaperText2, false);
            tierText.alignment = TextAnchor.MiddleCenter; tierText.raycastTarget = false;
            var title = ReviewText(page, "Level " + level, 160, 96, 400, 62, 46, ShikakuTitle);
            title.alignment = TextAnchor.MiddleCenter; title.raycastTarget = false;
            var sizeText = ReviewText(page, board.Columns + " × " + board.Rows, 200, 168, 320, 52, 34, ShikakuSubtitle);
            sizeText.alignment = TextAnchor.MiddleCenter; sizeText.raycastTarget = false;

            // ---- Board geometry: 161-unit pitch, 153-unit cells at Medium ----
            int cols = board.Columns, rows = board.Rows;
            float availTop = 312, availBottom = Mathf.Max(availTop + 300, ReviewHeight - 341);
            float pitch = Mathf.Min(161f, Mathf.Min(643f / cols, (availBottom - availTop + 7.65f) / rows));
            float gap = pitch * .0475f, cell = pitch - gap, k = pitch / 161f;
            float boardW = cols * pitch - gap, boardH = rows * pitch - gap;
            float bx = (720 - boardW) / 2, by = availTop + Mathf.Max(0, (availBottom - availTop - boardH) / 2);
            float radius = 21 * k, lift = 10 * k, lipHeight = 18 * k, overshoot = 12 * k;
            int clueSize = Mathf.RoundToInt(64 * k);

            PzFrame(page, bx - 24, by - 24, boardW + 48, boardH + 48, PzWoodRim, PzWoodRimDark, PzWoodRecess, 40, 18);
            var boardRect = Panel(page, new Color(1, 1, 1, 0)); boardRect.name = "Shikaku.Board";
            Place(boardRect, bx, by, boardW, boardH);
            boardRect.GetComponent<Image>().raycastTarget = true;
            Func<string, RectTransform> layer = name =>
            {
                var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
                rect.SetParent(boardRect, false); TopLeft(rect, boardW, boardH); return rect;
            };
            var cellLayer = layer("Shikaku.Cells");
            var ghostLayer = layer("Shikaku.Fading");
            var rectLayer = layer("Shikaku.Rects");
            var previewLayer = layer("Shikaku.Preview");
            var digitLayer = layer("Shikaku.Clues");
            var previewGroup = UiMotion.Ensure<CanvasGroup>(previewLayer.gameObject);
            previewGroup.blocksRaycasts = false; previewGroup.interactable = false;

            var cellTiles = new Image[cols * rows];
            for (int i = 0; i < cellTiles.Length; i++)
            {
                var tile = ShikakuTile(cellLayer, "Shikaku.Cell." + i, ShikakuEmpty, radius);
                PlaceCentered(tile.rectTransform, i % cols * pitch, i / cols * pitch, cell, cell);
                cellTiles[i] = tile;
            }
            var previewBacking = ShikakuTile(previewLayer, "Shikaku.Preview.Backing", Color.white, radius);
            var previewTiles = new Image[cols * rows];
            for (int i = 0; i < previewTiles.Length; i++) previewTiles[i] = ShikakuTile(previewLayer, "Shikaku.Preview." + i, Color.white, radius);
            previewLayer.gameObject.SetActive(false);

            Func<int, int, Rect> cellRect = (c, r) => new Rect(c * pitch, r * pitch, cell, cell);
            var digits = new Dictionary<int, RectTransform>();
            Rect? clueWash = null;
            Action recolorClues = () =>
            {
                foreach (var pair in digits)
                {
                    if (pair.Value == null) continue;
                    var label = pair.Value.GetComponent<Text>();
                    if (label == null) continue;
                    int ci = pair.Key;
                    int owner = board.RectAt(ci % cols, ci / cols);
                    bool pale = owner >= 0 && !board.IsValid(owner);
                    if (!pale && clueWash.HasValue)
                    {
                        var cr = cellRect(ci % cols, ci / cols);
                        pale = clueWash.Value.Overlaps(cr);
                    }
                    label.color = pale ? ShikakuClueOnPale : ShikakuClue;
                }
            };
            // Pale per-cell tiles clipped to a free-form area (board units, y down).
            Action<Rect, Color, Color, float> drawPreview = (area, pale, backing, alpha) =>
            {
                if (previewLayer == null) return;
                clueWash = area; recolorClues();
                previewLayer.gameObject.SetActive(true);
                previewGroup.alpha = alpha;
                previewBacking.color = backing;
                Place(previewBacking.rectTransform, area.xMin, area.yMin, area.width, area.height);
                for (int i = 0; i < previewTiles.Length; i++)
                {
                    var c = cellRect(i % cols, i / cols);
                    float x0 = Mathf.Max(c.xMin, area.xMin), x1 = Mathf.Min(c.xMax, area.xMax), y0 = Mathf.Max(c.yMin, area.yMin), y1 = Mathf.Min(c.yMax, area.yMax);
                    bool show = x1 - x0 >= 4 && y1 - y0 >= 4;
                    previewTiles[i].gameObject.SetActive(show);
                    if (!show) continue;
                    previewTiles[i].color = pale;
                    Place(previewTiles[i].rectTransform, x0, y0, x1 - x0, y1 - y0);
                }
            };
            Action hidePreview = () => { clueWash = null; recolorClues(); if (previewLayer != null) previewLayer.gameObject.SetActive(false); };

            // ---- Rectangle views ----
            var views = new Dictionary<int, RectTransform>();
            var pending = new HashSet<int>();
            Func<ShikakuRefRect, Rect> snapped = r => new Rect(r.Left * pitch, r.Top * pitch, r.Width * pitch - gap, r.Height * pitch - gap);
            Func<ShikakuRefRect, bool, RectTransform> buildView = (r, valid) =>
            {
                var root = new GameObject("Shikaku.Rect." + r.Id, typeof(RectTransform)).GetComponent<RectTransform>();
                root.SetParent(rectLayer, false);
                var area = snapped(r);
                if (valid)
                {
                    ShikakuTile(root, "Lip", ShikakuLip(r.Color), radius);
                    var faceTile = ShikakuTile(root, "Face", ShikakuSolid[r.Color], radius);
                    PzGloss(faceTile.transform, 5, .42f, radius * .8f, .2f);
                    var holder = new GameObject("Digits", typeof(RectTransform)).GetComponent<RectTransform>();
                    holder.SetParent(root, false);
                    for (int y = r.Top; y <= r.Bottom; y++)
                    for (int x = r.Left; x <= r.Right; x++)
                    {
                        if (board.Clue(x, y) == 0) continue;
                        var digit = ReviewText(holder, board.Clue(x, y).ToString(), 0, 0, cell, cell, clueSize, ShikakuClueSolid, false);
                        digit.alignment = TextAnchor.MiddleCenter;
                        PlaceCentered(digit.rectTransform, (x - r.Left) * pitch, (y - r.Top) * pitch, cell, cell);
                    }
                    ShikakuLayoutBlock(root, area, lift, lipHeight, 0);
                }
                else
                {
                    PlaceCentered(root, area.x, area.y, area.width, area.height);
                    var backing = ShikakuTile(root, "Backing", ShikakuBacking(r.Color), radius); Stretch(backing.rectTransform);
                    for (int y = r.Top; y <= r.Bottom; y++)
                    for (int x = r.Left; x <= r.Right; x++)
                        Place(ShikakuTile(root, "Tile", ShikakuPale[r.Color], radius).rectTransform, (x - r.Left) * pitch, (y - r.Top) * pitch, cell, cell);
                    GrapeDots(root, area.width, area.height, 2, 6, PaperAccent);
                }
                return root;
            };
            Action<RectTransform> fadeAway = view =>
            {
                if (view == null) return;
                if (MotionInstant) { Destroy(view.gameObject); return; }
                view.SetParent(ghostLayer, true);
                var group = UiMotion.Ensure<CanvasGroup>(view.gameObject);
                // Recording: the replaced rectangle fades to empty in ~0.18 s,
                // starting ~0.12 s after the new one is committed.
                StartCoroutine(ShikakuTween(session, .12f, .18f, t => { if (group != null) group.alpha = 1 - t; }, () => { if (view != null) Destroy(view.gameObject); }));
            };
            Action<RectTransform, Rect> animateCommit = (root, area) =>
            {
                // Lift 10 units with the lip growing in, plus a ~12-unit
                // overshoot that settles; ~0.13 s in all (recording 14.30-14.42 s).
                StartCoroutine(ShikakuTween(session, 0, .13f, t =>
                {
                    if (root == null) return;
                    float rise = Mathf.SmoothStep(0, 1, Mathf.Clamp01(t * .13f / .06f));
                    ShikakuLayoutBlock(root, area, lift * rise, lipHeight * rise, overshoot * Mathf.Sin(Mathf.PI * t));
                }, null));
            };

            Button undoButton = null, hintButton = null;
            Action refreshBadge = null;
            Action log = () =>
            {
                int valid = 0;
                for (int i = 0; i < board.RectCount; i++) if (board.IsValid(i)) valid++;
                var clues = new System.Text.StringBuilder(); var solution = new System.Text.StringBuilder();
                for (int i = 0; i < board.Cells; i++) if (board.Clue(i) > 0) clues.Append(clues.Length > 0 ? ";" : "").Append(i % cols).Append(',').Append(i / cols).Append(',').Append(board.Clue(i));
                for (int s = 0; s < board.SolutionCount; s++) { var r = board.SolutionRect(s); solution.Append(s > 0 ? ";" : "").Append(r[0]).Append(',').Append(r[1]).Append(',').Append(r[2]).Append(',').Append(r[3]); }
                Debug.Log("ReferenceShikaku level=" + level + " tier=" + tier + " grid=" + cols + "x" + rows + " rects=" + board.RectCount + " valid=" + valid
                    + " solved=" + board.IsSolved + " ops=" + board.OpCount + " hints=" + SaveStore.GetInt("shikaku.hints", ShikakuHintsPerLevel)
                    + " origin=" + bx.ToString("0.0") + "," + by.ToString("0.0") + " pitch=" + pitch.ToString("0.0") + " clues=" + clues + " solution=" + solution);
            };
            Action<int, bool> sync = (animateId, fadeInNew) =>
            {
                if (session != _screenSession) return;
                var present = new HashSet<int>();
                for (int i = 0; i < board.RectCount; i++) present.Add(board.Rect(i).Id);
                var stale = new List<int>();
                foreach (var pair in views) if (!present.Contains(pair.Key)) stale.Add(pair.Key);
                foreach (int key in stale) { if (views[key] != null) Destroy(views[key].gameObject); views.Remove(key); }
                for (int i = 0; i < board.RectCount; i++)
                {
                    var r = board.Rect(i);
                    if (views.ContainsKey(r.Id) || pending.Contains(r.Id)) continue;
                    bool valid = board.IsValid(i);
                    var view = buildView(r, valid);
                    views[r.Id] = view;
                    if (MotionInstant) continue;
                    if (r.Id == animateId && valid) animateCommit(view, snapped(r));
                    else if (r.Id == animateId || fadeInNew) UiMotion.Fade(view, .15f);
                }
                // Clues outside built solid blocks sit on top in grey.
                foreach (var pair in digits) if (pair.Value != null) Destroy(pair.Value.gameObject);
                digits.Clear();
                for (int i = 0; i < board.Cells; i++)
                {
                    if (board.Clue(i) == 0) continue;
                    int owner = board.RectAt(i % cols, i / cols);
                    if (owner >= 0 && board.IsValid(owner) && views.ContainsKey(board.Rect(owner).Id)) continue;
                    var digit = ReviewText(digitLayer, board.Clue(i).ToString(), 0, 0, cell, cell, clueSize, ShikakuClue, false);
                    digit.alignment = TextAnchor.MiddleCenter; digit.name = "Shikaku.Clue." + i;
                    PlaceCentered(digit.rectTransform, i % cols * pitch, i / cols * pitch, cell, cell);
                    digits[i] = digit.rectTransform;
                }
                recolorClues();
                if (refreshBadge != null) refreshBadge();
                log();
                if (board.IsSolved && !reported && pending.Count == 0)
                {
                    reported = true;
                    AnalyticsWin(id);
                    if (undoButton != null) undoButton.interactable = false;
                    if (hintButton != null) hintButton.interactable = false;
                    Play(Sfx.Good);
                    // APK ShikakuController.levelCompleteDelaySeconds = 1.1.
                    StartCoroutine(ResultAfter(session, MotionInstant ? 0f : 1.1f, () => ShowResult(true, "Level " + level + " clear!",
                        "Every number has its rectangle.", null, "NEXT LEVEL", nextLevel)));
                }
            };

            // ---- Drawing and committing ----
            Action finishPhase = null;
            Func<int, int, int, int, int, Rect?, bool> commit = (x0, y0, x1, y1, color, from) =>
            {
                if (session != _screenSession || reported) return false;
                if (finishPhase != null) finishPhase();
                var removed = new List<int>();
                if (!board.Place(x0, y0, x1, y1, color, removed)) return false;
                SaveStore.Write("shikaku.v2", board.Save());
                var added = board.Rect(board.RectCount - 1);
                bool valid = board.IsValid(board.RectCount - 1);
                Play(valid ? Sfx.Place : Sfx.Flip);
                foreach (int key in removed)
                {
                    pending.Remove(key);
                    RectTransform old;
                    if (views.TryGetValue(key, out old)) { views.Remove(key); fadeAway(old); }
                }
                if (MotionInstant || from == null) { hidePreview(); sync(added.Id, false); return true; }
                // On release the preview snaps to whole cells: a valid one
                // turns solid within ~0.05 s, an invalid one finishes growing
                // over ~0.1 s and stays pale.
                pending.Add(added.Id);
                sync(-1, false); // clues of replaced blocks reappear on top at once
                Rect start = from.Value, target = snapped(added);
                Color pale = ShikakuPale[color], solid = ShikakuSolid[color], backing = ShikakuBacking(color);
                bool finished = false; Coroutine handle = null;
                Action done = () =>
                {
                    if (finished) return;
                    finished = true; finishPhase = null;
                    if (handle != null) { StopCoroutine(handle); handle = null; }
                    hidePreview(); pending.Remove(added.Id); sync(added.Id, false);
                };
                finishPhase = done;
                handle = StartCoroutine(ShikakuTween(session, 0, valid ? .05f : .1f, t =>
                {
                    float e = 1 - (1 - t) * (1 - t);
                    var area = Rect.MinMaxRect(Mathf.Lerp(start.xMin, target.xMin, e), Mathf.Lerp(start.yMin, target.yMin, e),
                        Mathf.Lerp(start.xMax, target.xMax, e), Mathf.Lerp(start.yMax, target.yMax, e));
                    drawPreview(area, valid ? Color.Lerp(pale, solid, t) : pale, valid ? Color.Lerp(backing, ShikakuLip(color), t) : backing,
                        valid ? Mathf.Lerp(ShikakuPreviewAlpha, 1, t) : ShikakuPreviewAlpha);
                }, () => { handle = null; done(); }));
                return true;
            };
            _shikakuTry = (x0, y0, x1, y1) =>
            {
                if (session != _screenSession) return false;
                if (x0 == x1 && y0 == y1 && board.Clue(x0, y0) != 1) return false; // a tap draws nothing
                return commit(x0, y0, x1, y1, NextShikakuColor(), null);
            };

            // ---- Pointer input: preview follows the finger with ~0.1 s lag ----
            bool dragging = false;
            int startCol = 0, startRow = 0, dragColor = 0;
            Vector2 finger = Vector2.zero, lagged = Vector2.zero;
            float dragAge = 0;
            Rect current = new Rect();
            Func<Vector2, Vector2> clampToBoard = p => new Vector2(Mathf.Clamp(p.x, 0, boardW - .01f), Mathf.Clamp(p.y, 0, boardH - .01f));
            Func<Rect> dragArea = () =>
            {
                var s = cellRect(startCol, startRow);
                return Rect.MinMaxRect(Mathf.Min(s.xMin, lagged.x), Mathf.Min(s.yMin, lagged.y), Mathf.Max(s.xMax, lagged.x), Mathf.Max(s.yMax, lagged.y));
            };
            var input = boardRect.gameObject.AddComponent<ShikakuDragInput>();
            input.Down = p =>
            {
                if (session != _screenSession || reported || dragging) return;
                if (p.x < 0 || p.y < 0 || p.x > boardW || p.y > boardH) return;
                if (finishPhase != null) finishPhase();
                p = clampToBoard(p);
                startCol = Mathf.Clamp(Mathf.FloorToInt(p.x / pitch), 0, cols - 1); startRow = Mathf.Clamp(Mathf.FloorToInt(p.y / pitch), 0, rows - 1);
                dragColor = NextShikakuColor(); finger = lagged = p; dragAge = 0; dragging = true;
                current = cellRect(startCol, startRow);
                Play(Sfx.Tap);
                StartCoroutine(ShikakuLoop(session, () =>
                {
                    if (!dragging) return false;
                    float dt = Time.unscaledDeltaTime; dragAge += dt;
                    lagged = Vector2.Lerp(lagged, finger, 1 - Mathf.Exp(-dt * 16));
                    current = dragArea();
                    // The pale cell appears ~0.07 s after touch-down.
                    drawPreview(current, ShikakuPale[dragColor], ShikakuBacking(dragColor), Mathf.Clamp01((dragAge - .03f) / .04f) * ShikakuPreviewAlpha);
                    return true;
                }));
            };
            input.Move = p => { if (dragging) finger = clampToBoard(p); };
            input.Up = p =>
            {
                if (!dragging) return;
                dragging = false;
                if (session != _screenSession) return;
                finger = clampToBoard(p);
                int endCol = Mathf.Clamp(Mathf.FloorToInt(finger.x / pitch), 0, cols - 1), endRow = Mathf.Clamp(Mathf.FloorToInt(finger.y / pitch), 0, rows - 1);
                if (endCol != startCol || endRow != startRow || board.Clue(startCol, startRow) == 1)
                {
                    // Setup gear "Draw over rectangles" off: no drawing across existing rectangles.
                    if (!ShikakuDrawAllowed(board, startCol, startRow, endCol, endRow) || !commit(startCol, startRow, endCol, endRow, dragColor, current)) hidePreview();
                    return;
                }
                // Tap: the 1x1 flash holds briefly and fades over ~0.2 s.
                if (MotionInstant) { hidePreview(); return; }
                drawPreview(cellRect(startCol, startRow), ShikakuPale[dragColor], ShikakuBacking(dragColor), ShikakuPreviewAlpha);
                Coroutine fade = null; bool over = false;
                Action stop = () => { if (over) return; over = true; finishPhase = null; if (fade != null) StopCoroutine(fade); hidePreview(); };
                finishPhase = stop;
                fade = StartCoroutine(ShikakuTween(session, .04f, .2f, t => { if (previewGroup != null) previewGroup.alpha = ShikakuPreviewAlpha * (1 - t); }, () => { fade = null; stop(); }));
            };

            // ---- Bottom controls: yellow Undo and Hint circles ----
            float controlsY = ReviewHeight - 190;
            undoButton = PzTool(page, "Shikaku.Undo", "Undo", "Undo", 232, controlsY, () =>
            {
                if (session != _screenSession || reported) return;
                if (dragging) { dragging = false; hidePreview(); }
                if (finishPhase != null) finishPhase();
                if (!board.Undo()) return;
                SaveStore.Write("shikaku.v2", board.Save());
                Play(Sfx.Tap);
                sync(-1, true);
            }).Button;
            // Hint (APK ShikakuHintOverlayView + ShikakuLocalization2): a dimmed
            // board with the target outlined and a cream card at the bottom.
            // A wrong rectangle is reported first ("Incorrect Rectangle" ->
            // Remove); otherwise the next solution rectangle is shown (Apply).
            // The free hint is spent when the card's action is used; at zero
            // the video badge shows and opening the card needs a rewarded ad
            // (AdMob builds; granted directly where there are no ads).
            bool hintOpen = false;
            Action spendHint = () =>
            {
                int left = SaveStore.GetInt("shikaku.hints", ShikakuHintsPerLevel);
                if (left > 0) SaveStore.SetInt("shikaku.hints", left - 1);
                if (refreshBadge != null) refreshBadge();
            };
            Action openHint = null;
            hintButton = PzTool(page, "Shikaku.Hint", "Bulb", "Hint", 384, controlsY, () =>
            {
                if (session != _screenSession || reported || hintOpen) return;
                if (dragging) { dragging = false; hidePreview(); }
                if (finishPhase != null) finishPhase();
                // Nothing to show: no ad is offered.
                int hx0, hy0, hx1, hy1;
                if (board.IncorrectRects().Length == 0 && !board.Hint(out hx0, out hy0, out hx1, out hy1)) return;
                WithRewardedAd(SaveStore.GetInt("shikaku.hints", ShikakuHintsPerLevel) <= 0, () => openHint());
            }).Button;
            openHint = () =>
            {
                if (session != _screenSession || reported || hintOpen) return;
                var wrongRects = board.IncorrectRects();
                int x0 = 0, y0 = 0, x1 = 0, y1 = 0;
                bool remove = wrongRects.Length > 0;
                if (!remove && !board.Hint(out x0, out y0, out x1, out y1)) return;
                var areas = new List<Rect>();
                string title, body;
                if (remove)
                {
                    foreach (int k in wrongRects) areas.Add(snapped(board.Rect(k)));
                    bool many = wrongRects.Length > 1;
                    title = many ? "Incorrect Rectangles" : "Incorrect Rectangle";
                    body = many ? "These rectangles cannot be part of the solution. Remove them to continue." : "This rectangle cannot be part of the solution. Remove it to continue.";
                }
                else
                {
                    int clue = 0;
                    for (int y = Mathf.Min(y0, y1); y <= Mathf.Max(y0, y1); y++)
                    for (int x = Mathf.Min(x0, x1); x <= Mathf.Max(x0, x1); x++) if (board.Clue(x, y) > 0) clue = board.Clue(x, y);
                    areas.Add(snapped(new ShikakuRefRect(-1, Mathf.Min(x0, x1), Mathf.Min(y0, y1), Mathf.Max(x0, x1), Mathf.Max(y0, y1), 0)));
                    title = "Hint";
                    body = "Only the outlined rectangle for the number <color=#FFAB1F>" + clue + "</color> can cover the highlighted squares.";
                }
                hintOpen = true;
                AnalyticsHint(id);
                Play(Sfx.Pop);
                var previousBack = _back;
                RectTransform overlay = null;
                Action close = () => { if (overlay != null) Destroy(overlay.gameObject); overlay = null; hintOpen = false; _back = previousBack; };
                int cx0 = x0, cy0 = y0, cx1 = x1, cy1 = y1;
                var removeIds = new List<int>();
                foreach (int k in wrongRects) removeIds.Add(board.Rect(k).Id);
                Action act = () =>
                {
                    if (!hintOpen || session != _screenSession) return;
                    close();
                    if (remove)
                    {
                        foreach (int rectId in removeIds)
                        {
                            int index = -1;
                            for (int k = 0; k < board.RectCount; k++) if (board.Rect(k).Id == rectId) { index = k; break; }
                            var gone = new List<int>();
                            if (index < 0 || !board.Remove(index, gone)) continue;
                            foreach (int key in gone)
                            {
                                pending.Remove(key);
                                RectTransform old;
                                if (views.TryGetValue(key, out old)) { views.Remove(key); fadeAway(old); }
                            }
                        }
                        SaveStore.Write("shikaku.v2", board.Save());
                        Play(Sfx.Flip);
                        spendHint();
                        sync(-1, false);
                    }
                    else if (commit(cx0, cy0, cx1, cy1, NextShikakuColor(), null)) spendHint();
                };
                _back = close;
                overlay = ShikakuHintCard(page, session, bx, by, radius, areas, title, body, remove, act, close);
            };
            refreshBadge = () =>
            {
                var old = hintButton.transform.Find("Shikaku.HintBadge");
                if (old != null) { old.gameObject.SetActive(false); Destroy(old.gameObject); }
                int left = Mathf.Max(0, SaveStore.GetInt("shikaku.hints", ShikakuHintsPerLevel));
                ShikakuHintBadge(hintButton.transform, left);
                // Greyed with no ad loaded while the video badge shows (AdMob builds).
                if (left <= 0) MarkRewardedButton(hintButton.gameObject);
                else
                {
                    var watcher = hintButton.GetComponent<RewardedAdAvailability>();
                    if (watcher != null) { Destroy(watcher); var adLook = hintButton.GetComponent<CanvasGroup>(); if (adLook != null) adLook.alpha = 1; }
                }
            };
            refreshBadge();

            sync(-1, false);

            // ---- Entry: cells pop in along diagonals (r + c), ~0.075 s apart ----
            if (!MotionInstant)
            {
                var items = new List<Transform>(); var delays = new List<float>();
                float step = Mathf.Min(.075f, .9f / Mathf.Max(1, cols + rows - 2));
                for (int i = 0; i < cellTiles.Length; i++) { items.Add(cellTiles[i].transform); delays.Add(.05f + (i % cols + i / cols) * step); }
                foreach (var pair in digits) { items.Add(pair.Value); delays.Add(.05f + (pair.Key % cols + pair.Key / cols) * step); }
                for (int i = 0; i < board.RectCount; i++)
                {
                    RectTransform view;
                    if (views.TryGetValue(board.Rect(i).Id, out view)) { items.Add(view); delays.Add(.05f + (board.Rect(i).Left + board.Rect(i).Top) * step); }
                }
                foreach (var item in items) item.localScale = Vector3.zero;
                float clock = 0;
                StartCoroutine(ShikakuLoop(session, () =>
                {
                    clock += Time.unscaledDeltaTime;
                    bool running = false;
                    for (int i = 0; i < items.Count; i++)
                    {
                        if (items[i] == null) continue;
                        float t = (clock - delays[i]) / .22f;
                        items[i].localScale = Vector3.one * (t <= 0 ? 0 : t >= 1 ? 1 : ShikakuEaseBack(t));
                        if (t < 1) running = true;
                    }
                    return running;
                }));
            }
            if (board.IsSolved && !reported)
            {
                reported = true;
                StartCoroutine(ResultAfter(session, .2f, () => ShowResult(true, "Level " + level + " clear!", "Every number has its rectangle.", null, "NEXT LEVEL", nextLevel)));
            }
        }

        // Hint overlay from the APK ShikakuHintOverlayView: dim #0E0B13 at 55 %,
        // the target squares outlined above the dim, and a cream card along the
        // bottom (full width minus 12 units a side, 124 units tall) with the
        // purple title, dark body text, a white close circle and the primary
        // button at its lower right (green Apply / red Remove). Pixel sizes
        // are converted from canvas units (about 2.63 px per unit); the
        // highlight style and timings are not recorded (independent).
        private RectTransform ShikakuHintCard(RectTransform page, int session, float boardX, float boardY, float radius, List<Rect> areas,
            string title, string body, bool remove, Action act, Action close)
        {
            var layer = new GameObject("Shikaku.HintOverlay", typeof(RectTransform), typeof(CanvasGroup)).GetComponent<RectTransform>();
            layer.SetParent(page, false); Place(layer, 0, 0, 720, ReviewHeight); layer.SetAsLastSibling();
            var dim = Panel(layer, new Color(14 / 255f, 11 / 255f, 19 / 255f, .55f)); Place(dim, -40, -120, 800, ReviewHeight + 240);
            dim.name = "Shikaku.HintDim"; dim.GetComponent<Image>().raycastTarget = true;
            foreach (var area in areas)
            {
                var glow = ShikakuTile(layer, "Shikaku.HintOutline", ShikakuHintMark, radius + 6);
                Place(glow.rectTransform, boardX + area.x - 7, boardY + area.y - 7, area.width + 14, area.height + 14);
                var inner = ShikakuTile(layer, "Shikaku.HintArea", new Color(1, 1, 1, .9f), radius);
                Place(inner.rectTransform, boardX + area.x, boardY + area.y, area.width, area.height);
            }
            float cardW = 658, cardH = 326, cardX = 31, cardY = ReviewHeight - 100 - 26 - cardH;
            var card = Panel(layer, ShikakuCard); card.name = "Shikaku.HintCard"; Place(card, cardX, cardY, cardW, cardH); ReviewPlate(card, ShikakuCard, 30);
            card.GetComponent<Image>().raycastTarget = true;
            var heading = ReviewText(card, title, 60, 26, cardW - 120, 60, 44, ShikakuCardTitle); heading.alignment = TextAnchor.MiddleCenter;
            heading.resizeTextForBestFit = true; heading.resizeTextMinSize = 24; heading.resizeTextMaxSize = 44;
            var text = ReviewText(card, body, 47, 92, cardW - 94, 132, 32, ShikakuCardBody, false); text.alignment = TextAnchor.MiddleCenter;
            text.supportRichText = true; text.resizeTextForBestFit = true; text.resizeTextMinSize = 20; text.resizeTextMaxSize = 32;
            ReviewCircle(layer, "Shikaku.HintClose", "cross", null, cardX + cardW - 76, cardY - 20, 86, Color.white, ShikakuIcon, close);
            Color fill = remove ? Grape.DangerMid : Grape.PrimaryMid;
            Color lip = remove ? Grape.DangerLip : Grape.PrimaryLip;
            ShellLipButton(card, remove ? "Shikaku.HintRemove" : "Shikaku.HintApply", remove ? "Remove" : "Apply", fill, lip,
                cardW - 21 - 231, cardH - 18 - 78, 231, 78, () => { Play(Sfx.Tap); act(); }, 36);
            if (!MotionInstant)
            {
                UiMotion.Fade(layer, .18f);
                UiMotion.Slide(card, new Vector2(0, -60), .22f);
            }
            Debug.Log("ReferenceShikaku hint card title=" + title + " action=" + (remove ? "remove" : "apply") + " areas=" + areas.Count);
            return layer;
        }

        // Hint badge: white count disc with a grey ring (free hint left), else
        // the green video badge at the lower right (recorded f0082).
        private void ShikakuHintBadge(Transform button, int count)
        {
            var holder = new GameObject("Shikaku.HintBadge", typeof(RectTransform)).GetComponent<RectTransform>();
            holder.SetParent(button, false); TopLeft(holder, 104, 104);
            if (count > 0)
            {
                var ring = Panel(holder, PaperAccent); Place(ring, 66, -10, 44, 44);
                ring.GetComponent<Image>().sprite = ReviewDisc(); ring.GetComponent<Image>().raycastTarget = false;
                var disc = Panel(ring, PaperAccent); Place(disc, 2.5f, 2.5f, 39, 39);
                disc.GetComponent<Image>().sprite = ReviewDisc(); disc.GetComponent<Image>().raycastTarget = false;
                var label = ReviewText(ring, count.ToString(), 0, -1, 44, 44, 28, PaperOnAccent); label.alignment = TextAnchor.MiddleCenter;
                label.name = "Shikaku.HintCount";
                return;
            }
            var white = Panel(holder, Color.white); Place(white, 63, 63, 50, 50);
            white.GetComponent<Image>().sprite = ReviewDisc(); white.GetComponent<Image>().raycastTarget = false; white.name = "Shikaku.HintVideo";
            var green = Panel(white, Grape.C(0x1D8A60)); Place(green, 4, 4, 42, 42);
            green.GetComponent<Image>().sprite = ReviewDisc(); green.GetComponent<Image>().raycastTarget = false;
            var clap = Art.ReferenceIcon("WatchAdIcon");
            if (clap != null)
            {
                var img = new GameObject("WatchAd", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                img.transform.SetParent(green, false); img.sprite = clap; img.preserveAspect = true; img.raycastTarget = false;
                Place(img.rectTransform, 9, 9, 24, 24);
            }
        }

        // Solid block: face lifted by `lift` over a darker lip that shows
        // `lip` units below it; `grow` expands it for the commit overshoot.
        private static void ShikakuLayoutBlock(RectTransform root, Rect area, float lift, float lip, float grow)
        {
            float growX = grow * .35f, w = area.width + growX * 2, h = area.height + grow * 2;
            PlaceCentered(root, area.x - growX, area.y - lift - grow, w, h + lip);
            var face = root.Find("Face") as RectTransform; if (face != null) Place(face, 0, 0, w, h);
            var lipRect = root.Find("Lip") as RectTransform; if (lipRect != null) Place(lipRect, 0, 0, w, h + lip);
            var holder = root.Find("Digits") as RectTransform; if (holder != null) Place(holder, growX, grow, area.width, area.height);
        }

        private static Image ShikakuTile(Transform parent, string name, Color color, float radius)
        {
            var image = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image)).GetComponent<Image>();
            image.transform.SetParent(parent, false);
            image.sprite = LauncherRounded(); image.type = Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = 40f / Mathf.Max(1, radius);
            image.color = color; image.raycastTarget = false;
            return image;
        }

        private static float ShikakuEaseBack(float t)
        {
            const float c = 1.70158f;
            t -= 1;
            return 1 + (c + 1) * t * t * t + c * t * t;
        }

        private IEnumerator ShikakuTween(int session, float delay, float duration, Action<float> step, Action done)
        {
            float time = 0;
            while (time < delay)
            {
                if (session != _screenSession) yield break;
                time += Time.unscaledDeltaTime; yield return null;
            }
            time = 0;
            while (time < duration)
            {
                if (session != _screenSession) yield break;
                step(Mathf.Clamp01(time / duration));
                yield return null;
                time += Time.unscaledDeltaTime;
            }
            if (session != _screenSession) yield break;
            step(1);
            if (done != null) done();
        }

        private IEnumerator ShikakuLoop(int session, Func<bool> step)
        {
            while (session == _screenSession && step()) yield return null;
        }

        // Press, drag and release on the board in board units (x right, y down).
        private sealed class ShikakuDragInput : MonoBehaviour, IPointerDownHandler, IInitializePotentialDragHandler, IDragHandler, IPointerUpHandler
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
