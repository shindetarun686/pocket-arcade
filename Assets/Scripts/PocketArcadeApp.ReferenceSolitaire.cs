using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PocketArcade
{
    // Solitaire (Klondike) after the original APK (no recording exists;
    // evidence UIReview/apk-ui-analysis-20261126/58_SOLITAIRE.md).
    // From the APK: green table #087904 (dark #1B2E1B), camera 4.46 units
    // wide, 7 game piles 0.63 apart, 4 suit-fixed target piles top left
    // (hearts, diamonds, spades, clubs; placeholder #0000003F + suit icon),
    // big pile top right with the green restart ring when empty and a 3-card
    // window fanned 0.22 to the left, face-down step 0.12 / face-up 0.28,
    // move 0.4 s with the original acceleration curve, score +5 game pile /
    // +10 target pile / big-pile reset -100 / -50 / 0, yellow Undo power with
    // count badge, the four refusal toasts, draw 1 / 2 / 3 cards on EASY /
    // MEDIUM / HARD (tutorial), win stars then 2 s to the shared praise.
    // Rules: PatienceRefModels.cs; save "solitaire.v2.<tier>" (Codex's v1 untouched).
    public sealed partial class PocketArcadeApp
    {
        private SolitaireRefBoard _solitaireRef;
        private const string SolitaireRefKey = "solitaire.v2";
        private static readonly Color SolitairePill = Grape.C(0x43287A);

        private void ShowReferenceSolitaire()
        {
            const string id = "58_SOLITAIRE";
            int tier = Mathf.Clamp(ReferenceDifficultyFor(id), 0, SolitaireRefBoard.TierCount - 1);
            string key = SolitaireRefKey + "." + tier;
            if (_solitaireRef == null || _solitaireRef.Tier != tier)
            {
                _solitaireRef = null;
                var saved = SaveStore.Load<SolitaireRefSave>(key);
                if (saved != null)
                {
                    try { var restored = SolitaireRefBoard.FromSave(saved); if (!restored.Won) _solitaireRef = restored; }
                    catch (ArgumentException error) { Debug.LogWarning("Ignoring invalid Solitaire save: " + error.Message); }
                }
                if (_solitaireRef == null) _solitaireRef = SolitaireNextDeal(tier);
            }
            RenderReferenceSolitaire(id, key);
        }

        private static SolitaireRefBoard SolitaireNextDeal(int tier)
        {
            string counter = SolitaireRefKey + ".deal." + tier;
            int n = SaveStore.GetInt(counter, 0); SaveStore.SetInt(counter, n + 1); SaveStore.Flush();
            return SolitaireRefBoard.ForDeal(tier, n);
        }

        private void RenderReferenceSolitaire(string id, string key)
        {
            int session = ++_screenSession;
            var board = _solitaireRef;
            int tier = board.Tier;
            var fx = new PatienceFx();
            bool finished = board.Won, stuckShown = false;
            Action save = () => SaveStore.Write(key, board.Save());
            save();

            // Geometry (APK units -> page units).
            const float u = 720f / 4.46f;
            float w = .57f * u, h = w * CardKitAspect, y0 = 238, y1 = y0 + 1.08f * u;
            Func<float, float> X = gx => 360 + gx * u - w / 2;
            float[] targetX = { -1.89f, -1.25f, -.61f, .03f };
            float stockX = 1.89f; float[] windowX = { 1.25f, 1.03f, .81f };
            var columnCentres = new List<float>(); for (int c = 0; c < 7; c++) columnCentres.Add(X(-1.89f + .63f * c) + w / 2);
            var targetCentres = new List<float>(); for (int f = 0; f < 4; f++) targetCentres.Add(X(targetX[f]) + w / 2);

            RectTransform page = null, layer = null;
            Action render = null, afterMove = null, fresh = null, drawStock = null, undo = null;
            Action<int, int, RectTransform> tap = null;
            Action<int, int, float, float> drop = null;
            var columnViews = new List<RectTransform>[7];

            fresh = () =>
            {
                _solitaireRef = SolitaireNextDeal(tier); SaveStore.Write(key, _solitaireRef.Save());
                ShowReferenceSolitaire();
            };

            render = () =>
            {
                if (session != _screenSession) return;
                page = ReviewPage(CardKitTableColor(id), "Reference.Solitaire");
                float H = ReviewHeight;
                _back = () => BackToLobby(id);
                ReviewCircle(page, "Solitaire.Back", "chevron0", null, 18, 112, 96, Color.white, ReviewPink, () => BackToLobby(id));
                ReviewCircle(page, "Solitaire.Restart", "restart", null, 606, 112, 96, Color.white, ReviewPink, () =>
                {
                    if (finished) return;
                    Confirm("Restart game?", "Deal a new game?", () => { fresh(); AnalyticsRestart(id); });
                });
                int best = Mathf.Max(board.Score, Mathf.Max(0, Best(id + ".score." + tier)));
                ShellModeHeader(page, SortDifficultyNames[tier] + " MODE", board.Score.ToString(), "ALL TIME", best.ToString(), SolitairePill);

                GrapeTopBand(page, 8, y0 - 10, 424, h + 26);
                layer = PatienceLayer(page);
                var power = PatiencePowerSpot(0, .22f);
                float bottom = power.y - power.z / 2 - 18;

                // Target piles (suit fixed) with their top card.
                for (int f = 0; f < 4; f++)
                {
                    int slot = f;
                    var place = CardKitSlot(layer, CardKitSlotKind.Foundation, SolitaireRefBoard.FoundationSuits[f], X(targetX[f]), y0, w);
                    place.name = "Solitaire.Foundation." + f;
                    for (int r = 0; r < board.Foundation[f]; r++)
                    {
                        int cardId = SolitaireRefBoard.FoundationSuits[f] * 13 + r;
                        if (r < board.Foundation[f] - 1) { PatienceVirtual(fx, cardId, X(targetX[f]), y0, true); continue; }
                        var top = PatiencePlace(layer, fx, cardId, true, X(targetX[f]), y0, w, CardKitBack.Standard);
                        CardKitButton(top, "Solitaire.Foundation." + f + ".Top", () => tap(SolitaireRefBoard.FoundationBase + slot, 0, top));
                        var topRef = top;
                        CardKitDraggable(top, () => new List<RectTransform> { topRef }, (dx, dy) => drop(SolitaireRefBoard.FoundationBase + slot, 0, dx, dy));
                    }
                }

                // Big pile (face down) or the restart ring when empty.
                if (board.StockCards.Count > 0)
                {
                    for (int i = 0; i < board.StockCards.Count - 1; i++) PatienceVirtual(fx, board.StockCards[i], X(stockX), y0, false);
                    var stock = PatiencePlace(layer, fx, board.StockCards[board.StockCards.Count - 1], false, X(stockX), y0, w, CardKitBack.Standard);
                    CardKitButton(stock, "Solitaire.Stock", () => drawStock());
                }
                else
                {
                    var ring = CardKitSlot(layer, CardKitSlotKind.Stock, -1, X(stockX), y0, w);
                    var ringButton = UiMotion.Ensure<Button>(ring.gameObject); ring.name = "Solitaire.Stock";
                    ringButton.onClick.AddListener(() => { if (!_animating) drawStock(); });
                }

                // Waste: the newest card in window position 0, older ones fanned left.
                int shown = Mathf.Min(board.WasteCards.Count, Mathf.Min(3, Mathf.Max(1, board.Draw)));
                for (int i = 0; i < board.WasteCards.Count - shown - 1; i++) PatienceVirtual(fx, board.WasteCards[i], X(windowX[shown - 1]), y0, true);
                // The card under the fan stays drawn: a newly drawn card covers it when it
                // lands instead of the pile emptying the moment the draw starts.
                if (board.WasteCards.Count > shown)
                {
                    var under = PatiencePlace(layer, fx, board.WasteCards[board.WasteCards.Count - shown - 1], true, X(windowX[shown - 1]), y0, w, CardKitBack.Standard);
                    under.name = "Solitaire.WasteUnder"; under.GetComponent<Image>().raycastTarget = false;
                }
                for (int k = shown - 1; k >= 0; k--)
                {
                    int cardId = board.WasteCards[board.WasteCards.Count - 1 - k];
                    var view = PatiencePlace(layer, fx, cardId, true, X(windowX[k]), y0, w, CardKitBack.Standard);
                    if (k == 0)
                    {
                        CardKitButton(view, "Solitaire.Waste", () => tap(SolitaireRefBoard.Waste, 0, view));
                        CardKitDraggable(view, () => new List<RectTransform> { view }, (dx, dy) => drop(SolitaireRefBoard.Waste, 0, dx, dy));
                    }
                    else view.GetComponent<Image>().raycastTarget = false;
                }

                // Game piles.
                for (int c = 0; c < 7; c++)
                {
                    int pile = c;
                    var slot = CardKitSlot(layer, CardKitSlotKind.Tableau, -1, X(-1.89f + .63f * c), y1, w); slot.name = "Solitaire.Pile." + c;
                    var cards = board.Tableau[c]; int hidden = board.Hidden[c];
                    float hiddenStep = .12f * u, upStep = .28f * u;
                    PatienceSteps(hidden, cards.Count - hidden, y1, bottom, h, ref hiddenStep, ref upStep);
                    columnViews[c] = new List<RectTransform>();
                    float y = y1;
                    for (int i = 0; i < cards.Count; i++)
                    {
                        int index = i; bool up = i >= hidden;
                        var view = PatiencePlace(layer, fx, cards[i], up, X(-1.89f + .63f * c), y, w, CardKitBack.Standard);
                        columnViews[c].Add(view);
                        y += up ? upStep : hiddenStep;
                        if (!up) { view.name = "Solitaire.Card." + c + "." + i; continue; }
                        CardKitButton(view, "Solitaire.Card." + c + "." + i, () => tap(pile, index, view));
                        CardKitDraggable(view, () => columnViews[pile].GetRange(index, columnViews[pile].Count - index), (dx, dy) => drop(pile, index, dx, dy));
                    }
                }

                // Undo power (yellow, count badge; at 0 the video badge: a rewarded ad in
                // AdMob builds, granted directly where there are no ads).
                var undoView = ShellPower(page, "Solitaire.Undo", "Undo", "Undo", power.x, power.y, power.z, ShellYellow, () => undo(),
                    board.UndosLeft > 0 ? ShellBadge.Count : ShellBadge.Video, board.UndosLeft);
                undoView.SetActive(board.CanUndo && !finished);
                undoView.Button.interactable = true;

                fx.Commit();
                Debug.Log("ReferenceSolitaire tier=" + tier + " draw=" + board.Draw + " score=" + board.Score + " moves=" + board.Moves + " stock=" + board.StockCards.Count
                    + " waste=" + board.WasteCards.Count + " foundation=" + string.Join(",", Array.ConvertAll(board.Foundation, v => v.ToString())) + " undos=" + board.UndosLeft
                    + " vetted=" + board.Vetted + " won=" + board.Won + " stuck=" + board.IsStuck());
            };

            tap = (from, index, view) =>
            {
                if (session != _screenSession || finished) return;
                int to = board.AutoTarget(from, index);
                if (to < 0) { PatienceRefuse(page, view, PatienceRefusal.CantMove, false, false); return; }
                if (!board.Move(from, index, to)) { PatienceRefuse(page, view, PatienceRefusal.CantMove, false, false); return; }
                Play(to >= SolitaireRefBoard.FoundationBase ? Sfx.Good : Sfx.Place);
                afterMove();
            };

            drop = (from, index, dx, dy) =>
            {
                if (session != _screenSession || finished) return;
                float cx = dx + w / 2, cy = dy + h / 2;
                int to = -1;
                if (cy < y1 - 6) { int f = PatienceNearest(cx, targetCentres, w * .75f); if (f >= 0) to = SolitaireRefBoard.FoundationBase + f; }
                else { int c = PatienceNearest(cx, columnCentres, .63f * u * .75f); if (c >= 0) to = c; }
                var moving = board.Picked(from, index);
                // Cards fly from where the finger left them (short hop either way).
                for (int k = 0; k < moving.Count; k++) { fx.Last[moving[k]] = new Vector2(dx, dy + k * .28f * u); fx.Override[moving[k]] = .16f; }
                if (to < 0 || to == from) { render(); return; }
                var reason = board.Check(from, index, to);
                if (reason != PatienceRefusal.None)
                {
                    for (int k = 0; k < moving.Count; k++) fx.Override[moving[k]] = .25f;
                    render(); PatienceRefuse(page, null, reason, false, false); return;
                }
                board.Move(from, index, to);
                Play(to >= SolitaireRefBoard.FoundationBase ? Sfx.Good : Sfx.Place);
                afterMove();
            };

            drawStock = () =>
            {
                if (session != _screenSession || finished) return;
                if (!board.DrawStock()) return;
                Play(Sfx.Flip);
                // bigPileDuration 0.3 s (stock -> waste), bigPileReturnDuration 0.2 s (waste -> stock) [D].
                if (board.WasteCards.Count == 0) foreach (int c in board.StockCards) fx.Override[c] = .2f;
                else for (int k = Mathf.Max(0, board.WasteCards.Count - Mathf.Max(1, board.Draw)); k < board.WasteCards.Count; k++) fx.Override[board.WasteCards[k]] = .3f;
                afterMove();
            };

            undo = () =>
            {
                if (session != _screenSession || finished) return;
                if (!board.CanUndo) { ShellToast(page, "No undo is possible right now!", null, 1.6f); return; }
                // Free undos first; then a rewarded ad (AdMob builds) or, without ads, free.
                WithRewardedAd(board.UndosLeft <= 0, () =>
                {
                    if (finished || !board.CanUndo) return;
                    if (board.UndosLeft <= 0) { board.GrantUndo(); Toast("Free power added"); }
                    if (!board.Undo()) return;
                    Play(Sfx.Flip); stuckShown = false;
                    save(); render();
                });
            };

            afterMove = () =>
            {
                save();
                render();
                if (board.Won)
                {
                    finished = true;
                    AnalyticsWin(id, board.Score);
                    RecordBest(id + ".score." + tier, board.Score, false);
                    // Win_Effect (prefab y 1.26) [D]: gold square + Stella stars over the table.
                    PatienceWinFx(layer, id, 360, y1 + 1.26f * u, u);
                    StartCoroutine(ResultAfter(session, MotionInstant ? 0 : 2.0f, () => ShowResult(true, "You Win!", SortDifficultyNames[tier] + " game complete.",
                        new[] { new Stat("Score", board.Score.ToString()), new Stat("Moves", board.Moves.ToString()) }, "NEXT LEVEL", fresh)));
                    return;
                }
                if (!stuckShown && board.IsStuck())
                {
                    stuckShown = true;
                    ShellToast(page, "No more moves! Tap Undo or restart for a new deal.", "Undo", 2.6f);
                }
            };

            render();
        }
    }
}
