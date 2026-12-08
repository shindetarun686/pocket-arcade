using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace PocketArcade
{
    // Maze Paint (125_AMAZE) presentation rebuilt from the 2026-11-24
    // recording (UIReview/specs-20261124/125_AMAZE.md) and the APK sheet
    // (UIReview/apk-ui-analysis-20261124/125_AMAZE.md). The existing
    // MazePaintBoard remains the sole rules/state owner; graphics are drawn
    // independently (MazeSlabGraphic.cs) and no original code is used.
    public sealed partial class PocketArcadeApp
    {
        private static Color ReferenceMazePage { get { return ReferenceDarkMode ? Grape.C(0x150E22) : Grape.C(0x241250); } }
        private static readonly Color ReferenceMazePill = Grape.C(0x6E5E8A);
        private static Color ReferenceMazeLevelInk { get { return ReferenceDarkMode ? Grape.NightInk : Grape.DayMuted; } }
        private static readonly Color ReferenceMazeChevron = Grape.C(0x6B2FB3);
        private static readonly Color ReferenceMazeHintGold = Grape.C(0x8A4FD6);
        // APK AmazeController.colorSets (light mode) tileFilledColor, in order:
        // red, blue, lime, pink, cyan, coral, orange, purple. The recording's
        // Level 4 (pink) and Level 5 (cyan) are entries 4 and 5, so the set is
        // (level - 1) mod 8. Pink and cyan use the measured rendered values
        // (#FE73DE, #2CD6CF); the other six are the APK values.
        private static readonly Color[] ReferenceMazePaints = {
            Grape.C(0xF0436A), Grape.C(0x2FA8FF), Grape.C(0x7ED63A), Grape.C(0xF265D8), Grape.C(0x2FD6C8), Grape.C(0xFF7A4C), Grape.C(0xFFC23D), Grape.C(0x9A4FF0) };

        private sealed class MazeView
        {
            public RectTransform Page, Ball, Dots, Fx, HintEnd;
            public MazeSlabGraphic Slab;
            public MazeRibbonGraphic Trail, HintLine;
            public MazeRibbonGraphic[] HintSteps;
            public MazeProjection Projection;
            public Button Undo;
            public Button[] Moves;
            public ShellPowerButton Hint;
            public Color Paint;
            public int BallToken, TrailToken;
        }

        private static Color ReferenceMazePaintFor(int level)
        {
            int count = ReferenceMazePaints.Length, index = ((level - 1) % count + count) % count;
            return ReferenceMazePaints[index];
        }

        // Painted grout is the paint pushed slightly away from white
        // (#FE73DE -> #FD66D9 measured on Level 4).
        private static Color ReferenceMazeGroutFor(Color paint)
        {
            var c = Color.LerpUnclamped(Color.white, paint, 1.09f);
            return new Color(Mathf.Clamp01(c.r), Mathf.Clamp01(c.g), Mathf.Clamp01(c.b), 1);
        }

        private T ReferenceMazeLayer<T>(Transform parent, string name) where T : Graphic
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(T));
            go.transform.SetParent(parent, false);
            var graphic = go.GetComponent<T>(); graphic.raycastTarget = false;
            Place(graphic.rectTransform, 0, 0, 720, ReviewHeight);
            return graphic;
        }

        private RectTransform ReferenceMazeGroup(Transform parent, string name)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false); Place(rect, 0, 0, 720, ReviewHeight);
            return rect;
        }

        private static void ReferenceMazePlaceBall(MazeView view, Vector2 grid)
        {
            var p = view.Projection.Project(grid.x, grid.y); float pitch = view.Projection.ColumnPitch(grid.y);
            view.Ball.anchoredPosition = new Vector2(p.x, -p.y);
            // Recorded at rest: 61 x 66 px on an 80 px pitch, 69 x 73 on 86.
            view.Ball.sizeDelta = new Vector2(pitch * .78f, pitch * .84f);
        }

        private static Vector2 ReferenceMazeGrid(int cell)
        {
            return new Vector2(cell % MazePaintBoard.Size + .5f, cell / MazePaintBoard.Size + .5f);
        }

        private void ShowReferenceMazePaint(MazePaintBoard board, int session, int difficulty, Action nextLevel)
        {
            const string id = "125_AMAZE";
            // A board saved after its last move but before the level advanced
            // (app closed during the celebration) would otherwise be a dead end.
            if (board.IsSolved) { nextLevel(); return; }
            bool busy = false, reported = false;
            int hintDirection = -1, level = Level(id);
            int[] hintChain = new int[0];
            var view = new MazeView { Paint = ReferenceMazePaintFor(level) };
            Action refresh = null, controls = null;
            Action<int> move = null;

            MazeSlabGraphic.Ground = Color.clear;
            var page = ReviewPage(ReferenceMazePage, "VideoReview.MazePaint");
            view.Page = page;
            _back = () => BackToLobby(id);

            // ---- Board geometry: centred near (360, 820) of a 1612 page and
            // scaled so max(rows, cols) spans about 515 px (recorded 7-row
            // board ~75 px tiles, 6-row board ~85 px).
            const int n = MazePaintBoard.Size;
            int minX = n, maxX = -1, minY = n, maxY = -1;
            var floor = new bool[n * n]; var painted = new bool[n * n];
            for (int cell = 0; cell < n * n; cell++)
            {
                floor[cell] = board.IsFloor(cell); painted[cell] = board.IsPainted(cell);
                if (!floor[cell]) continue;
                int x = cell % n, y = cell / n;
                minX = Mathf.Min(minX, x); maxX = Mathf.Max(maxX, x); minY = Mathf.Min(minY, y); maxY = Mathf.Max(maxY, y);
            }
            int cols = maxX - minX + 1, rows = maxY - minY + 1;
            float height = ReviewHeight, centerY = height * (820f / 1612f);
            float room = 2 * Mathf.Min(centerY - 250, height - 240 - centerY);
            float pitch = Mathf.Max(48, Mathf.Min(100, Mathf.Min(515f / Mathf.Max(cols, rows), room / (rows * 1.1f + .5f))));
            var projection = new MazeProjection(n, minX, maxX, minY, maxY, pitch, 360, centerY);
            view.Projection = projection;

            Vector2 mazeLow = projection.Project(minX, maxY + 1), mazeHigh = projection.Project(maxX + 1, minY);
            float mazeLeft = Mathf.Min(mazeLow.x, projection.Project(minX, minY).x), mazeRight = Mathf.Max(mazeHigh.x, projection.Project(maxX + 1, maxY + 1).x);
            float mazeTop = projection.Project(minX, minY).y;
            GrapeTray(page, mazeLeft - 14, mazeTop - 14, mazeRight - mazeLeft + 28, mazeLow.y - mazeTop + pitch * .35f + 24,
                Grape.C(0x150A38), Grape.C(0x8A5FD0), 12, 28);
            view.Slab = ReferenceMazeLayer<MazeSlabGraphic>(page, "MazePaint.Board");
            view.Slab.Projection = projection; view.Slab.Floor = floor; view.Slab.Painted = painted;
            view.Slab.Paint = view.Paint; view.Slab.PaintGrout = ReferenceMazeGroutFor(view.Paint);
            view.Slab.GroutWidth = Mathf.Clamp(pitch * .06f, 4, 5.5f);

            // Invisible per-cell markers keep the test contract (one named,
            // non-intercepting Image per floor cell) while the slab draws.
            for (int cell = 0; cell < n * n; cell++)
            {
                if (!floor[cell]) continue;
                int x = cell % n, y = cell / n;
                Vector2 a = projection.Project(x, y), b = projection.Project(x + 1, y + 1), c = projection.Project(x, y + 1);
                float left = Mathf.Min(a.x, c.x), right = b.x;
                var marker = Panel(page, Color.clear); marker.name = "MazePaint.Cell." + cell;
                Place(marker, left, a.y, right - left, b.y - a.y);
                var image = marker.GetComponent<Image>(); image.raycastTarget = false; image.enabled = false;
            }

            view.Trail = ReferenceMazeLayer<MazeRibbonGraphic>(page, "MazePaint.Trail");
            view.Trail.color = new Color(1, 1, 1, 0); view.Trail.HeadAlpha = .5f; view.Trail.TailAlpha = 0; view.Trail.TailWidth = 0;
            // Hint path: one straight ribbon per slide (the first keeps the old name).
            view.HintSteps = new MazeRibbonGraphic[ReferenceMazeHintSteps];
            for (int i = 0; i < view.HintSteps.Length; i++)
            {
                var step = ReferenceMazeLayer<MazeRibbonGraphic>(page, i == 0 ? "MazePaint.HintLine" : "MazePaint.HintLine." + i);
                step.color = new Color(1, 1, 1, 0); step.HeadWidth = step.TailWidth = Mathf.Max(8, pitch * .13f);
                step.HeadAlpha = step.TailAlpha = 1; step.Taper = 1;
                view.HintSteps[i] = step;
            }
            view.HintLine = view.HintSteps[0];
            view.HintEnd = NutsFxImage(page, ReviewDisc(), new Color(1, 1, 1, .85f), 0, 0, pitch * .3f, pitch * .3f);
            view.HintEnd.name = "MazePaint.HintEnd"; view.HintEnd.gameObject.SetActive(false);
            view.Dots = ReferenceMazeGroup(page, "MazePaint.Dots");

            var ballGraphic = new GameObject("MazePaint.Ball", typeof(RectTransform), typeof(CanvasRenderer), typeof(MazeBallGraphic)).GetComponent<MazeBallGraphic>();
            ballGraphic.transform.SetParent(page, false); ballGraphic.raycastTarget = false;
            view.Ball = ballGraphic.rectTransform;
            var ballLight = GrapeImage(view.Ball, "MazePaint.BallLight", Art.Glow, new Color(1, .88f, .96f, .34f));
            ballLight.rectTransform.anchorMin = new Vector2(-.6f, -.6f); ballLight.rectTransform.anchorMax = new Vector2(1.6f, 1.6f);
            ballLight.rectTransform.offsetMin = ballLight.rectTransform.offsetMax = Vector2.zero;
            view.Ball.anchorMin = view.Ball.anchorMax = new Vector2(0, 1); view.Ball.pivot = new Vector2(.5f, .5f);
            ReferenceMazePlaceBall(view, ReferenceMazeGrid(board.Position));
            view.Fx = ReferenceMazeGroup(page, "MazePaint.Fx");

            // ---- Swipe area over the board (plus transparent one-tap edge
            // targets kept for tests and accessibility).
            float areaLeft = Mathf.Max(24, projection.Project(minX, maxY + 1).x - 60);
            float areaRight = Mathf.Min(696, projection.Project(maxX + 1, maxY + 1).x + 60);
            float areaTop = Mathf.Max(250, projection.Project(minX, minY).y - pitch * .3f - 70);
            float areaBottom = Mathf.Min(height - 230, projection.Project(minX, maxY + 1).y + 70);
            var gestureArea = Panel(page, Color.clear); gestureArea.name = "GestureArea";
            Place(gestureArea, areaLeft, areaTop, areaRight - areaLeft, Mathf.Max(200, areaBottom - areaTop));
            gestureArea.GetComponent<Image>().raycastTarget = true;
            float hit = 96, areaW = gestureArea.rect.width, areaH = gestureArea.rect.height;
            view.Moves = new[]
            {
                ReviewButton(gestureArea, "MazePaint.Move.0", "", Color.clear, () => move(0), 0, (areaH - hit) / 2, hit, hit),
                ReviewButton(gestureArea, "MazePaint.Move.1", "", Color.clear, () => move(1), areaW - hit, (areaH - hit) / 2, hit, hit),
                ReviewButton(gestureArea, "MazePaint.Move.2", "", Color.clear, () => move(2), (areaW - hit) / 2, 0, hit, hit),
                ReviewButton(gestureArea, "MazePaint.Move.3", "", Color.clear, () => move(3), (areaW - hit) / 2, areaH - hit, hit, hit)
            };

            // ---- Header: white back circle with the pink chevron, #B4ABA7
            // difficulty pill and #9A5879 "Level N" (no restart in this game).
            ReviewCircle(page, "TopBar.Back", "chevron0", null, 20, 112, 96, Color.white, ReferenceMazeChevron, () => { if (_back != null) _back(); });
            var levelText = ShellLevelHeader(page, SortDifficultyNames[difficulty], "Level " + level, false, ReferenceMazePill);
            levelText.color = Color.white; levelText.fontSize = 44;
            Place(levelText.rectTransform, 160, 146, 400, 52);

            // ---- Bottom: the recorded screen shows only Hint (gold, 100 px,
            // centre 626,1458 of 1612, badge "1", no caption). Undo stays an
            // invisible accessibility/test target without inventing visible UI.
            view.Undo = ReviewButton(page, "MazePaint.Undo", "", Color.clear, () =>
            {
                if (busy || board.IsSolved || !board.CanUndo) return;
                if (!board.Undo()) return;
                hintDirection = -1;
                view.BallToken++; view.TrailToken++;
                view.Ball.localScale = Vector3.one;
                view.Trail.Set(view.Trail.Head, view.Trail.Head, 0);
                refresh();
            }, 32, height - 210, 104, 104);
            // Hint count: APK startNumHints = 2 (pool; the recording showed 1 on
            // Level 4). At 0 the original shows a video badge: free hints first,
            // then a rewarded ad in AdMob builds (granted directly where there
            // are no ads).
            view.Hint = ShellPower(page, "MazePaint.Hint", "Hint", null, 626, height - 154, 100, ReferenceMazeHintGold, () =>
            {
                if (busy || board.IsSolved) return;
                if (ReferenceMazeHintChain(board).Length == 0) { hintChain = new int[0]; hintDirection = -1; Toast("Undo a move to continue"); Play(Sfx.Bad); return; }
                WithRewardedAd(PoolHintsLeft(id) <= 0, () =>
                {
                    if (busy || board.IsSolved) return;
                    hintChain = ReferenceMazeHintChain(board);
                    hintDirection = hintChain.Length > 0 ? hintChain[0] : -1;
                    if (hintDirection < 0) return;
                    AnalyticsHint(id);
                    PoolSpendHint(id);
                    PoolHintBadge(view.Hint.Button.transform, "MazePaint.Hint", 100, PoolHintsLeft(id));
                    if (PoolHintsLeft(id) <= 0) MarkRewardedButton(view.Hint.Button.gameObject);
                    Play(Sfx.Pop); refresh();
                });
            });
            PoolHintBadge(view.Hint.Button.transform, "MazePaint.Hint", 100, PoolHintsLeft(id));
            if (PoolHintsLeft(id) <= 0) MarkRewardedButton(view.Hint.Button.gameObject);

            controls = () =>
            {
                bool idle = !busy && !board.IsSolved;
                foreach (var control in view.Moves) control.interactable = idle;
                view.Undo.interactable = idle && board.CanUndo;
                view.Hint.Button.interactable = idle;
            };

            refresh = () =>
            {
                if (session != _screenSession || view.Page == null) return;
                SaveStore.Write("mazepaint.v1", board.Save());
                for (int cell = 0; cell < n * n; cell++) view.Slab.Painted[cell] = board.IsPainted(cell);
                view.Slab.SetVerticesDirty();
                ReferenceMazePlaceBall(view, ReferenceMazeGrid(board.Position));
                controls();

                // Hint (APK HintLineRenderer; tutorial: "see the steps needed to
                // paint the next square"): a line along every slide up to the
                // first one that paints a new tile, ending in a dot.
                ReferenceMazeClearHint(view);
                if (hintDirection >= 0 && !board.IsSolved)
                {
                    int at = board.Position, drawn = 0;
                    foreach (int direction in hintChain)
                    {
                        if (drawn >= view.HintSteps.Length) break;
                        int[] slide = board.PathOf(at, direction);
                        if (slide.Length == 0) break;
                        int end = slide[slide.Length - 1];
                        view.HintSteps[drawn++].Set(projection.CellCenter(end), projection.CellCenter(at), .8f);
                        at = end;
                    }
                    if (drawn > 0)
                    {
                        Vector2 tip = projection.CellCenter(at);
                        view.HintEnd.anchoredPosition = new Vector2(tip.x, -tip.y); view.HintEnd.gameObject.SetActive(true);
                    }
                }

                Debug.Log("ReferenceMaze screen=maze level=" + level + " moves=" + board.MoveCount + " painted=" + board.PaintedCount + "/" + board.FloorCount + " hints=" + PoolHintsLeft(id) + " hintSteps=" + (hintDirection >= 0 ? hintChain.Length : 0));
                if (board.IsSolved && !reported)
                {
                    reported = true;
                    AnalyticsWin(id);
                    RecordBest(id + ".moves." + level, board.MoveCount, true);
                    if (MotionInstant) { ShowLevelPraise(nextLevel, "AMAZING!"); return; }
                    StartCoroutine(ReferenceMazeComplete(view, session, nextLevel));
                }
            };

            move = direction =>
            {
                if (busy || board.IsSolved || direction < 0 || direction > 3 || session != _screenSession) return;
                // No input while the AMAZING! cover still hides the next level.
                if (_root.Find("LevelPraise") != null) return;
                int start = board.Position;
                int[] path = board.PathOf(start, direction);
                // Recorded blocked swipe: no visible reaction (weak evidence).
                if (path.Length == 0) { Play(Sfx.Bad); return; }
                hintDirection = -1;
                if (MotionInstant)
                {
                    if (board.Move(direction)) Play(Sfx.Place);
                    refresh();
                    return;
                }
                busy = true; controls();
                ReferenceMazeClearHint(view);
                StartCoroutine(ReferenceMazeRoll(view, start, path,
                    () => session == _screenSession && view.Page != null && view.Page.gameObject.activeInHierarchy,
                    () =>
                    {
                        busy = false;
                        if (board.Move(direction))
                        {
                            Play(Sfx.Place);
                            if (!board.IsSolved) StartCoroutine(ReferenceMazeSquash(view, direction));
                        }
                        refresh();
                    }));
            };

            refresh();
            if (!MotionInstant)
            {
                view.Ball.localScale = Vector3.zero;
                StartCoroutine(ReferenceMazePopIn(view, session));
            }
            StartCoroutine(SwipeInput(session, () => _root.Find("VideoReview.MazePaint/GestureArea") as RectTransform, move));
        }

        private const int ReferenceMazeHintSteps = 6;

        private static void ReferenceMazeClearHint(MazeView view)
        {
            if (view.HintSteps != null) foreach (var step in view.HintSteps) if (step != null) step.Set(Vector2.zero, Vector2.zero, 0);
            if (view.HintEnd != null) view.HintEnd.gameObject.SetActive(false);
        }

        // Solver directions from the current state up to (and including) the
        // first slide that paints at least one new tile. The model is stepped
        // forward and restored with Undo; nothing is saved in between.
        private static int[] ReferenceMazeHintChain(MazePaintBoard board)
        {
            var chain = new System.Collections.Generic.List<int>();
            int applied = 0, painted = board.PaintedCount;
            try
            {
                while (chain.Count < ReferenceMazeHintSteps && !board.IsSolved)
                {
                    int direction = board.Hint();
                    if (direction < 0) break;
                    chain.Add(direction);
                    if (!board.Move(direction)) break;
                    applied++;
                    if (board.PaintedCount > painted) break;
                }
            }
            finally { for (int i = 0; i < applied; i++) board.Undo(); }
            return chain.ToArray();
        }

        // True while the shared level-praise cover is still (nearly) opaque.
        // The how-to-play card is deliberately not waited for: the ball pops
        // in when the board appears, as recorded after the splash.
        private bool ReferenceMazeCovered()
        {
            var praise = _root.Find("LevelPraise");
            if (praise == null) return false;
            var group = praise.GetComponent<CanvasGroup>();
            return group == null || group.alpha > .9f;
        }

        // Recorded spawn: no ball when the board appears; ~0.26 s later it
        // scales 0 -> 1 over ~0.27 s with a mild ease-out and no overshoot.
        private IEnumerator ReferenceMazePopIn(MazeView view, int session)
        {
            int token = ++view.BallToken;
            while (true)
            {
                if (session != _screenSession || view.Ball == null || token != view.BallToken) yield break;
                if (!ReferenceMazeCovered()) break;
                yield return null;
            }
            float time = 0;
            while (time < .26f)
            {
                if (session != _screenSession || view.Ball == null || token != view.BallToken) yield break;
                time += Time.unscaledDeltaTime; yield return null;
            }
            time = 0;
            while (time < .27f)
            {
                if (session != _screenSession || view.Ball == null || token != view.BallToken) yield break;
                time += Time.unscaledDeltaTime;
                float k = Mathf.Clamp01(time / .27f);
                view.Ball.localScale = Vector3.one * (1 - (1 - k) * (1 - k));
                yield return null;
            }
            if (view.Ball != null && token == view.BallToken) view.Ball.localScale = Vector3.one;
        }

        // Recorded roll: one continuous, linear run at ~2,700 px/s (about
        // 0.035 s + distance / 2,700), each tile painted instantly as the ball
        // reaches it, a white comet trail up to ~3.25 tiles long and small
        // lingering paint-tinted dots.
        private IEnumerator ReferenceMazeRoll(MazeView view, int start, int[] path, Func<bool> active, Action arrived)
        {
            if (path == null || path.Length == 0 || view.Ball == null) yield break;
            int count = path.Length, painted = 0, trailToken = ++view.TrailToken;
            var projection = view.Projection;
            Vector2 g0 = ReferenceMazeGrid(start), g1 = ReferenceMazeGrid(path[count - 1]), step = (g1 - g0) / count;
            float duration = .035f + Vector2.Distance(projection.Project(g0.x, g0.y), projection.Project(g1.x, g1.y)) / 2700f;
            view.BallToken++; view.Ball.localScale = Vector3.one;
            Color dotTint = Color.Lerp(view.Paint, Color.white, .3f);
            var random = new System.Random(unchecked(start * 7919 + count * 31 + (int)(Time.realtimeSinceStartup * 1000)));
            float time = 0, nextDot = .4f;
            while (true)
            {
                if (active != null && !active()) yield break;
                float t = Mathf.Clamp01(time / duration), s = t * count;
                Vector2 g = Vector2.Lerp(g0, g1, t);
                ReferenceMazePlaceBall(view, g);
                while (painted < count && (s >= painted + .5f || t >= 1)) { view.Slab.SetPainted(path[painted], true); painted++; }
                float ballWidth = view.Ball.sizeDelta.x;
                view.Trail.HeadWidth = ballWidth * .75f;
                Vector2 tail = g - step * Mathf.Min(s, 3.25f);
                view.Trail.Set(projection.Project(g.x, g.y), projection.Project(tail.x, tail.y), 1);
                while (nextDot <= s)
                {
                    Vector2 at = projection.Project(g0.x + step.x * (nextDot - .3f), g0.y + step.y * (nextDot - .3f));
                    float size = 6 + (float)random.NextDouble() * 6, spread = ballWidth * .3f;
                    var dot = NutsFxImage(view.Dots, ReviewDisc(), dotTint,
                        at.x + ((float)random.NextDouble() - .5f) * spread, at.y + ((float)random.NextDouble() - .5f) * spread, size, size);
                    var fx = dot.gameObject.AddComponent<NutsFxParticle>();
                    fx.Velocity = new Vector2(((float)random.NextDouble() - .5f) * 30, ((float)random.NextDouble() - .5f) * 30);
                    fx.Life = .3f + (float)random.NextDouble() * .2f; fx.FadeIn = .02f; fx.FadeOut = .25f; fx.StartAlpha = .9f;
                    nextDot += .5f;
                }
                if (t >= 1) break;
                // The first frame shows the start state; time advances from the
                // next frame, so a landing is never committed in the input frame.
                yield return null;
                time += Time.unscaledDeltaTime;
            }
            arrived?.Invoke();
            StartCoroutine(ReferenceMazeTrailFade(view, trailToken));
        }

        // The trail fades out within ~0.08 s after the ball stops.
        private IEnumerator ReferenceMazeTrailFade(MazeView view, int token)
        {
            if (view.Trail == null) yield break;
            Vector2 head = view.Trail.Head, tail = view.Trail.Tail;
            float time = 0;
            while (time < .08f)
            {
                if (view.Trail == null || token != view.TrailToken) yield break;
                time += Time.unscaledDeltaTime;
                float k = Mathf.Clamp01(time / .08f);
                view.Trail.Set(head, Vector2.Lerp(tail, head, k * .6f), 1 - k);
                yield return null;
            }
            if (view.Trail != null && token == view.TrailToken) view.Trail.Set(head, head, 0);
        }

        // Recorded impact: damped jelly oscillation, first squash about 0.72
        // along the motion / 1.24 across, period ~0.11 s, settled by 0.25 s.
        private IEnumerator ReferenceMazeSquash(MazeView view, int direction)
        {
            int token = ++view.BallToken;
            bool horizontal = direction < 2;
            float time = 0;
            while (time < .25f)
            {
                if (view.Ball == null || token != view.BallToken) yield break;
                time += Time.unscaledDeltaTime;
                float a = .28f * Mathf.Exp(-time / .085f) * Mathf.Cos(2 * Mathf.PI * time / .11f);
                float along = 1 - a, across = 1 + a * .85f;
                view.Ball.localScale = horizontal ? new Vector3(along, across, 1) : new Vector3(across, along, 1);
                yield return null;
            }
            if (view.Ball != null && token == view.BallToken) view.Ball.localScale = Vector3.one;
        }

        private static MazeOutlineGraphic ReferenceMazeOutline(Transform parent, Color tint, float x, float y, float size, float stroke)
        {
            var go = new GameObject("MazePaint.Outline", typeof(RectTransform), typeof(CanvasRenderer), typeof(MazeOutlineGraphic));
            go.transform.SetParent(parent, false);
            var outline = go.GetComponent<MazeOutlineGraphic>(); outline.color = tint; outline.Stroke = stroke; outline.raycastTarget = false;
            var rect = outline.rectTransform;
            rect.anchorMin = rect.anchorMax = new Vector2(0, 1); rect.pivot = new Vector2(.5f, .5f);
            rect.anchoredPosition = new Vector2(x, -y); rect.sizeDelta = new Vector2(size, size);
            return outline;
        }

        // Recorded board-complete choreography (t = 0 at the last paint):
        // ball shrinks out (0.15 s); every tile gets a translucent raised
        // "cube frame" that sinks and fades (0.05-0.5 s); small square
        // outlines rise from the tiles with white glints (0.54-1.28 s); a
        // clean pause; then the shared AMAZING! transition at +1.63 s.
        private IEnumerator ReferenceMazeComplete(MazeView view, int session, Action nextLevel)
        {
            var projection = view.Projection;
            float unit = projection.Pitch / 75f;
            var random = new System.Random(unchecked((int)(Time.realtimeSinceStartup * 1000)));
            int n = MazePaintBoard.Size;
            for (int cell = 0; cell < n * n; cell++)
            {
                if (!view.Slab.Floor[cell]) continue;
                Vector2 c = projection.CellCenter(cell);
                float size = projection.ColumnPitch(cell / n + .5f);
                var frame = ReferenceMazeOutline(view.Fx, new Color32(142, 138, 142, 255), c.x, c.y - 50 * unit, size, 12 * unit);
                bool northOpen = cell / n == 0 || !view.Slab.Floor[cell - n];
                if (northOpen) { frame.TopBand = size * .26f; frame.TopColor = new Color(1, 1, 1, .5f); }
                var fx = frame.gameObject.AddComponent<NutsFxParticle>();
                fx.Delay = .05f; fx.Life = .45f; fx.FadeIn = .02f; fx.FadeOut = .4f; fx.StartAlpha = .35f; fx.Velocity = new Vector2(0, -70 * unit);
            }

            int token = ++view.BallToken;
            Vector3 from = view.Ball != null ? view.Ball.localScale : Vector3.one;
            float time = 0;
            while (time < .15f)
            {
                if (session != _screenSession || view.Ball == null) yield break;
                time += Time.unscaledDeltaTime;
                float k = Mathf.Clamp01(time / .15f);
                if (token == view.BallToken) view.Ball.localScale = from * (1 - k * k);
                yield return null;
            }
            if (view.Ball != null && token == view.BallToken) view.Ball.localScale = Vector3.zero;

            while (time < .54f) { if (session != _screenSession) yield break; time += Time.unscaledDeltaTime; yield return null; }
            for (int cell = 0; cell < n * n; cell++)
            {
                if (!view.Slab.Floor[cell]) continue;
                Vector2 c = projection.CellCenter(cell);
                float delay = (float)random.NextDouble() * .17f;
                var square = ReferenceMazeOutline(view.Fx, new Color(.97f, .96f, .98f, 1), c.x, c.y - 40 * unit, 30 * unit, 3.5f * unit);
                square.rectTransform.localScale = Vector3.one * .4f;
                var squareFx = square.gameObject.AddComponent<NutsFxParticle>();
                squareFx.Delay = delay; squareFx.Life = .6f + (float)random.NextDouble() * .15f; squareFx.FadeIn = .05f; squareFx.FadeOut = .4f;
                squareFx.StartAlpha = .62f; squareFx.Grow = 1.5f; squareFx.Velocity = new Vector2(0, 30 * unit);
                float gx = c.x + ((float)random.NextDouble() - .5f) * 24 * unit, gy = c.y + ((float)random.NextDouble() - .2f) * 20 * unit;
                var halo = NutsFxImage(view.Fx, Art.Glow, Color.white, gx, gy, 46 * unit, 46 * unit);
                var haloFx = halo.gameObject.AddComponent<NutsFxParticle>();
                haloFx.Delay = delay + .03f; haloFx.Life = .45f; haloFx.FadeIn = .05f; haloFx.FadeOut = .3f; haloFx.StartAlpha = .55f;
                var glint = NutsFxStar(view.Fx, Color.white, gx, gy, (16 + (float)random.NextDouble() * 10) * unit);
                var glintFx = glint.gameObject.AddComponent<NutsFxParticle>();
                glintFx.Delay = delay + .03f; glintFx.Life = .45f; glintFx.FadeIn = .04f; glintFx.FadeOut = .3f; glintFx.Velocity = new Vector2(0, 25 * unit);
            }

            while (time < 1.63f) { if (session != _screenSession) yield break; time += Time.unscaledDeltaTime; yield return null; }
            if (session != _screenSession) yield break;
            ShowLevelPraise(nextLevel, "AMAZING!");
        }
    }
}
