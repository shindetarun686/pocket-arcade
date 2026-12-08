using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PocketArcade
{
    // Freecell after the original APK (no recording exists; evidence
    // UIReview/apk-ui-analysis-20261126/93_FREECELL.md). From the APK: table
    // #095888 (camera colour; dark #192C37), camera 5.2 units wide, 8 game piles 0.64 apart, the Six / Five /
    // Four free-cell layouts (two rows of three, 3 + 2, one row of four) with
    // four suit-fixed target piles to the right, one locked bonus free cell
    // (lock #065887 + cyan video badge) unlocked by a power, unlimited undos,
    // vertical step 0.29, move 0.4 s, auto-moves to the target piles (setting
    // "Automatically move cards to target pile") and auto-finish, every
    // refusal toast, the pile-size rule only on EXTRA HARD, streak header
    // (GameInfo.hasStreakAsScore), win effect then 1.1 s to the praise.
    // Rules: PatienceRefModels.cs; save "freecell.v2.<tier>" (Codex's v1 untouched).
    public sealed partial class PocketArcadeApp
    {
        private FreecellRefBoard _freecellRef;
        private const string FreecellRefKey = "freecell.v2";
        public const string FreecellAutoMoveKey = "freecell.automove.v2";
        private static readonly Color FreecellPill = Grape.C(0x43287A);
        private static readonly Color FreecellTeal = Grape.C(0xFFC23D);

        private void ShowReferenceFreecell()
        {
            const string id = "93_FREECELL";
            int tier = Mathf.Clamp(ReferenceDifficultyFor(id), 0, FreecellRefBoard.TierCount - 1);
            string key = FreecellRefKey + "." + tier;
            if (_freecellRef == null || _freecellRef.Tier != tier)
            {
                _freecellRef = null;
                var saved = SaveStore.Load<FreecellRefSave>(key);
                if (saved != null)
                {
                    try { var restored = FreecellRefBoard.FromSave(saved); if (!restored.Won) _freecellRef = restored; }
                    catch (ArgumentException error) { Debug.LogWarning("Ignoring invalid Freecell save: " + error.Message); }
                }
                if (_freecellRef == null) _freecellRef = FreecellNextDeal(tier);
            }
            RenderReferenceFreecell(id, key);
        }

        private static FreecellRefBoard FreecellNextDeal(int tier)
        {
            string counter = FreecellRefKey + ".deal." + tier;
            int n = SaveStore.GetInt(counter, 0); SaveStore.SetInt(counter, n + 1); SaveStore.Flush();
            return FreecellRefBoard.ForDeal(tier, n);
        }

        // Free-cell layout of the original prefabs (APK units).
        private static Vector2[] FreecellCellSpots(int slots)
        {
            if (slots >= 6) return new[] { new Vector2(-1.96f, 2.7f), new Vector2(-1.32f, 2.7f), new Vector2(-.68f, 2.7f), new Vector2(-1.96f, 3.6f), new Vector2(-1.32f, 3.6f), new Vector2(-.68f, 3.6f) };
            if (slots == 5) return new[] { new Vector2(-1.96f, 2.7f), new Vector2(-1.32f, 2.7f), new Vector2(-.68f, 2.7f), new Vector2(-1.64f, 3.6f), new Vector2(-1f, 3.6f) };
            return new[] { new Vector2(-2.27f, 3.06f), new Vector2(-1.63f, 3.06f), new Vector2(-.99f, 3.06f), new Vector2(-.35f, 3.06f) };
        }

        private static Vector2[] FreecellTargetSpots(int slots)
        {
            if (slots >= 5) return new[] { new Vector2(.18f, 3.1f), new Vector2(.82f, 3.1f), new Vector2(1.46f, 3.1f), new Vector2(2.1f, 3.1f) };
            return new[] { new Vector2(.35f, 3.06f), new Vector2(.99f, 3.06f), new Vector2(1.63f, 3.06f), new Vector2(2.27f, 3.06f) };
        }

        private void RenderReferenceFreecell(string id, string key)
        {
            int session = ++_screenSession;
            var board = _freecellRef;
            int tier = board.Tier;
            var fx = new PatienceFx();
            bool finished = board.Won, stuckShown = false, autoRunning = false;
            Action save = () => SaveStore.Write(key, board.Save());
            save();

            const float u = 720f / 5.2f;
            float w = .57f * u, h = w * CardKitAspect, y0 = 238;
            var cells = FreecellCellSpots(board.Slots); var targets = FreecellTargetSpots(board.Slots);
            float topY = board.Slots >= 5 ? 3.6f : 3.06f;
            Func<float, float> X = gx => 360 + gx * u - w / 2;
            Func<float, float> Y = gy => y0 + (topY - gy) * u;
            float y1 = Y(1.6f);
            var columnCentres = new List<float>(); for (int c = 0; c < 8; c++) columnCentres.Add(X(-2.24f + .64f * c) + w / 2);

            RectTransform page = null, layer = null;
            Action render = null, afterMove = null, fresh = null, undo = null, unlock = null;
            Action<int, int, RectTransform> tap = null;
            Action<int, int, float, float> drop = null;
            var columnViews = new List<RectTransform>[8];

            fresh = () =>
            {
                _freecellRef = FreecellNextDeal(tier); SaveStore.Write(key, _freecellRef.Save());
                ShowReferenceFreecell();
            };

            render = () =>
            {
                if (session != _screenSession) return;
                page = ReviewPage(CardKitTableColor(id), "Reference.Freecell");
                _back = () => BackToLobby(id);
                ReviewCircle(page, "Freecell.Back", "chevron0", null, 18, 112, 96, Color.white, ReviewPink, () => BackToLobby(id));
                ReviewCircle(page, "Freecell.Restart", "restart", null, 606, 112, 96, Color.white, ReviewPink, () =>
                {
                    if (finished) return;
                    PatienceRestartStreak(id, () => { fresh(); AnalyticsRestart(id); });
                });
                int streak = Streak(id), best = Mathf.Max(streak, Mathf.Max(0, Best(id + ".streak")));
                ShellModeHeader(page, "CURRENT STREAK", streak.ToString(), "ALL TIME", best.ToString(), FreecellPill, FreecellTeal);

                if (board.Slots <= 4)
                {
                    GrapeTopBand(page, 8, y0 - 10, 346, h + 24);
                    GrapeTopBand(page, 366, y0 - 10, 346, h + 24);
                }
                layer = PatienceLayer(page);
                var power = PatiencePowerSpot(0, .22f);
                float bottom = power.y - power.z / 2 - 18;

                // Free cells (last one locked until the bonus is unlocked).
                for (int i = 0; i < board.Slots; i++)
                {
                    int cell = i; float x = X(cells[i].x), y = Y(cells[i].y);
                    var slot = CardKitSlot(layer, CardKitSlotKind.FreeCell, -1, x, y, w); slot.name = "Freecell.Free." + i;
                    var slotButton = UiMotion.Ensure<Button>(slot.gameObject);
                    if (i == board.LockedSlot)
                    {
                        var lockIcon = Art.ReferenceIcon("LockIcon") != null ? Art.ReferenceIcon("LockIcon") : Art.ReferenceIcon("UnlockIcon");
                        var img = new GameObject("Lock", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                        img.transform.SetParent(slot, false); img.sprite = lockIcon; img.color = Grape.Reward; img.preserveAspect = true; img.raycastTarget = false;
                        Place(img.rectTransform, w * .28f, h * .3f, w * .44f, w * .5f);
                        var badge = Panel(slot, Grape.Reward); badge.GetComponent<Image>().sprite = ReviewDisc(); badge.GetComponent<Image>().raycastTarget = false;
                        Place(badge, w * .55f, h * .66f, w * .38f, w * .38f);
                        var clap = Art.ReferenceIcon("WatchAdIcon");
                        if (clap != null)
                        {
                            var ci = new GameObject("WatchAd", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                            ci.transform.SetParent(badge, false); ci.sprite = clap; ci.color = new Color32(66, 73, 82, 255); ci.preserveAspect = true; ci.raycastTarget = false;
                            Place(ci.rectTransform, w * .08f, w * .08f, w * .22f, w * .22f);
                        }
                        slotButton.onClick.AddListener(() => { if (!_animating) unlock(); });
                        // Greyed while no rewarded ad is loaded (AdMob builds only).
                        MarkRewardedButton(slotButton.gameObject);
                    }
                    int card = board.Free[i];
                    if (card < 0) continue;
                    var view = PatiencePlace(layer, fx, card, true, x, y, w, CardKitBack.Standard);
                    CardKitButton(view, "Freecell.Free." + i + ".Card", () => tap(FreecellRefBoard.FreeBase + cell, 0, view));
                    CardKitDraggable(view, () => new List<RectTransform> { view }, (dx, dy) => drop(FreecellRefBoard.FreeBase + cell, 0, dx, dy));
                }

                // Target piles with their top card.
                for (int f = 0; f < 4; f++)
                {
                    float x = X(targets[f].x), y = Y(targets[f].y);
                    var slot = CardKitSlot(layer, CardKitSlotKind.Foundation, FreecellRefBoard.FoundationSuits[f], x, y, w); slot.name = "Freecell.Foundation." + f;
                    for (int r = 0; r < board.Foundation[f]; r++)
                    {
                        int cardId = FreecellRefBoard.FoundationSuits[f] * 13 + r;
                        if (r < board.Foundation[f] - 1) { PatienceVirtual(fx, cardId, x, y, true); continue; }
                        var top = PatiencePlace(layer, fx, cardId, true, x, y, w, CardKitBack.Standard);
                        top.name = "Freecell.Foundation." + f + ".Top"; top.GetComponent<Image>().raycastTarget = false;
                    }
                }

                // Game piles (all face up).
                for (int c = 0; c < 8; c++)
                {
                    int pile = c;
                    var slot = CardKitSlot(layer, CardKitSlotKind.Tableau, -1, X(-2.24f + .64f * c), y1, w); slot.name = "Freecell.Pile." + c;
                    var cards = board.Tableau[c];
                    float hiddenStep = 0, upStep = .29f * u;
                    PatienceSteps(0, cards.Count, y1, bottom, h, ref hiddenStep, ref upStep);
                    columnViews[c] = new List<RectTransform>();
                    for (int i = 0; i < cards.Count; i++)
                    {
                        int index = i;
                        var view = PatiencePlace(layer, fx, cards[i], true, X(-2.24f + .64f * c), y1 + i * upStep, w, CardKitBack.Standard);
                        columnViews[c].Add(view);
                        CardKitButton(view, "Freecell.Card." + c + "." + i, () => tap(pile, index, view));
                        CardKitDraggable(view, () => columnViews[pile].GetRange(index, columnViews[pile].Count - index), (dx, dy) => drop(pile, index, dx, dy));
                    }
                }

                // Undo: unlimited (APK unlimitedUndos), no count badge.
                var undoView = ShellPower(page, "Freecell.Undo", "Undo", "Undo", power.x, power.y, power.z, ShellYellow, () => undo());
                undoView.SetActive(board.CanUndo && !finished); undoView.Button.interactable = true;

                fx.Commit();
                Debug.Log("ReferenceFreecell tier=" + tier + " cells=" + FreecellRefBoard.CellsPerTier[tier] + " bonus=" + board.BonusUnlocked + " pileRule=" + board.PileSizeRule
                    + " moves=" + board.Moves + " undos=" + board.Undos + " foundation=" + string.Join(",", Array.ConvertAll(board.Foundation, v => v.ToString()))
                    + " streak=" + Streak(id) + " vetted=" + board.Vetted + " won=" + board.Won + " stuck=" + board.IsStuck());
            };

            // Sends cards home one by one (auto-move setting / auto-finish).
            Func<IEnumerator> autoRoutine = null;
            Func<int[]> nextAuto = () =>
            {
                bool autoMove = SaveStore.GetInt(FreecellAutoMoveKey, 1) != 0;
                if (board.CanAutoFinish()) return board.NextFinishMove();
                return autoMove ? board.NextSafeAutoMove() : null;
            };
            Action finish = () =>
            {
                save(); render();
                if (board.Won)
                {
                    finished = true;
                    AnalyticsWin(id);
                    int streak = Streak(id, true); RecordBest(id + ".streak", streak, false);
                    // WinEffect at (0, 1.59) under WinEffectParent [D].
                    PatienceWinFx(layer, id, 360, Y(1.59f) + h / 2, u);
                    StartCoroutine(ResultAfter(session, MotionInstant ? 0 : 1.1f, () => ShowResult(true, "You Win!", SortDifficultyNames[tier] + " game complete.",
                        new[] { new Stat("Moves", board.Moves.ToString()), new Stat("Streak", streak.ToString()) }, "NEXT LEVEL", fresh)));
                    return;
                }
                if (!stuckShown && board.IsStuck())
                {
                    stuckShown = true;
                    ShellToast(page, "If you're stuck, try undoing some moves!\nYou have unlimited free undos!", "undoing", 2.6f);
                }
            };
            autoRoutine = () => FreecellAutoSteps(session, nextAuto, m => { board.ApplyAuto(m); Play(Sfx.Good); save(); render(); }, () => { autoRunning = false; finish(); });

            afterMove = () =>
            {
                save(); render();
                if (MotionInstant)
                {
                    int[] m; int guard = 0;
                    while ((m = nextAuto()) != null && guard++ < 60) board.ApplyAuto(m);
                    finish(); return;
                }
                if (nextAuto() != null) { autoRunning = true; StartCoroutine(autoRoutine()); return; }
                finish();
            };

            tap = (from, index, view) =>
            {
                if (session != _screenSession || finished || autoRunning) return;
                var reason = PatienceRefusal.None;
                if (from < FreecellRefBoard.Columns && !board.InOrder(from, index)) reason = PatienceRefusal.NotInOrder;
                int to = reason == PatienceRefusal.None ? board.AutoTarget(from, index) : -1;
                if (to < 0)
                {
                    if (reason == PatienceRefusal.None && from < FreecellRefBoard.Columns && board.Tableau[from].Count - index > 1)
                    {
                        // A pile that only fails the size rule explains it.
                        for (int t = 0; t < FreecellRefBoard.Columns; t++) if (board.Check(from, index, t) == PatienceRefusal.PileTooBig) { reason = PatienceRefusal.PileTooBig; break; }
                    }
                    PatienceRefuse(page, view, reason == PatienceRefusal.None ? PatienceRefusal.CantMove : reason, true, false); return;
                }
                board.Move(from, index, to);
                Play(to >= FreecellRefBoard.FoundationBase && to < FreecellRefBoard.FoundationBase + 4 ? Sfx.Good : Sfx.Place);
                afterMove();
            };

            drop = (from, index, dx, dy) =>
            {
                if (session != _screenSession || finished || autoRunning) return;
                float cx = dx + w / 2, cy = dy + h / 2;
                int to = -1;
                if (cy < y1 - 6)
                {
                    float bestD = w * .8f;
                    for (int i = 0; i < board.Slots; i++) { float d = Vector2.Distance(new Vector2(cx, cy), new Vector2(X(cells[i].x) + w / 2, Y(cells[i].y) + h / 2)); if (d < bestD) { bestD = d; to = FreecellRefBoard.FreeBase + i; } }
                    for (int f = 0; f < 4; f++) { float d = Vector2.Distance(new Vector2(cx, cy), new Vector2(X(targets[f].x) + w / 2, Y(targets[f].y) + h / 2)); if (d < bestD) { bestD = d; to = FreecellRefBoard.FoundationBase + f; } }
                }
                else { int c = PatienceNearest(cx, columnCentres, .64f * u * .75f); if (c >= 0) to = c; }
                var moving = board.Picked(from, index);
                for (int k = 0; k < moving.Count; k++) { fx.Last[moving[k]] = new Vector2(dx, dy + k * .29f * u); fx.Override[moving[k]] = .16f; }
                if (to < 0 || to == from) { render(); return; }
                var reason = board.Check(from, index, to);
                if (reason != PatienceRefusal.None)
                {
                    for (int k = 0; k < moving.Count; k++) fx.Override[moving[k]] = .25f;
                    render(); PatienceRefuse(page, null, reason, true, false); return;
                }
                board.Move(from, index, to);
                Play(to >= FreecellRefBoard.FoundationBase && to < FreecellRefBoard.FoundationBase + 4 ? Sfx.Good : Sfx.Place);
                afterMove();
            };

            undo = () =>
            {
                if (session != _screenSession || finished || autoRunning) return;
                if (!board.Undo()) { ShellToast(page, "No undo is possible right now!", null, 1.6f); return; }
                Play(Sfx.Flip); stuckShown = false;
                save(); render();
            };

            unlock = () =>
            {
                if (session != _screenSession || finished || board.BonusUnlocked) return;
                // The bonus cell is behind the video badge: a rewarded ad in AdMob
                // builds, unlocked directly where there are no ads.
                WithRewardedAd(true, () =>
                {
                    if (finished || !board.UnlockBonus()) return;
                    int unlocked = -1; for (int i = 0; i < board.Slots; i++) if (layer != null && layer.Find("Freecell.Free." + i + "/Lock") != null) unlocked = i;
                    Play(Sfx.Win); save(); render();
                    // FreePile.unlockEffect [D]: BordoRounded #00C2F0 frame (0.61 x 0.85 units)
                    // scaling 0 -> 1 (ease-out) while fading 1 -> 0 over 0.8 s.
                    if (unlocked >= 0 && !MotionInstant && layer != null)
                    {
                        var ring = NutsFxImage(layer, Art.ReferenceIcon("BordoRounded"), new Color32(0, 194, 240, 255), X(cells[unlocked].x) + w / 2, Y(cells[unlocked].y) + h / 2, .609f * u, .852f * u);
                        ring.name = "Freecell.UnlockEffect";
                        var ringImage = ring.GetComponent<Image>(); if (ringImage.sprite != null && ringImage.sprite.border.sqrMagnitude > 0) ringImage.type = Image.Type.Sliced;
                        ring.localScale = Vector3.zero;
                        ReversiDotsTween(session, 0, .8f, t =>
                        {
                            if (ring == null) return;
                            ring.localScale = Vector3.one * (t * (2 - t));
                            var c = ringImage.color; c.a = 1 - t * t; ringImage.color = c;
                        }, () => { if (ring != null) Destroy(ring.gameObject); });
                    }
                    ShellToast(page, "Bonus free-pile unlocked for this game!\n\nGood luck!", null, 2.2f);
                });
            };

            render();
            if (!finished) afterMove();
        }

        private IEnumerator FreecellAutoSteps(int session, Func<int[]> next, Action<int[]> apply, Action done)
        {
            int guard = 0;
            while (session == _screenSession && guard++ < 60)
            {
                yield return new WaitForSecondsRealtime(.16f);
                if (session != _screenSession) yield break;
                var m = next(); if (m == null) break;
                apply(m);
            }
            if (session == _screenSession) done();
        }
    }
}
