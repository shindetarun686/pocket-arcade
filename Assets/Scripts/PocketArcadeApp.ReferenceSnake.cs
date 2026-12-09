using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace PocketArcade
{
    // Snake (79_SNAKE2) following the original APK prefab
    // (UIReview/apk-ui-analysis-20261125/79_SNAKE2.md) and the decoded poster
    // original-posters-20261125b/79_SNAKE2.png:
    //  - page = camera clear colour #00C2F0 (dark: #242424), navy walls #16324C
    //    one cell thick (dark #0E0F11), cream arena #FFEAB0 (dark #151618) with
    //    every other row/column tinted #FFC578 at 22% (dark #464646 at 11%);
    //  - body: rim #498251 (1.16 cell), fill #32B744 (0.93), three light pills
    //    #76CA3E parallel to the travel direction; head: rim #3D994A (1.24),
    //    fill #76CA3E, two nostrils #498251 at the front, big googly eyes at the
    //    back looking forward; pointed tail; soft shadows #0000002D up-left;
    //  - food: rim #95413D (1.32), fill #FF5F57 (1.07) with a black/green drop;
    //  - real-time movement at movesPerSecond 5 / 7.5 / 10 with smooth
    //    interpolation, swipes (40 px, no finger-up needed) and taps
    //    (always turn), eat burst (stars + apple parts), crash hit, then the
    //    shared score Game Over card. Rules: SnakeRefBoard (snake.v2.<tier>).
    public sealed partial class PocketArcadeApp
    {
        private SnakeRefBoard _snakeRef;

        private static Color SnakePageColor { get { return ReferenceDarkMode ? (Color)new Color32(36, 36, 36, 255) : (Color)new Color32(0, 194, 240, 255); } }
        private static Color SnakeArena { get { return ReferenceDarkMode ? (Color)new Color32(46, 76, 54, 255) : (Color)new Color32(160, 199, 144, 255); } }
        private static Color SnakeStripe { get { return ReferenceDarkMode ? (Color)new Color32(0, 0, 0, 28) : (Color)new Color32(70, 120, 70, 34); } }
        private static Color SnakeFrameStone { get { return ReferenceDarkMode ? (Color)new Color32(96, 88, 76, 255) : (Color)new Color32(176, 160, 136, 255); } }
        private static Color SnakeFrameDark { get { return ReferenceDarkMode ? (Color)new Color32(70, 64, 56, 255) : (Color)new Color32(140, 124, 104, 255); } }
        private static Color SnakeFrameRim { get { return ReferenceDarkMode ? (Color)new Color32(30, 36, 28, 255) : (Color)new Color32(70, 62, 50, 255); } }
        private static Color SnakeWall { get { return ReferenceDarkMode ? (Color)new Color32(14, 15, 17, 255) : (Color)new Color32(107, 70, 184, 255); } }
        private static readonly Color SnakeSegRim = new Color32(27, 74, 56, 255);     // dark scale outline
        private static readonly Color SnakeSegFill = new Color32(47, 143, 104, 255);   // scale green
        private static readonly Color SnakeDeco = new Color32(120, 192, 150, 120);     // belly stripe
        private static readonly Color SnakeHeadRim = new Color32(27, 74, 56, 255);    // head outline
        private static readonly Color SnakeEyeWhite = new Color32(247, 239, 214, 255); // poster; Frame #FFFFFF
        private static readonly Color SnakeShadow = new Color32(0, 0, 0, 45);         // #0000002D
        private static readonly Color SnakeFoodRim = new Color32(122, 24, 44, 255);   // apple edge
        private static readonly Color SnakeFoodFill = new Color32(200, 38, 62, 255);  // apple red
        private static readonly string[] SnakeDirNames = { "Up", "Right", "Down", "Left" };

        private sealed class SnakeView
        {
            public RectTransform Board, Shadows, FoodLayer, Body, Fx, Head, HeadShadow, Tail, TailShadow, Hint, Hand;
            public float C; public int W;
            public readonly List<RectTransform> Segments = new List<RectTransform>();      // body index i -> Segments[i - 1]
            public readonly List<RectTransform> SegmentShadows = new List<RectTransform>();
            public readonly Dictionary<int, RectTransform> Foods = new Dictionary<int, RectTransform>();
            public Vector2[] Pos = new Vector2[0];
            public Vector2 HeadPos;
            public float HeadPulse = -1;
            // Cell centre in board units (x right, y down; the wall is one cell).
            public Vector2 Center(int cell) { return new Vector2((1.5f + cell % W) * C, (1.5f + cell / W) * C); }
        }

        private void ShowReferenceSnake()
        {
            int session = ++_screenSession;
            const string id = "79_SNAKE2";
            int tier = Mathf.Clamp(ReferenceDifficultyFor(id), 0, SnakeRefBoard.Tiers - 1);
            string saveKey = "snake.v2." + tier, bestKey = id + ".score." + tier;
            if (_snakeRef == null || _snakeRef.Tier != tier)
            {
                try { _snakeRef = SnakeRefBoard.FromSave(SaveStore.Load<SnakeRefSave>(saveKey)); if (_snakeRef.Tier != tier || _snakeRef.Over) throw new ArgumentException("tier"); }
                catch (ArgumentException) { _snakeRef = new SnakeRefBoard(tier, (uint)Environment.TickCount); }
            }
            var board = _snakeRef;
            bool manual = SaveStore.UsesIsolatedTestStorage && !_referenceCaptureMotion; // tests step by hand
            bool finished = false, sparkled = false;
            float acc = 0;
            int bestAtStart = Mathf.Max(0, Best(bestKey));
            Action save = () => { if (!board.Over) SaveStore.Write(saveKey, board.Save()); };
            Action newBoard = () => { _snakeRef = new SnakeRefBoard(tier, (uint)Environment.TickCount); SaveStore.Write(saveKey, _snakeRef.Save()); };
            Action fresh = () => { newBoard(); ShowReferenceSnake(); };
            Action leave = () => { save(); BackToLobby(id); };
            float H = ReviewHeight;

            // ---- Page and shell header ----
            var page = ReviewPage(PaperPage, "Reference.Snake");
            ArcPaperPage(page);
            _back = leave;
            ArcBack(page, "Snake.Back", leave);
            ArcRestart(page, "Snake.Restart",
                () => { if (!finished) Confirm(Loc.T("New game?"), Loc.T("Start a new run? Your best score is kept."), () => { fresh(); AnalyticsRestart(id); }); });
            var pills = ArcSoloBar(page, PaperT("Score", "SCORE"), board.Score.ToString(), PaperT("All time", "ALL TIME"),
                Mathf.Max(board.Score, bestAtStart).ToString(), SortDifficultyNames[tier]);

            // ---- Board: walls, arena, stripes ----
            int W = board.Width, R = board.Height;
            float top = 232, bottom = H - 28;
            float c = Mathf.Min((720 - 24) / (W + 2f), (bottom - top) / (R + 2f));
            float bw = (W + 2) * c, bh = (R + 2) * c;
            var v = new SnakeView { C = c, W = W };
            ArcShadow(page, (720 - bw) / 2, top + (bottom - top - bh) / 2, bw, bh, .8f * c);
            v.Board = Panel(page, SnakeFrameStone); v.Board.name = "Snake.Board";
            Place(v.Board, (720 - bw) / 2, top + (bottom - top - bh) / 2, bw, bh);
            ReviewPlate(v.Board, SnakeFrameStone, .8f * c); v.Board.GetComponent<Image>().raycastTarget = false;
            ArcLayer(v.Board, "Snake.FrameGrain", ArcGrainSprite(), new Color(1, 1, 1, .5f), 0, 0, bw, bh, true);
            ArcRounded(v.Board, "Snake.FrameInner", SnakeFrameDark, c * .5f, c * .5f, bw - c, bh - c, .5f * c);
            ArcRounded(v.Board, "Snake.FrameRim", SnakeFrameRim, c * .72f, c * .72f, bw - c * 1.44f, bh - c * 1.44f, .3f * c);
            var arena = Panel(v.Board, SnakeArena); arena.name = "Snake.Arena"; Place(arena, c, c, W * c, R * c);
            arena.GetComponent<Image>().raycastTarget = false;
            ArcLayer(arena, "Snake.Grain", ArcGrainSprite(), new Color(1, 1, 1, .7f), 0, 0, W * c, R * c, true);
            for (int x = 1; x < W; x += 2) { var s = Panel(arena, SnakeStripe); s.name = "Snake.Stripe.Col." + x; s.GetComponent<Image>().raycastTarget = false; Place(s, x * c, 0, c, R * c); }
            for (int y = 1; y < R; y += 2) { var s = Panel(arena, SnakeStripe); s.name = "Snake.Stripe.Row." + y; s.GetComponent<Image>().raycastTarget = false; Place(s, 0, y * c, W * c, c); }
            SnakeScenery(arena, W, R, c);
            Func<string, RectTransform> layer = name =>
            {
                var r = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
                r.SetParent(v.Board, false); Place(r, 0, 0, bw, bh); return r;
            };
            v.Shadows = layer("Snake.Shadows"); v.FoodLayer = layer("Snake.Food"); v.Body = layer("Snake.Body"); v.Fx = layer("Snake.Fx");

            // ---- Snake pieces ----
            Func<RectTransform> makeShadow = () =>
            {
                var s = SnakeNode(v.Shadows, "Snake.Shadow", c, c);
                SnakeDisc(s, SnakeShadow, 1.32f * c, 0, 0);
                return s;
            };
            Func<RectTransform> makeSegment = () =>
            {
                var seg = SnakeNode(v.Body, "Snake.Segment", c, c);
                SnakeDisc(seg, SnakeSegRim, 1.16f * c, 0, 0);
                SnakeDisc(seg, SnakeSegFill, .98f * c, 0, 0);
                SnakeScales(seg, c);
                SnakePill(seg, SnakeDeco, .2f * c, 1.04f * c, 0, 0);
                return seg;
            };
            // Tail: pointed cone; the round end lies under the last body segment.
            v.TailShadow = SnakeNode(v.Shadows, "Snake.TailShadow", c, c);
            // SnakeTail SpriteShape: 1.16 cell wide, round end ~0.75 cell toward the body, point 0.42 cell beyond the cell centre.
            SnakeDrop(v.TailShadow, SnakeShadow, .62f * c, .72f * c, -.5f * c);
            v.Tail = SnakeNode(v.Body, "Snake.Tail", c, c);
            SnakeDrop(v.Tail, SnakeSegRim, .58f * c, .72f * c, -.45f * c);
            SnakeDrop(v.Tail, SnakeSegFill, .46f * c, .72f * c, -.29f * c);
            SnakePill(v.Tail, SnakeDeco, .16f * c, .7f * c, 0, .1f * c);
            // Head: googly eyes at the back looking forward, nostrils at the front.
            v.HeadShadow = SnakeNode(v.Shadows, "Snake.HeadShadow", c, c);
            SnakeDisc(v.HeadShadow, SnakeShadow, 1.32f * c, 0, 0);
            v.Head = SnakeNode(v.Body, "Snake.Head", c, c);
            // Head: scaled oval with yellow-ringed eyes, nostrils and a forked tongue in front.
            var tongue = SnakeNode(v.Head, "Tongue", c, c); tongue.anchorMin = tongue.anchorMax = new Vector2(.5f, .5f); tongue.anchoredPosition = Vector2.zero;
            SnakePill(tongue, SnakeTongue, .1f * c, .6f * c, 0, .98f * c);
            SnakePill(tongue, SnakeTongue, .09f * c, .34f * c, -.11f * c, 1.38f * c).transform.localRotation = Quaternion.Euler(0, 0, 28);
            SnakePill(tongue, SnakeTongue, .09f * c, .34f * c, .11f * c, 1.38f * c).transform.localRotation = Quaternion.Euler(0, 0, -28);
            SnakeOval(v.Head, SnakeHeadRim, 1.1f * c, 1.42f * c, 0, .08f * c);
            SnakeOval(v.Head, new Color32(58, 160, 120, 255), .92f * c, 1.24f * c, 0, .08f * c);
            var headScales = SnakeScales(v.Head, c); headScales.rectTransform.sizeDelta = new Vector2(1.2f * c, 1.2f * c); headScales.rectTransform.anchoredPosition = new Vector2(0, .1f * c);
            for (int side = -1; side <= 1; side += 2)
            {
                SnakeDisc(v.Head, SnakeSegRim, .1f * c, side * .13f * c, .56f * c).name = "Nostril";
                var eye = SnakeNode(v.Head, "Eye", c, c); eye.anchorMin = eye.anchorMax = new Vector2(.5f, .5f);
                eye.anchoredPosition = new Vector2(side * .4f * c, .14f * c);
                SnakeDisc(eye, new Color32(0, 0, 0, 61), .5f * c, -.04f * c, -.04f * c);
                SnakeDisc(eye, SnakeHeadRim, .5f * c, 0, 0);
                SnakeDisc(eye, new Color32(244, 200, 70, 255), .4f * c, 0, 0);
                SnakeDisc(eye, Color.black, .26f * c, 0, .02f * c).name = "Pupil";
                SnakeDisc(eye, Color.white, .08f * c, -.04f * c, .08f * c);
            }

            // ---- Food ----
            Action<int, bool> addFood = (cell, pop) =>
            {
                var f = SnakeNode(v.FoodLayer, "Snake.Food." + cell, c, c);
                SnakeOval(f, SnakeShadow, .95f * c, .3f * c, 0, -.46f * c);
                SnakeDisc(f, SnakeFoodRim, 1.0f * c, 0, -.04f * c);
                SnakeDisc(f, SnakeFoodFill, .88f * c, 0, -.04f * c);
                SnakeOval(f, new Color(1, 1, 1, .42f), .2f * c, .32f * c, -.2f * c, .02f * c).transform.localRotation = Quaternion.Euler(0, 0, 18);
                SnakePill(f, new Color32(92, 58, 34, 255), .07f * c, .26f * c, .04f * c, .5f * c);
                SnakeOval(f, new Color32(70, 150, 90, 255), .3f * c, .16f * c, .22f * c, .54f * c).transform.localRotation = Quaternion.Euler(0, 0, 20);
                var p = v.Center(cell); f.anchoredPosition = new Vector2(p.x, -p.y);
                v.Foods[cell] = f;
                if (pop && !MotionInstant) UiMotion.Pop(f, 0, .25f);
            };
            Action syncFood = () =>
            {
                var gone = new List<int>();
                foreach (var pair in v.Foods) if (!board.Food.Contains(pair.Key)) gone.Add(pair.Key);
                foreach (int cell in gone) { if (v.Foods[cell] != null) Destroy(v.Foods[cell].gameObject); v.Foods.Remove(cell); }
                foreach (int cell in board.Food) if (!v.Foods.ContainsKey(cell)) addFood(cell, true);
            };
            foreach (int cell in board.Food) addFood(cell, false);

            // ---- Layout of the moving snake (t = progress through the current step) ----
            Func<Vector2, float> angle = d => Mathf.Atan2(-d.y, d.x) * Mathf.Rad2Deg - 90;
            Action<RectTransform, Vector2> at = (r, p) => r.anchoredPosition = new Vector2(p.x, -p.y);
            Vector2 shadowOffset = new Vector2(-.3f * c, -.12f * c);
            Action<float> layout = t =>
            {
                int n = board.Body.Count;
                int need = Mathf.Max(0, n - 2);
                while (v.Segments.Count < need)
                {
                    var seg = makeSegment(); seg.SetSiblingIndex(1); // tail side: under the newer segments
                    v.Segments.Add(seg); v.SegmentShadows.Add(makeShadow());
                }
                if (v.Pos.Length != n) v.Pos = new Vector2[n];
                var prev = board.PreviousBody;
                for (int i = 0; i < n; i++)
                {
                    Vector2 from = v.Center(prev.Length == 0 ? board.Body[i] : prev[Mathf.Min(i, prev.Length - 1)]), to = v.Center(board.Body[i]);
                    v.Pos[i] = Vector2.Lerp(from, to, t);
                }
                Func<int, int, Vector2> forward = (a, b) =>
                {
                    Vector2 d = v.Pos[a] - v.Pos[b];
                    if (d.sqrMagnitude < .0001f * c * c) d = v.Center(board.Body[a]) - v.Center(board.Body[Mathf.Min(a + 1, n - 1)]);
                    if (d.sqrMagnitude < .0001f * c * c) d = new Vector2(SnakeRefBoard.DeltaX(board.Direction), SnakeRefBoard.DeltaY(board.Direction));
                    return d;
                };
                // Head
                v.HeadPos = v.Pos[0];
                at(v.Head, v.Pos[0]); at(v.HeadShadow, v.Pos[0] + shadowOffset);
                v.Head.localRotation = Quaternion.Euler(0, 0, angle(n > 1 ? forward(0, 1) : new Vector2(SnakeRefBoard.DeltaX(board.Direction), SnakeRefBoard.DeltaY(board.Direction))));
                // Body
                for (int i = 1; i < n - 1; i++)
                {
                    var seg = v.Segments[i - 1];
                    at(seg, v.Pos[i]); at(v.SegmentShadows[i - 1], v.Pos[i] + shadowOffset);
                    seg.localRotation = Quaternion.Euler(0, 0, angle(forward(i - 1, i + 1)));
                }
                // Tail
                if (n > 1)
                {
                    float a = angle(forward(n - 2, n - 1));
                    at(v.Tail, v.Pos[n - 1]); v.Tail.localRotation = Quaternion.Euler(0, 0, a);
                    at(v.TailShadow, v.Pos[n - 1] + shadowOffset); v.TailShadow.localRotation = Quaternion.Euler(0, 0, a);
                }
                v.Tail.gameObject.SetActive(n > 1); v.TailShadow.gameObject.SetActive(n > 1);
                v.Head.SetAsLastSibling();
            };

            // ---- Effects ----
            Action<Vector2> eatFx = p =>
            {
                v.HeadPulse = 0;
                if (MotionInstant) return;
                // EatEffect [D] (1 world unit = 1 cell [I]): one white Star2 sparkle
                // 4-6 cells growing fast (size curve slope 3.06 -> 1), random angle,
                // life 0.4 s, opaque to 47 % then fading; Stars: 5 small Star2 within
                // 1 cell, size 0 -> 0.44 at 63 %, alpha in (44 %) and out, life
                // 0.8-1 s; AppleParts: 5 #FE5F57 discs within 0.17 cell, size
                // 0 -> 0.77 at 46 % -> 0 at 68 %, life 0.3-1 s. All nearly still
                // (speed limit 1.23 cells/s easing to 0).
                var sparkle = Art.ReferenceIcon("Star2");
                var main = CardKitFxSprite(v.Fx, sparkle, Color.white, p.x, p.y, (4 + UnityEngine.Random.value * 2) * c);
                main.name = "Snake.EatFlash"; main.transform.localRotation = Quaternion.Euler(0, 0, UnityEngine.Random.value * 360);
                main.Life = .4f; main.AlphaIn = 0; main.AlphaHold = .47f; main.AlphaOut = 1;
                main.Size = new AnimationCurve(new Keyframe(0, 0, 3.06f, 3.06f), new Keyframe(1, 1, 0, 0));
                for (int k = 0; k < 5; k++)
                {
                    float a = UnityEngine.Random.value * Mathf.PI * 2, r = Mathf.Sqrt(UnityEngine.Random.value) * c;
                    var star = CardKitFxSprite(v.Fx, sparkle, Color.white, p.x + Mathf.Cos(a) * r, p.y + Mathf.Sin(a) * r, c);
                    star.name = "Snake.EatStar"; star.Life = .8f + UnityEngine.Random.value * .2f;
                    star.Velocity = new Vector2(Mathf.Cos(a), -Mathf.Sin(a)) * 1.23f * c; star.Limit = 1.23f * c; star.LimitEnd = .573f;
                    star.Size = new AnimationCurve(new Keyframe(0, 0, 1.82f, 1.82f), new Keyframe(.628f, .44f, .03f, .03f));
                    star.AlphaIn = .44f; star.AlphaHold = .44f; star.AlphaOut = 1;
                }
                for (int k = 0; k < 5; k++)
                {
                    float a = UnityEngine.Random.value * Mathf.PI * 2, r = UnityEngine.Random.value * .17f * c;
                    var part = CardKitFxSprite(v.Fx, ReviewDisc(), new Color32(254, 95, 87, 255), p.x + Mathf.Cos(a) * r, p.y + Mathf.Sin(a) * r, 3 * c);
                    part.name = "Snake.AppleBit"; part.Life = .3f + UnityEngine.Random.value * .7f;
                    part.Velocity = new Vector2(Mathf.Cos(a), -Mathf.Sin(a)) * 1.23f * c; part.Limit = 1.23f * c; part.LimitEnd = .573f; part.Dampen = .84f;
                    part.Size = new AnimationCurve(new Keyframe(0, 0, 1.14f, 1.14f), new Keyframe(.461f, .256f, .05f, .05f), new Keyframe(.681f, 0, .03f, .03f));
                    part.AlphaIn = .44f; part.AlphaHold = .44f; part.AlphaOut = 1;
                }
            };
            Action<Vector2, Vector2> crashFx = (p, dir) =>
            {
                if (MotionInstant) return;
                // CrashEffect [D]: a white Stella star 3 cells growing (slope 3.06),
                // random angle, life 0.3 s, opaque to 47 %; Hit: Stella 1.2 cells
                // growing, life 0.2 s, fading linearly; Hit/Particle: 3 black
                // HitEffect wedges on a 0.8-cell arc of ~100 deg, life 0.3 s.
                var stella = Art.ReferenceIcon("Stella");
                var big = CardKitFxSprite(v.Fx, stella, Color.white, p.x, p.y, 3 * c);
                big.name = "Snake.CrashStar"; big.transform.localRotation = Quaternion.Euler(0, 0, UnityEngine.Random.value * 360);
                big.Life = .3f; big.AlphaIn = 0; big.AlphaHold = .47f; big.AlphaOut = 1;
                big.Size = new AnimationCurve(new Keyframe(0, 0, 3.06f, 3.06f), new Keyframe(1, 1, 0, 0));
                var hit = CardKitFxSprite(v.Fx, stella, Color.white, p.x, p.y, 1.2f * c);
                hit.name = "Snake.CrashHit"; hit.transform.localRotation = Quaternion.Euler(0, 0, UnityEngine.Random.value * 360);
                hit.Life = .2f; hit.AlphaIn = 0; hit.AlphaHold = 0; hit.AlphaOut = 1;
                hit.Size = new AnimationCurve(new Keyframe(0, 0, 3.06f, 3.06f), new Keyframe(1, 1, 0, 0));
                var wedge = Art.ReferenceIcon("HitEffect");
                float facing = Mathf.Atan2(-dir.y, dir.x);
                for (int k = 0; k < 3; k++)
                {
                    float a = facing + (k - 1) * 50 * Mathf.Deg2Rad;
                    float px = p.x + Mathf.Cos(a) * .8f * c, py = p.y - Mathf.Sin(a) * .8f * c;
                    var spike = wedge != null ? NutsFxImage(v.Fx, wedge, Color.black, px, py, .6f * c, .25f * c) : NutsFxImage(v.Fx, ReviewDisc(), Color.black, px, py, .5f * c, .12f * c);
                    spike.name = "Snake.CrashSpike"; spike.localRotation = Quaternion.Euler(0, 0, a * Mathf.Rad2Deg);
                    var sp = spike.gameObject.AddComponent<CardKitFxParticle>(); sp.Life = .3f; sp.AlphaIn = 0; sp.AlphaHold = 0; sp.AlphaOut = 1;
                }
                UiMotion.Shake(v.Board); // [?] no shake in the APK data; kept from the earlier design
            };

            // ---- Start hint (designed: the original has no tutorial) ----
            Action dropHint = () => { if (v.Hint != null) { Destroy(v.Hint.gameObject); v.Hint = null; v.Hand = null; } };
            if (!board.Started)
            {
                v.Hint = new GameObject("Snake.Hint", typeof(RectTransform)).GetComponent<RectTransform>();
                v.Hint.SetParent(v.Board, false); Place(v.Hint, 0, 0, bw, bh);
                var head = v.Center(board.Head);
                float textY = head.y + 2.4f * c;
                var plate = Panel(v.Hint, new Color(SnakeWall.r, SnakeWall.g, SnakeWall.b, .88f)); plate.GetComponent<Image>().raycastTarget = false;
                Place(plate, bw / 2 - 190, textY, 380, 64); ReviewPlate(plate, new Color(SnakeWall.r, SnakeWall.g, SnakeWall.b, .88f), 32);
                var label = ReviewText(plate, Loc.T("Swipe to move"), 0, 0, 380, 64, 30, Color.white); label.alignment = TextAnchor.MiddleCenter;
                label.raycastTarget = false; label.resizeTextForBestFit = true; label.resizeTextMinSize = 16; label.resizeTextMaxSize = 30;
                var handSprite = Art.ReferenceIcon("Mano");
                if (handSprite != null)
                {
                    var hand = NutsFxImage(v.Hint, handSprite, Color.white, head.x + 1.2f * c, head.y + 1.1f * c, 84, 84);
                    hand.GetComponent<Image>().preserveAspect = true; hand.pivot = new Vector2(.3f, .9f); v.Hand = hand;
                }
            }

            // ---- Scores, log, game over ----
            Action log = () =>
            {
                Debug.Log("ReferenceSnake tier=" + tier + " grid=" + W + "x" + R + " speed=" + board.MovesPerSecond + " length=" + board.Length
                    + " score=" + board.Score + " best=" + Mathf.Max(0, Best(bestKey)) + " dir=" + SnakeDirNames[board.Direction]
                    + " head=" + board.Head + " food=" + string.Join(",", board.Food.ConvertAll(f => f.ToString()).ToArray())
                    + " queued=" + board.QueuedCount + " started=" + board.Started + " over=" + board.Over + " steps=" + board.Steps);
            };
            Action updateScores = () =>
            {
                if (board.Score > Mathf.Max(0, Best(bestKey))) RecordBest(bestKey, board.Score, false);
                if (board.Score > Mathf.Max(0, Best(id + ".score"))) RecordBest(id + ".score", board.Score, false); // launcher card
                pills[0].text = board.Score.ToString();
                pills[1].text = Mathf.Max(0, Best(bestKey)).ToString();
                if (!sparkled && bestAtStart > 0 && board.Score > bestAtStart)
                {
                    sparkled = true;
                    if (!MotionInstant) NumbersSparkle(page, 468, 176, new Color32(54, 199, 181, 255));
                }
            };
            Action gameOver = () =>
            {
                finished = true;
                SaveStore.Delete(saveKey);
                int score = board.Score, best = Mathf.Max(0, Best(bestKey));
                AnalyticsLoss(id, score);
                Debug.Log("ReferenceSnake gameover score=" + score + " best=" + best + " length=" + board.Length + " wall=" + board.LastCrashWall);
                StartCoroutine(ResultAfter(session, MotionInstant ? 0 : 1.1f, () => NumbersGameOver("Snake", tier, score, best,
                    score > 0 && score >= best && score > bestAtStart, () => { fresh(); AnalyticsNextLevel(id); }, () => { newBoard(); BackToLobby(id); })));
            };

            // ---- Stepping ----
            var pendingEat = new List<KeyValuePair<int, float>>();
            Action step = () =>
            {
                if (finished) return;
                var result = board.Step();
                if (result == SnakeRefBoard.StepResult.Idle) return;
                if (board.LastTurn >= 0) Play(Sfx.Tap); // turnSound ZampaPinguino
                if (result == SnakeRefBoard.StepResult.Ate)
                {
                    Play(Sfx.Pop); // eatSound Chomp
                    // The head reaches the food half a step later; the food goes then.
                    if (manual || MotionInstant) { syncFood(); eatFx(v.Center(board.LastEatenCell)); }
                    else pendingEat.Add(new KeyValuePair<int, float>(board.LastEatenCell, board.StepSeconds * .5f));
                    updateScores(); save(); log();
                }
                else if (result == SnakeRefBoard.StepResult.Crashed)
                {
                    Play(Sfx.Bad); // dieSound die
                    Vector2 head = v.Center(board.Head), dir = new Vector2(SnakeRefBoard.DeltaX(board.Direction), SnakeRefBoard.DeltaY(board.Direction));
                    crashFx(head + dir * .55f * c, dir);
                    log(); gameOver();
                }
                else if (board.LastTurn >= 0 || manual) log();
            };
            Action<int> turn = dir =>
            {
                if (session != _screenSession || finished) return;
                bool wasStarted = board.Started;
                board.QueueTurn(dir);
                if (!wasStarted && board.Started) { dropHint(); acc = 0; log(); }
                if (manual) { step(); layout(1); }
            };
            Action<Vector2, Camera> tap = (screen, cam) =>
            {
                if (session != _screenSession || finished) return;
                Vector2 local;
                if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(v.Board, screen, cam, out local)) return;
                var r = v.Board.rect;
                Vector2 p = new Vector2(local.x - r.xMin, r.yMax - local.y); // board units, y down
                bool wasStarted = board.Started;
                board.TapTurn((p.x - v.HeadPos.x) / c, (p.y - v.HeadPos.y) / c);
                if (!wasStarted && board.Started) { dropHint(); acc = 0; log(); }
                if (manual) { step(); layout(1); }
            };

            // ---- Input: swipe or tap anywhere below the header ----
            var catcher = Panel(page, new Color(0, 0, 0, 0)); catcher.name = "Snake.Input";
            Place(catcher, 0, 216, 720, H - 216); catcher.GetComponent<Image>().raycastTarget = true;
            var input = UiMotion.Ensure<SnakeSwipeInput>(catcher.gameObject);
            input.Threshold = Mathf.Max(16f, 40f * Screen.width / 1080f); // swipeDistanceThreshold 40 (px on a 1080-wide phone)
            input.Swipe = d => turn(d);
            input.Tap = (s, cam) => tap(s, cam);

            // Named controls for tests / accessibility (no raycast: the original has no on-screen buttons).
            string[] names = { "Snake.Up", "Snake.Right", "Snake.Down", "Snake.Left" };
            for (int d = 0; d < 4; d++)
            {
                int dir = d;
                var b = ReviewButton(page, names[d], "", new Color(0, 0, 0, 0), () => turn(dir), 0, 216, 1, 1);
                foreach (var g in b.GetComponentsInChildren<Graphic>()) g.raycastTarget = false;
            }
            var stepButton = ReviewButton(page, "Snake.Step", "", new Color(0, 0, 0, 0), () => { if (session == _screenSession && !finished) { board.Start(); dropHint(); step(); layout(1); } }, 0, 216, 1, 1);
            foreach (var g in stepButton.GetComponentsInChildren<Graphic>()) g.raycastTarget = false;

            // ---- Real-time driver ----
            var driver = UiMotion.Ensure<SnakeDriver>(page.gameObject);
            driver.Persist = () => { if (session == _screenSession && !finished) save(); };
            driver.Tick = dt =>
            {
                if (session != _screenSession || page == null) return;
                if (!finished)
                {
                    // Keyboard (WebGL / desktop): arrows or WASD.
                    if (Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.W)) turn(SnakeRefBoard.Up);
                    else if (Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.D)) turn(SnakeRefBoard.Right);
                    else if (Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.S)) turn(SnakeRefBoard.Down);
                    else if (Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.A)) turn(SnakeRefBoard.Left);
                }
                bool paused = _root.Find("ConfirmationOverlay") != null || _root.Find("HelpOverlay") != null;
                float stepTime = board.StepSeconds;
                if (!manual && !finished && board.Started && !paused)
                {
                    acc += Mathf.Min(dt, .1f);
                    int guard = 0;
                    while (acc >= stepTime && guard++ < 3 && !finished) { acc -= stepTime; step(); }
                    if (acc >= stepTime) acc = 0;
                }
                if (pendingEat.Count > 0 && !paused)
                {
                    for (int i = pendingEat.Count - 1; i >= 0; i--)
                    {
                        var e = pendingEat[i]; float left = e.Value - dt;
                        if (left > 0) { pendingEat[i] = new KeyValuePair<int, float>(e.Key, left); continue; }
                        pendingEat.RemoveAt(i); syncFood(); eatFx(v.Center(e.Key));
                    }
                }
                layout(manual || finished || !board.Started ? 1 : Mathf.Clamp01(acc / stepTime));
                // Head chomp pulse (designed) and the start-hint hand.
                if (v.HeadPulse >= 0 && !MotionInstant)
                {
                    v.HeadPulse += dt / .22f;
                    v.Head.localScale = Vector3.one * (1 + .14f * Mathf.Sin(Mathf.Clamp01(v.HeadPulse) * Mathf.PI));
                    if (v.HeadPulse >= 1) { v.HeadPulse = -1; v.Head.localScale = Vector3.one; }
                }
                if (v.Hand != null && !MotionInstant)
                {
                    float phase = Time.unscaledTime % 1.6f / 1.6f, move = Mathf.Clamp01(phase / .6f);
                    var head = v.Center(board.Head);
                    float ease = 1 - (1 - move) * (1 - move);
                    v.Hand.anchoredPosition = new Vector2(head.x + 1.2f * c + ease * 2.2f * c, -(head.y + 1.1f * c));
                    var img = v.Hand.GetComponent<Image>(); var col = img.color; col.a = phase < .75f ? 1 : Mathf.Clamp01((1 - phase) / .25f); img.color = col;
                }
            };

            layout(1);
            save(); log();
        }

        // ---------------- Snake drawing helpers ----------------

        private static RectTransform SnakeNode(Transform parent, string name, float w, float h)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = new Vector2(0, 1); rect.pivot = new Vector2(.5f, .5f); rect.sizeDelta = new Vector2(w, h);
            return rect;
        }

        private static readonly Color SnakeTongue = new Color32(200, 40, 70, 255);

        // Scale pattern over a segment (one cell, masked to a disc). Cheap: one Image from a cached sprite.
        private static Image SnakeScales(Transform parent, float c)
        {
            var image = new GameObject("Scales", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image)).GetComponent<Image>();
            image.transform.SetParent(parent, false); image.sprite = ArcScaleSprite(); image.raycastTarget = false;
            var r = image.rectTransform; r.anchorMin = r.anchorMax = r.pivot = new Vector2(.5f, .5f);
            r.anchoredPosition = Vector2.zero; r.sizeDelta = new Vector2(c, c);
            return image;
        }

        // Oval (disc stretched to w x h) centred on its parent, offset (x right, y up).
        private static Image SnakeOval(Transform parent, Color tint, float w, float h, float x, float y)
        {
            var image = SnakeDisc(parent, tint, w, x, y);
            image.rectTransform.sizeDelta = new Vector2(w, h);
            return image;
        }

        // Grass tufts, daisies, pebbles: fixed decoration drawn once under the snake (positions in cell units, y down).
        private static void SnakeScenery(RectTransform arena, int w, int h, float c)
        {
            var layer = new GameObject("Snake.Scenery", typeof(RectTransform)).GetComponent<RectTransform>();
            layer.SetParent(arena, false); Place(layer, 0, 0, w * c, h * c);
            Color blade = ReferenceDarkMode ? new Color32(70, 110, 76, 255) : new Color32(98, 150, 92, 255);
            Action<Image, float, float, float> put = (img, x, y, rot) =>
            {
                var r = img.rectTransform; r.anchorMin = r.anchorMax = new Vector2(0, 1);
                r.anchoredPosition = new Vector2(x, -y); r.localRotation = Quaternion.Euler(0, 0, rot);
            };
            int count = Mathf.Max(6, w * h / 12);
            for (int i = 0; i < count; i++)
            {
                float cx = ArcHash(i, 11) * w * c, cy = ArcHash(i, 29) * h * c, kind = ArcHash(i, 53);
                if (kind < .62f)
                {
                    put(SnakePill(layer, blade, .06f * c, .3f * c, 0, 0), cx, cy, 0);
                    put(SnakePill(layer, blade, .06f * c, .28f * c, 0, 0), cx + .09f * c, cy, -20);
                    put(SnakePill(layer, blade, .06f * c, .28f * c, 0, 0), cx - .09f * c, cy, 20);
                    if (kind < .22f)
                    {
                        put(SnakeDisc(layer, Color.white, .12f * c, 0, 0), cx + .3f * c, cy - .1f * c, 0);
                        put(SnakeDisc(layer, new Color32(240, 200, 70, 255), .06f * c, 0, 0), cx + .3f * c, cy - .1f * c, 0);
                    }
                }
                else if (kind < .86f)
                {
                    var stone = SnakeOval(layer, new Color32(170, 170, 160, 255), .34f * c, .22f * c, 0, 0); put(stone, cx, cy, 0);
                    var shine = SnakeOval(layer, new Color(1, 1, 1, .35f), .14f * c, .07f * c, 0, 0); put(shine, cx - .06f * c, cy - .04f * c, 0);
                }
            }
            put(SnakeDisc(layer, new Color(0, 0, 0, .06f), 1.3f * c, 0, 0), 1.2f * c, 1.4f * c, 0);
            put(SnakeDisc(layer, new Color(0, 0, 0, .06f), 1.1f * c, 0, 0), (w - 1.2f) * c, (h - 1.3f) * c, 0);
        }

        // Disc centred on its parent's centre, offset (x right, y up).
        private static Image SnakeDisc(Transform parent, Color tint, float size, float x, float y)
        {
            var image = new GameObject("Disc", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image)).GetComponent<Image>();
            image.transform.SetParent(parent, false); image.sprite = ReviewDisc(); image.color = tint; image.raycastTarget = false;
            var r = image.rectTransform; r.anchorMin = r.anchorMax = r.pivot = new Vector2(.5f, .5f);
            r.anchoredPosition = new Vector2(x, y); r.sizeDelta = new Vector2(size, size);
            return image;
        }

        private static Image SnakePill(Transform parent, Color tint, float w, float h, float x, float y)
        {
            var image = new GameObject("Pill", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image)).GetComponent<Image>();
            image.transform.SetParent(parent, false); image.raycastTarget = false;
            var r = image.rectTransform; r.anchorMin = r.anchorMax = r.pivot = new Vector2(.5f, .5f);
            r.anchoredPosition = new Vector2(x, y); r.sizeDelta = new Vector2(w, h);
            ReviewPlate(r, tint, Mathf.Min(w, h) / 2);
            return image;
        }

        // Teardrop: round end (radius, centre y) and a point at tipY (local units, y up).
        private static SnakeDropGraphic SnakeDrop(Transform parent, Color tint, float radius, float centerY, float tipY)
        {
            var g = new GameObject("Drop", typeof(RectTransform), typeof(CanvasRenderer), typeof(SnakeDropGraphic)).GetComponent<SnakeDropGraphic>();
            g.transform.SetParent(parent, false); g.raycastTarget = false; g.color = tint;
            var r = g.rectTransform; r.anchorMin = r.anchorMax = r.pivot = new Vector2(.5f, .5f);
            r.anchoredPosition = Vector2.zero; r.sizeDelta = new Vector2(radius * 2, centerY + radius - tipY);
            g.Radius = radius; g.CenterY = centerY; g.TipY = tipY; g.SetVerticesDirty();
            return g;
        }

        private sealed class SnakeDropGraphic : MaskableGraphic
        {
            public float Radius = 10, CenterY, TipY = -20;

            protected override void OnPopulateMesh(VertexHelper vh)
            {
                vh.Clear();
                Color32 tint = color;
                var centre = new Vector2(0, CenterY);
                float d = Mathf.Max(Radius * 1.01f, CenterY - TipY);
                float phi = Mathf.Acos(Mathf.Clamp(Radius / d, -1, 1)); // tangent points at +-phi from straight down
                const int segments = 28;
                vh.AddVert(centre, tint, Vector2.zero);                         // 0: centre
                vh.AddVert(new Vector2(0, CenterY - d), tint, Vector2.zero);      // 1: tip
                float start = -Mathf.PI / 2 + phi, sweep = 2 * Mathf.PI - 2 * phi;
                for (int i = 0; i <= segments; i++)
                {
                    float a = start + sweep * i / segments;
                    vh.AddVert(centre + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * Radius, tint, Vector2.zero);
                }
                for (int i = 0; i < segments; i++) vh.AddTriangle(0, 2 + i, 3 + i);
                vh.AddTriangle(0, 1, 2);
                vh.AddTriangle(0, 2 + segments, 1);
            }
        }

        private sealed class SnakeDriver : MonoBehaviour
        {
            public Action<float> Tick;
            public Action Persist;
            private void Update() { if (Tick != null) Tick(Time.unscaledDeltaTime); }
            private void OnApplicationPause(bool paused) { if (paused && Persist != null) Persist(); }
            private void OnDestroy() { if (Persist != null) Persist(); }
        }

        // SwipeDetector settings: distance 40, time window 0.3 s, no finger-up
        // needed between swipes (threshold x1.25 within 0.17 s of the last one),
        // taps always turn.
        private sealed class SnakeSwipeInput : MonoBehaviour, IPointerDownHandler, IInitializePotentialDragHandler, IDragHandler, IPointerUpHandler
        {
            public Action<int> Swipe;
            public Action<Vector2, Camera> Tap;
            public float Threshold = 40;
            private int _pointer = int.MinValue;
            private Vector2 _origin, _start;
            private float _originTime, _lastSwipe = -10;
            private bool _swiped;

            public void OnPointerDown(PointerEventData data)
            {
                _pointer = data.pointerId; _origin = _start = data.position; _originTime = Time.unscaledTime; _swiped = false;
            }

            public void OnInitializePotentialDrag(PointerEventData data) { data.useDragThreshold = false; }

            public void OnDrag(PointerEventData data)
            {
                if (data.pointerId != _pointer) return;
                float now = Time.unscaledTime;
                float threshold = Threshold * (_swiped && now - _lastSwipe < .17f ? 1.25f : 1f);
                Vector2 delta = data.position - _origin;
                if (delta.magnitude >= threshold)
                {
                    int dir = Mathf.Abs(delta.x) > Mathf.Abs(delta.y) ? (delta.x > 0 ? SnakeRefBoard.Right : SnakeRefBoard.Left) : (delta.y > 0 ? SnakeRefBoard.Up : SnakeRefBoard.Down);
                    _swiped = true; _lastSwipe = now; _origin = data.position; _originTime = now;
                    if (Swipe != null) Swipe(dir);
                }
                else if (now - _originTime > .3f) { _origin = data.position; _originTime = now; }
            }

            public void OnPointerUp(PointerEventData data)
            {
                if (data.pointerId != _pointer) return;
                _pointer = int.MinValue;
                if (!_swiped && (data.position - _start).magnitude < Threshold && Tap != null) Tap(data.position, data.pressEventCamera);
            }

            private void OnDisable() { _pointer = int.MinValue; }
        }
    }
}
