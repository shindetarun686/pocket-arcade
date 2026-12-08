using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PocketArcade
{
    // Spider Solitaire after the original APK (no recording exists; evidence
    // UIReview/apk-ui-analysis-20261126/109_SPIDERSOLITAIRE.md). From the APK:
    // camera colour #00743A (dark #2B1519), camera 4.85 units wide, 10 tableau
    // columns 0.48 apart plus the unlockable 11th ("Add Column": tableau scale
    // 0.9, x -0.26), stockpile piles 0.15 apart at the top right, completed
    // runs fanned 0.15 apart at the top left, face-down step 0.12, face-up
    // 0.23 - 0.27, SpiderCardVariant backs (coral inset + spider), Undo / Redo
    // / Add Column power buttons at canvas x -97 / -33 / 97 (scale 0.18),
    // toasts "No moves to undo!", "No moves to redo! ...", "You've already
    // added the extra column!", EXTRA HARD = two suits (tutorial), tap = best
    // move, game-over pause 1 s then the shared praise. Spiderette shares this
    // screen (PocketArcadeApp.ReferenceSpiderette.cs).
    // Rules: PatienceRefModels.cs; saves "spider.v2.<tier>" / "spiderette.v2.<tier>".
    public sealed partial class PocketArcadeApp
    {
        private SpiderRefBoard _spiderRef;
        private const string SpiderRefKey = "spider.v2";
        private static readonly Color SpiderPill = new Color32(55, 41, 85, 235);
        private static readonly Color SpiderTeal = new Color32(120, 236, 196, 255);

        private void ShowReferenceSpider()
        {
            const string id = "109_SPIDERSOLITAIRE";
            int tier = Mathf.Clamp(ReferenceDifficultyFor(id), 0, SpiderRefBoard.TierCount - 1);
            if (_spiderRef == null || _spiderRef.Tier != tier) _spiderRef = SpiderLoadOrDeal(false, SpiderRefKey, tier, id);
            RenderReferenceSpiderFamily(false, id, SpiderRefKey);
        }

        private SpiderRefBoard SpiderLoadOrDeal(bool single, string baseKey, int tier, string id)
        {
            var saved = SaveStore.Load<SpiderRefSave>(baseKey + "." + tier);
            if (saved != null)
            {
                try { var restored = SpiderRefBoard.FromSave(saved); if (!restored.Won && restored.Single == single) return restored; }
                catch (ArgumentException error) { Debug.LogWarning("Ignoring invalid " + id + " save: " + error.Message); }
            }
            return SpiderNextDeal(single, baseKey, tier, id);
        }

        private static SpiderRefBoard SpiderNextDeal(bool single, string baseKey, int tier, string id)
        {
            string counter = baseKey + ".deal." + tier;
            int n = SaveStore.GetInt(counter, 0); SaveStore.SetInt(counter, n + 1); SaveStore.Flush();
            return SpiderRefBoard.Create(single, tier, LevelSeed(id, n + 1) + tier * 1009 + (single ? 77 : 0));
        }

        private void RenderReferenceSpiderFamily(bool single, string id, string baseKey)
        {
            int session = ++_screenSession;
            var board = single ? _spideretteRef : _spiderRef;
            int tier = board.Tier;
            string key = baseKey + "." + tier, game = single ? "Spiderette" : "Spider";
            // SpiderShared ClassicCardAnimator: moveDuration 0.4 s with its ease-out moveCurve [D].
            var fx = new PatienceFx { Curve = CardKitEaseOutCurve };
            var back = single ? CardKitBack.Spiderette : CardKitBack.Spider;
            bool finished = board.Won, stuckShown = false;
            Action save = () => SaveStore.Write(key, board.Save());
            save();

            const float u = 720f / 4.85f;
            float y0 = 238, y1 = y0 + 1.0f * u;
            float[] spideretteX = { -2.2f, -1.72f, -1.23f, -.74f, -.25f, .25f, .74f, 1.23f };
            // Column centre (APK units) and card width for the current layout.
            Func<int, float> columnGx = c =>
            {
                if (!single) return board.ExtraColumn ? -.26f + .9f * (-2.16f + .48f * c) : -2.16f + .48f * c;
                return board.ExtraColumn ? .594f + 1.36f * .9f * spideretteX[c] : 1.0f + 1.36f * spideretteX[c];
            };
            Func<float> columnW = () => .44f * u * (single ? 1.36f : 1f) * (board.ExtraColumn ? .9f : 1f);
            float topW = .44f * u * (single ? 1.18f : 1f), topH = topW * CardKitAspect;
            Func<int, float> stockGx = k => single ? -.16f + 1.18f * (1.41f + .15f * k) : 1.56f + .15f * k;
            Func<int, float> foundationGx = k => single ? -2.08f + 1.18f * (.03f + .15f * k) : -2.16f + .15f * k;
            Func<float, float, float> X = (gx, w) => 360 + gx * u - w / 2;

            RectTransform page = null, layer = null;
            Action render = null, fresh = null, undo = null, redo = null, addColumn = null, deal = null;
            Action<HashSet<int>> afterChange = null;
            Action<int, int, RectTransform> tap = null;
            Action<int, int, float, float> drop = null;
            var columnViews = new List<RectTransform>[12];
            Func<HashSet<int>> liveIds = () =>
            {
                var set = new HashSet<int>();
                for (int c = 0; c < board.Tableau.Length; c++) foreach (int x in board.Tableau[c]) set.Add(x);
                foreach (int x in board.Stock) set.Add(x);
                return set;
            };

            fresh = () =>
            {
                var next = SpiderNextDeal(single, baseKey, tier, id);
                if (single) _spideretteRef = next; else _spiderRef = next;
                SaveStore.Write(key, next.Save());
                if (single) ShowReferenceSpiderette(); else ShowReferenceSpider();
            };

            render = () =>
            {
                if (session != _screenSession) return;
                page = ReviewPage(CardKitTableColor(id), single ? "Reference.Spiderette" : "Reference.Spider");
                _back = () => BackToLobby(id);
                ReviewCircle(page, game + ".Back", "chevron0", null, 18, 112, 96, Color.white, ReviewPink, () => BackToLobby(id));
                ReviewCircle(page, game + ".Restart", "restart", null, 606, 112, 96, Color.white, ReviewPink, () =>
                {
                    if (finished) return;
                    PatienceRestartStreak(id, () => { fresh(); AnalyticsRestart(id); });
                });
                int streak = Streak(id), best = Mathf.Max(streak, Mathf.Max(0, Best(id + ".streak")));
                ShellModeHeader(page, "CURRENT STREAK", streak.ToString(), "ALL TIME", best.ToString(), single ? new Color32(55, 41, 85, 235) : SpiderPill, SpiderTeal);

                layer = PatienceLayer(page);
                var undoSpot = PatiencePowerSpot(-97, .18f); var redoSpot = PatiencePowerSpot(-33, .18f); var addSpot = PatiencePowerSpot(97, .18f);
                float bottom = undoSpot.y - undoSpot.z / 2 - 18;
                float w = columnW(), h = w * CardKitAspect;

                GrapeTopBand(layer, 8, y0 - 10, 704, topW * CardKitAspect + 22);

                // Completed runs (king on top of each finished pile).
                for (int k = 0; k < board.Runs; k++)
                {
                    float fxX = X(foundationGx(k), topW);
                    if (k == 0 || k < board.Completed.Count)
                    {
                        var slot = CardKitSlot(layer, CardKitSlotKind.Tableau, -1, fxX, y0, topW); slot.name = game + ".Foundation." + k;
                        slot.GetComponent<Image>().raycastTarget = false;
                    }
                    if (k < board.Completed.Count)
                    {
                        var king = CardKitFace(layer, board.Completed[k], 12, true, fxX, y0, topW, back);
                        king.name = game + ".Foundation." + k + ".King"; king.GetComponent<Image>().raycastTarget = false;
                    }
                }

                // Stockpile: one face-down pile per remaining deal, next deal on the right.
                int cols = board.BaseColumns, deals = board.DealsLeft;
                for (int g = deals - 1; g >= 0; g--)
                {
                    int k = deals - 1 - g; float sx = X(stockGx(k), topW);
                    int first = board.Stock.Count - 1 - g * cols, last = Math.Max(0, first - cols + 1);
                    for (int i = last; i <= first; i++) PatienceVirtual(fx, board.Stock[i], sx, y0, false);
                    var pileTop = CardKitFace(layer, PatienceCard.Suit(board.Stock[first]), PatienceCard.Rank(board.Stock[first]), false, sx, y0, topW, back);
                    CardKitButton(pileTop, g == 0 ? game + ".Stock" : game + ".Stock." + k, () => deal());
                }

                // Tableau columns.
                for (int c = 0; c < board.ActiveColumns; c++)
                {
                    int pile = c; float cxLeft = X(columnGx(c), w);
                    var slot = CardKitSlot(layer, CardKitSlotKind.Tableau, -1, cxLeft, y1, w); slot.name = game + ".Pile." + c;
                    var cards = board.Tableau[c]; int hidden = board.Hidden[c];
                    float hiddenStep = .12f * u * (w / (.44f * u)), upStep = (cards.Count - hidden > 10 ? .23f : .27f) * u * (w / (.44f * u));
                    PatienceSteps(hidden, cards.Count - hidden, y1, bottom, h, ref hiddenStep, ref upStep);
                    columnViews[c] = new List<RectTransform>();
                    float y = y1;
                    for (int i = 0; i < cards.Count; i++)
                    {
                        int index = i; bool up = i >= hidden;
                        var view = PatiencePlace(layer, fx, cards[i], up, cxLeft, y, w, back);
                        columnViews[c].Add(view);
                        y += up ? upStep : hiddenStep;
                        if (!up) { view.name = game + ".Card." + c + "." + i; continue; }
                        CardKitButton(view, game + ".Card." + c + "." + i, () => tap(pile, index, view));
                        CardKitDraggable(view, () => board.IsRun(pile, index) ? columnViews[pile].GetRange(index, columnViews[pile].Count - index) : null, (dx, dy) => drop(pile, index, dx, dy));
                    }
                }

                // Powers: Undo / Redo (unlimited), Add Column (video badge: a rewarded ad in
                // AdMob builds, granted directly where there are no ads).
                var undoView = ShellPower(page, game + ".Undo", "Undo", "Undo", undoSpot.x, undoSpot.y, undoSpot.z, ShellYellow, () => undo());
                undoView.SetActive(board.CanUndo && !finished); undoView.Button.interactable = true;
                var redoView = ShellPower(page, game + ".Redo", "Cards/Redo", "Redo", redoSpot.x, redoSpot.y, redoSpot.z, ShellYellow, () => redo());
                redoView.SetActive(board.CanRedo && !finished); redoView.Button.interactable = true;
                var addView = ShellPower(page, game + ".AddColumn", "Add", "Add Column", addSpot.x, addSpot.y, addSpot.z, ShellYellow, () => addColumn(),
                    board.ExtraColumn ? ShellBadge.None : ShellBadge.Video);
                addView.SetActive(!board.ExtraColumn && !finished); addView.Button.interactable = true;

                fx.Commit();
                Debug.Log("Reference" + game + " tier=" + tier + " suits=" + board.Suits + " columns=" + board.ActiveColumns + " deals=" + board.DealsLeft
                    + " completed=" + board.Completed.Count + "/" + board.Runs + " moves=" + board.Moves + " undos=" + board.Undos + " extra=" + board.ExtraColumn
                    + " streak=" + Streak(id) + " won=" + board.Won + " stuck=" + board.IsStuck());
            };

            afterChange = before =>
            {
                save();
                var lastPositions = new Dictionary<int, Vector2>(fx.Last);
                render();
                // Completed runs fly to the top-left piles.
                if (before != null && !MotionInstant)
                {
                    var now = liveIds(); var gone = new List<int>();
                    foreach (int x in before) if (!now.Contains(x)) gone.Add(x);
                    gone.Sort((a, b2) => PatienceCard.Rank(a).CompareTo(PatienceCard.Rank(b2)));
                    if (gone.Count > 0)
                    {
                        var current = fx.Last; fx.Last = lastPositions;
                        int pileIndex = Mathf.Max(0, board.Completed.Count - 1);
                        float gx = X(foundationGx(pileIndex), topW);
                        for (int i = 0; i < gone.Count; i++) PatienceGhost(layer, fx, gone[i], new Vector2(gx, y0), columnW(), .25f + i * .03f, back);
                        fx.Last = current;
                        Play(Sfx.Good);
                        float landed = .25f + (gone.Count - 1) * .03f + .35f;
                        // The finished pile's king appears when the last card lands (it was
                        // drawn at once before, under the cards still flying in).
                        var king = layer.Find(game + ".Foundation." + pileIndex + ".King");
                        if (king != null) { king.gameObject.SetActive(false); ReversiDotsAfter(session, landed, () => { if (king != null) king.gameObject.SetActive(true); }); }
                        // trailEffect = LastCardTrailEffect [D]: gold sparkle trail behind the
                        // flying run (was a designed star burst at the pile).
                        var ghost = layer.childCount > 0 ? layer.GetChild(layer.childCount - 1) as RectTransform : null;
                        if (ghost != null && ghost.name == "Patience.Ghost") StartCoroutine(PatienceTrail(ghost, layer, u, .25f + (gone.Count - 1) * .03f, .35f));
                    }
                }
                if (board.Won)
                {
                    finished = true;
                    AnalyticsWin(id);
                    int streak = Streak(id, true); RecordBest(id + ".streak", streak, false);
                    // Foundation/Win_Effect at (0.06, 3.2) = centre of the top row [D].
                    PatienceWinFx(layer, id, 360 + .06f * u, y0 + topH / 2, u);
                    // SpiderGameController.gameOverPauseSeconds 1.0 [D].
                    StartCoroutine(ResultAfter(session, MotionInstant ? 0 : 1.0f, () => ShowResult(true, "You Win!", SortDifficultyNames[tier] + " game complete.",
                        new[] { new Stat("Moves", board.Moves.ToString()), new Stat("Streak", streak.ToString()) }, "NEXT LEVEL", fresh)));
                    return;
                }
                if (!stuckShown && board.IsStuck())
                {
                    stuckShown = true;
                    ShellToast(page, "You can undo as many moves as you want", "undo", 2.4f);
                }
            };

            tap = (from, index, view) =>
            {
                if (session != _screenSession || finished) return;
                if (!board.IsRun(from, index)) { PatienceRefuse(page, view, PatienceRefusal.NotInOrder, false, true); return; }
                int to = board.AutoTarget(from, index);
                if (to < 0) { PatienceRefuse(page, view, PatienceRefusal.CantMove, false, true); return; }
                var before = liveIds();
                board.Move(from, index, to); Play(Sfx.Place);
                afterChange(before);
            };

            drop = (from, index, dx, dy) =>
            {
                if (session != _screenSession || finished) return;
                float w = columnW(), h = w * CardKitAspect, cx = dx + w / 2;
                var centres = new List<float>(); for (int c = 0; c < board.ActiveColumns; c++) centres.Add(X(columnGx(c), w) + w / 2);
                float pitch = single ? (board.ExtraColumn ? .9f : 1f) * 1.36f * .49f * u : (board.ExtraColumn ? .9f : 1f) * .48f * u;
                int to = dy + h / 2 > y1 - 6 ? PatienceNearest(cx, centres, pitch * .75f) : -1;
                var moving = new List<int>(); for (int i = index; i < board.Tableau[from].Count; i++) moving.Add(board.Tableau[from][i]);
                // Tableau column ClassicCardAnimator: moveDuration 0.133 s for the drop settle [D].
                for (int k = 0; k < moving.Count; k++) { fx.Last[moving[k]] = new Vector2(dx, dy + k * .25f * u); fx.Override[moving[k]] = .133f; }
                if (to < 0 || to == from) { render(); return; }
                var reason = board.Check(from, index, to);
                if (reason != PatienceRefusal.None)
                {
                    for (int k = 0; k < moving.Count; k++) fx.Override[moving[k]] = .25f;
                    render(); PatienceRefuse(page, null, reason, false, true); return;
                }
                var before = liveIds();
                board.Move(from, index, to); Play(Sfx.Place);
                afterChange(before);
            };

            deal = () =>
            {
                if (session != _screenSession || finished) return;
                if (board.Stock.Count == 0) return;
                if (!board.CanDeal) { Play(Sfx.Bad); ShellToast(page, "Fill every empty column before dealing a new row of cards!", null, 2.0f); return; }
                var before = liveIds();
                int dealt = Mathf.Min(board.BaseColumns, board.Stock.Count);
                board.DealRow(); Play(Sfx.Flip);
                // StockpilePile.dealStaggerSeconds 0.02 [D]: one card per column, left to right.
                for (int c = 0; c < dealt; c++) { var col = board.Tableau[c]; if (col.Count > 0) fx.Delay[col[col.Count - 1]] = c * .02f; }
                afterChange(before);
            };

            undo = () =>
            {
                if (session != _screenSession || finished) return;
                if (!board.Undo()) { ShellToast(page, "No moves to undo!", null, 1.6f); return; }
                Play(Sfx.Flip); stuckShown = false; afterChange(null);
            };

            redo = () =>
            {
                if (session != _screenSession || finished) return;
                if (!board.Redo()) { ShellToast(page, "No moves to redo! Use this button to redo moves you've undone!", null, 2.0f); return; }
                Play(Sfx.Flip); afterChange(null);
            };

            addColumn = () =>
            {
                if (session != _screenSession || finished) return;
                if (board.ExtraColumn) { ShellToast(page, "You've already added the extra column!", null, 1.8f); return; }
                // The extra column is always behind the video badge: a rewarded ad in
                // AdMob builds, unlocked directly where there are no ads.
                WithRewardedAd(true, () =>
                {
                    if (finished || !board.AddColumn()) return;
                    Play(Sfx.Win); stuckShown = false; save(); render();
                    if (MotionInstant || layer == null) return;
                    // NewColumnEffect [D]: Bar = flat #FFF92D bar at alpha 0.19 over the new
                    // column, fading out by 83 % of 2 s; StarEffect sweeps in from the side
                    // (velocity x -15.9 -> 0) shedding lime #D6FF75 sparkles (alpha <= 0.24).
                    float w = columnW(); float nx = X(columnGx(board.BaseColumns), w) + w / 2;
                    float barTop = y1 - .1f * u, barH = Mathf.Max(w * CardKitAspect, ReviewHeight - 260 - barTop);
                    var bar = NutsFxImage(layer, null, new Color32(255, 249, 45, 49), nx, barTop + barH / 2, w * 1.1f, barH);
                    bar.name = game + ".NewColumnBar"; bar.SetAsFirstSibling();
                    var barFx = bar.gameObject.AddComponent<CardKitFxParticle>(); barFx.Life = 2; barFx.AlphaIn = 0; barFx.AlphaHold = 0; barFx.AlphaOut = .83f; barFx.StartAlpha = 49f / 255f;
                    var star = Art.ReferenceIcon("Star2"); var rnd = new System.Random(unchecked((int)(Time.realtimeSinceStartup * 1000)));
                    for (int i = 0; i < 16; i++)
                    {
                        float sy = barTop + (float)rnd.NextDouble() * barH * .6f;
                        var p = CardKitFxSprite(layer, star, new Color32(214, 255, 117, 255), nx + 1.2f * u * (1 - i / 16f), sy, .12f * u * 2.5f);
                        p.name = game + ".NewColumnSpark"; p.Delay = i * .02f; p.Life = .6f + (float)rnd.NextDouble() * .4f;
                        p.Velocity = new Vector2(0, -(.06f + (float)rnd.NextDouble() * 2.9f) * u);
                        p.AlphaIn = .44f; p.AlphaHold = .44f; p.AlphaOut = 1; p.StartAlpha = .6f;
                    }
                });
            };

            render();
        }
    }
}
