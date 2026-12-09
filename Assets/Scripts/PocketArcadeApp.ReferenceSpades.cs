using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PocketArcade
{
    // Spades (134_SPADES) reference screen built from the original prefab
    // (UIReview/apk-ui-analysis-20261126/134_SPADES.md):
    //   table field #262B3E, stroke #874D69, faint spade logo (#0000001F);
    //   top score bar US #FF5F57 | Goal 250 | THEM #00C2F0 with "MEDIUM mode";
    //   "Our Bid" / "Their Bid" team panels (tricks/bid); player tabs with the
    //   name pill and a #415373 tricks/bid bubble, "Bid N" bubbles while
    //   bidding (bot value #00C2F0, "Your Bid" / "Partner Bid" #FD6057);
    //   bid popup (cover #1A131FD5, panel #252A3D, difficulty strip, "Round N"
    //   #A78F8D, "Select your Bid", 14 cream #FEF2E1 buttons nil, 1..13 with
    //   #FD6057 text on #C05357, US / THEM total, "Reach 250 to Win!",
    //   Details, green "Place Bid", Hint power with a count of 3,
    //   "You must choose a bet before proceeding"); "Spades Broken" notice
    //   (1.0 s + 0.75 s); end-of-round popup (Bags x/6, This Round, Total,
    //   crown #FFBF2F on the leader, BAG PENALTY -50 / NIL'S BONUS +50 floats,
    //   Continue); Details popup (Bids, Tricks, Bags, Bid / Nil / Bag Points,
    //   Total Bags, Round / Total Points, OK); end of game "You win!" /
    //   "You lost!" in gold. Timings: first bid 0.5 s, other bids 0.45 s,
    //   1.25 s from the last bid to play, card move 0.4 s.
    // Rules: SpadesRefGame (spades.v2; cards.trick.v1 untouched). Points to
    // win (250 / 500) is the global pref "pref.spades.pointsToWin" set by the
    // settings gear (SetReferenceSpadesPointsToWin).
    // Independently designed: page colour, tab / bubble arrangement, team pill
    // colours, the short US-VS-THEM intro, bot pause and tap-to-play.
    public sealed partial class PocketArcadeApp
    {
        private SpadesRefGame _spadesRef;
        private TrickView _spadesView;
        private const string SpadesRefKey = "spades.v2.134_SPADES";
        private const string SpadesTargetPref = "pref.spades.pointsToWin";

        private static readonly Color SpadesPageColor = new Color32(16, 54, 62, 255);
        private static readonly Color SpadesField = new Color32(21, 68, 78, 255);
        private static readonly Color SpadesStroke = new Color32(150, 128, 70, 255);
        private static readonly Color SpadesUs = new Color32(244, 128, 136, 255);
        private static readonly Color SpadesThem = new Color32(120, 200, 226, 255);
        private static readonly Color SpadesThemPill = new Color32(44, 100, 128, 255);
        private static readonly Color SpadesBubble = new Color32(28, 72, 84, 255);
        private static readonly Color SpadesCream = new Color32(250, 245, 232, 255);
        private static readonly Color SpadesCreamLip = new Color32(224, 214, 190, 255);
        private static readonly Color SpadesBidInk = Grape.C(0xB02A55);
        private static readonly Color SpadesPopupFill = new Color32(16, 46, 54, 255);
        private static readonly Color SpadesRowFill = new Color32(30, 74, 86, 255);
        private static readonly Color SpadesRowLabel = new Color32(172, 204, 210, 255);
        private static readonly Color SpadesGridFill = Grape.C(0xA3315F);

        // For the lead: the settings gear (Points to win 250 / 500) calls this.
        private void SetReferenceSpadesPointsToWin(int points)
        {
            SaveStore.SetInt(SpadesTargetPref, SpadesRefGame.ClampTarget(points));
        }

        private void ShowReferenceSpades()
        {
            int session = ++_screenSession;
            const string id = "134_SPADES";
            int tier = Mathf.Clamp(ReferenceDifficultyFor(id), 0, TrickRefCard.Tiers - 1);
            int target = SpadesRefGame.ClampTarget(SaveStore.GetInt(SpadesTargetPref, 250));
            SpadesRefGame game = null;
            try { var save = SaveStore.Load<SpadesRefSave>(SpadesRefKey); if (save != null) game = SpadesRefGame.FromSave(save); }
            catch (ArgumentException) { game = null; }
            int played = 0, won = 0;
            if (game != null && (game.Difficulty != tier || game.Phase == SpadesRefGame.PhaseGameOver)) { played = game.GamesPlayed; won = game.GamesWon; game = null; }
            if (game == null) { game = new SpadesRefGame(TrickNewSeed(40 + tier), tier, target); game.GamesPlayed = played; game.GamesWon = won; }
            _spadesRef = game;
            SaveStore.Write(SpadesRefKey, game.Save());

            var page = ReviewPage(SpadesPageColor, "Reference.Spades");
            CardKitTable(page, new Color32(34, 100, 112, 235));
            var v = new TrickView(); v.Session = session; v.Page = page; _spadesView = v;
            _back = () => BackToLobby(id);

            float cy = TrickCenterY, top = 318, bottom = Mathf.Min(ReviewHeight - 16, cy + 3.3f * TrickUnit);
            var stroke = Panel(page, SpadesStroke); stroke.name = "Spades.TableStroke"; Place(stroke, 14, top, 692, bottom - top);
            ReviewPlate(stroke, SpadesStroke, 60); stroke.GetComponent<Image>().raycastTarget = false;
            var field = Panel(stroke, SpadesField); field.name = "Spades.Table"; Stretch(field);
            field.offsetMin = new Vector2(10, 10); field.offsetMax = new Vector2(-10, -10);
            ReviewPlate(field, SpadesField, 50); field.GetComponent<Image>().raycastTarget = false;
            GrapeGem(stroke, 60, 10);
            var glow = GrapeImage(field, "Grape.Glow", Art.Glow, new Color(.6f, .85f, .85f, .12f)); Stretch(glow.rectTransform);
            GrapeTrim(field, 44, 18);
            TrickIcon(page, "Cards/Solitaire_Spades_White", new Color(.8f, .9f, .75f, .16f), 360 - 130, cy - 130, 260, 260).name = "Spades.Logo";

            CardKitBackRestart(page, "Spades.Back", "Spades.Restart", () => BackToLobby(id),
                () => VersusConfirm("Spades", "Restart game?", "You will lose all your progress!", () => { SpadesRestart(); AnalyticsRestart(id); }));

            v.Table = TrickLayer(page, "Spades.Layer");
            Debug.Log("ReferenceSpades enter " + SpadesState());
            SpadesRender(v);
            SpadesAdvance(v);
        }

        private string SpadesState()
        {
            var g = _spadesRef; if (g == null) return "none";
            return "tier=" + g.Difficulty + " round=" + g.Round + " phase=" + g.Phase + " dealer=" + g.Dealer + " turn=" + g.Turn
                + " trick=" + g.TrickNumber + " table=" + g.CardsOnTable + " hand=" + g.Hands[0].Count
                + " bids=" + g.Bids[0] + "/" + g.Bids[1] + "/" + g.Bids[2] + "/" + g.Bids[3]
                + " tricks=" + g.TricksTaken[0] + "/" + g.TricksTaken[1] + "/" + g.TricksTaken[2] + "/" + g.TricksTaken[3]
                + " score=" + g.TeamScore[0] + "/" + g.TeamScore[1] + " bags=" + g.TeamBags[0] + "/" + g.TeamBags[1]
                + " target=" + g.Target + " broken=" + (g.SpadesBroken ? 1 : 0) + " hints=" + g.HintsLeft;
        }

        private void SpadesRestart()
        {
            var g = _spadesRef;
            int target = SpadesRefGame.ClampTarget(SaveStore.GetInt(SpadesTargetPref, 250));
            var fresh = new SpadesRefGame(TrickNewSeed(g == null ? 7 : g.Round + 57), g == null ? 0 : g.Difficulty, target);
            if (g != null) { fresh.GamesPlayed = g.GamesPlayed; fresh.GamesWon = g.GamesWon; }
            SaveStore.Write(SpadesRefKey, fresh.Save());
            TrickClosePopup(_spadesView);
            ShowReferenceSpades();
        }

        private Vector2 SpadesTabPos(int seat)
        {
            if (seat == 1) return TrickAt(-1.9f, 0);
            if (seat == 2) return TrickAt(0, 2.55f);
            if (seat == 3) return TrickAt(1.9f, 0);
            return TrickAt(0, -2.55f);
        }

        private string SpadesBidText(int bid) { return bid < 0 ? "-" : bid == 0 ? Loc.T("nil") : bid.ToString(); }

        private void SpadesRender(TrickView v)
        {
            var g = _spadesRef;
            if (v == null || g == null || v.Session != _screenSession || v.Table == null) return;
            for (int i = v.Table.childCount - 1; i >= 0; i--) { var c = v.Table.GetChild(i); c.gameObject.SetActive(false); Destroy(c.gameObject); }
            v.Cards.Clear();

            SpadesScoreBar(v);
            for (int team = 0; team < 2; team++) SpadesTeamPanel(v, team);
            for (int seat = 1; seat < 4; seat++) TrickOpponentHand(v.Table, "Spades", seat, g.Hands[seat].Count, 2.65f);
            for (int seat = 0; seat < 4; seat++) SpadesTab(v, seat);

            var trick = v.ShowLast ? g.LastTrick : g.Trick;
            int leader = v.ShowLast ? g.LastLeader : g.Leader;
            for (int k = 0; k < 4; k++)
            {
                int seat = ((leader < 0 ? 0 : leader) + k) % 4, card = trick[seat];
                if (card < 0) continue;
                var view = TrickCardAt(v.Table, card, true, TrickSlot(seat), TrickTableCardW);
                view.name = "Spades.Trick." + seat; view.GetComponent<Image>().raycastTarget = false;
                v.Cards[card] = view;
            }

            var hand = g.Hands[0];
            var spots = TrickFan(hand.Count, TrickHandCardW);
            bool myTurn = g.Phase == SpadesRefGame.PhasePlay && g.Turn == 0 && v.InputOpen;
            for (int i = 0; i < hand.Count; i++)
            {
                int card = hand[i];
                var view = TrickCardAt(v.Table, card, true, spots[i], TrickHandCardW);
                CardKitButton(view, "Spades.Hand." + i, () => SpadesTapCard(v, card));
                if (myTurn && !g.IsLegal(0, card)) CardKitDim(view, .62f);
                v.Cards[card] = view;
            }
            // A fresh round's 13 cards are dealt in before the first bid (SpadesFxSettings deal timings) [D].
            if (g.Phase == SpadesRefGame.PhaseBid && hand.Count == 13 && g.Bids[0] < 0 && g.Bids[1] < 0 && g.Bids[2] < 0 && g.Bids[3] < 0)
                TrickDealIn(v, "Spades", hand, g.Round);
            Debug.Log("ReferenceSpades " + SpadesState() + " input=" + (v.InputOpen ? 1 : 0));
        }

        private void SpadesScoreBar(TrickView v)
        {
            var g = _spadesRef;
            var bar = PaperGameStatPlate(v.Table, 150, 128, 420, 88); bar.name = "Spades.ScoreBar";
            var modePill = Panel(v.Table, PaperAccent); modePill.name = "Spades.ModePill"; Place(modePill, 270, 110, 180, 30);
            ReviewPlate(modePill, PaperAccent, 15); modePill.GetComponent<Image>().raycastTarget = false;
            TrickText(modePill, Loc.T(TrickTierWords[g.Difficulty] + " mode"), 6, 0, 168, 30, 20, PaperOnAccent).name = "Spades.Mode";
            Color usInk = ReferenceDarkMode ? SpadesUs : (Color)new Color32(168, 38, 66, 255), themInk = ReferenceDarkMode ? SpadesThem : (Color)new Color32(30, 96, 128, 255);
            TrickText(bar, Loc.T("US"), 8, 12, 140, 24, 20, PaperText2);
            TrickText(bar, g.TeamScore[0].ToString(), 8, 32, 140, 54, 44, usInk).name = "Spades.ScoreUs";
            TrickText(bar, Loc.T("THEM"), 272, 12, 140, 24, 20, PaperText2);
            TrickText(bar, g.TeamScore[1].ToString(), 272, 32, 140, 54, 44, themInk).name = "Spades.ScoreThem";
            TrickText(bar, Loc.T("Goal"), 150, 12, 120, 24, 20, PaperText2).name = "Spades.GoalTitle";
            TrickText(bar, g.Target.ToString(), 150, 34, 120, 44, 34, PaperText).name = "Spades.Goal";
        }

        private void SpadesTeamPanel(TrickView v, int team)
        {
            var g = _spadesRef;
            float x = team == 0 ? 30 : 470;
            Color tint = team == 0 ? SpadesUs : SpadesThem;
            var panel = Panel(v.Table, new Color32(12, 36, 42, 200)); panel.name = team == 0 ? "Spades.OurBid" : "Spades.TheirBid";
            Place(panel, x, 228, 220, 76); ReviewPlate(panel, new Color32(12, 36, 42, 200), 20); panel.GetComponent<Image>().raycastTarget = false;
            GrapeGem(panel, 20, 7);
            TrickText(panel, Loc.T(team == 0 ? "Our Bid" : "Their Bid"), 0, 4, 220, 28, 22, Color.white);
            int bid = g.TeamBid(team), tricks = g.TeamTricks(team);
            bool made = g.Phase != SpadesRefGame.PhaseBid && bid > 0 && tricks >= bid;
            TrickText(panel, tricks + "/" + bid + (made ? "  ✓" : ""), 0, 32, 220, 40, 34, made ? new Color32(118, 202, 62, 255) : Color.white).name = team == 0 ? "Spades.OurBidValue" : "Spades.TheirBidValue";
        }

        private void SpadesTab(TrickView v, int seat)
        {
            var g = _spadesRef;
            var pos = SpadesTabPos(seat); v.Frames[seat] = pos;
            bool us = SpadesRefGame.Team(seat) == 0;
            bool active = (g.Phase == SpadesRefGame.PhasePlay || g.Phase == SpadesRefGame.PhaseBid) && g.Turn == seat;
            float w = 150, h = 50;
            Color pill = us ? (Color)new Color32(150, 40, 74, 255) : SpadesThemPill;
            var name = Panel(v.Table, pill); name.name = "Spades.Tab." + seat; Place(name, pos.x - w / 2, pos.y - h, w, h);
            ReviewPlate(name, pill, h / 2); name.GetComponent<Image>().raycastTarget = false;
            GrapeGem(name, h / 2, 5);
            if (active)
            {
                var glow = Panel(name, TrickGold); glow.GetComponent<Image>().raycastTarget = false; Stretch(glow); glow.SetAsFirstSibling();
                glow.offsetMin = new Vector2(-5, -5); glow.offsetMax = new Vector2(5, 5); ReviewPlate(glow, TrickGold, h / 2 + 5);
            }
            string label = seat == 0 ? Loc.T("YOU") : g.NameOf(seat);
            TrickText(name, label, 8, 0, w - 16, h, 28, Color.white).name = "Spades.Name." + seat;
            int bid = g.Bids[seat];
            if (g.Phase == SpadesRefGame.PhaseBid)
            {
                if (bid < 0) return;
                // "Bid N" bubble (BidStart_*): cream, title, value blue (them) / red (us).
                var bubble = Panel(v.Table, SpadesCream); bubble.name = "Spades.BidBubble." + seat;
                Place(bubble, pos.x - 60, pos.y + 4, 120, 64); ReviewPlate(bubble, SpadesCream, 18); bubble.GetComponent<Image>().raycastTarget = false;
                string title = seat == 0 ? "Your Bid" : seat == 2 ? "Partner Bid" : "Bid";
                TrickText(bubble, Loc.T(title), 4, 2, 112, 22, 18, Grape.DayMuted);
                TrickText(bubble, SpadesBidText(bid), 4, 22, 112, 40, 34, us ? SpadesBidInk : SpadesThemPill).name = "Spades.BidValue." + seat;
                if (!MotionInstant) UiMotion.Pop(bubble, 0, .2f);
                return;
            }
            var value = Panel(v.Table, SpadesBubble); value.name = "Spades.TricksBubble." + seat;
            Place(value, pos.x - 52, pos.y + 4, 104, 44); ReviewPlate(value, SpadesBubble, 22); value.GetComponent<Image>().raycastTarget = false;
            TrickText(value, g.TricksTaken[seat] + "/" + SpadesBidText(bid), 4, 0, 96, 44, 30, Color.white).name = "Spades.Tricks." + seat;
        }

        private void SpadesTapCard(TrickView v, int card)
        {
            var g = _spadesRef;
            if (g == null || v.Session != _screenSession) return;
            if (g.Phase != SpadesRefGame.PhasePlay || g.Turn != 0 || !v.InputOpen) return;
            if (!g.IsLegal(0, card))
            {
                Play(Sfx.Bad);
                RectTransform view;
                if (!MotionInstant && v.Cards.TryGetValue(card, out view)) UiMotion.Shake(view);
                return;
            }
            SpadesPlay(v, 0, card);
        }

        private void SpadesPlay(TrickView v, int seat, int card)
        {
            var g = _spadesRef;
            if (g == null || v.Session != _screenSession) return;
            Vector2 from;
            RectTransform source;
            if (v.Cards.TryGetValue(card, out source) && source != null) from = TrickCentreOf(source);
            else from = TrickHandAnchor(seat, 2.65f);
            if (!g.Play(seat, card)) return;
            bool broke = g.JustBroke, trickDone = g.CardsOnTable == 0;
            v.InputOpen = false; v.ShowLast = trickDone;
            SaveStore.Write(SpadesRefKey, g.Save());
            Play(Sfx.Place);
            SpadesRender(v);
            RectTransform moved;
            if (!MotionInstant && v.Cards.TryGetValue(card, out moved))
            {
                var target = TrickCentreOf(moved);
                var s = moved.sizeDelta; CardKitMoveTo(moved, new Vector2(from.x - s.x / 2, from.y - s.y / 2));
                TrickFlyTo(moved, target, TrickMoveSeconds, null);
            }
            Debug.Log("ReferenceSpades play seat=" + seat + " card=" + TrickRefCard.Label(card) + (trickDone ? " winner=" + g.LastWinner : ""));
            float extra = 0;
            if (broke)
            {
                // spadesBrokenShowPopupDuration 1.0 s, then 0.75 s before play resumes.
                extra = TrickBrokenSeconds + .75f;
                ReversiDotsAfter(v.Session, TrickMoveSeconds, () => { if (v.Session == _screenSession) TrickBanner(v.Page, "Spades.Broken", "Spades Broken", TrickRefCard.Spades, new Color32(0, 47, 111, 255), TrickCenterY, TrickBrokenSeconds); });
            }
            if (trickDone) ReversiDotsAfter(v.Session, TrickMoveSeconds + Mathf.Max(TrickDiscardDelay, extra), () => SpadesCollect(v));
            else ReversiDotsAfter(v.Session, TrickMoveSeconds + extra, () => SpadesAdvance(v));
        }

        private void SpadesCollect(TrickView v)
        {
            var g = _spadesRef;
            if (g == null || v.Session != _screenSession) return;
            var to = v.Frames[g.LastWinner < 0 ? 0 : g.LastWinner];
            int pending = 0;
            Action finish = () =>
            {
                if (v.Session != _screenSession) return;
                v.ShowLast = false;
                SpadesRender(v);
                ReversiDotsAfter(v.Session, TrickCollectBuffer, () => SpadesAdvance(v));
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

        private void SpadesAdvance(TrickView v)
        {
            var g = _spadesRef;
            if (g == null || v.Session != _screenSession) return;
            if (g.Phase == SpadesRefGame.PhaseBid)
            {
                bool firstBid = true;
                for (int s = 0; s < 4; s++) if (g.Bids[s] >= 0) firstBid = false;
                if (firstBid && g.Round == 1 && v.IntroRound != g.Round && !MotionInstant)
                {
                    v.IntroRound = g.Round;
                    SpadesIntro(v);
                    return;
                }
                v.IntroRound = g.Round;
                if (g.Turn == 0) { SpadesBidPopup(v); return; }
                int seat = g.Turn, round = g.Round;
                // firstBetDelay 0.5 / otherBetsDelay 0.45 [D]; the first bid also waits for the deal.
                float bidWait = firstBid ? Mathf.Max(.5f, v.DealEnd - Time.unscaledTime + .1f) : .45f;
                ReversiDotsAfter(v.Session, bidWait, () =>
                {
                    if (v.Session != _screenSession || g.Phase != SpadesRefGame.PhaseBid || g.Turn != seat || g.Round != round) return;
                    int bid = g.BotBidStep();
                    SaveStore.Write(SpadesRefKey, g.Save());
                    Play(Sfx.Pop);
                    Debug.Log("ReferenceSpades bid seat=" + seat + " bid=" + bid);
                    SpadesRender(v);
                    SpadesAdvance(v);
                });
                return;
            }
            if (g.Phase == SpadesRefGame.PhasePlay)
            {
                if (g.TrickNumber == 0 && g.CardsOnTable == 0 && v.NoticeRound != g.Round)
                {
                    // delayBetweenLastBetAndPlaysStart 1.25 s.
                    v.NoticeRound = g.Round;
                    SpadesRender(v);
                    ReversiDotsAfter(v.Session, 1.25f, () => SpadesAdvance(v));
                    return;
                }
                if (g.Turn == 0) { v.InputOpen = true; SpadesRender(v); return; }
                v.InputOpen = false;
                int seat = g.Turn, round = g.Round, trick = g.TrickNumber, onTable = g.CardsOnTable;
                ReversiDotsAfter(v.Session, TrickBotSeconds, () =>
                {
                    if (v.Session != _screenSession || g.Phase != SpadesRefGame.PhasePlay || g.Turn != seat || g.Round != round || g.TrickNumber != trick || g.CardsOnTable != onTable) return;
                    int card = g.ChooseCard(seat);
                    if (card >= 0) SpadesPlay(v, seat, card);
                });
                return;
            }
            SpadesRender(v);
            bool over = g.Phase == SpadesRefGame.PhaseGameOver;
            if (over) { if (g.UserWon) AnalyticsWin("134_SPADES", g.TeamScore[0]); else AnalyticsLoss("134_SPADES", g.TeamScore[0]); }
            ReversiDotsAfter(v.Session, .5f, () => { if (v.Session == _screenSession) SpadesRoundPopup(v, over); });
        }

        // Short US / VS / THEM intro at the start of a game (IntroStaticElements:
        // US #FF5F57 @ 25 %, THEM #00C2F0 @ 25 %, white "VS"; globalStartDelay 2 s).
        private void SpadesIntro(TrickView v)
        {
            var g = _spadesRef;
            var holder = new GameObject("Spades.Intro", typeof(RectTransform), typeof(CanvasGroup)).GetComponent<RectTransform>();
            holder.SetParent(v.Page, false); Place(holder, 0, 0, 720, ReviewHeight); holder.SetAsLastSibling();
            // The intro is decorative: it must not swallow taps (Back / Restart stay usable).
            var cover = Panel(holder, new Color(.1f, .07f, .12f, .7f)); Stretch(cover); cover.GetComponent<Image>().raycastTarget = false;
            holder.GetComponent<CanvasGroup>().blocksRaycasts = false;
            float cy = TrickCenterY;
            for (int team = 0; team < 2; team++)
            {
                Color tint = team == 0 ? SpadesUs : SpadesThem;
                float y = team == 0 ? cy + 40 : cy - 250;
                var box = Panel(holder, new Color(tint.r, tint.g, tint.b, .25f)); Place(box, 197, y, 326, 210); ReviewPlate(box, new Color(tint.r, tint.g, tint.b, .25f), 40);
                box.GetComponent<Image>().raycastTarget = false;
                TrickText(box, Loc.T(team == 0 ? "US" : "THEM"), 0, 10, 326, 60, 50, tint);
                string names = team == 0 ? Loc.T("You") + "  +  " + g.NameOf(2) : g.NameOf(1) + "  +  " + g.NameOf(3);
                TrickText(box, names, 10, 90, 306, 80, 36, Color.white);
                // ScoresAndBetsController: moveStartPlayerDelay 0.5, movePlayerDuration 0.5 [D].
                if (!MotionInstant) UiMotion.Slide(box, new Vector2(team == 0 ? 260 : -260, 0), .5f, .5f);
            }
            TrickText(holder, "VS", 260, cy - 40, 200, 80, 66, Color.white).name = "Spades.IntroVS";
            Debug.Log("ReferenceSpades intro");
            int session = v.Session;
            // globalEndDelay 1.5 s after the panels arrive, then bgFadeDuration 0.5 s [D].
            StartCoroutine(ShellFadeAway(holder.GetComponent<CanvasGroup>(), 2.5f, .5f));
            ReversiDotsAfter(session, 3.0f, () => SpadesAdvance(v));
        }

        private void SpadesBidPopup(TrickView v)
        {
            var g = _spadesRef;
            if (g == null || v.Session != _screenSession || g.Phase != SpadesRefGame.PhaseBid || g.Turn != 0) return;
            Action close;
            var layer = TrickOverlay("Spades.BidPopup", new Color32(26, 19, 31, 213), out close, true);
            v.ClosePopup = close; v.SelectedBid = -1;
            const float W = 620, H = 1150;
            var panel = TrickPanel(layer, "Spades.BidPanel", SpadesPopupFill, W, H, ReviewHeight / 2);
            TrickIcon(panel, "Cards/Solitaire_Spades_White", SpadesPopupFill, W / 2 - 40, -44, 80, 80).name = "Spades.Badge";
            TrickDifficultyBadge(panel, g.Difficulty, W / 2, 28);
            TrickText(panel, string.Format(Loc.T("Round {0}"), g.Round), 20, 80, W - 40, 80, 64, SpadesRowLabel).name = "Spades.BidTitle";
            var line = Panel(panel, SpadesRowFill); line.GetComponent<Image>().raycastTarget = false; Place(line, W / 2 - 86, 166, 172, 9); ReviewPlate(line, SpadesRowFill, 4);
            TrickText(panel, Loc.T("Select your Bid"), 20, 180, W - 40, 56, 40, Color.white);
            int partner = g.Bids[2];
            if (partner >= 0)
            {
                var bubble = Panel(panel, SpadesCream); bubble.name = "Spades.PartnerBid"; Place(bubble, W / 2 - 90, 238, 180, 62);
                ReviewPlate(bubble, SpadesCream, 18); bubble.GetComponent<Image>().raycastTarget = false;
                TrickText(bubble, Loc.T("Partner Bid"), 4, 2, 172, 22, 18, Grape.DayMuted);
                TrickText(bubble, SpadesBidText(partner), 4, 22, 172, 38, 32, SpadesBidInk);
            }
            var grid = Panel(panel, SpadesGridFill); grid.name = "Spades.BidGrid"; Place(grid, 40, 310, W - 80, 456);
            ReviewPlate(grid, SpadesGridFill, 30); grid.GetComponent<Image>().raycastTarget = false;
            var faces = new Image[14]; var labels = new Text[14];
            Action repaint = () =>
            {
                for (int b = 0; b < 14; b++)
                {
                    if (faces[b] == null) continue;
                    bool on = b == v.SelectedBid;
                    faces[b].color = on ? SpadesBidInk : SpadesCream;
                    labels[b].color = on ? Color.white : SpadesBidInk;
                }
            };
            float cw = 120, ch = 96, gx = (W - 80 - 4 * cw) / 5f, gy = (456 - 4 * ch) / 5f;
            for (int b = 0; b < 14; b++)
            {
                int bid = b, col = b % 4, row = b / 4;
                float x = gx + col * (cw + gx), y = gy + row * (ch + gy);
                var lip = Panel(grid, SpadesCreamLip); lip.GetComponent<Image>().raycastTarget = false; Place(lip, x, y + 6, cw, ch - 6); ReviewPlate(lip, SpadesCreamLip, 22);
                var button = ReviewButton(grid, "Spades.Bid." + b, "", SpadesCream, () => { v.SelectedBid = bid; Play(Sfx.Tap); repaint(); }, x, y, cw, ch - 6);
                ReviewPlate(button.GetComponent<RectTransform>(), SpadesCream, 22);
                faces[b] = button.image;
                labels[b] = TrickText(button.transform, b == 0 ? Loc.T("nil") : b.ToString(), 0, 0, cw, ch - 6, 52, SpadesBidInk);
            }
            // Score summary (MainPanel): US / THEM header, Total, footer.
            float ty = 790;
            var header = Panel(panel, SpadesRowFill); header.GetComponent<Image>().raycastTarget = false; Place(header, 40, ty, W - 80, 56); ReviewPlate(header, SpadesRowFill, 18);
            TrickText(header, Loc.T("US"), 230, 0, 140, 56, 32, SpadesUs);
            TrickText(header, Loc.T("THEM"), 380, 0, 140, 56, 32, SpadesThem);
            var totals = Panel(panel, SpadesRowFill); totals.GetComponent<Image>().raycastTarget = false; Place(totals, 40, ty + 64, W - 80, 56); ReviewPlate(totals, SpadesRowFill, 18);
            TrickText(totals, Loc.T("Total"), 20, 0, 200, 56, 30, SpadesRowLabel, TextAnchor.MiddleLeft);
            TrickText(totals, g.TeamScore[0].ToString(), 230, 0, 140, 56, 32, Color.white).name = "Spades.BidTotalUs";
            TrickText(totals, g.TeamScore[1].ToString(), 380, 0, 140, 56, 32, Color.white).name = "Spades.BidTotalThem";
            TrickText(panel, string.Format(Loc.T("Reach {0} to Win!"), g.Target), 20, ty + 126, W - 40, 40, 26, Color.white).name = "Spades.Footer";
            var details = ReviewButton(panel, "Spades.Details", "", new Color(1, 1, 1, 0), () => SpadesDetailsPopup(v), W / 2 - 90, ty + 168, 180, 44);
            TrickText(details.transform, Loc.T("Details"), 0, 0, 180, 44, 26, SpadesRowLabel);
            var place = TrickButton(panel, "Spades.PlaceBid", "Place Bid", TrickGreen, TrickGreenLip, 60, H - 136, 340, 106, () =>
            {
                if (v.SelectedBid < 0) { ShellToast(v.Page, "You must choose a bet before proceeding", "bet", 1.4f); Play(Sfx.Bad); return; }
                SpadesPlaceBid(v, v.SelectedBid);
            });
            place.name = "Spades.PlaceBid";
            ShellPowerButton hint = null;
            hint = CardKitTool(panel, "Spades.Hint", "Hint", null, W - 120, H - 84, 100, () =>
            {
                if (!g.UseHint()) { Play(Sfx.Bad); return; }
                AnalyticsHint("134_SPADES");
                v.SelectedBid = g.SuggestBid(0);
                SaveStore.Write(SpadesRefKey, g.Save());
                Play(Sfx.Good); repaint();
                if (hint != null) { if (hint.BadgeText != null) hint.BadgeText.text = g.HintsLeft.ToString(); CardKitToolState(hint, g.HintsLeft > 0); }
                Debug.Log("ReferenceSpades hint bid=" + v.SelectedBid + " left=" + g.HintsLeft);
            }, ShellBadge.Count, g.HintsLeft);
            CardKitToolState(hint, g.HintsLeft > 0);
            _back = () => { TrickClosePopup(v); BackToLobby("134_SPADES"); };
            Debug.Log("ReferenceSpades popup=bid partner=" + partner + " " + SpadesState());
        }

        private void SpadesPlaceBid(TrickView v, int bid)
        {
            var g = _spadesRef;
            if (g == null || g.Phase != SpadesRefGame.PhaseBid || g.Turn != 0) return;
            if (!g.PlaceBid(0, bid)) return;
            TrickClosePopup(v);
            _back = () => BackToLobby("134_SPADES");
            SaveStore.Write(SpadesRefKey, g.Save());
            Play(Sfx.Pop);
            Debug.Log("ReferenceSpades bid seat=0 bid=" + bid);
            SpadesRender(v);
            SpadesAdvance(v);
        }

        private Text SpadesRow(Transform panel, string name, string label, string us, string them, float y, float width)
        {
            var row = Panel(panel, SpadesRowFill); row.name = name; row.GetComponent<Image>().raycastTarget = false;
            Place(row, 40, y, width - 80, 62); ReviewPlate(row, SpadesRowFill, 18);
            TrickText(row, Loc.T(label), 20, 0, 230, 62, 30, SpadesRowLabel, TextAnchor.MiddleLeft);
            TrickText(row, us, 240, 0, 140, 62, 34, Color.white).name = name + ".Us";
            return TrickText(row, them, 390, 0, 140, 62, 34, Color.white);
        }

        private static string Signed(int value) { return value > 0 ? "+" + value : value.ToString(); }

        private void SpadesRoundPopup(TrickView v, bool gameOver)
        {
            var g = _spadesRef;
            if (g == null || v.Session != _screenSession) return;
            Action close;
            var layer = TrickOverlay("Spades.RoundPopup", new Color32(26, 19, 31, 213), out close);
            v.ClosePopup = close;
            const float W = 620, H = 900;
            var panel = TrickPanel(layer, "Spades.RoundPanel", SpadesPopupFill, W, H, ReviewHeight / 2);
            TrickIcon(panel, "Cards/Solitaire_Spades_White", SpadesPopupFill, W / 2 - 40, -44, 80, 80);
            TrickDifficultyBadge(panel, g.Difficulty, W / 2, 28);
            TrickText(panel, string.Format(Loc.T("Round {0}"), g.Round), 20, 80, W - 40, 80, 64, SpadesRowLabel).name = "Spades.RoundTitle";
            float y = 190;
            var header = Panel(panel, SpadesRowFill); header.name = "Spades.RoundHeader"; header.GetComponent<Image>().raycastTarget = false;
            Place(header, 40, y, W - 80, 62); ReviewPlate(header, SpadesRowFill, 18);
            TrickText(header, Loc.T("US"), 240, 0, 140, 62, 34, SpadesUs);
            TrickText(header, Loc.T("THEM"), 390, 0, 140, 62, 34, SpadesThem);
            if (g.TeamScore[0] != g.TeamScore[1])
            {
                var crown = TrickIcon(header, "BackgroundCrown", TrickGold, g.TeamScore[0] > g.TeamScore[1] ? 285 : 435, -30, 50, 33);
                crown.name = "Spades.Crown";
            }
            SpadesRow(panel, "Spades.RowBags", "Bags", g.TeamBags[0] + "/" + SpadesRefGame.BagsPerPenalty, g.TeamBags[1] + "/" + SpadesRefGame.BagsPerPenalty, y + 74, W);
            SpadesRow(panel, "Spades.RowRound", "This Round", Signed(g.RoundPoints[0]), Signed(g.RoundPoints[1]), y + 148, W);
            SpadesRow(panel, "Spades.RowTotal", "Total", g.TeamScore[0].ToString(), g.TeamScore[1].ToString(), y + 222, W);
            if (gameOver)
            {
                var result = TrickText(panel, Loc.T(g.UserWon ? "You win!" : "You lost!"), 20, y + 300, W - 40, 100, 62, TrickGold);
                result.name = "Spades.Result";
                if (!MotionInstant) UiMotion.Pop(result.rectTransform, .2f, .3f);
                Play(g.UserWon ? Sfx.Win : Sfx.Lose);
                if (g.UserWon && !MotionInstant) CardKitSparkle(layer, 360, ReviewHeight / 2 - 120, TrickGold, 14);
            }
            else TrickText(panel, string.Format(Loc.T("Reach {0} to Win!"), g.Target), 20, y + 300, W - 40, 50, 28, Color.white).name = "Spades.Footer";
            var details = ReviewButton(panel, "Spades.Details", "", new Color(1, 1, 1, 0), () => SpadesDetailsPopup(v), W / 2 - 90, y + 410, 180, 50);
            TrickText(details.transform, Loc.T("Details"), 0, 0, 180, 50, 28, SpadesRowLabel);
            // Floating penalties / bonuses (tutorial labels BAG PENALTY -50, NIL'S BONUS +50).
            float baseY = ReviewHeight / 2 - H / 2 + y + 74;
            for (int t = 0; t < 2; t++)
            {
                float fx = 360 - W / 2 + (t == 0 ? 310 : 460);
                if (g.RoundBagPoints[t] < 0) TrickFloat(layer, Loc.T("BAG PENALTY") + "\n" + g.RoundBagPoints[t], SpadesUs, fx, baseY);
                if (g.RoundNilPoints[t] > 0) TrickFloat(layer, Loc.T("NIL'S BONUS") + "\n+" + g.RoundNilPoints[t], new Color32(118, 202, 62, 255), fx, baseY + 80);
                if (g.RoundNilPoints[t] < 0) TrickFloat(layer, Loc.T("Nil") + " " + g.RoundNilPoints[t], SpadesUs, fx, baseY + 80);
            }
            if (gameOver)
            {
                TrickButton(panel, "Spades.RestartGame", "", TrickRed, TrickRedLip, 60, H - 140, 110, 110, () => { SpadesRestart(); AnalyticsNextLevel("134_SPADES"); }, "RestartIcon");
                TrickButton(panel, "Spades.NewGame", "Continue", TrickGreen, TrickGreenLip, 200, H - 140, 360, 110, () => { SpadesRestart(); AnalyticsNextLevel("134_SPADES"); });
                _back = () => { TrickClosePopup(v); BackToLobby("134_SPADES"); };
            }
            else
            {
                Action next = () => SpadesNextRound(v);
                TrickButton(panel, "Spades.Continue", "Continue", TrickGreen, TrickGreenLip, W / 2 - 180, H - 140, 360, 110, next);
                _back = next;
            }
            Debug.Log("ReferenceSpades popup=" + (gameOver ? "game" : "round") + " roundPoints=" + g.RoundPoints[0] + "/" + g.RoundPoints[1] + " " + SpadesState());
        }

        private void SpadesDetailsPopup(TrickView v)
        {
            var g = _spadesRef;
            if (g == null) return;
            Action close;
            var layer = TrickOverlay("Spades.DetailsPopup", new Color32(26, 19, 31, 213), out close);
            const float W = 620, H = 1060;
            var panel = TrickPanel(layer, "Spades.DetailsPanel", SpadesPopupFill, W, H, ReviewHeight / 2);
            TrickDifficultyBadge(panel, g.Difficulty, W / 2, 28);
            bool finished = g.Phase == SpadesRefGame.PhaseRoundEnd || g.Phase == SpadesRefGame.PhaseGameOver;
            int shownRound = finished ? g.Round : g.Round - 1;
            TrickText(panel, shownRound >= 1 ? string.Format(Loc.T("Round {0} Details"), shownRound) : Loc.T("Details"), 20, 80, W - 40, 70, 52, SpadesRowLabel);
            float y = 170;
            var header = Panel(panel, SpadesRowFill); header.GetComponent<Image>().raycastTarget = false; Place(header, 40, y, W - 80, 62); ReviewPlate(header, SpadesRowFill, 18);
            TrickText(header, Loc.T("US"), 240, 0, 140, 62, 34, SpadesUs);
            TrickText(header, Loc.T("THEM"), 390, 0, 140, 62, 34, SpadesThem);
            bool any = shownRound >= 1;
            Func<int[], int, string> val = (a, t) => any ? a[t].ToString() : "-";
            Func<int[], int, string> sig = (a, t) => any ? Signed(a[t]) : "-";
            string[] labels = { "Bids", "Tricks", "Bags", "Bid Points", "Nil Points", "Bag Points", "Total Bags", "Round Points", "Total Points" };
            for (int i = 0; i < labels.Length; i++)
            {
                string us, them;
                switch (i)
                {
                    case 0: us = val(g.RoundBid, 0); them = val(g.RoundBid, 1); break;
                    case 1: us = val(g.RoundTricks, 0); them = val(g.RoundTricks, 1); break;
                    case 2: us = val(g.RoundBags, 0); them = val(g.RoundBags, 1); break;
                    case 3: us = sig(g.RoundBidPoints, 0); them = sig(g.RoundBidPoints, 1); break;
                    case 4: us = sig(g.RoundNilPoints, 0); them = sig(g.RoundNilPoints, 1); break;
                    case 5: us = sig(g.RoundBagPoints, 0); them = sig(g.RoundBagPoints, 1); break;
                    case 6: us = g.TeamBags[0] + "/" + SpadesRefGame.BagsPerPenalty; them = g.TeamBags[1] + "/" + SpadesRefGame.BagsPerPenalty; break;
                    case 7: us = sig(g.RoundPoints, 0); them = sig(g.RoundPoints, 1); break;
                    default: us = g.TeamScore[0].ToString(); them = g.TeamScore[1].ToString(); break;
                }
                SpadesRow(panel, "Spades.Detail." + i, labels[i], us, them, y + 70 + i * 70, W);
            }
            var previousBack = _back;
            Action ok = () => { close(); _back = previousBack; };
            TrickButton(panel, "Spades.DetailsOK", "OK", TrickGreen, TrickGreenLip, W / 2 - 150, H - 136, 300, 106, ok);
            _back = ok;
            Debug.Log("ReferenceSpades popup=details round=" + shownRound);
        }

        private void SpadesNextRound(TrickView v)
        {
            var g = _spadesRef;
            if (g == null || g.Phase != SpadesRefGame.PhaseRoundEnd) return;
            TrickClosePopup(v);
            _back = () => BackToLobby("134_SPADES");
            g.StartNextRound();
            v.ShowLast = false; v.SelectedBid = -1;
            SaveStore.Write(SpadesRefKey, g.Save());
            Play(Sfx.Flip);
            SpadesRender(v);
            SpadesAdvance(v);
        }

        // Test hook: one deterministic user action through the UI path (place
        // the Hint bid, play the lowest legal card, Continue after a round, a
        // new game after the end). Returns false when nothing waits for the user.
        private bool SpadesRefAutoStep()
        {
            var g = _spadesRef; var v = _spadesView;
            if (g == null || v == null || v.Session != _screenSession) return false;
            if (g.Phase == SpadesRefGame.PhaseRoundEnd) { SpadesNextRound(v); return true; }
            if (g.Phase == SpadesRefGame.PhaseGameOver) { SpadesRestart(); return true; }
            if (g.Phase == SpadesRefGame.PhaseBid && g.Turn == 0) { SpadesPlaceBid(v, g.SuggestBid(0)); return true; }
            if (g.Phase == SpadesRefGame.PhasePlay && g.Turn == 0) { int c = g.AutoUserCard(); if (c < 0) return false; v.InputOpen = true; SpadesPlay(v, 0, c); return true; }
            return false;
        }
    }
}
