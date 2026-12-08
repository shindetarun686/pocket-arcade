using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PocketArcade
{
    // HEARTS (98_HEARTS) reference screen built from the original prefab
    // (UIReview/apk-ui-analysis-20261126/98_HEARTS.md):
    //   table field #145771 with stroke #F4A842 and a big #13526A heart;
    //   player frames #F4A842 / name circle #FFCF8F / names #BB4242 ("You" and
    //   bots from the APK name pool), hearts / Q-of-spades counters and the
    //   gold position coin; pass panel #9F3A3E (cards area #C05357, line
    //   #BF5258, gold "Round N", "Select 3 cards to pass left|right|across",
    //   green "Pass"); "No passing this round!" panel #135771; "Hearts broken"
    //   notice (1.0 s); score popups #7D2F2B with the difficulty strip,
    //   "Round N Complete" / "Game Finished!", note "When any player's total is
    //   100 or more the game ends", Player | Round | Total rows #FFE46D (1st) /
    //   #FEDB9A, user #DE443C, totals #CE453F, Next Round (green) + Restart Game.
    //   Timings: card move 0.4 s, trick shown 0.9 s, collect buffer 0.1 s,
    //   moon toast 7 s. Rules: HeartsRefGame (hearts.v2; cards.trick.v1 untouched).
    // Independently designed: page colour, bot pause, tap-to-play, the frame
    // highlight for the player to move, and opening the scores by tapping a frame.
    public sealed partial class PocketArcadeApp
    {
        private HeartsRefGame _heartsRef;
        private TrickView _heartsView;
        private const string HeartsRefKey = "hearts.v2.98_HEARTS";

        private static readonly Color HeartsPageColor = Grape.C(0x3A0E30);
        private static readonly Color HeartsField = Grape.C(0x7A1E52);
        private static readonly Color HeartsStroke = Grape.C(0x8A5A2E);
        private static readonly Color HeartsBigHeart = Grape.C(0x8E2860);
        private static readonly Color HeartsFrameFill = Grape.C(0x6B4BB0);
        private static readonly Color HeartsFrameActive = Grape.C(0xFFC23D);
        private static readonly Color HeartsFrameCircle = Grape.C(0x43287A);
        private static readonly Color HeartsFrameName = Color.white;
        private static readonly Color HeartsPopupFill = Grape.C(0x3A1F66);
        private static readonly Color HeartsRowFirst = new Color32(255, 228, 109, 255);
        private static readonly Color HeartsRowOther = new Color32(254, 219, 154, 255);
        private static readonly Color HeartsRowInk = new Color32(66, 73, 82, 255);
        private static readonly Color HeartsRowUser = new Color32(222, 68, 60, 255);
        private static readonly Color HeartsRowTotal = new Color32(206, 69, 63, 255);
        private static readonly Color HeartsNote = new Color32(253, 230, 189, 255);
        private static readonly Color HeartsPassFill = Grape.C(0x43287A);
        private static readonly Color HeartsPassCards = Grape.C(0x5B3A9E);
        private static readonly Color HeartsPassLine = Grape.C(0x5B3A9E);
        private static readonly Color HeartsNoPassFill = Grape.C(0x43287A);

        private static int TrickNewSeed(int salt)
        {
            if (SaveStore.UsesIsolatedTestStorage) return 9800 + salt;
            return (Environment.TickCount & 0x7fffffff) ^ (salt * 7919);
        }

        private void ShowReferenceHearts()
        {
            int session = ++_screenSession;
            const string id = "98_HEARTS";
            int tier = Mathf.Clamp(ReferenceDifficultyFor(id), 0, TrickRefCard.Tiers - 1);
            HeartsRefGame game = null;
            try { var save = SaveStore.Load<HeartsRefSave>(HeartsRefKey); if (save != null) game = HeartsRefGame.FromSave(save); }
            catch (ArgumentException) { game = null; }
            int played = 0, won = 0;
            if (game != null && (game.Difficulty != tier || game.Phase == HeartsRefGame.PhaseGameOver)) { played = game.GamesPlayed; won = game.GamesWon; game = null; }
            if (game == null) { game = new HeartsRefGame(TrickNewSeed(tier), tier); game.GamesPlayed = played; game.GamesWon = won; }
            _heartsRef = game;
            SaveStore.Write(HeartsRefKey, game.Save());

            var page = ReviewPage(HeartsPageColor, "Reference.Hearts");
            var v = new TrickView(); v.Session = session; v.Page = page; _heartsView = v;
            _back = () => BackToLobby(id);

            // Table: stroke + field + the big heart (scale 1.73 of the 155 x 145 sprite).
            float cy = TrickCenterY, top = 236, bottom = Mathf.Min(ReviewHeight - 16, cy + 3.3f * TrickUnit);
            var stroke = Panel(page, HeartsStroke); stroke.name = "Hearts.TableStroke"; Place(stroke, 14, top, 692, bottom - top);
            ReviewPlate(stroke, HeartsStroke, 60); stroke.GetComponent<Image>().raycastTarget = false;
            var field = Panel(stroke, HeartsField); field.name = "Hearts.Table"; Stretch(field);
            field.offsetMin = new Vector2(12, 12); field.offsetMax = new Vector2(-12, -12);
            ReviewPlate(field, HeartsField, 50); field.GetComponent<Image>().raycastTarget = false;
            GrapeGem(stroke, 60, 10);
            var glow = GrapeImage(field, "Grape.Glow", Art.Glow, Grape.C(0xFF6A9A, 120)); Stretch(glow.rectTransform);
            var line = GrapeImage(field, "Grape.Trim", GrapeRing, Grape.C(0xFFD66B, 150)); line.type = Image.Type.Sliced;
            line.pixelsPerUnitMultiplier = .9f; Stretch(line.rectTransform);
            line.rectTransform.offsetMin = new Vector2(18, 18); line.rectTransform.offsetMax = new Vector2(-18, -18);
            var heart = TrickIcon(page, "Heart", HeartsBigHeart, 360 - 148, cy - 139, 296, 278); heart.name = "Hearts.BigHeart";

            ReviewCircle(page, "Hearts.Back", "chevron0", null, 18, 112, 96, Color.white, ReviewPink, () => BackToLobby(id));
            ReviewCircle(page, "Hearts.Restart", "restart", null, 605, 112, 96, Color.white, ReviewPink,
                () => VersusConfirm("Hearts", "Restart game?", "You will lose all your progress!", () => { HeartsRestart(); AnalyticsRestart(id); }));
            v.Header = ShellLevelHeader(page, TrickTierWords[game.Difficulty], "Round " + game.Round, false);

            v.Table = TrickLayer(page, "Hearts.Layer");
            Debug.Log("ReferenceHearts enter " + HeartsState());
            HeartsRender(v);
            HeartsAdvance(v);
        }

        private string HeartsState()
        {
            var g = _heartsRef; if (g == null) return "none";
            return "tier=" + g.Difficulty + " round=" + g.Round + " phase=" + g.Phase + " pass=" + g.PassDirection + " trick=" + g.TrickNumber
                + " turn=" + g.Turn + " table=" + g.CardsOnTable + " hand=" + g.Hands[0].Count + " broken=" + (g.HeartsBroken ? 1 : 0)
                + " scores=" + g.Scores[0] + "/" + g.Scores[1] + "/" + g.Scores[2] + "/" + g.Scores[3]
                + " taken=" + g.PointsThisRound(0) + "/" + g.PointsThisRound(1) + "/" + g.PointsThisRound(2) + "/" + g.PointsThisRound(3);
        }

        private void HeartsRestart()
        {
            var g = _heartsRef;
            var fresh = new HeartsRefGame(TrickNewSeed(g == null ? 0 : g.Round + 31), g == null ? 0 : g.Difficulty);
            if (g != null) { fresh.GamesPlayed = g.GamesPlayed; fresh.GamesWon = g.GamesWon; }
            SaveStore.Write(HeartsRefKey, fresh.Save());
            TrickClosePopup(_heartsView);
            ShowReferenceHearts();
        }

        private Vector2 HeartsFramePos(int seat)
        {
            if (seat == 1) return TrickAt(-1.9f, 0);
            if (seat == 2) return TrickAt(0, 2.5f);
            if (seat == 3) return TrickAt(1.9f, 0);
            return TrickAt(0, -2.5f);
        }

        private void HeartsRender(TrickView v)
        {
            var g = _heartsRef;
            if (v == null || g == null || v.Session != _screenSession || v.Table == null) return;
            for (int i = v.Table.childCount - 1; i >= 0; i--) { var c = v.Table.GetChild(i); c.gameObject.SetActive(false); Destroy(c.gameObject); }
            v.Cards.Clear();
            if (v.Header != null) v.Header.text = string.Format(Loc.T("Round {0}"), g.Round);

            for (int seat = 0; seat < 4; seat++) HeartsFrame(v, seat);
            for (int seat = 1; seat < 4; seat++) TrickOpponentHand(v.Table, "Hearts", seat, g.Hands[seat].Count, 2.9f);

            var trick = v.ShowLast ? g.LastTrick : g.Trick;
            int leader = v.ShowLast ? g.LastLeader : g.Leader;
            for (int k = 0; k < 4; k++)
            {
                int seat = ((leader < 0 ? 0 : leader) + k) % 4, card = trick[seat];
                if (card < 0) continue;
                var view = TrickCardAt(v.Table, card, true, TrickSlot(seat), TrickTableCardW);
                view.name = "Hearts.Trick." + seat; view.GetComponent<Image>().raycastTarget = false;
                v.Cards[card] = view;
            }

            bool passing = g.Phase == HeartsRefGame.PhasePass;
            if (passing) HeartsPassPanel(v);

            var hand = g.Hands[0];
            var shown = new List<int>();
            foreach (int c in hand) if (!(passing && v.Selected.Contains(c))) shown.Add(c);
            var spots = TrickFan(shown.Count, TrickHandCardW);
            bool myTurn = g.Phase == HeartsRefGame.PhasePlay && g.Turn == 0 && v.InputOpen;
            for (int i = 0; i < shown.Count; i++)
            {
                int card = shown[i], handIndex = hand.IndexOf(card);
                var view = TrickCardAt(v.Table, card, true, spots[i], TrickHandCardW);
                CardKitButton(view, "Hearts.Hand." + handIndex, () => HeartsTapCard(v, card));
                if (myTurn && !g.IsLegal(0, card)) CardKitDim(view, .62f);
                if (v.Received != null && Array.IndexOf(v.Received, card) >= 0) { CardKitHighlight(view, true); view.anchoredPosition += new Vector2(0, .3f * TrickUnit); }
                v.Cards[card] = view;
            }
            if (passing)
            {
                // Selected cards sit in the three Pass Selection places (-0.76 / 0 / 0.76, -0.17).
                for (int i = 0; i < v.Selected.Count; i++)
                {
                    int card = v.Selected[i];
                    var view = TrickCardAt(v.Table, card, true, TrickAt((i - 1) * .76f, -.17f + .2f), TrickTableCardW);
                    CardKitButton(view, "Hearts.Hand." + hand.IndexOf(card), () => HeartsTapCard(v, card));
                    CardKitHighlight(view, true);
                    v.Cards[card] = view;
                }
            }
            // A fresh round's 13 cards are dealt in (FxSettings deal timings) [D].
            if (hand.Count == 13 && g.TrickNumber == 0 && g.CardsOnTable == 0 && v.Selected.Count == 0 && v.Received == null
                && (g.Phase == HeartsRefGame.PhasePass || g.Phase == HeartsRefGame.PhasePlay))
                TrickDealIn(v, "Hearts", hand, g.Round);
            Debug.Log("ReferenceHearts " + HeartsState() + " selected=" + v.Selected.Count + " input=" + (v.InputOpen ? 1 : 0));
        }

        private void HeartsFrame(TrickView v, int seat)
        {
            var g = _heartsRef;
            var pos = HeartsFramePos(seat); v.Frames[seat] = pos;
            float h = 78, w = seat == 0 ? 132 : 78;
            bool active = g.Phase == HeartsRefGame.PhasePlay && g.Turn == seat;
            var frame = ReviewButton(v.Table, "Hearts.Frame." + seat, "", active ? HeartsFrameActive : HeartsFrameFill, () => HeartsScorePopup(v, 0), pos.x - w / 2, pos.y - h / 2, w, h);
            ReviewPlate(frame.GetComponent<RectTransform>(), active ? HeartsFrameActive : HeartsFrameFill, h / 2);
            GrapeGem(frame, h / 2, 7);
            frame.transition = Selectable.Transition.None;
            var circle = Panel(frame.transform, HeartsFrameCircle); circle.GetComponent<Image>().raycastTarget = false;
            Place(circle, 7, 7, w - 14, h - 14); ReviewPlate(circle, HeartsFrameCircle, (h - 14) / 2);
            string name = seat == 0 ? Loc.T("You") : g.NameOf(seat);
            var label = TrickText(circle, name, 2, 0, w - 18, h - 14, 24, HeartsFrameName);
            label.name = "Hearts.Name." + seat;
            if (g.HeartsTaken[seat] > 0)
            {
                var icon = TrickIcon(frame.transform, "Cards/Solitaire_Hearts", Color.white, w - 26, -18, 46, 44);
                var count = TrickText(icon.transform, g.HeartsTaken[seat].ToString(), 0, 2, 46, 38, 22, new Color32(253, 253, 251, 255));
                count.name = "Hearts.HeartsTaken." + seat;
            }
            if (g.QueenTaken[seat])
            {
                var icon = TrickIcon(frame.transform, "Cards/Solitaire_Spades", Color.white, w - 26, h - 30, 46, 46);
                var count = TrickText(icon.transform, "13", 0, 4, 46, 38, 20, new Color32(253, 253, 251, 255));
                count.name = "Hearts.QueenTaken." + seat;
            }
            if (g.Phase == HeartsRefGame.PhaseRoundEnd || g.Phase == HeartsRefGame.PhaseGameOver)
                TrickCoin(frame.transform, g.Position(seat), -20, -16, 40).name = "Hearts.Position." + seat;
        }

        private void HeartsPassPanel(TrickView v)
        {
            var g = _heartsRef;
            float cy = TrickCenterY;
            var cover = Panel(v.Table, new Color(0, 0, 0, .76f)); cover.name = "Hearts.PassCover"; Place(cover, 0, 222, 720, ReviewHeight - 222);
            cover.GetComponent<Image>().raycastTarget = false;
            var panel = Panel(v.Table, HeartsPassFill); panel.name = "Hearts.PassPanel"; Place(panel, 72, cy - 330, 576, 640);
            ReviewPlate(panel, HeartsPassFill, 40); panel.GetComponent<Image>().raycastTarget = false;
            TrickText(panel, string.Format(Loc.T("Round {0}"), g.Round), 20, 26, 536, 70, 56, TrickGold).name = "Hearts.PassTitle";
            var line = Panel(panel, HeartsPassLine); line.GetComponent<Image>().raycastTarget = false; Place(line, 120, 108, 336, 9); ReviewPlate(line, HeartsPassLine, 4);
            TrickText(panel, Loc.T(HeartsRefGame.PassDescription(g.PassDirection)), 40, 132, 496, 100, 36, Color.white).name = "Hearts.PassDescription";
            var area = Panel(panel, HeartsPassCards); area.GetComponent<Image>().raycastTarget = false; Place(area, 78, 248, 420, 190);
            ReviewPlate(area, HeartsPassCards, 24);
            for (int i = 0; i < 3; i++)
            {
                var slot = Panel(v.Table, new Color32(41, 58, 58, 120)); slot.name = "Hearts.PassSlot." + i; slot.GetComponent<Image>().raycastTarget = false;
                var at = TrickAt((i - 1) * .76f, -.17f + .2f);
                Place(slot, at.x - TrickTableCardW / 2, at.y - TrickTableCardW * CardKitAspect / 2, TrickTableCardW, TrickTableCardW * CardKitAspect);
                ReviewPlate(slot, new Color32(41, 58, 58, 120), 12);
            }
            bool ready = v.Selected.Count == 3;
            var pass = TrickButton(panel, "Hearts.Pass", "Pass", ready ? TrickGreen : new Color32(83, 100, 103, 255), ready ? TrickGreenLip : new Color32(79, 87, 96, 255),
                148, 488, 280, 104, () => HeartsSubmitPass(v));
            pass.interactable = ready;
        }

        private void HeartsTapCard(TrickView v, int card)
        {
            var g = _heartsRef;
            if (g == null || v.Session != _screenSession) return;
            if (g.Phase == HeartsRefGame.PhasePass)
            {
                if (v.Selected.Contains(card)) v.Selected.Remove(card);
                else if (v.Selected.Count < 3) v.Selected.Add(card);
                else return;
                Play(Sfx.Tap);
                HeartsRender(v);
                return;
            }
            if (g.Phase != HeartsRefGame.PhasePlay || g.Turn != 0 || !v.InputOpen) return;
            if (!g.IsLegal(0, card))
            {
                Play(Sfx.Bad);
                RectTransform view;
                if (!MotionInstant && v.Cards.TryGetValue(card, out view)) UiMotion.Shake(view);
                return;
            }
            HeartsPlay(v, 0, card);
        }

        private void HeartsSubmitPass(TrickView v)
        {
            var g = _heartsRef;
            if (g == null || g.Phase != HeartsRefGame.PhasePass || v.Selected.Count != 3) return;
            var chosen = new List<int>(v.Selected);
            if (!g.SubmitPass(chosen)) return;
            v.Selected.Clear(); v.Received = g.Received;
            SaveStore.Write(HeartsRefKey, g.Save());
            Play(Sfx.Flip);
            Debug.Log("ReferenceHearts pass dir=" + g.PassDirection + " received=" + g.Received.Length);
            v.InputOpen = false;
            HeartsRender(v);
            // Passed-cards presentation time 0.5 s [D].
            ReversiDotsAfter(v.Session, .5f, () => HeartsAdvance(v));
        }

        private void HeartsPlay(TrickView v, int seat, int card)
        {
            var g = _heartsRef;
            if (g == null || v.Session != _screenSession) return;
            Vector2 from;
            RectTransform source;
            if (v.Cards.TryGetValue(card, out source) && source != null) from = TrickCentreOf(source);
            else from = TrickHandAnchor(seat, 2.9f);
            if (!g.Play(seat, card)) return;
            if (seat == 0) v.Received = null;
            bool broke = g.JustBroke, trickDone = g.CardsOnTable == 0;
            v.InputOpen = false; v.ShowLast = trickDone;
            SaveStore.Write(HeartsRefKey, g.Save());
            Play(Sfx.Place);
            HeartsRender(v);
            RectTransform moved;
            if (!MotionInstant && v.Cards.TryGetValue(card, out moved))
            {
                var target = TrickCentreOf(moved);
                var s = moved.sizeDelta; CardKitMoveTo(moved, new Vector2(from.x - s.x / 2, from.y - s.y / 2));
                TrickFlyTo(moved, target, TrickMoveSeconds, null);
            }
            Debug.Log("ReferenceHearts play seat=" + seat + " card=" + TrickRefCard.Label(card) + (trickDone ? " winner=" + g.LastWinner : ""));
            if (broke) ReversiDotsAfter(v.Session, TrickMoveSeconds, () => { if (v.Session == _screenSession) TrickBanner(v.Page, "Hearts.Broken", "Hearts broken", TrickRefCard.Hearts, Color.black, TrickCenterY + 161, TrickBrokenSeconds); });
            if (trickDone) ReversiDotsAfter(v.Session, TrickMoveSeconds + TrickDiscardDelay, () => HeartsCollect(v));
            else ReversiDotsAfter(v.Session, TrickMoveSeconds, () => HeartsAdvance(v));
        }

        // The finished trick slides to the winner's frame, then play continues.
        private void HeartsCollect(TrickView v)
        {
            var g = _heartsRef;
            if (g == null || v.Session != _screenSession) return;
            int winner = g.LastWinner < 0 ? 0 : g.LastWinner;
            var to = v.Frames[winner];
            int pending = 0;
            Action finish = () =>
            {
                if (v.Session != _screenSession) return;
                v.ShowLast = false;
                HeartsRender(v);
                ReversiDotsAfter(v.Session, TrickCollectBuffer, () => HeartsAdvance(v));
            };
            if (!MotionInstant)
            {
                foreach (int card in g.LastTrick)
                {
                    RectTransform view;
                    if (card < 0 || !v.Cards.TryGetValue(card, out view)) continue;
                    pending++;
                    TrickFlyTo(view, to, TrickMoveSeconds, () => { pending--; if (pending == 0) finish(); }, CardKitDiscardCurve);
                }
            }
            if (pending == 0) finish();
        }

        private void HeartsAdvance(TrickView v)
        {
            var g = _heartsRef;
            if (g == null || v.Session != _screenSession) return;
            if (g.Phase == HeartsRefGame.PhasePass) { v.InputOpen = true; return; }
            if (g.Phase == HeartsRefGame.PhasePlay)
            {
                if (g.PassDirection == HeartsRefGame.PassNone && g.TrickNumber == 0 && g.CardsOnTable == 0 && v.NoticeRound != g.Round)
                {
                    v.NoticeRound = g.Round;
                    HeartsNoPassPopup(v);
                    return;
                }
                if (g.Turn == 0)
                {
                    v.InputOpen = true;
                    HeartsRender(v);
                    return;
                }
                v.InputOpen = false;
                int seat = g.Turn, round = g.Round, trick = g.TrickNumber, onTable = g.CardsOnTable;
                ReversiDotsAfter(v.Session, TrickBotSeconds, () =>
                {
                    if (v.Session != _screenSession || g.Phase != HeartsRefGame.PhasePlay || g.Turn != seat || g.Round != round || g.TrickNumber != trick || g.CardsOnTable != onTable) return;
                    int card = g.ChooseCard(seat);
                    if (card >= 0) HeartsPlay(v, seat, card);
                });
                return;
            }
            bool over = g.Phase == HeartsRefGame.PhaseGameOver;
            if (over) HeartsAnalyticsEnd(g);
            HeartsRender(v);
            if (g.MoonShooter >= 0)
            {
                // moonShotDescription toast (moonShotToastDuration 7 s) before the results.
                ShellToast(v.Page, "When all hearts and the queen of spades are taken by one player they win the round!", "win the round", MotionInstant ? .1f : 3f);
                TrickBanner(v.Page, "Hearts.Moon", "Shooting the moon", TrickRefCard.Hearts, new Color32(19, 82, 106, 255), TrickCenterY, 1.6f);
            }
            float wait = g.MoonShooter >= 0 ? 2.2f : .5f;
            ReversiDotsAfter(v.Session, wait, () => { if (v.Session == _screenSession) HeartsScorePopup(v, over ? 2 : 1); });
        }

        // Analytics (observation only): match outcome for "You" as the game
        // itself declares it, with your total penalty points as the score.
        private void HeartsAnalyticsEnd(HeartsRefGame g)
        {
            const string id = "98_HEARTS";
            if (g.UserWon) AnalyticsWin(id, g.Scores[0]); else AnalyticsLoss(id, g.Scores[0]);
        }

        private void HeartsNoPassPopup(TrickView v)
        {
            var g = _heartsRef;
            Action close;
            var layer = TrickOverlay("Hearts.NoPassing", new Color32(24, 31, 19, 242), out close);
            v.ClosePopup = close;
            float cy = ReviewHeight / 2;
            var panel = TrickPanel(layer, "Hearts.NoPassingPanel", HeartsNoPassFill, 560, 700, cy);
            TrickText(panel, Loc.T("No passing this round!"), 40, 90, 480, 200, 54, Color.white).name = "Hearts.NoPassingText";
            TrickText(panel, string.Format(Loc.T("Round {0}"), g.Round), 40, 330, 480, 80, 56, TrickGold);
            Action ok = () => { TrickClosePopup(v); HeartsAdvance(v); };
            TrickButton(panel, "Hearts.NoPassOK", "OK", TrickGreen, TrickGreenLip, 150, 540, 260, 104, ok);
            _back = ok;
            Debug.Log("ReferenceHearts notice=no-passing round=" + g.Round);
        }

        // kind 0 = scores during a round (tap a frame), 1 = round complete, 2 = game finished.
        private void HeartsScorePopup(TrickView v, int kind)
        {
            var g = _heartsRef;
            if (g == null || v.Session != _screenSession) return;
            if (kind == 0 && g.Phase != HeartsRefGame.PhasePlay) return;
            Action close;
            var layer = TrickOverlay("Hearts.Scores", new Color32(24, 31, 19, 242), out close);
            v.ClosePopup = close;
            const float W = 640, H = 1040;
            var panel = TrickPanel(layer, "Hearts.ScoresPanel", HeartsPopupFill, W, H, ReviewHeight / 2);
            var crown = TrickIcon(panel, "BackgroundCrown", HeartsPopupFill, W / 2 - 50, -46, 100, 66); crown.name = "Hearts.Crown";
            TrickDifficultyBadge(panel, g.Difficulty, W / 2, 24);
            string title = kind == 2 ? "Game Finished!" : kind == 1 ? string.Format(Loc.T("Round {0} Complete"), g.Round) : string.Format(Loc.T("Round {0}"), g.Round);
            TrickText(panel, Loc.T(title), 20, 84, W - 40, 90, 60, TrickGold).name = "Hearts.ScoresTitle";
            if (kind == 1) TrickText(panel, Loc.T("When any player's total is 100 or more the game ends"), 40, 178, W - 80, 80, 30, HeartsNote).name = "Hearts.ScoresNote";
            if (kind == 2) TrickText(panel, Loc.T(g.UserWon ? "You win!" : "You lost!"), 40, 178, W - 80, 80, 44, g.UserWon ? Color.white : HeartsNote).name = "Hearts.Result";
            float headerY = 272;
            TrickText(panel, Loc.T("Player"), 120, headerY, 200, 44, 30, Color.white, TextAnchor.MiddleLeft);
            TrickText(panel, Loc.T("Round"), 330, headerY, 130, 44, 30, Color.white);
            TrickText(panel, Loc.T(kind == 0 ? "Previous Total" : "Total"), 450, headerY, 170, 44, 30, Color.white);
            var order = new List<int> { 0, 1, 2, 3 };
            order.Sort(delegate (int a, int b)
            {
                int c = g.Scores[a].CompareTo(g.Scores[b]);
                return c != 0 ? c : a.CompareTo(b);
            });
            for (int r = 0; r < 4; r++)
            {
                int seat = order[r], position = g.Position(seat);
                float y = 330 + r * 106;
                var row = Panel(panel, position == 1 ? HeartsRowFirst : HeartsRowOther); row.name = "Hearts.ScoreRow." + r;
                Place(row, 40, y, W - 80, 92); ReviewPlate(row, position == 1 ? HeartsRowFirst : HeartsRowOther, 30); row.GetComponent<Image>().raycastTarget = false;
                TrickCoin(row, position, 12, 12, 68);
                Color ink = seat == 0 ? HeartsRowUser : HeartsRowInk;
                TrickText(row, seat == 0 ? Loc.T("You") : g.NameOf(seat), 92, 8, 200, 76, 38, ink, TextAnchor.MiddleLeft).name = "Hearts.ScoreName." + r;
                int roundValue = kind == 0 ? g.PointsThisRound(seat) : g.RoundPoints[seat];
                TrickText(row, (roundValue > 0 ? "+" : "") + roundValue, 290, 8, 130, 76, 38, HeartsRowInk).name = "Hearts.ScoreRound." + r;
                int total = kind == 0 ? g.Scores[seat] : g.Scores[seat];
                TrickText(row, total.ToString(), 410, 8, 160, 76, 40, HeartsRowTotal).name = "Hearts.ScoreTotal." + r;
            }
            float by = H - 160;
            if (kind == 0)
            {
                Action ok = () => TrickClosePopup(v);
                TrickButton(panel, "Hearts.ScoresOK", "OK", TrickGreen, TrickGreenLip, W / 2 - 150, by, 300, 110, ok);
                _back = ok;
            }
            else if (kind == 1)
            {
                Action next = () => HeartsNextRound(v);
                TrickButton(panel, "Hearts.NextRound", "Next Round", TrickGreen, TrickGreenLip, 60, by, 380, 110, next);
                TrickButton(panel, "Hearts.RestartGame", "", TrickRed, TrickRedLip, 470, by, 110, 110,
                    () => VersusConfirm("Hearts", "Restart game?", "You will lose all your progress!", () => { HeartsRestart(); AnalyticsRestart("98_HEARTS"); }), "RestartIcon");
                _back = next;
            }
            else
            {
                Action again = () => { HeartsRestart(); AnalyticsNextLevel("98_HEARTS"); };
                TrickButton(panel, "Hearts.RestartGame", "", TrickRed, TrickRedLip, 60, by, 110, 110, again, "RestartIcon");
                TrickButton(panel, "Hearts.NewGame", "Next", TrickGreen, TrickGreenLip, 200, by, 380, 110, again);
                _back = () => { TrickClosePopup(v); BackToLobby("98_HEARTS"); };
                Play(g.UserWon ? Sfx.Win : Sfx.Lose);
                if (g.UserWon && !MotionInstant) CardKitSparkle(layer, 360, ReviewHeight / 2 - 300, TrickGold, 14);
            }
            Debug.Log("ReferenceHearts popup=" + (kind == 2 ? "game" : kind == 1 ? "round" : "scores") + " " + HeartsState());
        }

        private void HeartsNextRound(TrickView v)
        {
            var g = _heartsRef;
            if (g == null || g.Phase != HeartsRefGame.PhaseRoundEnd) return;
            TrickClosePopup(v);
            g.StartNextRound();
            v.Selected.Clear(); v.Received = null; v.ShowLast = false;
            SaveStore.Write(HeartsRefKey, g.Save());
            Play(Sfx.Flip);
            HeartsRender(v);
            HeartsAdvance(v);
        }

        // Test hook: one deterministic user action through the UI path
        // (pass the model's suggested 3 cards, play the lowest legal card,
        // press Next Round / Next on the score popup). Returns false when
        // nothing was waiting for the user.
        private bool HeartsRefAutoStep()
        {
            var g = _heartsRef; var v = _heartsView;
            if (g == null || v == null || v.Session != _screenSession) return false;
            if (g.Phase == HeartsRefGame.PhaseRoundEnd) { HeartsNextRound(v); return true; }
            if (g.Phase == HeartsRefGame.PhaseGameOver) { HeartsRestart(); return true; }
            if (v.ClosePopup != null && g.Phase == HeartsRefGame.PhasePlay) { TrickClosePopup(v); HeartsAdvance(v); return true; }
            if (g.Phase == HeartsRefGame.PhasePass) { v.Selected = g.ChoosePass(0); HeartsSubmitPass(v); return true; }
            if (g.Phase == HeartsRefGame.PhasePlay && g.Turn == 0) { int c = g.AutoUserCard(); if (c < 0) return false; v.InputOpen = true; HeartsPlay(v, 0, c); return true; }
            return false;
        }
    }
}
