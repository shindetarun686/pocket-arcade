using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PocketArcade
{
    // Water Sort gameplay screen. Layout, colours, selection lift, pour pose and
    // timing, completion effects and the level-complete choreography follow the
    // original recording Screen_Recording_20261124_113945 as measured in
    // UIReview/specs-20261124/99_WATERSORT.md (Easy Level 5, 720 x 1612) and
    // UIReview/apk-ui-analysis-20261124/99_WATERSORT.md. Rules, saves and the
    // model are unchanged. All graphics are independently drawn or come from
    // Resources/ReferenceUI; no original code is used.
    public sealed partial class PocketArcadeApp
    {
        // Colour order follows the APK palette (WaterSortController.allColors:
        // yellow, red, blue, green, orange, pink, cyan), so a 3-colour level is
        // yellow/red/blue as recorded. Red, blue and yellow are the measured
        // rendered values; green, orange, pink and cyan are the APK values.
        private static readonly Color[] WaterLiquids = {
            new Color32(212, 169, 74, 255), new Color32(194, 90, 107, 255),
            new Color32(94, 151, 205, 255), new Color32(91, 169, 138, 255),
            new Color32(233, 222, 195, 255), new Color32(140, 53, 86, 255), new Color32(143, 123, 196, 255)
        };
        // Completion balls: red #FD1D97, blue #27A0FE, yellow #FEED38 measured;
        // the rest are inferred lighter variants (same order as WaterLiquids).
        private static readonly Color[] WaterBright = {
            new Color32(240, 200, 100, 255), new Color32(235, 110, 130, 255),
            new Color32(110, 170, 235, 255), new Color32(110, 210, 170, 255),
            new Color32(250, 240, 215, 255), new Color32(190, 80, 120, 255), new Color32(180, 160, 235, 255)
        };
        private static readonly Color WaterLockGrey = new Color32(235, 226, 208, 255);
        private static readonly Color WaterCongratsPink = new Color32(244, 102, 218, 255); // #F466DA

        // Board geometry in 720-wide review units (y grows downward).
        // Recording: column pitch 187, centres 171.5/358.5/545.5, rim tops
        // 467 and 840 (row pitch 373), tube 100 x 304, lift 51.
        private struct WaterLayout
        {
            public float K, Spacing, TopY, Width, Height, RowGap, Lift;
            public int TopCount, BottomCount;
            public float CenterX(int column, int inRow) { return 358.5f + (column - (inRow - 1) * .5f) * Spacing; }
            public float RimY(int row) { return TopY + row * RowGap; }
        }

        private WaterLayout WaterGeometry(int count, int topCount)
        {
            var g = new WaterLayout();
            g.TopCount = topCount; g.BottomCount = count - topCount;
            int widest = Mathf.Max(1, Mathf.Max(g.TopCount, g.BottomCount));
            g.Spacing = Mathf.Min(187, 680f / widest);
            // Scale down only when a row is too crowded or the screen too short
            // for both rows, the add button and the 51 px lift.
            float k = Mathf.Min(1, g.Spacing / 128f);
            k = Mathf.Min(k, Mathf.Max(.45f, (ReviewHeight - 422) / 813f));
            g.K = k; g.Width = 100 * k; g.Height = 304 * k; g.RowGap = 373 * k; g.Lift = 51 * k;
            float lowest = 215 + g.Lift + 8, highest = ReviewHeight - 207 - (g.RowGap + g.Height + 85 * k);
            g.TopY = Mathf.Clamp(ReviewHeight * .5f - 339 * k, lowest, Mathf.Max(lowest, highest));
            return g;
        }

        // Measured tilt at which the remaining liquid reaches the lip.
        private static float WaterPourAngle(int unitsLeft)
        {
            if (unitsLeft >= 4) return 40;
            if (unitsLeft == 3) return 58; // interpolated (not observed)
            if (unitsLeft == 2) return 72;
            if (unitsLeft == 1) return 86;
            return 90;
        }

        // Original level complete: CONGRATS! in pink through the shared praise screen.
        private void WaterSortCongrats(Action advance) { ShowLevelPraise(advance, "CONGRATS!", WaterCongratsPink); }

        private void ShowReferenceWaterSort(ColorSortBoard board, int session, int difficulty, int offset, string track, string prefix, string saveKey,
            Action<ColorSortBoard> replace, Action restart, Action next)
        {
            int selected = -1, hintFrom = -1, hintTo = -1, justCompleted = -1;
            bool busy = false, reported = board.IsSolved;
            int[] liftVersion = new int[board.Tubes];
            var hintMarks = new List<GameObject>();
            Action render = null, logState = null;
            render = () =>
            {
                if (session != _screenSession) return;
                var page = ReviewPage(PaperPage, "VideoReview.WaterSort");
                var oldBackdrop = page.Find("Grape.Backdrop"); if (oldBackdrop != null) { oldBackdrop.gameObject.SetActive(false); Destroy(oldBackdrop.gameObject); }
                Action back = VideoReviewEnabled ? (Action)ShowLauncher : () => BackToLobby("99_WATERSORT");
                _back = back;
                int level = board.Level > 0 ? board.Level - offset : Level(track);
                hintMarks.Clear();

                // Header: back arrow, tier, "Level N", restart (paper style).
                var restartButton = WaterHeader(page, "water-sort-back", "water-sort-restart", board.Level > 0 ? SortDifficultyNames[difficulty] : PaperT("Classic", "CLASSIC"),
                    "Level " + level, back,
                    () => { if (!busy) Confirm("Restart level?", "Return this level to its starting position?", () => { restart(); AnalyticsRestart("99_WATERSORT"); }); });
                // Original: disabled (#414952) until the first move.
                restartButton.interactable = board.Moves > 0;
                Button undoView = null;

                int count = board.Tubes, topCount = Mathf.CeilToInt((count - (board.HasExtraTube ? 1 : 0)) / 2f);
                var g = WaterGeometry(count, topCount);
                float k = g.K;
                var buttons = new Button[count];
                var glasses = new ReferenceTubeGraphic[count];
                var centers = new float[count];
                var rims = new float[count];
                Action offerSpare = () =>
                {
                    if (busy || board.IsSolved) return;
                    // The spare bottle is a rewarded ad in AdMob builds (granted directly elsewhere).
                    Confirm("Free empty bottle", "Use a token to get a free empty bottle?", () => WithRewardedAd(true, () =>
                    {
                        if (session != _screenSession || busy || board.IsSolved || !board.UnlockExtraTube()) return;
                        selected = hintFrom = hintTo = -1; justCompleted = -1; Play(Sfx.Good); render();
                    }));
                };
                Action<int, bool> lift = (tube, up) =>
                {
                    var rect = buttons[tube].GetComponent<RectTransform>();
                    float rest = -rims[tube], raised = rest + g.Lift;
                    int version = ++liftVersion[tube];
                    if (MotionInstant) { rect.anchoredPosition = new Vector2(rect.anchoredPosition.x, up ? raised : rest); return; }
                    StartCoroutine(WaterLiftMotion(rect, up ? raised : rest, liftVersion, tube, version));
                };
                // Wooden board and one shelf per row (decoration, behind the tubes).
                WaterBoard(page, true, 204, ReviewHeight - 202);
                for (int shelfRow = 0; shelfRow < 2; shelfRow++)
                    if ((shelfRow == 0 ? g.TopCount : g.BottomCount) > 0) WaterShelf(page, g.RimY(shelfRow) + 292 * k, k);
                for (int t = 0; t < count; t++)
                {
                    int tube = t, row = t < topCount ? 0 : 1, column = row == 0 ? t : t - topCount;
                    int inRow = row == 0 ? g.TopCount : g.BottomCount;
                    float cx = g.CenterX(column, inRow), rim = g.RimY(row);
                    centers[t] = cx; rims[t] = rim;
                    bool locked = board.IsLocked(tube);
                    // Stand under the bottle (decoration only; added first so it stays behind).
                    var stand = Panel(page, new Color(0, 0, 0, .26f)); stand.name = prefix + "-stand-" + tube;
                    stand.GetComponent<Image>().sprite = ReviewDisc();
                    Place(stand, cx - 80 * k, rim + 291 * k, 160 * k, 28 * k);
                    stand.GetComponent<Image>().raycastTarget = false;
                    var button = ReviewButton(page, prefix + "-container-" + tube, "", Color.clear, () =>
                    {
                        if (busy || board.IsSolved) return;
                        if (board.IsLocked(tube)) { offerSpare(); return; }
                        foreach (var mark in hintMarks) if (mark != null) Destroy(mark);
                        hintMarks.Clear(); hintFrom = hintTo = -1;
                        if (selected < 0)
                        {
                            if (board.Count(tube) == 0 || board.IsComplete(tube)) { UiMotion.Shake(buttons[tube]); Play(Sfx.Bad); return; }
                            selected = tube; Play(Sfx.Tap); lift(tube, true); logState(); return;
                        }
                        if (selected == tube) { selected = -1; Play(Sfx.Tap); lift(tube, false); logState(); return; }
                        int source = selected;
                        if (!board.CanMove(source, tube)) { UiMotion.Shake(buttons[tube]); Play(Sfx.Bad); return; }
                        int sourceCount = board.Count(source), liquidColor = board.ColorAt(source, sourceCount - 1), amount = 1;
                        while (amount < sourceCount && board.ColorAt(source, sourceCount - amount - 1) == liquidColor) amount++;
                        amount = Mathf.Min(amount, ColorSortBoard.Capacity - board.Count(tube));
                        if (MotionInstant)
                        {
                            board.Move(source, tube); selected = -1;
                            justCompleted = board.IsComplete(tube) ? tube : -1;
                            Play(justCompleted >= 0 ? Sfx.Good : Sfx.Pop); render(); return;
                        }
                        // Input is held during the pour, but Undo/Hint/Restart keep
                        // their normal look (original keeps them enabled-looking).
                        busy = true; ++liftVersion[source];
                        // Recording: Restart turns white as the first pour starts (7.35 s).
                        restartButton.interactable = true; if (undoView != null) undoView.interactable = true;
                        var sourceRect = buttons[source].GetComponent<RectTransform>();
                        Vector2 rest = new Vector2(centers[source] - g.Width / 2, -rims[source]);
                        // Fixed pour point: lowest lip corner at (target centre + 1, target rim - 150).
                        Vector2 lipPoint = new Vector2(centers[tube] + k, -(rims[tube] - 150 * k));
                        // Body leans toward the screen centre; centre-column targets lean left.
                        bool bodyRight = centers[tube] < 340;
                        logState();
                        StartCoroutine(WaterPourMotion(page, sourceRect, glasses[source], glasses[tube], rest, lipPoint, bodyRight, sourceCount, amount, liquidColor, k,
                            () => session == _screenSession && page != null, () => Play(Sfx.Pop), () =>
                            {
                                if (session != _screenSession) return;
                                board.Move(source, tube); selected = -1; busy = false;
                                justCompleted = board.IsComplete(tube) ? tube : -1;
                                if (justCompleted >= 0) Play(Sfx.Good);
                                render();
                            }));
                    }, cx - g.Width / 2, rim - (selected == t ? g.Lift : 0), g.Width, g.Height);
                    buttons[t] = button; button.interactable = true;
                    // Original selection is a pure lift: no press scaling of the glass.
                    var press = button.GetComponent<PressScale>(); if (press != null) Destroy(press);
                    var graphic = new GameObject("Tube.GlassAndLiquid", typeof(RectTransform), typeof(CanvasRenderer), typeof(ReferenceTubeGraphic)).GetComponent<ReferenceTubeGraphic>();
                    graphic.transform.SetParent(button.transform, false); Stretch(graphic.rectTransform); graphic.raycastTarget = false;
                    var layers = new int[ColorSortBoard.Capacity];
                    for (int s = 0; s < layers.Length; s++) layers[s] = board.ColorAt(tube, s);
                    graphic.Layers = layers; graphic.Palette = WaterLiquids; graphic.Locked = locked;
                    glasses[t] = graphic;
                    if (PlayerPrefs.GetInt("review.coloursymbols", 0) != 0 && !locked)
                    {
                        for (int slot = 0; slot < ColorSortBoard.Capacity; slot++)
                        {
                            int colorIndex = board.ColorAt(tube, slot); if (colorIndex < 0) continue;
                            float bottom = ReferenceTubeGraphic.LevelY(slot) * k, top = ReferenceTubeGraphic.LevelY(slot + 1) * k;
                            var symbols = new GameObject("Colour symbol", typeof(RectTransform)).GetComponent<RectTransform>();
                            symbols.SetParent(button.transform, false); Place(symbols, 9 * k, g.Height - top, 82 * k, top - bottom);
                            SortSymbol(symbols, colorIndex, 82 * k, top - bottom);
                        }
                    }
                    if (hintFrom == t || hintTo == t)
                    {
                        var arrow = Glyph(page, "arrow3", Grape.Reward, cx - 20, rim - 70, 40, 42); arrow.Weight = 6; arrow.raycastTarget = false;
                        hintMarks.Add(arrow.gameObject);
                        if (!MotionInstant) UiMotion.Pulse(arrow);
                    }
                    if (locked)
                    {
                        var padlock = Glyph(button.transform, "lock", WaterLockGrey, 50 * k - 16 * k, 265 * k - 18 * k, 32 * k, 36 * k);
                        padlock.Weight = 4 * k; padlock.raycastTarget = false;
                        WaterSpareButton(page, cx + 1.5f * k, rim + 351 * k + 20, 75 * k, offerSpare);
                    }
                }

                // Bottom controls: Undo (39-145, 106 px) and Hint (576-680, 104 px).
                // Hint count: APK startNumHints = 2 and the recording shows "2"
                // (the previous build showed 3). At 0 the original shows a video
                // badge: free hints first, then a rewarded ad in AdMob builds
                // (granted directly where there are no ads).
                int hints = PoolHintsLeft("99_WATERSORT");
                float toolsY = ReviewHeight - 190;
                var undo = WaterToolButton(page, prefix + "-undo", "undo", "Undo", 232, toolsY,
                    () => { if (busy || board.IsSolved) return; if (board.Undo()) { selected = hintFrom = hintTo = -1; justCompleted = -1; render(); } });
                undo.interactable = board.CanUndo;
                undoView = undo;
                var hintButton = WaterToolButton(page, prefix + "-hint", "bulb", "Hint", 384, toolsY, () =>
                {
                    if (busy || board.IsSolved) return;
                    var move = board.Hint();
                    if (!move.HasValue) { Toast("Try Undo or the spare tube"); return; }
                    var found = move.Value;
                    WithRewardedAd(PoolHintsLeft("99_WATERSORT") <= 0, () =>
                    {
                        if (busy || board.IsSolved) return;
                        AnalyticsHint("99_WATERSORT");
                        PoolSpendHint("99_WATERSORT"); selected = -1; hintFrom = found.From; hintTo = found.To; render();
                    });
                });
                hintButton.interactable = true;
                WaterHintBadge(hintButton.transform, prefix + "-hint", hints);
                if (hints <= 0) MarkRewardedButton(hintButton.gameObject);
                SaveStore.Write(saveKey, board.ExportSave());

                // Completed tube: glow, rising coloured balls and a white burst
                // (no check mark). Then, if solved, the level choreography.
                if (justCompleted >= 0 && justCompleted < count && !MotionInstant)
                    WaterTubeCompleteFx(page, buttons[justCompleted].GetComponent<RectTransform>(), centers[justCompleted], rims[justCompleted], k,
                        board.ColorAt(justCompleted, 0));
                justCompleted = -1;
                if (board.IsSolved && !reported)
                {
                    reported = true; busy = true;
                    AnalyticsWin("99_WATERSORT", null, level);
                    if (board.Level > 0) RecordBest("99_WATERSORT.moves." + board.Level, board.Moves, true);
                    var done = new List<Vector3>();
                    for (int t = 0; t < count; t++) if (board.IsComplete(t)) done.Add(new Vector3(centers[t], rims[t], board.ColorAt(t, 0)));
                    StartCoroutine(WaterLevelComplete(page, session, done, g, next));
                }
                logState = () => Debug.Log("VideoReview screen=water level=" + level + " tubes=" + count + " moves=" + board.Moves + " selected=" + selected
                    + " busy=" + busy + " geometry=" + Mathf.RoundToInt(g.Spacing) + "," + Mathf.RoundToInt(g.TopY) + "," + Mathf.RoundToInt(g.Height) + ","
                    + Mathf.RoundToInt(g.RowGap) + "," + g.TopCount + " hints=" + hints);
                logState();
            };
            render();
        }

        // ---- Paper look shared by Water Sort and Nuts and Bolts (decoration only) ----------------------------

        private static Sprite _waterWoodBoard, _waterSteelBoard;

        // Rounded board with its material baked in (128 px, sliced): dark walnut with grain, or brushed blue steel.
        private static Sprite WaterBoardSprite(bool wood)
        {
            if (wood && _waterWoodBoard != null) return _waterWoodBoard;
            if (!wood && _waterSteelBoard != null) return _waterSteelBoard;
            const int size = 128, radius = 40;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            texture.wrapMode = TextureWrapMode.Clamp; texture.filterMode = FilterMode.Bilinear;
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float px = x + .5f, py = y + .5f;
                float cx = Mathf.Clamp(px, radius, size - radius), cy = Mathf.Clamp(py, radius, size - radius);
                float d = Vector2.Distance(new Vector2(px, py), new Vector2(cx, cy));
                float inside = d > 0 ? radius - d : Mathf.Min(Mathf.Min(px, size - px), Mathf.Min(py, size - py));
                float alpha = Mathf.Clamp01(inside + .5f);
                float u = px / size, v = py / size;
                float glow = Mathf.Clamp01(1 - Vector2.Distance(new Vector2(u, v), new Vector2(.5f, .72f)) * 1.35f);
                float noise = ((x * 73856093) ^ (y * 19349663)) & 255;
                noise = (noise / 255f - .5f) * 6f;
                Color c;
                if (wood)
                {
                    c = Color.Lerp(new Color32(92, 58, 40, 255), new Color32(142, 92, 62, 255), glow);
                    float grain = Mathf.Sin(py * .55f + Mathf.Sin(px * .09f) * 2.2f);
                    if (grain > .86f) c *= .84f;
                }
                else
                {
                    c = Color.Lerp(new Color32(52, 76, 106, 255), new Color32(86, 116, 150, 255), glow);
                    if (y % 2 == 0) c *= .95f;
                }
                c = new Color(c.r + noise / 255f, c.g + noise / 255f, c.b + noise / 255f, 1);
                if (inside < 3.5f) c = wood ? new Color32(168, 140, 118, 255) : new Color32(150, 166, 184, 255);
                else if (inside < 8) c = Color.Lerp(c * .62f, c, (inside - 3.5f) / 4.5f);
                c.a = alpha;
                pixels[y * size + x] = c;
            }
            texture.SetPixels32(pixels); texture.Apply(false, true);
            var sprite = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(.5f, .5f), 100, 0, SpriteMeshType.FullRect, new Vector4(radius, radius, radius, radius));
            if (wood) _waterWoodBoard = sprite; else _waterSteelBoard = sprite;
            return sprite;
        }

        // Game board panel behind the tubes / bolts.
        private static RectTransform WaterBoard(RectTransform page, bool wood, float top, float bottom)
        {
            var board = Panel(page, Color.white); board.name = wood ? "Water.Board" : "Nuts.Board";
            Place(board, 32, top, 656, Mathf.Max(100, bottom - top));
            var image = board.GetComponent<Image>();
            image.sprite = WaterBoardSprite(wood); image.type = Image.Type.Sliced; image.pixelsPerUnitMultiplier = 40f / 34f; image.raycastTarget = false;
            return board;
        }

        // Light wooden shelf plank a tube row stands on.
        private static void WaterShelf(RectTransform page, float y, float k)
        {
            var outer = Panel(page, new Color32(46, 30, 24, 255)); outer.name = "Water.Shelf";
            Place(outer, 52, y, 616, 32 * k); ReviewPlate(outer, new Color32(46, 30, 24, 255), 10 * k); outer.GetComponent<Image>().raycastTarget = false;
            var plank = Panel(outer, new Color32(222, 190, 140, 255));
            Place(plank, 3, 2.5f * k, 610, 27 * k); ReviewPlate(plank, new Color32(222, 190, 140, 255), 8 * k); plank.GetComponent<Image>().raycastTarget = false;
            var top = Panel(plank, new Color32(240, 218, 176, 255));
            Place(top, 0, 0, 610, 11 * k); ReviewPlate(top, new Color32(240, 218, 176, 255), 6 * k); top.GetComponent<Image>().raycastTarget = false;
        }

        // Header of Water Sort and Nuts and Bolts: back arrow, tier above a slab "Level N", restart. Returns the restart button.
        private Button WaterHeader(RectTransform page, string backName, string restartName, string tier, string title, Action back, Action restart)
        {
            PaperGameIconButton(page, backName, "PaperBack", 14, 82, 84, 40, PaperText, back);
            PaperGameStatPlate(page, 190, 66, 340, 108);
            var tierText = ReviewText(page, tier, 160, 74, 400, 34, 24, PaperText2, false);
            tierText.alignment = TextAnchor.MiddleCenter; tierText.raycastTarget = false;
            var titleText = PaperMeLabel(page, title, 140, 106, 440, 66, 50, PaperText, TextAnchor.MiddleCenter, true);
            titleText.name = "Water.Title";
            var restartButton = PaperGameIconButton(page, restartName, "PaperReset", 622, 82, 84, 40, PaperText, restart);
            restartButton.gameObject.AddComponent<WaterToolState>().Initialize(restartButton);
            return restartButton;
        }

        // Bold paper tool button (face, accent ring, tinted line icon, caption) and a caption below it (Undo, Hint, Add).
        // glyph is a GameplayGlyph kind ("undo", "bulb", "plus"); pass null to draw your own icon inside the returned button.
        private Button WaterToolButton(RectTransform page, string name, string glyph, string caption, float x, float y, Action action)
        {
            const float box = 104;
            var button = ReviewButton(page, name, "", Color.clear, action, x, y, box, box);
            var oldLabel = button.GetComponentInChildren<Text>();
            if (oldLabel != null) UnityEngine.Object.Destroy(oldLabel.gameObject);
            PaperGameToolFace(button.transform, 0, 0, box);
            if (glyph != null)
            {
                var icon = Glyph(button.transform, glyph, PaperGameToolInk, box * .27f, box * .27f, box * .46f, box * .46f);
                icon.Weight = 6f; icon.raycastTarget = false;
            }
            PaperGameToolCaption(button.transform, caption, 0, box + 8, box);
            button.gameObject.AddComponent<WaterToolState>().Initialize(button);
            return button;
        }

        // Small burgundy count dot on the Hint button (top right), or the green video badge at 0.
        private void WaterHintBadge(Transform button, string name, int hints)
        {
            for (int i = button.childCount - 1; i >= 0; i--)
            {
                var child = button.GetChild(i);
                if (child.name == name + ".Badge" || child.name == name + ".Video") { child.gameObject.SetActive(false); Destroy(child.gameObject); }
            }
            if (hints <= 0) { PoolHintVideoBadge(button, name + ".Video", 104); return; }
            var dot = Panel(button, PaperAccent); dot.name = name + ".Badge";
            dot.GetComponent<Image>().sprite = ReviewDisc(); dot.GetComponent<Image>().raycastTarget = false;
            Place(dot, 100 - 36 + 8, -14, 36, 36);
            var number = ReviewText(dot, hints.ToString(), 0, -1, 36, 36, 22, PaperOnAccent, false);
            number.alignment = TextAnchor.MiddleCenter; number.raycastTarget = false;
        }

        // Add-bottle button under the locked slot: 75 px gold disc with "+",
        // a small bottle and the rewarded-video badge (a rewarded ad in AdMob builds).
        private void WaterSpareButton(RectTransform page, float cx, float cy, float size, Action action)
        {
            var spare = ReviewButton(page, "water-sort-spare", "", PaperAccent, action, cx - size / 2, cy - size / 2, size, size);
            spare.image.sprite = ReviewDisc(); spare.image.type = Image.Type.Simple;
            float u = size / 75f;
            var plus = Art.ReferenceIcon("Add");
            if (plus != null)
            {
                var image = new GameObject("Spare.Plus", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                image.transform.SetParent(spare.transform, false); image.sprite = plus; image.preserveAspect = true; image.raycastTarget = false;
                Place(image.rectTransform, 6 * u, 22 * u, 30 * u, 30 * u);
            }
            else { var g = Glyph(spare.transform, "plus", Color.white, 6 * u, 22 * u, 30 * u, 30 * u); g.Weight = 6 * u; g.raycastTarget = false; }
            var bottle = Art.ReferenceIcon("BottleFillIcon1");
            if (bottle != null)
            {
                var image = new GameObject("Spare.Bottle", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                image.transform.SetParent(spare.transform, false); image.sprite = bottle; image.preserveAspect = true; image.raycastTarget = false;
                Place(image.rectTransform, 39 * u, 13 * u, 18 * u, 46 * u);
            }
            var badge = Panel(spare.transform, Color.white); badge.name = "water-sort-spare.Video";
            badge.GetComponent<Image>().sprite = ReviewDisc(); badge.GetComponent<Image>().raycastTarget = false;
            Place(badge, 48.5f * u, 47.5f * u, 30 * u, 30 * u);
            var green = Panel(badge, new Color32(47, 183, 69, 255)); green.GetComponent<Image>().sprite = ReviewDisc();
            green.GetComponent<Image>().raycastTarget = false; Place(green, 2.5f * u, 2.5f * u, 25 * u, 25 * u);
            var clap = Art.ReferenceIcon("WatchAdIcon");
            if (clap != null)
            {
                var image = new GameObject("WatchAd", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                image.transform.SetParent(green, false); image.sprite = clap; image.preserveAspect = true; image.raycastTarget = false;
                Place(image.rectTransform, 5.5f * u, 5.5f * u, 14 * u, 14 * u);
            }
            MarkRewardedButton(spare.gameObject);
        }

        // Selection: straight up 51 px in ~0.22 s (measured curve fits smoothstep).
        private IEnumerator WaterLiftMotion(RectTransform tube, float toY, int[] versions, int index, int version)
        {
            if (tube == null) yield break;
            float fromY = tube.anchoredPosition.y, time = 0;
            while (time < .22f)
            {
                if (tube == null || versions[index] != version) yield break;
                time += Time.unscaledDeltaTime;
                float e = Mathf.SmoothStep(0, 1, Mathf.Clamp01(time / .22f));
                tube.anchoredPosition = new Vector2(tube.anchoredPosition.x, Mathf.Lerp(fromY, toY, e));
                yield return null;
            }
        }

        // View-only pour. Travel 0.28-0.31 s (ease in-out, angle ramps with it),
        // pour 0.18 + 0.12 x units s with the lip corner fixed while the tilt
        // follows the liquid, return 0.33-0.41 s straight to the rest position.
        // The caller commits the already validated move in done().
        private IEnumerator WaterPourMotion(RectTransform page, RectTransform source, ReferenceTubeGraphic sourceGlass, ReferenceTubeGraphic targetGlass,
            Vector2 rest, Vector2 lip, bool bodyRight, int sourceCount, int amount, int colorIndex, float k, Func<bool> alive, Action pouring, Action done)
        {
            if (source == null || sourceGlass == null || targetGlass == null) { if (alive()) done(); yield break; }
            var streamObject = new GameObject("Water.PourStream", typeof(RectTransform), typeof(CanvasRenderer), typeof(ReferencePourStreamGraphic));
            var stream = streamObject.GetComponent<ReferencePourStreamGraphic>();
            var streamRect = stream.rectTransform;
            streamRect.SetParent(page, false);
            streamRect.anchorMin = Vector2.zero; streamRect.anchorMax = Vector2.one; streamRect.pivot = new Vector2(0, 1);
            streamRect.offsetMin = streamRect.offsetMax = Vector2.zero;
            stream.raycastTarget = false;
            // Moving tube above every other tube; stream above the target rim.
            source.SetAsLastSibling();
            Color liquid = WaterLiquids[colorIndex % WaterLiquids.Length];
            Vector2 corner = bodyRight ? Vector2.zero : new Vector2(source.rect.width, 0);
            float sign = bodyRight ? 1 : -1;
            float a0 = sign * WaterPourAngle(sourceCount), a1 = sign * WaterPourAngle(sourceCount - amount);
            Vector2 start = source.anchoredPosition;
            Vector2 poured = lip - (Vector2)(Quaternion.Euler(0, 0, a0) * corner);
            Vector2 finish = lip - (Vector2)(Quaternion.Euler(0, 0, a1) * corner);
            float travel = Mathf.Clamp(.25f + Vector2.Distance(start, poured) / 6000f, .28f, .31f);
            float pour = .18f + .12f * amount;
            float back = Mathf.Clamp(.33f + Vector2.Distance(finish, rest) / 3000f, .33f, .41f);
            float streamWidth = 7.5f * k, crownWidth = 24 * k;
            bool finished = false;
            try
            {
                float time = 0;
                while (time < travel)
                {
                    if (!alive() || source == null) yield break;
                    time += Time.unscaledDeltaTime;
                    float e = Mathf.SmoothStep(0, 1, Mathf.Clamp01(time / travel)), angle = a0 * e;
                    source.anchoredPosition = Vector2.Lerp(start, poured, e);
                    source.localRotation = Quaternion.Euler(0, 0, angle);
                    sourceGlass.SetPresentation(0, colorIndex, angle);
                    yield return null;
                }
                if (pouring != null) pouring();
                time = 0;
                Vector2 surface = lip;
                while (time < pour)
                {
                    if (!alive() || source == null || targetGlass == null) yield break;
                    time += Time.unscaledDeltaTime;
                    float p = Mathf.Clamp01(time / pour), angle = Mathf.Lerp(a0, a1, p);
                    source.localRotation = Quaternion.Euler(0, 0, angle);
                    source.anchoredPosition = lip - (Vector2)(Quaternion.Euler(0, 0, angle) * corner);
                    sourceGlass.SetPresentation(-amount * p, colorIndex, angle);
                    targetGlass.SetPresentation(amount * p, colorIndex, 0);
                    // Full-length stream from the first frame, down to the rising surface.
                    surface = page.InverseTransformPoint(targetGlass.rectTransform.TransformPoint(targetGlass.SurfaceLocal()));
                    stream.Set(lip, new Vector2(lip.x, surface.y), liquid, streamWidth, true, 1, crownWidth);
                    yield return null;
                }
                sourceGlass.SetPresentation(-amount, colorIndex, a1);
                targetGlass.SetPresentation(amount, colorIndex, 0);
                surface = page.InverseTransformPoint(targetGlass.rectTransform.TransformPoint(targetGlass.SurfaceLocal()));
                // Stream cuts in one frame; the splash crown settles in ~0.05 s.
                time = 0;
                while (time < back)
                {
                    if (!alive() || source == null) yield break;
                    time += Time.unscaledDeltaTime;
                    float e = Mathf.SmoothStep(0, 1, Mathf.Clamp01(time / back)), angle = a1 * (1 - e);
                    stream.Set(lip, new Vector2(lip.x, surface.y), liquid, streamWidth, false, 1 - Mathf.Clamp01(time / .05f), crownWidth);
                    source.anchoredPosition = Vector2.Lerp(finish, rest, e);
                    source.localRotation = Quaternion.Euler(0, 0, angle);
                    sourceGlass.SetPresentation(-amount, colorIndex, angle);
                    yield return null;
                }
                source.anchoredPosition = rest; source.localRotation = Quaternion.identity;
                finished = alive();
            }
            finally
            {
                if (streamObject != null) Destroy(streamObject);
            }
            if (finished) done();
        }

        // Single tube completed (recording 10.09 s, ~0.95 s): liquid brightens
        // with rising bubbles, a warm halo, coloured balls leave the mouth and
        // gather above it, collapse to one disc and burst into white dots.
        private void WaterTubeCompleteFx(RectTransform page, RectTransform tube, float cx, float rim, float k, int colorIndex)
        {
            var random = new System.Random(unchecked((int)(Time.realtimeSinceStartup * 1000) + colorIndex));
            Color liquid = WaterLiquids[colorIndex % WaterLiquids.Length], bright = WaterBright[colorIndex % WaterBright.Length];
            Func<float> r = () => (float)random.NextDouble();
            var halo = NutsFxImage(page, Art.Glow, new Color32(255, 172, 72, 255), cx, rim + 152 * k, 230 * k, 430 * k);
            halo.SetSiblingIndex(tube.GetSiblingIndex());
            var haloFx = halo.gameObject.AddComponent<NutsFxParticle>(); haloFx.Delay = .05f; haloFx.FadeIn = .04f; haloFx.Life = .3f; haloFx.FadeOut = .24f; haloFx.StartAlpha = .55f;
            for (int i = 0; i < 3; i++)
            {
                var warm = NutsFxImage(page, Art.Glow, Color.Lerp(liquid, new Color32(255, 196, 120, 255), .5f), cx + (r() - .5f) * 30 * k, rim + (80 + r() * 190) * k, 62 * k, 62 * k);
                var fx = warm.gameObject.AddComponent<NutsFxParticle>(); fx.FadeIn = .1f; fx.Life = .5f; fx.FadeOut = .3f; fx.StartAlpha = .7f; fx.Delay = i * .04f;
            }
            for (int i = 0; i < 6; i++)
            {
                float size = (10 + r() * 10) * k;
                var bubble = NutsFxImage(page, ReviewDisc(), Color.white, cx + (r() - .5f) * 50 * k, rim + (150 + r() * 140) * k, size, size);
                var fx = bubble.gameObject.AddComponent<NutsFxParticle>(); fx.Velocity = new Vector2(0, (220 + r() * 120) * k);
                fx.Life = .4f; fx.Delay = r() * .15f; fx.FadeIn = .06f; fx.FadeOut = .15f; fx.StartAlpha = .4f;
            }
            // Ball cluster: rises from inside the mouth to ~64 px above the rim.
            Vector2 gather = new Vector2(cx + 25 * k, rim - 64 * k);
            for (int i = 0; i < 4; i++)
            {
                Vector2 from = new Vector2(cx + (r() - .5f) * 40 * k, rim + (30 + r() * 20) * k);
                Vector2 to = gather + new Vector2((r() - .5f) * 70 * k, (r() - .5f) * 40 * k);
                float size = (20 + r() * 6) * k;
                var ball = NutsFxImage(page, ReviewDisc(), bright, from.x, from.y, size, size);
                var fx = ball.gameObject.AddComponent<NutsFxParticle>();
                fx.Velocity = new Vector2(to.x - from.x, -(to.y - from.y)) / .5f; fx.Delay = .05f + i * .02f; fx.Life = .5f - i * .02f;
                fx.FadeIn = .05f; fx.FadeOut = .03f; fx.Grow = .8f;
            }
            var core = NutsFxImage(page, ReviewDisc(), bright, gather.x, gather.y, 76 * k, 76 * k);
            var coreFx = core.gameObject.AddComponent<NutsFxParticle>(); coreFx.Delay = .55f; coreFx.Life = .08f; coreFx.FadeIn = .01f; coreFx.FadeOut = .04f; coreFx.Grow = -.4f;
            int dots = 8 + random.Next(7);
            for (int i = 0; i < dots; i++)
            {
                float size = (8 + r() * 8) * k, side = i % 2 == 0 ? 1 : -1;
                var dot = NutsFxImage(page, ReviewDisc(), Color.white, gather.x, gather.y, size, size);
                var fx = dot.gameObject.AddComponent<NutsFxParticle>();
                fx.Velocity = new Vector2(side * (120 + r() * 200), (r() - .5f) * 160) * k;
                fx.Delay = .58f; fx.Life = .3f + r() * .07f; fx.FadeIn = .02f; fx.FadeOut = .14f;
            }
        }

        // Level complete (recording 18.31-20.64 s): last tube effect, white
        // bubbles in every finished tube (+0.75 s), one star per tube rising in
        // its colour (+0.90 s), white dot swooshes (+1.54 s), then the shared
        // CONGRATS! screen 2.33 s after the final pour returned.
        private IEnumerator WaterLevelComplete(RectTransform page, int session, List<Vector3> done, WaterLayout g, Action next)
        {
            if (MotionInstant)
            {
                yield return NutsWait(.25f, session);
                if (session == _screenSession) WaterSortCongrats(next);
                yield break;
            }
            float k = g.K;
            var random = new System.Random(unchecked((int)(Time.realtimeSinceStartup * 1000)));
            Func<float> r = () => (float)random.NextDouble();
            yield return NutsWait(.75f, session);
            if (session != _screenSession || page == null) yield break;
            foreach (var tube in done)
                for (int i = 0; i < 10; i++)
                {
                    float size = (12 + r() * 14) * k;
                    var bubble = NutsFxImage(page, ReviewDisc(), Color.white, tube.x + (r() - .5f) * 52 * k, tube.y + (70 + r() * 220) * k, size, size);
                    var fx = bubble.gameObject.AddComponent<NutsFxParticle>(); fx.Velocity = new Vector2(0, (60 + r() * 80) * k);
                    fx.Delay = r() * .15f; fx.Life = .7f + r() * .2f; fx.FadeIn = .1f; fx.FadeOut = .35f; fx.StartAlpha = .35f + r() * .15f;
                }
            yield return NutsWait(.15f, session);
            if (session != _screenSession || page == null) yield break;
            var starSprite = Art.ReferenceIcon("Stella");
            foreach (var tube in done)
            {
                Color tint = WaterLiquids[(int)tube.z % WaterLiquids.Length];
                float rise = (90 + r() * 20) * k / .6f;
                RectTransform star;
                if (starSprite != null) { star = NutsFxImage(page, starSprite, tint, tube.x, tube.y - 10 * k, 24 * k, 24 * k); star.GetComponent<Image>().preserveAspect = true; }
                else star = NutsFxStar(page, tint, tube.x, tube.y - 10 * k, 24 * k);
                star.localRotation = Quaternion.Euler(0, 0, (r() - .5f) * 40);
                var fx = star.gameObject.AddComponent<NutsFxParticle>(); fx.Velocity = new Vector2((r() - .5f) * 20 * k, rise);
                fx.Life = .6f; fx.FadeIn = .05f; fx.FadeOut = .06f; fx.Grow = 40f / 24f - 1;
                for (int i = 0; i < 9; i++)
                {
                    float size = (14 + r() * 9) * k, at = i * .06f;
                    var trail = NutsFxImage(page, ReviewDisc(), new Color32(196, 156, 232, 255), tube.x + (r() - .5f) * 12 * k, tube.y - 10 * k - rise * at, size, size);
                    var trailFx = trail.gameObject.AddComponent<NutsFxParticle>(); trailFx.Delay = at; trailFx.Life = .45f; trailFx.FadeIn = .04f; trailFx.FadeOut = .3f;
                    trailFx.StartAlpha = .45f; trailFx.Velocity = new Vector2(0, 20 * k);
                }
                var pop = NutsFxImage(page, Art.Glow, Color.white, tube.x, tube.y - 10 * k - rise * .6f, 54 * k, 54 * k);
                var popFx = pop.gameObject.AddComponent<NutsFxParticle>(); popFx.Delay = .57f; popFx.Life = .16f; popFx.FadeIn = .02f; popFx.FadeOut = .1f; popFx.Grow = .6f;
            }
            yield return NutsWait(.64f, session);
            if (session != _screenSession || page == null) yield break;
            StartCoroutine(WaterSweep(page, session, g.TopY - 160 * k, 160 * k, 46 * k, 0, 14, 1));
            StartCoroutine(WaterSweep(page, session, g.TopY + 240 * k, 120 * k, 6 * k, .06f, 12, 2));
            StartCoroutine(WaterSweep(page, session, g.TopY + g.Height + 34 * k, 145 * k, 48 * k, .12f, 14, 3));
            yield return NutsWait(.79f, session);
            if (session != _screenSession) yield break;
            WaterSortCongrats(next);
        }

        // A ring/train of white dots sweeping left to right along a shallow
        // ellipse, then dispersing (~0.75 s).
        private IEnumerator WaterSweep(RectTransform page, int session, float y, float rx, float ry, float delay, int count, int seed)
        {
            yield return NutsWait(delay, session);
            if (session != _screenSession || page == null) yield break;
            var random = new System.Random(seed * 7919 + (int)(Time.realtimeSinceStartup * 100));
            var dots = new RectTransform[count];
            var images = new Image[count];
            var phases = new float[count];
            for (int i = 0; i < count; i++)
            {
                float size = 8 + (float)random.NextDouble() * 4;
                dots[i] = NutsFxImage(page, ReviewDisc(), Color.white, -100, y, size, size);
                images[i] = dots[i].GetComponent<Image>();
                phases[i] = i * Mathf.PI * 2 / count + (float)random.NextDouble() * .2f;
            }
            float duration = .75f, time = 0;
            try
            {
                while (time < duration)
                {
                    if (session != _screenSession || page == null) yield break;
                    time += Time.unscaledDeltaTime;
                    float t = Mathf.Clamp01(time / duration);
                    float centre = Mathf.Lerp(-rx * .4f, 720 + rx * .2f, t * (2 - t) * .9f);
                    float spread = 1 + Mathf.Max(0, (t - .65f) / .35f) * .9f;
                    float alpha = Mathf.Clamp01((1 - t) / .3f) * Mathf.Clamp01(t / .08f);
                    for (int i = 0; i < count; i++)
                    {
                        if (dots[i] == null) continue;
                        float a = phases[i] + t * 4.5f;
                        dots[i].anchoredPosition = new Vector2(centre + Mathf.Cos(a) * rx * spread, -(y + Mathf.Sin(a) * ry * spread));
                        images[i].color = new Color(1, 1, 1, alpha);
                    }
                    yield return null;
                }
            }
            finally
            {
                foreach (var dot in dots) if (dot != null) Destroy(dot.gameObject);
            }
        }
    }
    // Fades a paper tool button's icon and caption while the button is disabled (Undo before the first move).
    public sealed class WaterToolState : MonoBehaviour
    {
        private UnityEngine.UI.Button _button;
        private UnityEngine.UI.Graphic[] _parts;
        private bool _last, _ready;

        public void Initialize(UnityEngine.UI.Button button) { _button = button; _ready = false; }

        private void LateUpdate()
        {
            if (_button == null) return;
            bool active = _button.IsInteractable();
            if (_ready && active == _last) return;
            _ready = true; _last = active;
            _parts = GetComponentsInChildren<UnityEngine.UI.Graphic>(true);
            for (int i = 0; i < _parts.Length; i++)
                if (_parts[i] != null) _parts[i].canvasRenderer.SetAlpha(active ? 1f : .4f);
        }
    }
}
