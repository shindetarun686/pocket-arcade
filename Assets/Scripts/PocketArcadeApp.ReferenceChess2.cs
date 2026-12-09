using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PocketArcade
{
    // Chess (66_CHESS2) versus screen. No recording of this game exists; the
    // layout follows the decoded 66_CHESS2 prefab and the Chess Puzzles
    // recording, which draws the same ChessSharedCore board (UIReview/
    // apk-ui-analysis-20261130/66_CHESS2-match.md). Everything is drawn here
    // (no original sprites or text).
    // [D] ChessSharedCore: last-move squares #CF5B41 @35 % (bottom seat) and
    //   #3E9ACA @43 % (top seat), selection #FF986E @62 %, ValidMove dots
    //   #DBB275 @60 % and InvalidMove dots #D9696C @77 %, both 0.83 squares
    //   (Cerchio_128 10.32 u x 0.08); pieces 0.9 squares (Chess_* 144 px at
    //   160 ppu) with a shadow to the right; board/frame/camera fit in the
    //   BoardKit below; piece slide 0.3 s (Muovi), captured piece removed
    //   0.1 s into the move (DelayedCall), promotion punch to 1.2x over 0.3 s,
    //   page colour change on every turn (Colore), bot thinks at least
    //   1000 ms, Undo power button (one undo, re-granted after 75 moves),
    //   OfferDrawRed / OfferDrawBlue panels, showBlackPerspective, FlipPieces,
    //   GameOver popup (cover, title, button), check particle
    //   (Avvertimento_Scacco), allowPreMoves 0, gameColor #A95A40.
    // [O] Chess Puzzles recording (same core): no coordinates, no capture
    //   effect, "sweat drops" from a king in check (~3-4 per second, 0.4 s,
    //   and for ~2 s after mate), selection = square colour + dots, no lift.
    // [I] piece drawing, the bot's draw answer, colour alternation between
    //   games, wording, the static check disc used only with reduced motion.
    //   UI/UX Pro Max: 0.83-square dots plus red "not allowed" dots and a
    //   toast (state not by colour alone), >= 88-unit buttons, motion skipped
    //   under MotionInstant (reduced motion), one primary action per seat.
    public sealed partial class PocketArcadeApp
    {
        private Chess2RefGame _chess2Ref;
        private const string Chess2RefKey = "chess2.v1";
        private static readonly Color BoardKitNeutral = new Color32(36, 21, 80, 255);
        // Paper look: the move marks are chosen apart from each other and from the dots (see PvChess* in PaperVersus.cs).
        private static Color Chess2PlayerMove { get { return PvChessLast; } }
        private static Color Chess2OpponentMove { get { return PvChessLastOpp; } }
        private static Color Chess2Selected { get { return PvChessSelect; } }
        private static readonly Color Chess2Warning = new Color32(214, 48, 64, 215);       // check: strong red disc
        private const float Chess2Slide = .3f, Chess2CaptureAt = .1f, Chess2PunchScale = 1.2f, Chess2PunchTime = .3f;
        private const float Chess2TargetWidth = 8.2f, Chess2MaxAspect = .5f;              // [D] GameScaler
        private const int Chess2BotTimeCapMs = 450;                                         // [I] WebGL frame budget

        // For the lead: PLAY VS. BOT / PLAY VS. FRIEND on the setup screen.
        private void SetReferenceChess2Mode(bool vsBot) { SaveStore.SetInt(Chess2RefKey + ".mode", vsBot ? 1 : 0); }

        private void ShowReferenceChess2()
        {
            int session = ++_screenSession;
            const string id = "66_CHESS2";
            int tier = Chess2RefGame.ClampTier(ReferenceDifficultyFor(id));
            bool vsBot = SaveStore.GetInt(Chess2RefKey + ".mode", 1) != 0;
            string key = Chess2RefKey + "." + tier;
            var random = new System.Random(MotionInstant ? 66 : Environment.TickCount);
            var save = SaveStore.Load<Chess2RefSave>(key);
            if (save == null || save.version != 1) save = new Chess2RefSave();
            if (_chess2Ref == null || _chess2Ref.Tier != tier || _chess2Ref.VsBot != vsBot)
            {
                _chess2Ref = null;
                try { if (save.moves != null && save.vsBot == vsBot) _chess2Ref = Chess2RefGame.FromSave(save); }
                catch (ArgumentException) { _chess2Ref = null; }
            }
            // A finished game was already presented; the next visit starts a new one.
            if (_chess2Ref == null || _chess2Ref.IsOver)
            {
                _chess2Ref = new Chess2RefGame(tier, vsBot, !vsBot || save.games % 2 == 0);
                save.counted = false;
            }
            var game = _chess2Ref;
            game.TimeBudgetMs = MotionInstant ? 0 : Chess2BotTimeCapMs;
            game.WriteTo(save); SaveStore.Write(key, save);
            bool flipped = vsBot && !game.PlayerWhite;

            Action restart = () =>
            {
                _chess2Ref = null; save.moves = null; save.drawAgreed = false; save.counted = false; SaveStore.Write(key, save);
                ShowReferenceChess2();
            };

            float H = ReviewHeight;
            var page = ReviewPage(PaperPage, "Reference.Chess2.Paper");
            var backdrop = VersusPagePaint(page, "Chess2.PageColour", PaperPage);

            _back = () => BackToLobby(id);
            Text[] scores;
            if (vsBot)
            {
                scores = PaperVersusHeader(page, "Chess2", StrengthNames[tier], game.PieceCount(game.PlayerWhite), game.PieceCount(!game.PlayerWhite), "YOU", "BOT", () => BackToLobby(id),
                    () => VersusConfirm("Chess2", "Restart game?", "This game will be lost.", () => { restart(); AnalyticsRestart(id); }));
            }
            else scores = VersusFriendHud(page, "Chess2", 2, 0, game.PieceCount(true), game.PieceCount(false), () => BackToLobby(id));

            float cell, top;
            var field = BoardKitBoard(page, "Chess2", Chess2TargetWidth, Chess2MaxAspect, vsBot ? 300 : 120, new Color(0, 0, 0, 0), Vector2.zero, PvChessLight, PvChessDark, out cell, out top);
            // Seat strips (decoration plus the turn pill that replaces the old arc and pill), and board coordinates in the frame.
            PaperVersusSeats seats = null;
            if (vsBot)
                seats = PaperVersusSeatStrips(page, "Chess2", top - .4f * cell - 78, top + 8.4f * cell + 14,
                    (parent, cx, cy) => PaperVersusDisc(parent, cx, cy, 44, game.PlayerWhite ? new Color32(62, 46, 52, 255) : new Color32(246, 240, 226, 255), game.PlayerWhite ? PvInk : (Color)new Color32(176, 160, 130, 255)),
                    (parent, cx, cy) => PaperVersusDisc(parent, cx, cy, 44, game.PlayerWhite ? new Color32(246, 240, 226, 255) : new Color32(62, 46, 52, 255), game.PlayerWhite ? (Color)new Color32(176, 160, 130, 255) : PvInk));
            // Coordinates in the corner squares (decoration, drawn under the marks and pieces; they ignore input).
            for (int k = 0; k < 8; k++)
            {
                string file = ((char)('a' + (flipped ? 7 - k : k))).ToString(), rank = ((char)('1' + (flipped ? k : 7 - k))).ToString();
                int fontSize = Mathf.Max(14, Mathf.RoundToInt(cell * .2f));
                Color rankInk = k % 2 == 0 ? new Color32(150, 100, 62, 255) : new Color32(238, 222, 190, 255);
                Color fileInk = (7 + k) % 2 == 0 ? new Color32(150, 100, 62, 255) : new Color32(238, 222, 190, 255);
                var rk = ReviewText(field, rank, 3, k * cell + 1, 24, 24, fontSize, rankInk, true);
                rk.alignment = TextAnchor.UpperLeft; rk.raycastTarget = false; rk.name = "Chess2.Rank." + rank;
                var fl = ReviewText(field, file, (k + 1) * cell - 27, 8 * cell - 25, 24, 24, fontSize, fileInk, true);
                fl.alignment = TextAnchor.LowerRight; fl.raycastTarget = false; fl.name = "Chess2.File." + file;
            }
            Func<int, int> disp = sq => flipped ? 63 - sq : sq;
            Func<int, Vector2> centre = sq => { int d = disp(sq); return new Vector2((d % 8 + .5f) * cell, (d / 8 + .5f) * cell); };

            var markLayer = BoardKitLayer(field, "Chess2.Marks", cell * 8);
            Func<string, Color, float, Image> mark = (name, tint, size) =>
            {
                var m = Panel(markLayer, tint); m.name = name; m.GetComponent<Image>().raycastTarget = false;
                Place(m, 0, 0, size, size); m.gameObject.SetActive(false);
                return m.GetComponent<Image>();
            };
            var lastFrom = mark("Chess2.LastFrom", Chess2PlayerMove, cell);
            var lastTo = mark("Chess2.LastTo", Chess2PlayerMove, cell);
            var selectMark = mark("Chess2.Selected", Chess2Selected, cell);
            // Static check cue only for reduced motion; otherwise the sweat drops show the check [I].
            var checkGlow = mark("Chess2.Check", Chess2Warning, cell * .96f); checkGlow.sprite = ReviewDisc();
            var dotLayer = BoardKitLayer(field, "Chess2.Dots", cell * 8);
            var pieceLayer = BoardKitLayer(field, "Chess2.Pieces", cell * 8);
            var fxLayer = BoardKitLayer(field, "Chess2.Fx", cell * 8);
            Action<Image, int> putOn = (img, sq) =>
            {
                var at = centre(sq); float s = img.rectTransform.sizeDelta.x;
                Place(img.rectTransform, at.x - s / 2, at.y - s / 2, s, s); img.gameObject.SetActive(true);
            };

            var pieces = new Dictionary<int, ChessPieceGraphic>();
            Func<int, char, ChessPieceGraphic> makePiece = (sq, c) =>
            {
                var p = new GameObject("Chess2.Piece." + sq, typeof(RectTransform), typeof(CanvasRenderer), typeof(ChessPieceGraphic)).GetComponent<ChessPieceGraphic>();
                p.transform.SetParent(pieceLayer, false); p.raycastTarget = false;
                p.Kind = Chess2RefPos.Kind(c); p.White = Chess2RefPos.IsWhite(c); p.color = Color.white;
                var at = centre(sq);
                // [D] Chess_* sprites: 144 px at 160 ppu = 0.9 squares.
                PlaceCentered(p.rectTransform, at.x - cell * .45f, at.y - cell * .46f, cell * .9f, cell * .9f);
                // FlipPieces [D]: between friends the top seat's pieces face the top edge.
                if (!vsBot && !p.White) p.rectTransform.localRotation = Quaternion.Euler(0, 0, 180);
                pieces[sq] = p;
                return p;
            };
            Action buildPieces = () =>
            {
                foreach (var piece in pieces.Values) if (piece != null) Destroy(piece.gameObject);
                pieces.Clear();
                for (int sq = 0; sq < 64; sq++) { char c = game.PieceAt(sq); if (c != Chess2RefPos.Empty) makePiece(sq, c); }
            };
            buildPieces();

            bool inputOpen = false, promoting = false;
            int selected = -1;
            var invalidTargets = new HashSet<int>();
            float sweatAfter = 0, sweatUntil = -1;
            RectTransform pill = null;
            Action<int> humanTap = null;
            Action beginTurn = null, finish = null, refreshButtons = null;
            Action<int, bool> apply = null;
            float lastToast = -10;
            for (int sq = 0; sq < 64; sq++)
            {
                int at = sq; var c = centre(sq);
                var target = ReviewButton(field, "Chess2.Cell." + sq, "", new Color(1, 1, 1, 0), () => { if (humanTap != null) humanTap(at); },
                    c.x - cell / 2, c.y - cell / 2, cell, cell);
                target.transition = Selectable.Transition.None;
            }

            Func<string> state = () => "mode=" + (vsBot ? "bot" : "friend") + " tier=" + tier + " colour=" + (game.PlayerWhite ? "white" : "black")
                + " plies=" + game.Plies + " turn=" + (game.IsOver ? "over" : vsBot ? (game.IsBotTurn ? "bot" : "you") : (game.WhiteToMove ? "red" : "blue"))
                + " check=" + (game.InCheck && !game.IsOver ? 1 : 0) + " result=" + game.Result + " reason=" + game.Reason
                + " white=" + game.PieceCount(true) + " black=" + game.PieceCount(false) + " undos=" + game.UndosLeft
                + " drawOffer=" + (game.DrawOfferAvailable ? 1 : 0) + " last=" + (game.LastMove >= 0 ? Chess2RefGame.MoveName(game.LastMove) : "-");
            Action<string, string> toast = (text, keyword) =>
            {
                if (Time.unscaledTime - lastToast < 1.6f && !MotionInstant) return;
                lastToast = Time.unscaledTime; ShellToast(page, text, keyword, 1.5f);
            };

            Action paintMarks = () =>
            {
                int last = game.LastMove;
                if (last >= 0)
                {
                    bool whiteMoved = !game.WhiteToMove;
                    bool redSeat = vsBot ? whiteMoved == game.PlayerWhite : whiteMoved;
                    lastFrom.color = lastTo.color = redSeat ? Chess2PlayerMove : Chess2OpponentMove;
                    putOn(lastFrom, Chess2RefPos.From(last)); putOn(lastTo, Chess2RefPos.To(last));
                }
                else { lastFrom.gameObject.SetActive(false); lastTo.gameObject.SetActive(false); }
                if (game.InCheck && MotionInstant) putOn(checkGlow, game.KingSquare(game.WhiteToMove)); else checkGlow.gameObject.SetActive(false);
            };
            paintMarks();

            Action clearSelection = () =>
            {
                selected = -1; selectMark.gameObject.SetActive(false); invalidTargets.Clear();
                for (int i = dotLayer.childCount - 1; i >= 0; i--) Destroy(dotLayer.GetChild(i).gameObject);
            };
            // Legal-move dot: small, dark, opaque. A target that holds a piece (capture) gets a square-size red wash instead,
            // so it still shows under the piece. Squares and highlights are all lighter or in other hues than these.
            Action<string, int, Color> dot = (name, to, tint) =>
            {
                bool capture = game.PieceAt(to) != Chess2RefPos.Empty && tint == BoardKitDot;
                var d = Panel(dotLayer, capture ? PvChessCapture : tint); d.name = name + to; d.GetComponent<Image>().sprite = ReviewDisc(); d.GetComponent<Image>().raycastTarget = false;
                var at = centre(to); float size = cell * (capture ? .98f : .40f);
                PlaceCentered(d, at.x - size / 2, at.y - size / 2, size, size);
            };
            Action<int> select = sq =>
            {
                clearSelection(); selected = sq; putOn(selectMark, sq);
                var seen = new HashSet<int>();
                foreach (int m in game.LegalFrom(sq)) { int to = Chess2RefPos.To(m); if (seen.Add(to)) dot("Chess2.Dot.", to, BoardKitDot); }
                // [D] InvalidMove pool: moves the piece could make but that would leave the King in check.
                var pseudo = new List<int>();
                game.PositionCopy().Pseudo(pseudo, false);
                foreach (int m in pseudo)
                {
                    if (Chess2RefPos.From(m) != sq) continue;
                    int to = Chess2RefPos.To(m);
                    if (!seen.Contains(to) && invalidTargets.Add(to)) dot("Chess2.Invalid.", to, BoardKitInvalid);
                }
                Play(Sfx.Tap);
                Debug.Log("ReferenceChess2 select=" + Chess2RefGame.SquareName(sq) + " targets=" + seen.Count + " blocked=" + invalidTargets.Count);
            };

            // Undo power button (vs Bot) [D PowerButtonUndo, ~0.39 H below the centre, right of the draw button].
            PaperVersusTool undo = null;
            if (vsBot)
                undo = PaperVersusToolButton(page, "Chess2.Undo", "Undo", "Undo", BoardKitUndoX, BoardKitControlsY, BoardKitUndoSize, () =>
                {
                    if (session != _screenSession || !inputOpen || promoting || !game.CanUndo) return;
                    game.Undo(); clearSelection();
                    game.WriteTo(save); SaveStore.Write(key, save);
                    buildPieces(); paintMarks();
                    scores[0].text = game.PieceCount(game.PlayerWhite).ToString(); scores[1].text = game.PieceCount(!game.PlayerWhite).ToString();
                    Play(Sfx.Flip);
                    Debug.Log("ReferenceChess2 undo " + state());
                    if (refreshButtons != null) refreshButtons();
                }, ShellBadge.Count, game.UndosLeft);

            // Draw-offer panels [D OfferDrawRed / OfferDrawBlue geometry and colours]; wording independent.
            bool offeredRed = false, offeredBlue = false; int declinedAt = -100;
            Action<bool> offer = null;
            var offerRed = BoardKitOfferPanel(page, "Chess2.OfferDraw", false, () => { if (offer != null) offer(true); });
            RectTransform offerBlue = null;
            if (!vsBot) offerBlue = BoardKitOfferPanel(page, "Chess2.OfferDraw.Blue", true, () => { if (offer != null) offer(false); });

            refreshButtons = () =>
            {
                if (undo != null)
                {
                    undo.SetActive(game.CanUndo && inputOpen);
                    if (undo.BadgeText != null) undo.BadgeText.text = game.UndosLeft.ToString();
                }
                bool show = game.DrawOfferAvailable && !promoting && (vsBot ? game.IsPlayerTurn && game.Plies - declinedAt >= Chess2RefGame.DrawOfferPlies : true);
                BoardKitShowPanel(offerRed, show);
                if (offerBlue != null) BoardKitShowPanel(offerBlue, show);
                BoardKitOfferState(offerRed, offeredRed); if (offerBlue != null) BoardKitOfferState(offerBlue, offeredBlue);
            };

            Action dropArc = () => VersusDropTurnArc(session, page, .3f);
            Action dropPill = () => { var p = pill; pill = null; VersusEndThinking(session, p, .25f, 0); };
            Color pageColor = BoardKitNeutral;

            offer = red =>
            {
                if (session != _screenSession || game.IsOver || !game.DrawOfferAvailable) return;
                if (vsBot)
                {
                    if (!inputOpen) return;
                    bool accepted = game.BotAcceptsDraw();
                    Debug.Log("ReferenceChess2 drawOffer accepted=" + accepted + " " + state());
                    if (accepted) { game.AgreeDraw(); game.WriteTo(save); SaveStore.Write(key, save); inputOpen = false; clearSelection(); finish(); }
                    else { declinedAt = game.Plies; toast("The bot wants to keep playing", "keep playing"); refreshButtons(); }
                    return;
                }
                if (red) offeredRed = !offeredRed; else offeredBlue = !offeredBlue;
                Play(Sfx.Tap);
                Debug.Log("ReferenceChess2 drawOffer red=" + offeredRed + " blue=" + offeredBlue);
                if (offeredRed && offeredBlue) { game.AgreeDraw(); game.WriteTo(save); SaveStore.Write(key, save); inputOpen = false; clearSelection(); finish(); return; }
                refreshButtons();
            };

            // Promotion picker [I layout]: queen, rook, bishop, knight in the mover's colour.
            Action<int, int> showPromotion = (from, to) =>
            {
                promoting = true; refreshButtons();
                bool white = game.WhiteToMove;
                var shell = Panel(page, new Color(0, 0, 0, .55f)); shell.name = "Chess2.Promotion";
                Place(shell, 0, 0, 720, H); shell.GetComponent<Image>().raycastTarget = true;
                Action close = () => { promoting = false; if (shell != null) { shell.gameObject.SetActive(false); Destroy(shell.gameObject); } };
                var cancel = ReviewButton(shell, "Chess2.Promotion.Cancel", "", new Color(0, 0, 0, 0), () =>
                {
                    close(); clearSelection(); refreshButtons(); Debug.Log("ReferenceChess2 promotion=cancel");
                }, 0, 0, 720, H);
                cancel.transition = Selectable.Transition.None;
                float cy = top + cell * 4;
                var plate = Panel(shell, new Color32(255, 243, 223, 255)); plate.name = "Chess2.Promotion.Plate";
                ReviewPlate(plate, new Color32(255, 243, 223, 255), 28); plate.GetComponent<Image>().raycastTarget = true;
                Place(plate, 60, cy - 130, 600, 260);
                var title = ReviewText(plate, Loc.T("Promote your pawn"), 20, 18, 560, 56, 40, new Color32(66, 73, 82, 255));
                title.alignment = TextAnchor.MiddleCenter; title.raycastTarget = false;
                if (!vsBot && !white) { plate.pivot = new Vector2(.5f, .5f); plate.anchoredPosition += new Vector2(300, -130); plate.localRotation = Quaternion.Euler(0, 0, 180); }
                char[] kinds = { 'q', 'r', 'b', 'n' };
                for (int i = 0; i < kinds.Length; i++)
                {
                    char kind = kinds[i];
                    var choice = ReviewButton(plate, "Chess2.Promote." + kind, "", BoardKitLight, () =>
                    {
                        if (session != _screenSession) return;
                        close(); int move = game.FindMove(from, to, Chess2RefPos.PromoCode(kind));
                        Debug.Log("ReferenceChess2 promotion=" + kind);
                        clearSelection(); if (move >= 0) apply(move, false);
                    }, 34 + i * 136, 92, 124, 124);
                    ReviewPlate(choice.GetComponent<RectTransform>(), BoardKitLight, 20);
                    var g = new GameObject("Piece", typeof(RectTransform), typeof(CanvasRenderer), typeof(ChessPieceGraphic)).GetComponent<ChessPieceGraphic>();
                    g.transform.SetParent(choice.transform, false); g.raycastTarget = false; g.Kind = kind; g.White = white; g.color = Color.white;
                    Place(g.rectTransform, 12, 10, 100, 100);
                }
                if (!MotionInstant) { UiMotion.Fade(shell, .15f); UiMotion.Pop(plate, 0, .22f); }
                Debug.Log("ReferenceChess2 promotion=open " + Chess2RefGame.SquareName(from) + Chess2RefGame.SquareName(to));
            };

            humanTap = sq =>
            {
                if (session != _screenSession || !inputOpen || promoting || game.IsOver || !game.IsPlayerTurn) return;
                char c = game.PieceAt(sq);
                bool own = c != Chess2RefPos.Empty && Chess2RefPos.IsWhite(c) == game.WhiteToMove;
                if (selected >= 0)
                {
                    if (sq == selected) { clearSelection(); return; }
                    if (own) { if (game.LegalFrom(sq).Count > 0) select(sq); else clearSelection(); return; }
                    int move = game.FindMove(selected, sq, 0);
                    if (move >= 0)
                    {
                        int from = selected;
                        if (game.NeedsPromotion(from, sq)) { showPromotion(from, sq); return; }
                        clearSelection(); apply(move, false); return;
                    }
                    bool blocked = invalidTargets.Contains(sq);
                    clearSelection();
                    if (blocked) toast("That move would leave your King in check", "check");
                    else if (game.InCheck) toast("Your King is in check: protect it first", "check");
                    return;
                }
                if (own)
                {
                    if (game.LegalFrom(sq).Count > 0) select(sq);
                    else
                    {
                        ChessPieceGraphic stuck; if (pieces.TryGetValue(sq, out stuck) && !MotionInstant) UiMotion.Shake(stuck);
                        if (game.InCheck) toast("Your King is in check: protect it first", "check");
                    }
                }
                else if (c != Chess2RefPos.Empty) toast(vsBot ? "Those pieces belong to the bot" : "Wait for your turn to move those pieces", vsBot ? "bot" : "your turn");
            };

            Action<RectTransform, Vector2, float, Action> slide = (rect, to, duration, done) =>
            {
                Vector2 from = rect.anchoredPosition;
                Vector2 target = new Vector2(to.x, -to.y);
                VersusAnimate(session, 0, duration, t =>
                {
                    if (rect == null) return;
                    float e = 1 - (1 - t) * (1 - t);
                    rect.anchoredPosition = Vector2.Lerp(from, target, e);
                }, done);
            };

            apply = (move, byBot) =>
            {
                if (session != _screenSession || game.IsOver) return;
                inputOpen = false; dropArc(); clearSelection(); offeredRed = offeredBlue = false;
                var info = game.Play(move);
                game.WriteTo(save); SaveStore.Write(key, save);
                sweatAfter = Time.unscaledTime + Chess2Slide;
                ChessPieceGraphic mover; pieces.TryGetValue(info.From, out mover);
                ChessPieceGraphic victim = null;
                if (info.CapturedSquare >= 0) { pieces.TryGetValue(info.CapturedSquare, out victim); pieces.Remove(info.CapturedSquare); }
                pieces.Remove(info.From);
                if (mover != null)
                {
                    pieces[info.To] = mover; mover.name = "Chess2.Piece." + info.To; mover.transform.SetAsLastSibling();
                    var dest = centre(info.To);
                    slide(mover.rectTransform, dest, Chess2Slide, () =>
                    {
                        if (mover == null || info.Promotion == '\0') return;
                        mover.Kind = info.Promotion; mover.SetVerticesDirty();
                        // [D] Chess2Piece.Promote: punch only, no particles.
                        BoardKitPunch(session, mover.rectTransform, Chess2PunchScale, Chess2PunchTime);
                    });
                }
                if (info.RookFrom >= 0)
                {
                    ChessPieceGraphic rook; if (pieces.TryGetValue(info.RookFrom, out rook))
                    {
                        pieces.Remove(info.RookFrom); pieces[info.RookTo] = rook; rook.name = "Chess2.Piece." + info.RookTo;
                        slide(rook.rectTransform, centre(info.RookTo), Chess2Slide, null);
                    }
                }
                if (victim != null)
                {
                    // [D] CapturePiece DelayedCall 0.1 s; [O] no capture effect in the shared core.
                    var gone = victim;
                    VersusAfter(session, Chess2CaptureAt, () => { if (gone != null) Destroy(gone.gameObject); });
                    if (MotionInstant && gone != null) { gone.gameObject.SetActive(false); }
                }
                Play(info.CapturedSquare >= 0 ? Sfx.Pop : Sfx.Place);
                if (info.Check) VersusAfter(session, Chess2Slide, () => Play(Sfx.Bad));
                if (vsBot) { scores[0].text = game.PieceCount(game.PlayerWhite).ToString(); scores[1].text = game.PieceCount(!game.PlayerWhite).ToString(); }
                else { scores[0].text = game.PieceCount(true).ToString(); scores[1].text = game.PieceCount(false).ToString(); }
                Debug.Log("ReferenceChess2 move=" + Chess2RefGame.MoveName(move) + " by=" + (byBot ? "bot" : vsBot ? "you" : info.Piece >= 'a' ? "blue" : "red")
                    + " capture=" + (info.CapturedSquare >= 0 ? 1 : 0) + " castle=" + (info.RookFrom >= 0 ? 1 : 0) + " ep=" + (info.EnPassant ? 1 : 0)
                    + " promo=" + (info.Promotion == '\0' ? "-" : info.Promotion.ToString()) + " " + state());
                refreshButtons();
                VersusAfter(session, Chess2Slide + .05f, () => { if (session == _screenSession) paintMarks(); });
                VersusAfter(session, Chess2Slide + .25f, () => { if (session != _screenSession) return; if (game.IsOver) finish(); else beginTurn(); });
            };

            // [O] Check "sweat drops" from the king (shared ChessSweat, as Chess Puzzles).
            if (!MotionInstant)
                StartCoroutine(ChessSweat(session, fxLayer, () =>
                {
                    if (Time.unscaledTime < sweatAfter) return null;
                    if (game.IsOver)
                    {
                        if (game.Reason != Chess2RefGame.ReasonCheckmate || Time.unscaledTime > sweatUntil) return null;
                    }
                    else if (!game.InCheck) return null;
                    return centre(game.KingSquare(game.WhiteToMove));
                }));

            beginTurn = () =>
            {
                if (session != _screenSession) return;
                if (game.IsOver) { finish(); return; }
                bool botTurn = game.IsBotTurn;
                bool redSeat = vsBot ? !botTurn : game.WhiteToMove;
                Color colour = redSeat ? VersusPlayerPage : VersusBotPage;
                bool changed = pageColor != colour; pageColor = colour;
                VersusBlend(session, backdrop, PaperPage, .5f);
                paintMarks(); refreshButtons();
                Debug.Log("ReferenceChess2 turn " + state());
                if (botTurn)
                {
                    PaperVersusSetSeat(seats, 2, Loc.T("Bot thinking"));
                    float started = Time.unscaledTime;
                    VersusAfter(session, .35f, () =>
                    {
                        if (session != _screenSession || !game.IsBotTurn) return;
                        int choice = game.ChooseMove(random);
                        Debug.Log("ReferenceChess2 botSearch depth=" + game.LastDepth + " nodes=" + game.LastNodes);
                        // [D] minimumCPUThinkTimeMs 1000.
                        float wait = Mathf.Max(0, Chess2RefGame.MinimumBotThinkMs / 1000f - (Time.unscaledTime - started));
                        VersusAfter(session, wait, () =>
                        {
                            if (session != _screenSession || !game.IsBotTurn || choice < 0) return;
                            dropPill(); apply(choice, true);
                        });
                    });
                }
                else
                {
                    if (vsBot) PaperVersusSetSeat(seats, 1, Loc.T("Your turn"));
                    if (changed && !vsBot) VersusAfter(session, .04f, () =>
                    {
                        if (session == _screenSession && !game.IsOver && game.IsPlayerTurn && redSeat == (vsBot || game.WhiteToMove))
                            VersusYourTurn(session, page, redSeat ? VersusArcCoral : VersusArcBlue, .13f, !vsBot && !redSeat);
                    });
                    inputOpen = true; refreshButtons();
                }
            };

            finish = () =>
            {
                if (session != _screenSession || !game.IsOver) return;
                inputOpen = false; dropArc(); dropPill(); refreshButtons(); PaperVersusSetSeat(seats, 0, "");
                BoardKitShowPanel(offerRed, false); if (offerBlue != null) BoardKitShowPanel(offerBlue, false);
                if (undo != null) undo.SetActive(false);
                int outcome;
                if (game.Result == Chess2RefGame.Draw) outcome = 3;
                else
                {
                    bool whiteWon = game.Result == Chess2RefGame.WhiteWins;
                    outcome = vsBot ? (whiteWon == game.PlayerWhite ? 1 : 2) : (whiteWon ? 1 : 2);
                }
                if (!save.counted)
                {
                    if (vsBot) { if (outcome == 1) save.youWins++; else if (outcome == 2) save.botWins++; else save.draws++; }
                    else { if (outcome == 1) save.redWins++; else if (outcome == 2) save.blueWins++; else save.draws++; }
                    save.games++; save.counted = true; game.WriteTo(save); SaveStore.Write(key, save);
                }
                int analyticsPieces = game.PieceCount(vsBot ? game.PlayerWhite : true);
                if (outcome == 3) AnalyticsDraw(id, analyticsPieces); else if (outcome == 1) AnalyticsWin(id, analyticsPieces); else AnalyticsLoss(id, analyticsPieces);
                string[] words = { "", "Checkmate!", "Stalemate", "Draw by repetition", "50 moves without progress", "Not enough pieces to mate", "Draw agreed" };
                Debug.Log("ReferenceChess2 end outcome=" + outcome + " " + state());
                // [O] sweat drops keep coming from a mated king for about 2 s.
                if (game.Reason == Chess2RefGame.ReasonCheckmate) { paintMarks(); sweatUntil = Time.unscaledTime + Chess2Slide + 2f; }
                Action playAgain = () =>
                {
                    _chess2Ref = null; save.moves = null; save.drawAgreed = false; save.counted = false; SaveStore.Write(key, save);
                    ShowReferenceChess2();
                    AnalyticsNextLevel(id);
                };
                BoardKitGameOver(session, page, "Chess2.Banner", words[Mathf.Clamp(game.Reason, 0, words.Length - 1)], .35f, 3f,
                    () => VersusRoundEnd("Chess2", outcome, vsBot, playAgain, () => BackToLobby(id)));
            };

            refreshButtons();
            Debug.Log("ReferenceChess2 enter " + state());
            // Neutral page for 0.45 s, then the first turn (as Reversi/Mancala).
            VersusAfter(session, .45f, beginTurn);
        }

        // ---- Board kit shared by the Chess and Checkers reference screens ----
        // [D] Both prefabs draw the same 'Scacchiera' mesh: 8 x 8 squares with
        // materials ScacchieraBianca2 #F1DCC0 (light, a8 light) and
        // ScacchieraSfondo2 #BC9774 (dark), plus ScacchieraBordo #000000 as a
        // frame 0.4 squares wide (mesh extent 4.4). The camera is centred on
        // the board; GameScaler fits CameraTargetWidth squares across the
        // screen (Chess 8.2, Checkers 8.5) while the screen is narrower than
        // MaxCameraAspect (0.5 / 0.6). [I] On wider screens the visible width
        // grows with the aspect; the board shrinks only if the frame would run
        // under the top HUD. The side frame runs off the screen edges [D].
        // Paper look (colours only; the geometry above is unchanged). Chess uses PvChess*, Checkers its own squares.
        private static readonly Color BoardKitLight = new Color32(238, 222, 190, 255);
        private static readonly Color BoardKitDark = new Color32(176, 120, 78, 255);
        private static readonly Color BoardKitDot = new Color32(48, 34, 40, 215);        // legal move: dark ink, clearly visible
        private static readonly Color BoardKitInvalid = new Color32(206, 56, 72, 235);   // blocked move: red
        private const float BoardKitDotSize = .40f;                                      // small dot (was a 0.83 square wash)
        private static readonly Color BoardKitGameRed = new Color32(122, 31, 61, 255), BoardKitGameRedLip = new Color32(92, 20, 44, 255);
        private static readonly Color BoardKitGameBlue = new Color32(47, 101, 144, 255), BoardKitGameBlueLip = new Color32(34, 78, 114, 255);

        // [D] OfferDraw/EndTurn buttons and the Undo power button sit 0.392 H
        // below the screen centre (Chess canvas -842 / 2150; Checkers -250 of a
        // 640-unit-high canvas); Undo ~0.17 H right of the centre, ~0.07 H wide.
        private float BoardKitControlsY { get { return Mathf.Min(ReviewHeight * .892f, ReviewHeight - 120); } }
        private float BoardKitUndoSize { get { return Mathf.Clamp(ReviewHeight * .071f, 88, 116); } }
        private float BoardKitUndoX { get { return Mathf.Min(360 + ReviewHeight * .172f, 720 - BoardKitUndoSize / 2 - 12); } }

        // Returns the 8 x 8 field (square size cell, field top y).
        private RectTransform BoardKitBoard(RectTransform page, string prefix, float targetWidth, float maxAspect, float minTop, Color shadow, Vector2 shadowOffset,
            Color lightSquare, Color darkSquare, out float cell, out float top)
        {
            float H = ReviewHeight;
            float visible = targetWidth * Mathf.Max(1f, 720f / H / maxAspect);
            cell = 720f / visible;
            if (H / 2 - 4.4f * cell < minTop) cell = Mathf.Max(40, Mathf.Min(cell, (H - 2 * minTop) / 8.8f));
            float rim = .4f * cell, left = 360 - 4 * cell;
            top = H / 2 - 4 * cell;
            if (shadow.a > 0)
            {
                // Checkers 'Ombra': quad 9.14 x 8.96 squares, offset (+0.17, -0.08) [D].
                var s = Panel(page, shadow); s.name = prefix + ".BoardShadow"; s.GetComponent<Image>().raycastTarget = false;
                Place(s, 360 + shadowOffset.x * cell - 4.57f * cell, H / 2 + shadowOffset.y * cell - 4.48f * cell, 9.14f * cell, 8.96f * cell);
            }
            float fx0 = Mathf.Max(0, left - rim), fx1 = Mathf.Min(720, left + 8 * cell + rim);
            PaperVersusWood(page, prefix + ".Board", fx0, top - rim, fx1 - fx0, 8 * cell + 2 * rim, rim);
            var well = Panel(page, new Color32(40, 26, 24, 255)); well.name = prefix + ".Well"; well.GetComponent<Image>().raycastTarget = false;
            Place(well, left - 5, top - 5, 8 * cell + 10, 8 * cell + 10);
            var field = new GameObject(prefix + ".Field", typeof(RectTransform)).GetComponent<RectTransform>();
            field.SetParent(page, false); Place(field, left, top, cell * 8, cell * 8);
            for (int d = 0; d < 64; d++)
            {
                int r = d / 8, c = d % 8;
                var square = Panel(field, (r + c) % 2 == 0 ? lightSquare : darkSquare); square.name = prefix + ".Square." + d;
                square.GetComponent<Image>().raycastTarget = false;
                Place(square, c * cell, r * cell, cell, cell);
            }
            return field;
        }

        private static RectTransform BoardKitLayer(RectTransform parent, string name, float size)
        {
            var layer = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            layer.SetParent(parent, false); Place(layer, 0, 0, size, size);
            return layer;
        }

        // Seat panel [D OfferDraw*/EndTurn* geometry]: caption centred 0.329 H
        // and a button 0.225 H x 0.073 H centred 0.392 H below the screen
        // centre in the seat colour (GameRed / GameBlue); the top seat's copy is
        // the same panel turned 180 degrees about the screen centre. Starts
        // hidden; show/hide with BoardKitShowPanel. A soft dark pill behind the
        // caption keeps it readable on the coral/blue turn pages [I contrast].
        private RectTransform BoardKitSeatPanel(RectTransform page, string name, bool topSeat, string caption, string label, Action tap)
        {
            float H = ReviewHeight;
            var holder = new GameObject(name + ".Panel", typeof(RectTransform), typeof(CanvasGroup)).GetComponent<RectTransform>();
            holder.SetParent(page, false); Place(holder, 0, 0, 720, H);
            holder.pivot = new Vector2(.5f, .5f); holder.anchoredPosition += new Vector2(360, -H / 2);
            if (topSeat) holder.localRotation = Quaternion.Euler(0, 0, 180);
            float bw = Mathf.Clamp(.225f * H, 280, 400), bh = Mathf.Clamp(.073f * H, 84, 120);
            float by = BoardKitControlsY, cy = by - (.392f - .329f) * H;
            float font = Mathf.Clamp(.02f * H, 24, 32);
            var backing = Panel(holder, new Color(.14f, .1f, .15f, .86f)); backing.name = "Backing"; backing.GetComponent<Image>().raycastTarget = false;
            Place(backing, 120, cy - font * .9f, 480, font * 1.8f); ReviewPlate(backing, new Color(.14f, .1f, .15f, .86f), Mathf.RoundToInt(font * .9f));
            var text = ReviewText(holder, Loc.T(caption), 130, cy - font * .9f, 460, font * 1.8f, Mathf.RoundToInt(font), Color.white);
            text.alignment = TextAnchor.MiddleCenter; text.raycastTarget = false; text.name = "Caption";
            text.resizeTextForBestFit = true; text.resizeTextMinSize = 16; text.resizeTextMaxSize = Mathf.RoundToInt(font);
            var button = ShellLipButton(holder, name, label, topSeat ? BoardKitGameBlue : BoardKitGameRed, topSeat ? BoardKitGameBlueLip : BoardKitGameRedLip,
                360 - bw / 2, by - bh / 2, bw, bh, tap, Mathf.RoundToInt(Mathf.Clamp(bh * .36f, 28, 40)));
            var words = button.GetComponentInChildren<Text>(); if (words != null) words.name = "Label";
            UiMotion.Ensure<BoardKitFade>(holder.gameObject);
            holder.gameObject.SetActive(false);
            return holder;
        }

        private RectTransform BoardKitOfferPanel(RectTransform page, string name, bool topSeat, Action tap)
        {
            return BoardKitSeatPanel(page, name, topSeat, "No progress lately?", "Offer a draw", tap);
        }

        private void BoardKitShowPanel(RectTransform panel, bool show)
        {
            if (panel == null) return;
            UiMotion.Ensure<BoardKitFade>(panel.gameObject).Set(show, MotionInstant);
        }

        private static void BoardKitOfferState(RectTransform panel, bool offered)
        {
            if (panel == null) return;
            var labels = panel.GetComponentsInChildren<Text>(true);
            foreach (var t in labels)
            {
                if (t.name == "Label") t.text = Loc.T(offered ? "Offered - tap to cancel" : "Offer a draw");
                if (t.name == "Caption") t.text = Loc.T(offered ? "Waiting for the other player" : "No progress lately?");
            }
        }

        // [D] JTransition on the OfferDraw/EndTurn panels: entry after 0.3 s over
        // 0.2 s, opacity 0 -> 1 and scale 0.99 -> 1 on an ease-out curve (key
        // slopes 2 / 0); exit opacity 1 -> 0 over 0.2 s (slopes 0 / 0), then
        // disabled. Unscaled time (timeIndependent 1).
        private sealed class BoardKitFade : MonoBehaviour
        {
            public bool Shown;
            private CanvasGroup _group;
            private float _time, _from, _to, _delay;
            private bool _showing;

            public void Set(bool show, bool instant)
            {
                if (_group == null) _group = UiMotion.Ensure<CanvasGroup>(gameObject);
                if (show == Shown && !instant) return;
                Shown = show;
                _group.blocksRaycasts = _group.interactable = show;
                if (instant || (!show && !gameObject.activeSelf))
                {
                    enabled = false; _group.alpha = show ? 1 : 0; transform.localScale = Vector3.one;
                    gameObject.SetActive(show);
                    return;
                }
                bool wasActive = gameObject.activeSelf;
                _showing = show; _time = 0; _delay = show ? .3f : 0;
                _from = wasActive ? _group.alpha : 0; _to = show ? 1 : 0;
                if (show)
                {
                    gameObject.SetActive(true); _group.alpha = _from;
                    if (!wasActive) transform.localScale = new Vector3(.99f, .99f, 1);
                }
                enabled = true;
            }

            private void Update()
            {
                if (_group == null) { enabled = false; return; }
                _time += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01((_time - _delay) / .2f);
                float e = _showing ? 1 - (1 - t) * (1 - t) : t * t * (3 - 2 * t);
                _group.alpha = Mathf.Lerp(_from, _to, e);
                if (_showing) { float s = Mathf.Lerp(.99f, 1, e); transform.localScale = new Vector3(s, s, 1); }
                if (t >= 1)
                {
                    enabled = false;
                    if (!_showing) gameObject.SetActive(false);
                }
            }
        }

        // Game-over popup [D 66_CHESS2 GameOver]: full-screen cover #04003896,
        // a dark glow (#070707 @73 %) behind the result title 0.134 H from the
        // top, and a coral button (#DE8F6E, lip #D17F5E) 0.13 H above the
        // bottom edge. Our wording; the button opens the shared result screen,
        // which also follows by itself after autoAfter seconds [I]. Fades in
        // (duration [I]; the Transizione values were not decoded).
        private void BoardKitGameOver(int session, RectTransform page, string name, string title, float delay, float autoAfter, Action next)
        {
            bool done = false;
            Action proceed = () => { if (done || session != _screenSession) return; done = true; if (next != null) next(); };
            VersusAfter(session, MotionInstant ? 0 : delay, () =>
            {
                if (session != _screenSession) return;
                float H = ReviewHeight;
                var cover = Panel(page, new Color32(4, 0, 56, 150)); cover.name = name;
                Place(cover, 0, 0, 720, H); cover.GetComponent<Image>().raycastTarget = true;
                var group = UiMotion.Ensure<CanvasGroup>(cover.gameObject);
                float gy = .122f * H, gw = .821f * H, gh = .196f * H;
                for (int i = 0; i < 3; i++)
                {
                    float k = 1 - i * .18f;
                    var glow = Panel(cover, new Color32(7, 7, 7, 62)); glow.name = name + ".Glow"; glow.GetComponent<Image>().sprite = ReviewDisc();
                    glow.GetComponent<Image>().raycastTarget = false;
                    Place(glow, 360 - gw * k / 2, gy - gh * k / 2, gw * k, gh * k);
                }
                float th = Mathf.Max(80, .0623f * H);
                var label = ReviewText(cover, Loc.T(title), 20, .1335f * H - th / 2, 680, th, Mathf.RoundToInt(Mathf.Clamp(.045f * H, 44, 72)), Color.white);
                label.alignment = TextAnchor.MiddleCenter; label.raycastTarget = false; label.name = name + ".Title";
                label.resizeTextForBestFit = true; label.resizeTextMinSize = 28; label.resizeTextMaxSize = Mathf.RoundToInt(Mathf.Clamp(.045f * H, 44, 72));
                float bw = Mathf.Clamp(.1427f * H, 220, 260), bh = Mathf.Clamp(.0789f * H, 88, 126);
                ShellLipButton(cover, name + ".Continue", "Continue", new Color32(222, 143, 110, 255), new Color32(209, 127, 94, 255),
                    360 - bw / 2, H - .13f * H - bh / 2, bw, bh, proceed, 40);
                if (!MotionInstant)
                {
                    group.alpha = 0;
                    VersusAnimate(session, 0, .25f, t => { if (group != null) group.alpha = t; }, () => { if (group != null) group.alpha = 1; });
                }
                VersusAfter(session, autoAfter, proceed);
            });
        }

        // Punch scale up and back (APK JindoTween.Punch on promotion: 1.2x, 0.3 s).
        private void BoardKitPunch(int session, RectTransform rect, float scale, float duration)
        {
            Vector3 baseScale = rect.localScale;
            VersusAnimate(session, 0, duration, t =>
            {
                if (rect == null) return;
                float k = 1 + (scale - 1) * Mathf.Sin(t * Mathf.PI);
                rect.localScale = new Vector3(baseScale.x * k, baseScale.y * k, 1);
            }, () => { if (rect != null) rect.localScale = baseScale; });
        }
    }
}
