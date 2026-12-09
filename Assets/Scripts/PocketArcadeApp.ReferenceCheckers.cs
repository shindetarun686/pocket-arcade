using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PocketArcade
{
    // Checkers (23_DAMA) versus screen. No recording exists; layout, timings
    // and colours follow the decoded 23_DAMA prefab (UIReview/
    // apk-ui-analysis-20261130/23_DAMA-match.md); boards, pieces, crowns,
    // selector and effects are drawn here (no original sprites or text).
    // [D] Board: the shared BoardKit 'Scacchiera' (GameScaler 8.5 squares
    //   across, max aspect 0.6) with the 'Ombra' shadow #00000021. PezzoDama:
    //   RED seat #FFFFFF, BLUE seat #424952, disc 0.77 squares (Snake_Corpo
    //   2.56 u x 0.3), shadow #00000026 offset (+0.08, -0.09) squares, faint
    //   ring #0000000B; King marker 'Corona' black, ~0.30 x 0.26 squares;
    //   'Selettore' (black blade ring, 1.06 squares, shadow #0000001B offset
    //   (+0.10, -0.09)) spinning (Rotazione z -1.5) on pieces that must
    //   capture; move dots #DBB275 @60 %, 0.83 squares; no move highlight and
    //   no particle system in the prefab; piece slide 0.4 s (Muovi); 0.8 s
    //   between the bot's chained jumps; turn starts after 1 s; page colour
    //   per turn (Colore); EndTurn / OfferDraw panels per seat (GameRed /
    //   GameBlue buttons 0.39 H below the centre, JTransition fades); Undo
    //   power button; settings card with one rule toggle (compulsory capture,
    //   default on); pvpScorePosition 2, pvpExitPosition 0, gameColor #7D5360.
    // [I] crown and blade drawing, the spin unit (turns per second), slide
    //   curve, toast wording, rule chip, starter alternation, the bot's draw
    //   answer, the reason popup for draws/blocked games. UI/UX Pro Max:
    //   mandatory pieces marked by motion + shape (not colour alone), a light
    //   crown outline on dark pieces (non-text contrast), visible rule state,
    //   labelled buttons, instant state under MotionInstant.
    public sealed partial class PocketArcadeApp
    {
        private CheckersRefGame _checkersRef;
        private const string CheckersRefKey = "checkers.v1";
        // Settings popup toggle ("compulsory capture"), 1 = on (APK default true).
        private const string CheckersForcedKey = "pref.checkers.forcedCapture";
        // Paper look: cream and charcoal pieces on cream / burgundy squares, gold crowns.
        private static readonly Color[] CheckersFace = { new Color32(246, 240, 226, 255), new Color32(64, 62, 72, 255) };   // [D] coloreRosso / coloreBlu
        private static readonly Color CheckersSquareLight = new Color32(238, 224, 190, 255);
        private static readonly Color CheckersSquareDark = new Color32(122, 36, 62, 255);
        private static readonly Color CheckersCrown = new Color32(232, 176, 52, 255);
        private const float CheckersSlide = .4f, CheckersChainGap = .8f, CheckersTurnDelay = 1f;
        private const float CheckersTargetWidth = 8.5f, CheckersMaxAspect = .6f;   // [D] GameScaler
        private const float CheckersPiece = .768f, CheckersSelector = 1.062f;      // [D] sprite size x scale, in squares
        private const float CheckersSpin = -540f;                                  // [D] Rotazione z -1.5; [I] read as turns per second

        // For the lead: PLAY VS. BOT / PLAY VS. FRIEND on the setup screen.
        private void SetReferenceCheckersMode(bool vsBot) { SaveStore.SetInt(CheckersRefKey + ".mode", vsBot ? 1 : 0); }
        private static bool ReferenceCheckersForced() { return SaveStore.GetInt(CheckersForcedKey, 1) != 0; }

        private void ShowReferenceCheckers()
        {
            int session = ++_screenSession;
            const string id = "23_DAMA";
            int tier = CheckersRefGame.ClampTier(ReferenceDifficultyFor(id));
            bool vsBot = SaveStore.GetInt(CheckersRefKey + ".mode", 1) != 0;
            bool forcedSetting = ReferenceCheckersForced();
            string key = CheckersRefKey + "." + tier;
            var random = new System.Random(MotionInstant ? 23 : Environment.TickCount);
            var save = SaveStore.Load<CheckersRefSave>(key);
            if (save == null || save.version != 1) save = new CheckersRefSave();
            if (_checkersRef == null || _checkersRef.Tier != tier || _checkersRef.VsBot != vsBot)
            {
                _checkersRef = null;
                try { if (save.cells != null && save.vsBot == vsBot) _checkersRef = CheckersRefGame.FromSave(save); }
                catch (ArgumentException) { _checkersRef = null; }
            }
            // A finished game was already presented; a new game uses the current rule setting.
            if (_checkersRef == null || _checkersRef.IsOver)
            {
                _checkersRef = new CheckersRefGame(tier, vsBot, forcedSetting, save.nextStarter);
                save.counted = false;
            }
            var game = _checkersRef;
            game.WriteTo(save); SaveStore.Write(key, save);

            Action restart = () =>
            {
                _checkersRef = null; save.cells = null; save.counted = false; SaveStore.Write(key, save);
                ShowReferenceCheckers();
            };

            float H = ReviewHeight;
            var page = ReviewPage(PaperPage, "Reference.Checkers.Paper");
            var backdrop = VersusPagePaint(page, "Checkers.PageColour", PaperPage);
            _back = () => BackToLobby(id);
            Text[] scores;
            if (vsBot)
            {
                scores = PaperVersusHeader(page, "Checkers", StrengthNames[tier], game.Count(CheckersRefGame.Red), game.Count(CheckersRefGame.Blue), "YOU", "BOT", () => BackToLobby(id),
                    () => VersusConfirm("Checkers", "Restart game?", "This game will be lost.", () => { restart(); AnalyticsRestart(id); }));
            }
            else scores = VersusFriendHud(page, "Checkers", 2, 0, game.Count(CheckersRefGame.Red), game.Count(CheckersRefGame.Blue), () => BackToLobby(id));

            float cell, top;
            var field = BoardKitBoard(page, "Checkers", CheckersTargetWidth, CheckersMaxAspect, vsBot ? 300 : 120, new Color32(0, 0, 0, 33), new Vector2(.17f, .08f), CheckersSquareLight, CheckersSquareDark, out cell, out top);
            // Seat strips (decoration plus the turn pill that replaces the old arc and pill).
            PaperVersusSeats seats = null;
            if (vsBot)
                seats = PaperVersusSeatStrips(page, "Checkers", top - .4f * cell - 78, top + 8.4f * cell + 14,
                    (parent, cx, cy) => PaperVersusDisc(parent, cx, cy, 44, CheckersFace[CheckersRefGame.Blue], new Color32(30, 28, 36, 255)),
                    (parent, cx, cy) => PaperVersusDisc(parent, cx, cy, 44, CheckersFace[CheckersRefGame.Red], new Color32(176, 160, 130, 255)));
            Func<int, Vector2> centre = sq => new Vector2((sq % 8 + .5f) * cell, (sq / 8 + .5f) * cell);
            // The rule is configured from the setup gear. The original runtime
            // gameplay capture has no extra status chip beneath the board.

            var markLayer = BoardKitLayer(field, "Checkers.Marks", cell * 8);
            var dotLayer = BoardKitLayer(field, "Checkers.Dots", cell * 8);
            var pieceLayer = BoardKitLayer(field, "Checkers.Pieces", cell * 8);

            var pieces = new Dictionary<int, RectTransform>();
            Func<int, int, RectTransform> makePiece = (sq, piece) =>
            {
                int side = CheckersRefGame.Owner(piece);
                var holder = new GameObject("Checkers.Piece." + sq, typeof(RectTransform)).GetComponent<RectTransform>();
                holder.SetParent(pieceLayer, false);
                var at = centre(sq); float d = cell * CheckersPiece;
                PlaceCentered(holder, at.x - d / 2, at.y - d / 2, d, d);
                Func<string, Color, float, float, float, Image> disc = (name, tint, x, y, size) =>
                {
                    var img = Panel(holder, tint); img.name = name; img.GetComponent<Image>().sprite = ReviewDisc(); img.GetComponent<Image>().raycastTarget = false;
                    Place(img, x, y, size, size); return img.GetComponent<Image>();
                };
                // [D] Ombra #00000026 offset (+0.078, -0.09) squares; flat face; Ring #0000000B, 0.675 squares, offset (-0.033, +0.033).
                disc("Shadow", new Color32(0, 0, 0, 38), cell * .078f, cell * .09f, d);
                disc("Face", CheckersFace[side], 0, 0, d);
                float ring = cell * .675f;
                disc("Ring", side == CheckersRefGame.Blue ? new Color32(255, 255, 255, 46) : new Color32(0, 0, 0, 30), (d - ring) / 2 - cell * .033f, (d - ring) / 2 - cell * .033f, ring);
                // [D] Corona: black, ~0.30 x 0.26 squares; [I] light outline on dark pieces (non-text contrast).
                var crown = new GameObject("Crown", typeof(RectTransform), typeof(CanvasRenderer), typeof(CheckersCrownGraphic)).GetComponent<CheckersCrownGraphic>();
                crown.transform.SetParent(holder, false); crown.raycastTarget = false; crown.color = CheckersCrown;
                crown.Outline = new Color32(96, 64, 16, 255);
                float cw = cell * .36f;
                Place(crown.rectTransform, (d - cw) / 2, (d - cw) / 2 - cell * .01f, cw, cw);
                crown.gameObject.SetActive(CheckersRefGame.IsKing(piece));
                if (!vsBot && side == CheckersRefGame.Blue) holder.localRotation = Quaternion.Euler(0, 0, 180);
                pieces[sq] = holder;
                return holder;
            };
            Action buildPieces = () =>
            {
                foreach (var p in pieces.Values) if (p != null) Destroy(p.gameObject);
                pieces.Clear();
                for (int sq = 0; sq < 64; sq++) if (game.Cell(sq) != CheckersRefGame.Empty) makePiece(sq, game.Cell(sq));
            };
            buildPieces();

            bool inputOpen = false;
            int selected = -1;
            RectTransform pill = null;
            Action<int> humanTap = null;
            Action beginTurn = null, finish = null, refreshButtons = null, showMandatory = null;
            Action<int, int, bool> applyStep = null;
            float lastToast = -10;
            for (int sq = 0; sq < 64; sq++)
            {
                if (!CheckersRefGame.Dark(sq)) continue;
                int at = sq; var c = centre(sq);
                var target = ReviewButton(field, "Checkers.Cell." + sq, "", new Color(1, 1, 1, 0), () => { if (humanTap != null) humanTap(at); },
                    c.x - cell / 2, c.y - cell / 2, cell, cell);
                target.transition = Selectable.Transition.None;
            }

            Func<string> state = () => "mode=" + (vsBot ? "bot" : "friend") + " tier=" + tier + " forced=" + (game.Forced ? 1 : 0)
                + " plies=" + game.Plies + " turn=" + (game.IsOver ? "over" : vsBot ? (game.IsBotTurn ? "bot" : "you") : (game.Current == CheckersRefGame.Red ? "red" : "blue"))
                + " chain=" + game.ChainSquare + " red=" + game.Count(CheckersRefGame.Red) + " blue=" + game.Count(CheckersRefGame.Blue)
                + " result=" + game.Result + " reason=" + game.Reason + " undos=" + game.UndosLeft + " quiet=" + game.QuietPlies
                + " drawOffer=" + (game.DrawOfferAvailable ? 1 : 0);
            Action<string, string> toast = (text, keyword) =>
            {
                if (Time.unscaledTime - lastToast < 1.6f && !MotionInstant) return;
                lastToast = Time.unscaledTime; ShellToast(page, text, keyword, 1.5f);
            };

            // Mandatory selector [D MarkAsMandatory / Selettore]: a black blade ring
            // (1.06 squares) with a faint offset shadow, spinning clockwise.
            var spinners = new List<RectTransform>();
            showMandatory = () =>
            {
                foreach (var s in spinners) if (s != null) Destroy(s.gameObject);
                spinners.Clear();
                if (game.IsOver || (vsBot && !game.IsPlayerTurn)) return;
                foreach (int sq in game.MandatoryPieces())
                {
                    var at = centre(sq); float d = cell * CheckersSelector;
                    for (int layer = 0; layer < 2; layer++)
                    {
                        bool shade = layer == 0;
                        var blade = new GameObject(shade ? "Checkers.Mandatory.Shadow." + sq : "Checkers.Mandatory." + sq,
                            typeof(RectTransform), typeof(CanvasRenderer), typeof(CheckersBladeGraphic)).GetComponent<CheckersBladeGraphic>();
                        blade.transform.SetParent(markLayer, false); blade.raycastTarget = false;
                        blade.color = shade ? (Color)new Color32(0, 0, 0, 27) : (Color)new Color32(236, 188, 64, 255);
                        float ox = shade ? cell * .097f : 0, oy = shade ? cell * .09f : 0;
                        PlaceCentered(blade.rectTransform, at.x - d / 2 + ox, at.y - d / 2 + oy, d, d);
                        if (!MotionInstant)
                        {
                            var fx = blade.gameObject.AddComponent<NutsFxParticle>();
                            fx.Velocity = Vector2.zero; fx.Gravity = 0; fx.Spin = CheckersSpin; fx.Life = 3600; fx.FadeIn = .2f; fx.FadeOut = .01f;
                            fx.StartAlpha = blade.color.a;   // NutsFxParticle drives alpha; keep the 11 % shadow
                        }
                        spinners.Add(blade.rectTransform);
                    }
                }
            };

            Action clearSelection = () =>
            {
                if (selected >= 0) { RectTransform p; if (pieces.TryGetValue(selected, out p) && p != null) p.localScale = Vector3.one; }
                selected = -1;
                for (int i = dotLayer.childCount - 1; i >= 0; i--) Destroy(dotLayer.GetChild(i).gameObject);
            };
            Action<int> select = sq =>
            {
                clearSelection(); selected = sq;
                RectTransform p; if (pieces.TryGetValue(sq, out p) && p != null) p.localScale = Vector3.one * 1.1f;
                var steps = game.StepsFrom(sq);
                foreach (int s in steps)
                {
                    int to = s % 64;
                    var dot = Panel(dotLayer, new Color32(236, 190, 96, 255)); dot.name = "Checkers.Dot." + to;
                    dot.GetComponent<Image>().sprite = ReviewDisc(); dot.GetComponent<Image>().raycastTarget = false;
                    var at = centre(to); float d = cell * BoardKitDotSize;
                    PlaceCentered(dot, at.x - d / 2, at.y - d / 2, d, d);
                }
                Play(Sfx.Tap);
                Debug.Log("ReferenceCheckers select=" + sq + " targets=" + steps.Count);
            };

            PaperVersusTool undo = null;
            if (vsBot)
                undo = PaperVersusToolButton(page, "Checkers.Undo", "Undo", "Undo", BoardKitUndoX, BoardKitControlsY, BoardKitUndoSize, () =>
                {
                    if (session != _screenSession || !inputOpen || !game.CanUndo) return;
                    game.Undo(); clearSelection();
                    game.WriteTo(save); SaveStore.Write(key, save);
                    buildPieces(); showMandatory();
                    scores[0].text = game.Count(CheckersRefGame.Red).ToString(); scores[1].text = game.Count(CheckersRefGame.Blue).ToString();
                    Play(Sfx.Flip);
                    Debug.Log("ReferenceCheckers undo " + state());
                    refreshButtons();
                }, ShellBadge.Count, game.UndosLeft);

            // End-turn panels [D EndTurnRed / EndTurnBlue geometry and colours], wording independent.
            Action finishTurn = null;
            var endRed = BoardKitSeatPanel(page, "Checkers.EndTurn", false, "Keep jumping, or", "End turn", () => { if (finishTurn != null) finishTurn(); });
            var endBlue = vsBot ? null : BoardKitSeatPanel(page, "Checkers.EndTurn.Blue", true, "Keep jumping, or", "End turn", () => { if (finishTurn != null) finishTurn(); });

            bool offeredRed = false, offeredBlue = false; int declinedAt = -100;
            Action<bool> offer = null;
            var offerRed = BoardKitOfferPanel(page, "Checkers.OfferDraw", false, () => { if (offer != null) offer(true); });
            RectTransform offerBlue = vsBot ? null : BoardKitOfferPanel(page, "Checkers.OfferDraw.Blue", true, () => { if (offer != null) offer(false); });

            refreshButtons = () =>
            {
                if (undo != null)
                {
                    undo.SetActive(game.CanUndo && inputOpen);
                    if (undo.BadgeText != null) undo.BadgeText.text = game.UndosLeft.ToString();
                }
                bool humanChain = inputOpen && game.CanFinish;
                bool showOffer = !humanChain && game.DrawOfferAvailable && (vsBot ? inputOpen && game.Plies - declinedAt >= CheckersRefGame.DrawOfferPlies : true);
                BoardKitShowPanel(endRed, humanChain && game.Current == CheckersRefGame.Red);
                BoardKitShowPanel(endBlue, humanChain && game.Current == CheckersRefGame.Blue);
                BoardKitShowPanel(offerRed, showOffer); BoardKitShowPanel(offerBlue, showOffer);
                BoardKitOfferState(offerRed, offeredRed); if (offerBlue != null) BoardKitOfferState(offerBlue, offeredBlue);
            };

            Action dropArc = () => VersusDropTurnArc(session, page, .3f);
            Action dropPill = () => { var p = pill; pill = null; VersusEndThinking(session, p, .25f, 0); };
            Color pageColor = BoardKitNeutral;
            Action<int> afterTurnEnded = null;

            offer = red =>
            {
                if (session != _screenSession || game.IsOver || !game.DrawOfferAvailable) return;
                if (vsBot)
                {
                    if (!inputOpen) return;
                    bool accepted = game.BotAcceptsDraw();
                    Debug.Log("ReferenceCheckers drawOffer accepted=" + accepted + " " + state());
                    if (accepted) { game.AgreeDraw(); game.WriteTo(save); SaveStore.Write(key, save); inputOpen = false; clearSelection(); finish(); }
                    else { declinedAt = game.Plies; toast("The bot wants to keep playing", "keep playing"); refreshButtons(); }
                    return;
                }
                if (red) offeredRed = !offeredRed; else offeredBlue = !offeredBlue;
                Play(Sfx.Tap);
                Debug.Log("ReferenceCheckers drawOffer red=" + offeredRed + " blue=" + offeredBlue);
                if (offeredRed && offeredBlue) { game.AgreeDraw(); game.WriteTo(save); SaveStore.Write(key, save); inputOpen = false; clearSelection(); finish(); return; }
                refreshButtons();
            };

            finishTurn = () =>
            {
                if (session != _screenSession || !inputOpen || !game.CanFinish) return;
                inputOpen = false; clearSelection();
                game.FinishTurn(); game.WriteTo(save); SaveStore.Write(key, save);
                Play(Sfx.Tap);
                Debug.Log("ReferenceCheckers endTurn " + state());
                refreshButtons();
                afterTurnEnded(1);
            };

            humanTap = sq =>
            {
                if (session != _screenSession || !inputOpen || game.IsOver || !game.IsPlayerTurn) return;
                int piece = game.Cell(sq);
                bool own = piece != CheckersRefGame.Empty && CheckersRefGame.Owner(piece) == game.Current;
                if (game.InChain)
                {
                    if (selected >= 0 && game.StepsFrom(selected).Contains(selected * 64 + sq)) { int from = selected; clearSelection(); applyStep(from, sq, false); return; }
                    if (sq != game.ChainSquare && game.Forced) toast("Keep capturing with the same piece", "same piece");
                    else if (sq != game.ChainSquare) toast("Jump again with the same piece, or end your turn", "end your turn");
                    return;
                }
                if (selected >= 0 && !own)
                {
                    if (game.StepsFrom(selected).Contains(selected * 64 + sq)) { int from = selected; clearSelection(); applyStep(from, sq, false); return; }
                    clearSelection(); return;
                }
                if (own)
                {
                    if (sq == selected) { clearSelection(); return; }
                    if (game.StepsFrom(sq).Count > 0) select(sq);
                    else
                    {
                        RectTransform p; if (pieces.TryGetValue(sq, out p) && p != null && !MotionInstant) UiMotion.Shake(p);
                        if (game.MandatoryPieces().Count > 0) toast("A capture is compulsory: move a marked piece", "compulsory");
                    }
                }
                else if (piece != CheckersRefGame.Empty) toast(vsBot ? "Those pieces belong to the bot" : "Wait for your turn to move those pieces", vsBot ? "bot" : "your turn");
                else if (selected < 0) toast("Choose one of your pieces first", "your pieces");
            };

            Action<RectTransform, Vector2, float, Action> slide = (rect, to, duration, done) =>
            {
                Vector2 from = rect.anchoredPosition;
                Vector2 target = new Vector2(to.x, -to.y);
                VersusAnimate(session, 0, duration, t =>
                {
                    if (rect == null) return;
                    float e = t * t * (3 - 2 * t);                       // ease in-out [I] (APK curve not decoded)
                    float lift = Mathf.Sin(t * Mathf.PI) * cell * .12f;   // a small hop for jumps and moves
                    rect.anchoredPosition = Vector2.Lerp(from, target, e) + new Vector2(0, lift);
                }, done);
            };

            applyStep = (from, to, byBot) =>
            {
                if (session != _screenSession || game.IsOver) return;
                inputOpen = false; dropArc(); offeredRed = offeredBlue = false;
                int moverPiece = game.Cell(from);
                var step = game.Step(from, to);
                game.WriteTo(save); SaveStore.Write(key, save);
                RectTransform mover; pieces.TryGetValue(from, out mover); pieces.Remove(from);
                RectTransform victim = null;
                if (step.Captured >= 0) { pieces.TryGetValue(step.Captured, out victim); pieces.Remove(step.Captured); }
                if (mover != null)
                {
                    pieces[to] = mover; mover.name = "Checkers.Piece." + to; mover.SetAsLastSibling(); mover.localScale = Vector3.one;
                    var dest = centre(to);
                    slide(mover, dest, CheckersSlide, () =>
                    {
                        if (mover == null) return;
                        mover.anchoredPosition = new Vector2(dest.x, -dest.y);
                        if (step.Promoted)
                        {
                            // [D] Corona shown on promotion; its Transizione values were not decoded, so the pop is [I].
                            var crown = mover.Find("Crown") as RectTransform;
                            if (crown != null) { crown.gameObject.SetActive(true); BoardKitPunch(session, crown, 1.25f, .3f); }
                        }
                    });
                }
                if (victim != null)
                {
                    // [D] no particle system in the 23_DAMA prefab: the jumped piece is removed (timing [I]).
                    var gone = victim;
                    VersusAfter(session, CheckersSlide * .6f, () => { if (gone != null) { gone.gameObject.SetActive(false); Destroy(gone.gameObject); } });
                }
                Play(step.Captured >= 0 ? Sfx.Pop : Sfx.Place);
                if (step.Promoted) VersusAfter(session, CheckersSlide, () => Play(Sfx.Good));
                scores[0].text = game.Count(CheckersRefGame.Red).ToString(); scores[1].text = game.Count(CheckersRefGame.Blue).ToString();
                foreach (var s in spinners) if (s != null) Destroy(s.gameObject);
                spinners.Clear();
                Debug.Log("ReferenceCheckers step=" + from + "-" + to + " by=" + (byBot ? "bot" : vsBot ? "you" : CheckersRefGame.Owner(moverPiece) == CheckersRefGame.Red ? "red" : "blue")
                    + " capture=" + (step.Captured >= 0 ? 1 : 0) + " king=" + (step.Promoted ? 1 : 0) + " chain=" + (step.ChainContinues ? 1 : 0) + " " + state());
                VersusAfter(session, CheckersSlide + .05f, () =>
                {
                    if (session != _screenSession) return;
                    if (step.ChainContinues)
                    {
                        if (byBot) return;   // the bot's own loop plays the next jump
                        inputOpen = true; select(to); showMandatory(); refreshButtons();
                        return;
                    }
                });
                if (step.TurnEnded) VersusAfter(session, CheckersSlide + .1f, () => afterTurnEnded(0));
            };

            afterTurnEnded = unused =>
            {
                if (session != _screenSession) return;
                if (game.IsOver) finish(); else beginTurn();
            };

            Action<int[], int> botPlay = null;
            botPlay = (seq, index) =>
            {
                if (session != _screenSession || game.IsOver || !game.IsBotTurn) return;
                if (index >= seq.Length)
                {
                    // An optional chain the bot chose to stop early.
                    if (game.CanFinish) { game.FinishTurn(); game.WriteTo(save); SaveStore.Write(key, save); Debug.Log("ReferenceCheckers endTurn by=bot " + state()); afterTurnEnded(0); }
                    return;
                }
                applyStep(seq[index - 1], seq[index], true);
                if (game.InChain && game.IsBotTurn) VersusAfter(session, CheckersChainGap, () => botPlay(seq, index + 1));
            };

            beginTurn = () =>
            {
                if (session != _screenSession) return;
                if (game.IsOver) { finish(); return; }
                clearSelection();
                bool botTurn = game.IsBotTurn;
                bool redSeat = game.Current == CheckersRefGame.Red;
                Color colour = redSeat ? VersusPlayerPage : VersusBotPage;
                bool changed = pageColor != colour; pageColor = colour;
                VersusBlend(session, backdrop, PaperPage, .5f);
                Debug.Log("ReferenceCheckers turn " + state());
                if (botTurn)
                {
                    showMandatory(); refreshButtons();
                    PaperVersusSetSeat(seats, 2, Loc.T("Bot thinking"));
                    VersusAfter(session, CheckersTurnDelay, () =>
                    {
                        if (session != _screenSession || !game.IsBotTurn) return;
                        var seq = game.ChooseSequence(random);
                        if (seq == null) return;
                        dropPill();
                        Debug.Log("ReferenceCheckers botSequence=" + string.Join(",", Array.ConvertAll(seq, x => x.ToString())));
                        botPlay(seq, 1);
                    });
                }
                else
                {
                    if (vsBot) PaperVersusSetSeat(seats, 1, Loc.T("Your turn"));
                    if (changed && !vsBot) VersusAfter(session, .04f, () =>
                    {
                        if (session == _screenSession && !game.IsOver && game.IsPlayerTurn && (game.Current == CheckersRefGame.Red) == redSeat)
                            VersusYourTurn(session, page, redSeat ? VersusArcCoral : VersusArcBlue, .13f, !vsBot && !redSeat);
                    });
                    inputOpen = true; showMandatory(); refreshButtons();
                    if (game.InChain) select(game.ChainSquare);
                }
            };

            finish = () =>
            {
                if (session != _screenSession || !game.IsOver) return;
                inputOpen = false; dropArc(); dropPill(); clearSelection(); showMandatory(); PaperVersusSetSeat(seats, 0, "");
                BoardKitShowPanel(endRed, false); BoardKitShowPanel(endBlue, false);
                BoardKitShowPanel(offerRed, false); BoardKitShowPanel(offerBlue, false);
                if (undo != null) undo.SetActive(false);
                int outcome = game.Result == CheckersRefGame.Draw ? 3 : game.Result == CheckersRefGame.RedWins ? 1 : 2;
                if (!save.counted)
                {
                    if (vsBot) { if (outcome == 1) save.youWins++; else if (outcome == 2) save.botWins++; else save.draws++; }
                    else { if (outcome == 1) save.redWins++; else if (outcome == 2) save.blueWins++; else save.draws++; }
                    save.nextStarter = 1 - game.Starter; save.counted = true; game.WriteTo(save); SaveStore.Write(key, save);
                }
                if (outcome == 3) AnalyticsDraw(id, game.Count(CheckersRefGame.Red)); else if (outcome == 1) AnalyticsWin(id, game.Count(CheckersRefGame.Red)); else AnalyticsLoss(id, game.Count(CheckersRefGame.Red));
                Debug.Log("ReferenceCheckers end outcome=" + outcome + " " + state());
                string[] words = { "", "", "No moves left!", "Too many moves without progress", "Draw agreed" };
                string word = words[Mathf.Clamp(game.Reason, 0, words.Length - 1)];
                Action playAgain = () =>
                {
                    _checkersRef = null; save.cells = null; save.counted = false; SaveStore.Write(key, save);
                    ShowReferenceCheckers();
                    AnalyticsNextLevel(id);
                };
                Action result = () => { if (session == _screenSession) VersusRoundEnd("Checkers", outcome, vsBot, playAgain, () => BackToLobby(id)); };
                // [D] the 23_DAMA prefab has no game-over popup of its own: a win by
                // capture goes straight to the shared result; blocked games and
                // draws get the BoardKit reason popup first [I].
                if (word.Length > 0) BoardKitGameOver(session, page, "Checkers.Banner", word, .4f, 3f, result);
                else VersusAfter(session, .7f, result);
            };

            refreshButtons();
            Debug.Log("ReferenceCheckers enter " + state());
            VersusAfter(session, .45f, beginTurn);
        }

        // Three-point crown for Kings (independent drawing, unit coordinates, y up).
        private sealed class CheckersCrownGraphic : MaskableGraphic
        {
            public Color Outline = Color.black;
            protected override void OnPopulateMesh(VertexHelper vh)
            {
                vh.Clear();
                var r = rectTransform.rect;
                Color outline = new Color(Outline.r, Outline.g, Outline.b, Outline.a * color.a);
                Vector2[] band = { new Vector2(.18f, .2f), new Vector2(.82f, .2f), new Vector2(.82f, .36f), new Vector2(.18f, .36f) };
                Vector2[][] spikes =
                {
                    new[] { new Vector2(.16f, .33f), new Vector2(.36f, .33f), new Vector2(.12f, .78f) },
                    new[] { new Vector2(.34f, .33f), new Vector2(.66f, .33f), new Vector2(.5f, .86f) },
                    new[] { new Vector2(.64f, .33f), new Vector2(.84f, .33f), new Vector2(.88f, .78f) },
                };
                SceMesh.Fan(vh, r, SceMesh.Expand(band, .05f), outline, Vector2.zero);
                foreach (var s in spikes) SceMesh.Fan(vh, r, SceMesh.Expand(s, .05f), outline, Vector2.zero);
                SceMesh.Fan(vh, r, band, color, Vector2.zero);
                foreach (var s in spikes) SceMesh.Fan(vh, r, s, color, Vector2.zero);
                Vector2[] tips = { new Vector2(.12f, .8f), new Vector2(.5f, .88f), new Vector2(.88f, .8f) };
                foreach (var t in tips) SceMesh.Fan(vh, r, SceMesh.Ellipse(t.x, t.y, .065f, .065f, 12), outline, Vector2.zero);
                foreach (var t in tips) SceMesh.Fan(vh, r, SceMesh.Ellipse(t.x, t.y, .04f, .04f, 12), color, Vector2.zero);
            }
        }

        // Spinning "must capture" marker (independent drawing of a blade ring:
        // a thin band just outside the piece with eight swept teeth that read
        // as turning clockwise). Unit coordinates, y up.
        private sealed class CheckersBladeGraphic : MaskableGraphic
        {
            protected override void OnPopulateMesh(VertexHelper vh)
            {
                vh.Clear();
                var r = rectTransform.rect;
                const int segments = 48;
                const float inner = .405f, band = .445f;
                for (int i = 0; i < segments; i++)
                {
                    float a0 = i * Mathf.PI * 2 / segments, a1 = (i + 1) * Mathf.PI * 2 / segments;
                    SceMesh.Fan(vh, r, new[]
                    {
                        new Vector2(.5f + Mathf.Cos(a0) * inner, .5f + Mathf.Sin(a0) * inner),
                        new Vector2(.5f + Mathf.Cos(a0) * band, .5f + Mathf.Sin(a0) * band),
                        new Vector2(.5f + Mathf.Cos(a1) * band, .5f + Mathf.Sin(a1) * band),
                        new Vector2(.5f + Mathf.Cos(a1) * inner, .5f + Mathf.Sin(a1) * inner),
                    }, color, Vector2.zero);
                }
                for (int k = 0; k < 8; k++)
                {
                    // Tooth: base on the band, tip swept forward (clockwise = decreasing angle).
                    float a = k * Mathf.PI / 4;
                    SceMesh.Fan(vh, r, new[]
                    {
                        new Vector2(.5f + Mathf.Cos(a + .30f) * (band - .01f), .5f + Mathf.Sin(a + .30f) * (band - .01f)),
                        new Vector2(.5f + Mathf.Cos(a - .02f) * (band - .01f), .5f + Mathf.Sin(a - .02f) * (band - .01f)),
                        new Vector2(.5f + Mathf.Cos(a - .16f) * .5f, .5f + Mathf.Sin(a - .16f) * .5f),
                    }, color, Vector2.zero);
                }
            }
        }
    }
}
