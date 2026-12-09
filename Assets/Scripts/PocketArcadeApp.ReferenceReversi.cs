using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace PocketArcade
{
    // Reversi presentation following the user's recording
    // Screen_Recording_20261124_152114 (129.4-143.8 s, MEDIUM vs Bot;
    // UIReview/specs-20261124/117_REVERSI.md) and the APK sheet
    // (UIReview/apk-ui-analysis-20261124/117_REVERSI.md).
    // Observed: the bot plays black and moves first, the player is white;
    // slate neutral page, then blue (bot) / coral (player) pages; bright green
    // board in a thick black frame with four star points; full-cell hint
    // squares; 0.13 s pop-in, coin flips 0.2 s after the pop, all together.
    // Inferred / independently designed: game end (APK texts "You win!",
    // "You lost!", "Draw", "RED WINS!", "BLUE WINS!"), pass notice, Restart
    // confirmation, friend-mode labels. Rules and AI are the existing
    // ReversiBoard (independent, not recovered code). Discs are drawn here;
    // the inner ring uses the original Ring sprite when bundled.
    public sealed partial class PocketArcadeApp
    {
        private static readonly Color ReversiNeutral = new Color32(18, 66, 63, 255);
        private static readonly Color ReversiTurnBot = new Color32(97, 172, 212, 255);
        private static readonly Color ReversiTurnPlayer = new Color32(244, 151, 120, 255);
        private static readonly Color ReversiCellGreen = new Color32(48, 124, 92, 255);
        private static readonly Color ReversiHintGreen = new Color32(176, 212, 196, 255);
        private static readonly Color ReversiGridSlate = new Color32(26, 78, 58, 255);
        // New save track (the v1 board had the player on black). Scoped per
        // difficulty by SaveStore because it starts with "duel.Reversi.".
        private const string ReversiSaveKey = "duel.Reversi.v2";
        private const int ReversiBotSide = 1;   // black, moves first
        private const int ReversiYouSide = 2;   // white

        // For the lead: PLAY VS. BOT / PLAY VS. FRIEND on the setup screen.
        // The mode is read from the same lobby save the current setup writes.
        private void SetReferenceReversiMode(bool vsBot)
        {
            var lobby = SaveStore.Load<DuelSave>("duel.Reversi.v1") ?? new DuelSave();
            lobby.vsComputer = vsBot;
            SaveStore.Write("duel.Reversi.v1", lobby);
        }

        private void ShowReferenceReversi()
        {
            int session = ++_screenSession;
            const string id = "117_REVERSI";
            int strength = Mathf.Clamp(ReferenceDifficultyFor(id), 0, 4);
            var lobby = SaveStore.Load<DuelSave>("duel.Reversi.v1");
            bool vsBot = lobby == null || lobby.vsComputer;
            var save = SaveStore.Load<DuelSave>(ReversiSaveKey);
            if (save == null || save.version != 2) { save = new DuelSave(); save.version = 2; save.moves = null; }
            save.strength = strength; save.humanPlayer = ReversiYouSide;
            if (save.vsComputer != vsBot) { save.vsComputer = vsBot; save.moves = null; }
            var board = new ReversiBoard();
            try { if (save.moves != null) board.RestoreMoves(save.moves); }
            catch (ArgumentException) { board.Reset(); }
            // A finished game was already presented; the next visit starts fresh.
            if (board.Result != 0) board.Reset();
            save.gameCounted = false;
            save.moves = board.ExportMoves(); SaveStore.Write(ReversiSaveKey, save);
            var random = new System.Random();

            Action restart = () =>
            {
                save.moves = null; save.gameCounted = false; SaveStore.Write(ReversiSaveKey, save);
                ShowReferenceReversi();
            };

            var page = ReviewPage(PaperPage, "Reference.Reversi.Paper");
            var backdrop = Panel(page, PaperPage); backdrop.name = "Reversi.PageColour";
            Place(backdrop, 0, 0, 720, ReviewHeight);
            GrapeOverPaint(page, backdrop);
            var backdropImage = backdrop.GetComponent<Image>(); backdropImage.raycastTarget = false;

            // vs Bot: Back, the score bar with its centre tab (disc counts) and
            // Restart (APK RestartPopup texts). PLAY VS. FRIEND: the APK PvP layout
            // (pvpScorePosition=2, pvpExitPosition=0); white = RED, black = BLUE.
            _back = () => BackToLobby(id);
            Text[] scores;
            PaperVersusStatus status = null;
            if (vsBot)
            {
                scores = PaperVersusHeader(page, "Reversi", StrengthNames[strength], board.Count(ReversiYouSide), board.Count(ReversiBotSide), "YOU", "BOT", () => BackToLobby(id),
                    () => VersusConfirm("Reversi", "Restart game?", "You will lose all your progress!", () => { restart(); AnalyticsRestart(id); }));
                status = PaperVersusStatusCard(page, "Reversi",
                    (parent, cx, cy) => PaperVersusDisc(parent, cx, cy, 46, new Color32(246, 242, 230, 255), new Color32(176, 166, 144, 255)),
                    (parent, cx, cy) => PaperVersusDisc(parent, cx, cy, 46, new Color32(52, 46, 58, 255), new Color32(20, 18, 24, 255)));
            }
            else scores = VersusFriendHud(page, "Reversi", 2, 0, board.Count(ReversiYouSide), board.Count(ReversiBotSide), () => BackToLobby(id));

            // Board: frame x 32-688, y 478-1135 on the 1612 page (centred), 21 px
            // black frame, 614 px green field, 8 x 8 cells, 4 px slate lines.
            const float frameSize = 656, inner = 614, border = 21;
            const float cell = inner / 8f;
            float top = ReviewHeight / 2 - 328;
            var frame = PaperVersusWood(page, "Reversi.Board", 32, top, frameSize, frameSize, 30);
            var field = Panel(frame, ReversiCellGreen); field.name = "Reversi.Field";
            Place(field, border, border, inner, inner); ReviewPlate(field, ReversiCellGreen, 6); field.GetComponent<Image>().raycastTarget = false;

            var hints = new RectTransform[64];
            for (int i = 0; i < 64; i++)
            {
                // Legal-move hint: a small ring dot in the cell centre (same object, same on/off use).
                var hint = Panel(field, ReversiGridSlate); hint.name = "Reversi.Hint." + i;
                hint.GetComponent<Image>().sprite = ReviewDisc(); hint.GetComponent<Image>().raycastTarget = false;
                Place(hint, (i % 8) * cell + cell / 2 - 17, (i / 8) * cell + cell / 2 - 17, 34, 34);
                var hintFace = Panel(hint, ReversiHintGreen); hintFace.GetComponent<Image>().sprite = ReviewDisc(); hintFace.GetComponent<Image>().raycastTarget = false;
                Place(hintFace, 6, 6, 22, 22);
                hint.gameObject.SetActive(false);
                hints[i] = hint;
            }
            for (int k = 1; k < 8; k++)
            {
                var v = Panel(field, ReversiGridSlate); v.GetComponent<Image>().raycastTarget = false; Place(v, k * cell - 2, 0, 4, inner);
                var h = Panel(field, ReversiGridSlate); h.GetComponent<Image>().raycastTarget = false; Place(h, 0, k * cell - 2, inner, 4);
            }
            int[] stars = { 2, 6 };
            foreach (int sx in stars) foreach (int sy in stars)
            {
                var star = Panel(field, ReversiGridSlate); star.name = "Reversi.StarPoint";
                star.GetComponent<Image>().sprite = ReviewDisc(); star.GetComponent<Image>().raycastTarget = false;
                PlaceCentered(star, sx * cell - 7, sy * cell - 7, 14, 14);
            }

            var discLayer = new GameObject("Reversi.Discs", typeof(RectTransform)).GetComponent<RectTransform>();
            discLayer.SetParent(field, false); Place(discLayer, 0, 0, inner, inner);
            var holders = new RectTransform[64];
            var rims = new Image[64]; var faces = new Image[64]; var rings = new Image[64];
            var ringSprite = Art.ReferenceIcon("Ring");
            Action<int, int> paint = (i, player) =>
            {
                bool black = player == ReversiBotSide;
                if (rims[i] != null) rims[i].color = black ? new Color32(18, 16, 22, 255) : new Color32(176, 166, 144, 255);
                if (faces[i] != null) faces[i].color = black ? new Color32(50, 44, 56, 255) : new Color32(246, 242, 230, 255);
                if (rings[i] != null) rings[i].color = black ? new Color32(96, 88, 106, 255) : new Color32(206, 196, 172, 255);
            };
            Func<int, int, RectTransform> makeDisc = (i, player) =>
            {
                var holder = new GameObject("Reversi.Disc." + i, typeof(RectTransform)).GetComponent<RectTransform>();
                holder.SetParent(discLayer, false);
                PlaceCentered(holder, (i % 8 + .5f) * cell - 33.5f, (i / 8 + .5f) * cell - 33.5f, 67, 67);
                var shadow = Panel(holder, new Color32(8, 40, 24, 120)); shadow.name = "Shadow";
                shadow.GetComponent<Image>().sprite = ReviewDisc(); shadow.GetComponent<Image>().raycastTarget = false; Place(shadow, 3, 5, 67, 67);
                var rim = Panel(holder, Color.black); rim.name = "Rim";
                rim.GetComponent<Image>().sprite = ReviewDisc(); rim.GetComponent<Image>().raycastTarget = false; Place(rim, 0, 0, 67, 67);
                var face = Panel(holder, Color.white); face.name = "Face";
                face.GetComponent<Image>().sprite = ReviewDisc(); face.GetComponent<Image>().raycastTarget = false; Place(face, 4.5f, 4.5f, 58, 58);
                rims[i] = rim.GetComponent<Image>(); faces[i] = face.GetComponent<Image>(); rings[i] = null;
                if (ringSprite != null)
                {
                    var ring = new GameObject("Ring", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                    ring.transform.SetParent(holder, false); ring.sprite = ringSprite; ring.preserveAspect = true; ring.raycastTarget = false;
                    Place(ring.rectTransform, 11, 11, 45, 45);
                    rings[i] = ring;
                }
                holders[i] = holder;
                paint(i, player);
                return holder;
            };
            for (int i = 0; i < 64; i++)
            {
                if (board.Cell(i) == 0) continue;
                var disc = makeDisc(i, board.Cell(i));
                // Entry: the start discs settle from 65 to 67 px (0.05 s).
                ReversiDotsTween(session, 0, .05f, t => { if (disc != null) disc.localScale = Vector3.one * Mathf.Lerp(.97f, 1, t); }, null);
            }

            bool inputOpen = false;
            float lastHumanMove = -1;
            RectTransform pill = null;
            Action<int> humanTap = null;
            for (int i = 0; i < 64; i++)
            {
                int at = i;
                var target = ReviewButton(field, "Reversi.Cell." + i, "", new Color(1, 1, 1, 0), () => { if (humanTap != null) humanTap(at); },
                    (i % 8) * cell, (i / 8) * cell, cell, cell);
                target.transition = Selectable.Transition.None;
            }

            Color pageColor = ReversiNeutral; int blendTicket = 0;
            Func<Color, bool> blendTo = colour =>
            {
                if (pageColor == colour) return false;
                Color from = backdropImage.color; pageColor = colour; int ticket = ++blendTicket;
                ReversiDotsTween(session, 0, .28f, t => { if (ticket == blendTicket && backdropImage != null) backdropImage.color = PaperPage; }, null);
                return true;
            };
            Action hideHints = () => { for (int i = 0; i < 64; i++) if (hints[i] != null) hints[i].gameObject.SetActive(false); };
            Action showHints = () => { hideHints(); foreach (int m in board.LegalMoves()) hints[m].gameObject.SetActive(true); };
            // Recorded indicators (shared Versus helpers): the arc fades when the
            // player moves; the pill fades out over 0.25 s just before the bot's disc.
            Action dropArc = () => VersusDropTurnArc(session, page, .3f);
            Action dropPill = () => { var p = pill; pill = null; VersusEndThinking(session, p, .25f, 0); };
            Func<string> state = () => "mode=" + (vsBot ? "bot" : "friend") + " strength=" + strength + " moves=" + board.MoveCount
                + " turn=" + (board.Result != 0 ? "over" : board.CurrentPlayer == ReversiYouSide ? "you" : "bot")
                + " you=" + board.Count(ReversiYouSide) + " bot=" + board.Count(ReversiBotSide) + " result=" + board.Result;

            Action beginTurn = null, finish = null;
            Action<int, bool> apply = null;

            beginTurn = () =>
            {
                if (session != _screenSession) return;
                if (board.Result != 0) { ReversiDotsAfter(session, .6f, finish); return; }
                int mover = board.CurrentPlayer;
                bool botTurn = vsBot && mover == ReversiBotSide;
                bool changed = blendTo(mover == ReversiYouSide ? ReversiTurnPlayer : ReversiTurnBot);
                Debug.Log("ReferenceReversi " + state());
                if (botTurn)
                {
                    // Pill fades in over ~0.12 s about 0.18 s into the page blend (131.22-131.34 s).
                    float pillIn = changed ? .18f : 0;
                    PaperVersusSetTurn(status, 2, Loc.T("Bot thinking"));
                    // First bot move 1.09 s after the blend starts; later ones about
                    // 1.05 s after the player's disc (recording 134.50 -> 135.59).
                    float wait = lastHumanMove < 0 ? 1.09f : Mathf.Max(.12f, lastHumanMove + 1.05f - Time.unscaledTime);
                    if (!changed) wait = Mathf.Max(wait, .8f);
                    // The pill is a timed indicator: it starts fading ~0.82 s after it
                    // starts to appear, whenever the bot's disc lands (recorded
                    // 131.22 -> 132.04 with the disc at 132.13, and 135.54 -> 136.38
                    // with the disc already at 135.59). Dropping it before its own
                    // fade-in had started made two fades fight (flicker).
                    var shown = pill;
                    ReversiDotsAfter(session, pillIn + .82f, () => { if (pill != null && pill == shown) dropPill(); });
                    ReversiDotsAfter(session, wait, () =>
                    {
                        if (session != _screenSession || board.Result != 0 || board.CurrentPlayer != ReversiBotSide) return;
                        int choice = board.ChooseMove(strength, random);
                        if (choice >= 0) apply(choice, true);
                    });
                }
                else
                {
                    // Arc grows ~0.13 s from the start of the blend (133.21-133.34 s);
                    // between friends BLUE (black) gets the arc turned to the top.
                    bool redSeat = mover == ReversiYouSide;
                    if (vsBot) PaperVersusSetTurn(status, 1, Loc.T("Your turn"));
                    if (changed && !vsBot) ReversiDotsAfter(session, .04f, () =>
                    {
                        if (session == _screenSession && board.Result == 0 && board.CurrentPlayer == mover)
                            VersusYourTurn(session, page, redSeat ? VersusArcCoral : VersusArcBlue, .13f, !vsBot && !redSeat);
                    });
                    // Hint squares appear about 0.2 s into the blend (133.17 -> 133.375).
                    ReversiDotsAfter(session, changed ? .2f : 0, () =>
                    {
                        if (session != _screenSession || board.Result != 0 || board.CurrentPlayer != mover) return;
                        showHints(); inputOpen = true;
                    });
                }
            };

            apply = (index, byBot) =>
            {
                if (session != _screenSession) return;
                int mover = board.CurrentPlayer;
                int[] flips = board.Flips(index, mover);
                if (!board.Move(index)) return;
                inputOpen = false; hideHints(); dropArc();
                if (!byBot) lastHumanMove = Time.unscaledTime;
                save.moves = board.ExportMoves(); SaveStore.Write(ReversiSaveKey, save);
                Play(Sfx.Place);
                scores[0].text = board.Count(ReversiYouSide).ToString(); scores[1].text = board.Count(ReversiBotSide).ToString();
                var disc = makeDisc(index, mover);
                if (!MotionInstant) disc.localScale = Vector3.one * .21f;
                // Pop-in from a 14 px dot to 67 px in 0.13 s, ease-out, no overshoot.
                ReversiDotsTween(session, 0, .13f, t => { if (disc != null) disc.localScale = Vector3.one * Mathf.Lerp(.21f, 1, 1 - (1 - t) * (1 - t)); }, null);
                // Coin flips about the vertical axis start 0.2 s after the disc is
                // full size, all together, 0.42 s; the face swaps edge-on.
                foreach (int f in flips)
                {
                    int at = f; bool swapped = false;
                    ReversiDotsTween(session, .33f, .42f, t =>
                    {
                        var holder = holders[at]; if (holder == null) return;
                        if (t >= .5f && !swapped) { swapped = true; paint(at, mover); }
                        float u = t < .5f ? t * 2 : (t - .5f) * 2;
                        float sx = t < .5f ? Mathf.Lerp(1, .15f, u * u) : Mathf.Lerp(.15f, 1, 1 - (1 - u) * (1 - u));
                        holder.localScale = new Vector3(sx, 1, 1);
                    }, null);
                }
                if (flips.Length > 0) ReversiDotsAfter(session, .33f, () => Play(Sfx.Flip));
                bool passed = board.Result == 0 && board.CurrentPlayer == mover;
                Debug.Log("ReferenceReversi move=" + index + " by=" + (byBot ? "bot" : mover == ReversiYouSide ? "you" : "black") + " flips=" + flips.Length + " " + state());
                // The next page blend begins about 0.3 s after the flips finish.
                ReversiDotsAfter(session, .33f + .42f + .3f, () =>
                {
                    if (session != _screenSession) return;
                    if (passed)
                    {
                        bool youPass = 3 - mover == ReversiYouSide;
                        string text = vsBot ? (youPass ? "You have no moves, so the BOT plays again" : "The BOT has no moves, so you play again")
                            : "There are no moves, so the same player plays again";
                        ShellToast(page, text, "no moves", 1.6f);
                    }
                    beginTurn();
                });
            };

            humanTap = index =>
            {
                if (session != _screenSession || !inputOpen || board.Result != 0) return;
                if (vsBot && board.CurrentPlayer != ReversiYouSide) return;
                if (board.Flips(index, board.CurrentPlayer).Length == 0) return;
                apply(index, false);
            };

            finish = () =>
            {
                if (session != _screenSession || board.Result == 0) return;
                int you = board.Count(ReversiYouSide), bot = board.Count(ReversiBotSide);
                if (!save.gameCounted)
                {
                    if (board.Result == ReversiYouSide) save.playerTwoWins++;
                    else if (board.Result == ReversiBotSide) save.playerOneWins++;
                    else save.draws++;
                    save.gameCounted = true; SaveStore.Write(ReversiSaveKey, save);
                }
                int outcome = board.Result == 3 ? 3 : board.Result == ReversiYouSide ? 1 : 2;
                if (outcome == 3) AnalyticsDraw(id, you); else if (outcome == 1) AnalyticsWin(id, you); else AnalyticsLoss(id, you);
                Debug.Log("ReferenceReversi end outcome=" + outcome + " you=" + you + " bot=" + bot + " " + state());
                dropArc(); dropPill(); PaperVersusSetTurn(status, 0, "");
                VersusRoundEnd("Reversi", outcome, vsBot, () => { restart(); AnalyticsNextLevel(id); }, () => BackToLobby(id));
            };

            Debug.Log("ReferenceReversi enter " + state());
            // Neutral slate page for 0.45 s, then the first turn.
            ReversiDotsAfter(session, .45f, beginTurn);
        }

        // ---- Shared by the Reversi and Dots and Boxes reference screens ----

        // Tween driver: step(t) with t in 0..1 after an optional delay. Under
        // MotionInstant it applies the final state and calls done synchronously.
        private void ReversiDotsTween(int session, float delay, float duration, Action<float> step, Action done)
        {
            if (MotionInstant)
            {
                if (step != null) step(1);
                if (done != null) done();
                return;
            }
            StartCoroutine(ReversiDotsTweenRoutine(session, delay, duration, step, done));
        }

        private void ReversiDotsAfter(int session, float delay, Action act) { ReversiDotsTween(session, delay, 0, null, act); }

        private IEnumerator ReversiDotsTweenRoutine(int session, float delay, float duration, Action<float> step, Action done)
        {
            float time = 0;
            while (time < delay) { if (session != _screenSession) yield break; time += Time.unscaledDeltaTime; yield return null; }
            time = 0;
            while (time < duration)
            {
                if (session != _screenSession) yield break;
                time += Time.unscaledDeltaTime;
                if (step != null) step(Mathf.Clamp01(time / duration));
                yield return null;
            }
            if (session != _screenSession) yield break;
            if (step != null && duration <= 0) step(1);
            if (done != null) done();
        }
    }
}
