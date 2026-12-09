using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PocketArcade
{
    // Mancala (67_MANCALA) reference screen. No recording exists; geometry,
    // colours and timing come from the APK prefab 67_MANCALA / _TUTORIAL
    // (UIReview/apk-ui-analysis-20261126/67_MANCALA.md):
    // [D] slate camera #424952 (ortho 8.214); a vertical rounded board (black
    //   frame, #F1AD55 rim, #FFC477 face, faint drop shadow) scaled 0.9;
    //   RED pits in the right column (index 0 at the bottom, 1.6 apart, x +1.8)
    //   sowing up into the RED Mancala at the top (y +5.55); BLUE pits down the
    //   left column into the BLUE Mancala at the bottom; pits = black ring,
    //   #F14941 / #0BAFD6 bowl with a masked lighter #FF5F57 / #00C2F0 disc;
    //   Mancalas = black pill, #F14741 / #0AAFD6 pill, lighter pill; pit counts
    //   in #BE6227 beside each pit towards the centre, turned 90 degrees;
    //   48 cream #FFE9BD balls with black rims, a shadow and a white gloss;
    //   0.2 s between balls, 0.3 s ease-out flight (moveToCenterCurve);
    //   hole border flash (enterBallColor, 1.5 s back); capture star effect;
    //   FreeMove effect + "+1 Turn" pill on the Mancala; page colour change
    //   0.5 s (timeToChangeBackground); bot timeToPlay 2 s; tutorial score bar
    //   "You" red / "Bot" blue with the Mancala totals.
    // [F] isTwoPlayer, canPlayVsHuman, pvpScorePosition 2, pvpExitPosition 0.
    // [I] shared versus shell pieces (score bar, Your turn arc, Bot thinking,
    //   round end, friend HUD) as used by the recording-matched Reversi; ball
    //   heaping (the original uses 2D physics) and the flight lift are
    //   independently designed; the player (RED) opens the first game, then the
    //   opener alternates.
    public sealed partial class PocketArcadeApp
    {
        private MancalaRefGame _mancalaRef;
        private const string MancalaRefKey = "mancala.v2";
        private static readonly Color MancalaNeutral = new Color32(43, 23, 88, 255);
        // Paper look: warm wood board, dark carved pits and stores, glass marbles.
        private static readonly Color MancalaRim = new Color32(112, 66, 40, 150);
        private static readonly Color MancalaCount = new Color32(248, 226, 192, 255);
        private static readonly Color MancalaBall = new Color32(240, 232, 205, 255);
        private static readonly Color MancalaFrame = new Color32(54, 32, 24, 255);
        private static readonly Color MancalaPitFlash = new Color32(176, 124, 74, 255);
        private static readonly Color[] MancalaMarbles = {
            new Color32(240, 232, 205, 255), new Color32(212, 169, 74, 255), new Color32(194, 90, 107, 255),
            new Color32(94, 151, 205, 255), new Color32(91, 169, 138, 255) };
        private static readonly Color[] MancalaBowl = { new Color32(92, 52, 44, 255), new Color32(60, 58, 80, 255) };
        private static readonly Color[] MancalaBowlLight = { new Color32(124, 70, 60, 255), new Color32(92, 76, 112, 255) };
        private static readonly Color[] MancalaStoreFill = { new Color32(150, 62, 74, 255), new Color32(62, 100, 142, 255) };
        private static readonly Color[] MancalaStoreFlash = { new Color32(205, 112, 120, 255), new Color32(112, 160, 205, 255) };

        // For the lead: PLAY VS. BOT / PLAY VS. FRIEND on the setup screen.
        private void SetReferenceMancalaMode(bool vsBot) { SaveStore.SetInt(MancalaRefKey + ".mode", vsBot ? 1 : 0); }

        private void ShowReferenceMancala()
        {
            int session = ++_screenSession;
            const string id = "67_MANCALA";
            int tier = MancalaRefGame.ClampTier(ReferenceDifficultyFor(id));
            bool vsBot = SaveStore.GetInt(MancalaRefKey + ".mode", 1) != 0;
            string key = MancalaRefKey + "." + tier;
            var random = new System.Random(MotionInstant ? 67 : Environment.TickCount);
            var save = SaveStore.Load<MancalaRefSave>(key);
            if (save == null || save.version != 2) save = new MancalaRefSave();
            if (_mancalaRef == null || _mancalaRef.Tier != tier || _mancalaRef.VsBot != vsBot)
            {
                _mancalaRef = null;
                try { if (save.holes != null) _mancalaRef = MancalaRefGame.FromSave(save); }
                catch (ArgumentException) { _mancalaRef = null; }
                if (_mancalaRef != null && _mancalaRef.VsBot != vsBot) _mancalaRef = null;
            }
            // A finished game was already presented; the next visit deals a new one.
            if (_mancalaRef == null || _mancalaRef.IsOver)
            {
                _mancalaRef = new MancalaRefGame(tier, vsBot, save.nextStarter == 1 ? 1 : 0, random);
                save.counted = false;
            }
            var game = _mancalaRef;
            game.WriteTo(save); SaveStore.Write(key, save);

            Action restart = () =>
            {
                _mancalaRef = null; save.holes = null; save.counted = false; SaveStore.Write(key, save);
                ShowReferenceMancala();
            };

            float H = ReviewHeight;
            var page = ReviewPage(PaperPage, "Reference.Mancala");
            var backdrop = BoardPaperBackdrop(page, "Mancala.PageColour");

            // Header: vs Bot = Back, score bar (Mancala totals), Restart; friend = APK PvP layout.
            _back = () => BackToLobby(id);
            Text[] scores;
            if (vsBot)
            {
                scores = BoardPaperBar(page, "Mancala", () => BackToLobby(id),
                    () => VersusConfirm("Mancala", "Restart game?", "You will lose all your progress!", () => { restart(); AnalyticsRestart(id); }),
                    Loc.T("YOU"), game.Store(0).ToString(), Loc.T(StrengthNames[tier].ToUpperInvariant()), "VS", Loc.T("BOT"), game.Store(1).ToString());
            }
            else { scores = VersusFriendHud(page, "Mancala", 2, 0, game.Store(0), game.Store(1), () => BackToLobby(id)); BoardPaperFriendSwatches(page, "Mancala", 2, MancalaStoreFill[0], MancalaStoreFill[1]); }

            // Board geometry: prefab units x S px (S = board scale 0.9 x px per world unit).
            float top = vsBot ? 224 : 24, bottom = H - 22;
            float S = Mathf.Min(.9f * H / 16.43f, (bottom - top) / 13.9f);
            float cx = 360, cy = vsBot ? Mathf.Max(H / 2, top + 6.95f * S) : H / 2;
            Func<float, float, Vector2> at = (wx, wy) => new Vector2(cx + wx * S, cy - wy * S);
            var board = new GameObject("Mancala.Board", typeof(RectTransform)).GetComponent<RectTransform>();
            board.SetParent(page, false); Place(board, 0, 0, 720, H);
            Func<Transform, string, Color, Vector2, float, float, float, Image> plate = (parent, name, color, centre, w, h, radius) =>
            {
                var rect = Panel(parent, color); rect.name = name;
                ReviewPlate(rect, color, radius); rect.GetComponent<Image>().raycastTarget = false;
                PlaceCentered(rect, centre.x - w / 2, centre.y - h / 2, w, h);
                return rect.GetComponent<Image>();
            };
            Func<Transform, string, Color, Vector2, float, Image> disc = (parent, name, color, centre, d) =>
            {
                var rect = Panel(parent, color); rect.name = name;
                var image = rect.GetComponent<Image>(); image.sprite = ReviewDisc(); image.raycastTarget = false;
                PlaceCentered(rect, centre.x - d / 2, centre.y - d / 2, d, d);
                return image;
            };
            // Board: shadow 6.27 x 13.70 (+0.21, -0.18), frame 5.88 x 13.38, rim 5.51 x 13.00, face 5.25 x 12.71.
            BoardPaperWood(board, "Mancala.BoardFrame", at(0, 0).x - 2.942f * S, at(0, 0).y - 6.688f * S, 5.884f * S, 13.376f * S, .971f * S, 1, true);
            plate(board, "Mancala.BoardRim", MancalaRim, at(0, 0), 5.512f * S, 13.001f * S, .767f * S);
            BoardPaperWood(board, "Mancala.BoardFace", at(0, 0).x - 2.623f * S, at(0, 0).y - 6.356f * S, 5.246f * S, 12.712f * S, .664f * S, 1, false);

            // Hole centres (prefab units).
            var centres = new Vector2[MancalaRefGame.HoleCount];
            for (int k = 0; k < 6; k++) { centres[k] = at(1.8f, -4 + 1.6f * k); centres[7 + k] = at(-1.8f, 4 - 1.6f * k); }
            centres[MancalaRefGame.RedStore] = at(0, 5.55f); centres[MancalaRefGame.BlueStore] = at(0, -5.55f);

            var borders = new Image[MancalaRefGame.HoleCount];
            var counts = new Text[MancalaRefGame.HoleCount];
            for (int side = 0; side < 2; side++)
            {
                int store = MancalaRefGame.StoreOf(side);
                Vector2 c = centres[store];
                borders[store] = plate(board, "Mancala.Store." + store, MancalaFrame, c, 5.03f * S, 1.318f * S, .659f * S);
                plate(board, "Mancala.StoreFill." + store, MancalaStoreFill[side], c, 4.722f * S, 1.018f * S, .509f * S);
                plate(board, "Mancala.StoreLight." + store, MancalaBowlLight[side], c + new Vector2(.03f * S, .06f * S), 4.44f * S, .874f * S, .437f * S);
                for (int k = 0; k < 6; k++)
                {
                    int hole = MancalaRefGame.FirstPit(side) + k;
                    Vector2 p = centres[hole];
                    borders[hole] = disc(board, "Mancala.PitFrame." + hole, MancalaFrame, p, 1.434f * S);
                    var bowl = disc(board, "Mancala.PitBowl." + hole, MancalaBowl[side], p, 1.229f * S);
                    var mask = bowl.gameObject.AddComponent<Mask>(); mask.showMaskGraphic = true;
                    var light = disc(bowl.transform, "Light", MancalaBowlLight[side], Vector2.zero, 1.155f * S);
                    PlaceCentered(light.rectTransform, .614f * S + .27f * S - .578f * S, .614f * S + .21f * S - .578f * S, 1.155f * S, 1.155f * S);
                }
            }

            // Balls (independent heap layout; the original drops physics balls into each hole).
            var ballLayer = new GameObject("Mancala.Balls", typeof(RectTransform)).GetComponent<RectTransform>();
            ballLayer.SetParent(page, false); Place(ballLayer, 0, 0, 720, H);
            float ball = .3556f * S;
            Func<int, int, Vector2> slot = (hole, index) =>
            {
                Vector2 c = centres[hole];
                if (MancalaRefGame.IsStore(hole))
                {
                    int layer = index / 39, within = index % 39, column = within / 3, row = within % 3;
                    int offset = column == 0 ? 0 : ((column + 1) / 2) * (column % 2 == 1 ? 1 : -1);
                    float jx = ((index * 37) % 7 - 3) * .008f, jy = ((index * 53) % 7 - 3) * .008f;
                    return c + new Vector2((offset * .33f + layer * .165f + jx) * S, ((row - 1) * .29f + (column % 2 == 0 ? 0 : .06f) + layer * .145f + jy) * S);
                }
                float angle = index * 2.39996f + hole * 1.3f, radius = .2f * Mathf.Sqrt(index + .5f);
                if (radius > .62f) radius = .62f - ((index * 13) % 5) * .05f;
                return c + new Vector2(Mathf.Cos(angle) * radius * S, Mathf.Sin(angle) * radius * S);
            };
            int marbleCount = 0;
            Func<Vector2, RectTransform> makeBall = position =>
            {
                var holder = new GameObject("Mancala.Ball", typeof(RectTransform)).GetComponent<RectTransform>();
                holder.SetParent(ballLayer, false); PlaceCentered(holder, position.x - ball / 2, position.y - ball / 2, ball, ball);
                var shadow = disc(holder, "Shadow", new Color32(0, 0, 0, 76), new Vector2(ball / 2 + .117f * ball, ball / 2 + .125f * ball), ball);
                Color marble = MancalaMarbles[(marbleCount++) % MancalaMarbles.Length];
                disc(holder, "Rim", DiceKitDarker(marble, .6f), new Vector2(ball / 2, ball / 2), ball);
                disc(holder, "Face", marble, new Vector2(ball / 2, ball / 2), ball * .84f);
                var gloss = disc(holder, "Gloss", Color.white, Vector2.zero, 1);
                PlaceCentered(gloss.rectTransform, ball / 2 - .086f * ball - .19f * ball, ball / 2 - .148f * ball - .12f * ball, .38f * ball, .24f * ball);
                gloss.rectTransform.localRotation = Quaternion.Euler(0, 0, 28.7f);
                return holder;
            };
            var views = new List<RectTransform>[MancalaRefGame.HoleCount];
            var shown = new int[MancalaRefGame.HoleCount];
            for (int i = 0; i < MancalaRefGame.HoleCount; i++)
            {
                views[i] = new List<RectTransform>();
                shown[i] = game.Count(i);
                for (int k = 0; k < game.Count(i); k++) views[i].Add(makeBall(slot(i, k)));
            }

            // Pit counts: 1 x 0.6 box, 1 unit towards the centre, turned +90 degrees.
            for (int i = 0; i < MancalaRefGame.HoleCount; i++)
            {
                if (MancalaRefGame.IsStore(i)) continue;
                Vector2 p = centres[i] + new Vector2((MancalaRefGame.OwnerOf(i) == 0 ? -1f : 1f) * S, 0);
                var label = ReviewText(page, game.Count(i).ToString(), 0, 0, S, .6f * S, Mathf.RoundToInt(.5f * S), MancalaCount);
                label.name = "Mancala.Count." + i; label.alignment = TextAnchor.MiddleCenter; label.raycastTarget = false;
                label.resizeTextForBestFit = true; label.resizeTextMinSize = 12; label.resizeTextMaxSize = Mathf.RoundToInt(.5f * S);
                PlaceCentered(label.rectTransform, p.x - S / 2, p.y - .3f * S, S, .6f * S);
                label.rectTransform.localRotation = Quaternion.Euler(0, 0, 90);
                counts[i] = label;
            }
            Action refreshTexts = () =>
            {
                for (int i = 0; i < MancalaRefGame.HoleCount; i++) if (counts[i] != null) counts[i].text = shown[i].ToString();
                scores[0].text = shown[MancalaRefGame.RedStore].ToString(); scores[1].text = shown[MancalaRefGame.BlueStore].ToString();
            };

            // Tap targets (named for tests).
            Action<int> humanTap = null;
            var pitButtons = new RectTransform[MancalaRefGame.HoleCount];
            for (int i = 0; i < MancalaRefGame.HoleCount; i++)
            {
                if (MancalaRefGame.IsStore(i)) continue;
                int hole = i; float d = 1.434f * S;
                var target = ReviewButton(page, "Mancala.Pit." + i, "", new Color(1, 1, 1, 0), () => { if (humanTap != null) humanTap(hole); },
                    centres[i].x - d / 2, centres[i].y - d / 2, d, d);
                target.transition = Selectable.Transition.None;
                pitButtons[i] = target.GetComponent<RectTransform>();
            }

            // Hole.enterBallColor flash, reset over timeToResetColor 1.5 s along
            // enterBallCurve (0 -> 1, slopes 2 -> 0: quadratic ease-out) [D].
            var flashTokens = new int[MancalaRefGame.HoleCount];
            Action<int> flash = hole =>
            {
                var border = borders[hole]; if (border == null) return;
                Color from = MancalaRefGame.IsStore(hole) ? MancalaStoreFlash[MancalaRefGame.OwnerOf(hole)] : MancalaPitFlash;
                border.color = from;
                int token = ++flashTokens[hole];
                VersusAnimate(session, 0, 1.5f, t =>
                {
                    if (border == null || flashTokens[hole] != token) return;
                    border.color = Color.Lerp(from, MancalaFrame, 1 - (1 - t) * (1 - t));
                }, null);
            };
            // Particle units: the hole / Mancala systems use Local or Shape
            // scaling, so the board group's 0.9 does not shrink them: one world
            // unit = S / 0.9 px.
            float unit = S / .9f;
            var fxRandom = new System.Random();
            Func<float, float, float> range = (a, b) => a + (float)fxRandom.NextDouble() * (b - a);
            // Hole captureParticle [D]: CaptureEffect = one soft white flash
            // (size 2 x 0.30 -> 1, alpha peak 0.29 at 16.5 %, 0.4 s) and Stars =
            // a burst of 10 white RatingStar_Emply stars from a ring of radius
            // 0.63, speed 3 clamped to 1.23 x (1 -> 0 at 57 % of the life, full
            // dampen), size 0.78 x (0 -> 0.263 at 68 %), alpha 0 -> 1 at 44 % -> 0,
            // life 0.8-1.0 s.
            Action<Vector2> captureBurst = centre =>
            {
                if (MotionInstant) return;
                var glow = NutsFxImage(page, ReviewDisc(), Color.white, centre.x, centre.y, 2 * unit, 2 * unit);
                var g = glow.gameObject.AddComponent<VersusFxParticle>();
                g.Life = .4f; g.SizeKeys = new[] { 0, .304f, 1.726f, 1.726f, 1, 1, .292f, .292f }; g.AlphaKeys = new[] { 0, 0, .165f, .289f, 1, 0 };
                var starSprite = Art.ReferenceIcon("RatingStar_Emply");
                for (int k = 0; k < 10; k++)
                {
                    float a = range(0, Mathf.PI * 2);
                    float x = centre.x + Mathf.Cos(a) * .63f * unit, y = centre.y - Mathf.Sin(a) * .63f * unit;
                    var star = starSprite != null ? NutsFxImage(page, starSprite, Color.white, x, y, .78f * unit, .78f * unit) : NutsFxStar(page, Color.white, x, y, .78f * unit);
                    var image = star.GetComponent<Image>(); if (image != null) image.preserveAspect = true;
                    var p = star.gameObject.AddComponent<VersusFxParticle>();
                    p.Velocity = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 3 * unit; p.Life = range(.8f, 1f);
                    p.SpeedLimit = 1.23f * unit; p.LimitKeys = new[] { 0, 1, 0, 0, .573f, 0, -3.312f, -3.312f }; p.Dampen = 1;
                    p.SizeKeys = new[] { 0, 0, 1.138f, 1.138f, .681f, .263f, .029f, .029f }; p.AlphaKeys = new[] { 0, 0, .444f, 1, 1, 0 };
                }
            };
            // Mancala FreeMove [D]: 20 white Cerchio_128 dots from a single-sided
            // edge 1.69 units long (radius 12.81 x scale 0.132) on the Mancala,
            // speed 16-48 x 0.132 = 2.1-6.3 units/s away from the edge, size
            // 0.6-1 x 0.132, life 0.5-1 s, size held at 0.82 then shrinking to 0
            // over the last 16 %; no colour fade. The edge position on the
            // Mancala and the emission side (outwards here) are [I].
            Action<int> freeMove = player =>
            {
                if (MotionInstant) return;
                Vector2 c = centres[MancalaRefGame.StoreOf(player)];
                float side = player == 0 ? 1 : -1;
                for (int k = 0; k < 20; k++)
                {
                    float x = c.x + range(-1.69f, 1.69f) * unit, size = range(.6f, 1f) * .132f * unit;
                    var dot = NutsFxImage(page, ReviewDisc(), Color.white, x, c.y, size, size);
                    var p = dot.gameObject.AddComponent<VersusFxParticle>();
                    p.Velocity = new Vector2(range(-.15f, .15f), side) * range(16, 48) * .132f * unit; p.Life = range(.5f, 1f);
                    p.SizeKeys = new[] { 0, .82f, 1.362f, 1.362f, .843f, .813f, .14f, .14f, 1, 0, 0, 0 };
                }
            };
            // One ball flies to the next free slot of `hole` (ease-out, 0.3 s, lifted mid-way).
            Action<RectTransform, int, float, float, Action, Action> fly = (piece, hole, delay, duration, launched, landed) =>
            {
                int index = views[hole].Count; views[hole].Add(piece);
                Vector2 to = slot(hole, index); Vector2 from = Vector2.zero; bool started = false;
                VersusAnimate(session, delay, duration, t =>
                {
                    if (piece == null) return;
                    if (!started)
                    {
                        started = true; piece.SetAsLastSibling();
                        from = new Vector2(piece.anchoredPosition.x, -piece.anchoredPosition.y);
                        if (launched != null) launched();
                    }
                    float e = 1 - (1 - t) * (1 - t);
                    Vector2 p = Vector2.Lerp(from, to, e);
                    piece.anchoredPosition = new Vector2(p.x, -p.y);
                    piece.localScale = Vector3.one * (1 + .3f * Mathf.Sin(Mathf.PI * t));
                }, landed);
            };

            // "+1 Turn" pill on the Mancala (tutorial: player-coloured pill, black
            // outline, white text, about half the Mancala's width, nudged inward).
            Action<int> extraTurnPill = player =>
            {
                int store = MancalaRefGame.StoreOf(player);
                Vector2 c = centres[store] + new Vector2(0, (player == 0 ? .5f : -.5f) * S);
                float w = 2.44f * S, h = .69f * S;
                var holder = new GameObject("Mancala.PlusTurn", typeof(RectTransform), typeof(CanvasGroup)).GetComponent<RectTransform>();
                holder.SetParent(page, false); PlaceCentered(holder, c.x - w / 2, c.y - h / 2, w, h);
                var outline = Panel(holder, Color.black); ReviewPlate(outline, Color.black, h / 2); Stretch(outline); outline.GetComponent<Image>().raycastTarget = false;
                var fill = Panel(holder, MancalaStoreFill[player]); ReviewPlate(fill, MancalaStoreFill[player], h / 2 - 3);
                Place(fill, 3, 3, w - 6, h - 6); fill.GetComponent<Image>().raycastTarget = false;
                var word = ReviewText(holder, Loc.T("+1 Turn"), 0, 0, w, h, Mathf.RoundToInt(.42f * S), Color.white);
                word.alignment = TextAnchor.MiddleCenter; word.raycastTarget = false; Stretch(word.rectTransform);
                if (!vsBot && player == 1) holder.localRotation = Quaternion.Euler(0, 0, 180);
                Debug.Log("ReferenceMancala extra-turn player=" + (player == 0 ? "red" : "blue"));
                if (MotionInstant) { Destroy(holder.gameObject); return; }
                UiMotion.Pop(holder, 0, .2f);
                VersusFade(session, holder.GetComponent<CanvasGroup>(), 0, .3f, 1.1f, true);
                freeMove(player);
            };

            bool inputOpen = false;
            RectTransform pill = null;
            Action dropArc = () => VersusDropTurnArc(session, page, .3f);
            Action dropPill = () => { var p = pill; pill = null; VersusEndThinking(session, p, .25f, 0); };
            Color pageColor = MancalaNeutral;
            Func<Color, bool> blendTo = colour =>
            {
                if (pageColor == colour) return false;
                pageColor = colour; VersusBlend(session, backdrop, colour, .5f);
                return true;
            };
            Func<string> state = () =>
            {
                var sb = new System.Text.StringBuilder();
                for (int i = 0; i < MancalaRefGame.HoleCount; i++) { if (i > 0) sb.Append(i == 7 ? "|" : ","); sb.Append(game.Count(i)); }
                return "mode=" + (vsBot ? "bot" : "friend") + " tier=" + tier + " moves=" + game.Moves
                    + " turn=" + (game.IsOver ? "over" : game.Current == 0 ? (vsBot ? "you" : "red") : (vsBot ? "bot" : "blue"))
                    + " red=" + game.Store(0) + " blue=" + game.Store(1) + " holes=" + sb + " result=" + game.Result;
            };

            Action beginTurn = null, finish = null;
            Action<int, bool> apply = null;

            beginTurn = () =>
            {
                if (session != _screenSession) return;
                if (game.IsOver) { VersusAfter(session, .6f, finish); return; }
                int mover = game.Current;
                bool botTurn = vsBot && mover == 1;
                bool changed = blendTo(mover == 0 ? VersusPlayerPage : VersusBotPage);
                Debug.Log("ReferenceMancala turn " + state());
                if (botTurn)
                {
                    if (pill == null) pill = VersusBotThinking(session, page, VersusPillOnPage, .12f, changed ? .18f : 0);
                    // APK timeToPlay = 2 s; an extra bot turn follows its +1 Turn pill sooner.
                    float wait = changed ? 2f : 1.2f;
                    VersusAfter(session, wait - .03f, dropPill);
                    VersusAfter(session, wait, () =>
                    {
                        if (session != _screenSession || game.IsOver || game.Current != 1) return;
                        int choice = game.ChooseBotPit(random);
                        if (choice >= 0) apply(choice, true);
                    });
                }
                else
                {
                    if (changed) VersusAfter(session, .04f, () =>
                    {
                        if (session == _screenSession && !game.IsOver && game.Current == mover)
                            VersusYourTurn(session, page, mover == 0 ? VersusArcCoral : VersusArcBlue, .13f, !vsBot && mover == 1);
                    });
                    VersusAfter(session, changed ? .2f : 0, () =>
                    {
                        if (session == _screenSession && !game.IsOver && game.Current == mover) inputOpen = true;
                    });
                }
            };

            apply = (pit, byBot) =>
            {
                if (session != _screenSession || !game.IsLegal(pit)) return;
                inputOpen = false; dropArc();
                var move = game.Play(pit);
                game.WriteTo(save); SaveStore.Write(key, save);
                Play(Sfx.Tap);
                Debug.Log("ReferenceMancala move=" + pit + " by=" + (byBot ? "bot" : vsBot ? "you" : move.Player == 0 ? "red" : "blue")
                    + " stones=" + move.Stones + " last=" + (move.Drops.Length > 0 ? move.Drops[move.Drops.Length - 1] : -1)
                    + " extra=" + move.ExtraTurn + " capture=" + (move.Captured ? move.CapturedStones : 0) + " " + state());
                if (pitButtons[pit] != null && !MotionInstant) UiMotion.Pop(pitButtons[pit], 0, .15f);

                // Sowing: ball k leaves 0.2 s after ball k-1 and lands 0.3 s later.
                var source = views[pit];
                var moving = new List<RectTransform>(source); source.Clear();
                for (int k = 0; k < moving.Count && k < move.Drops.Length; k++)
                {
                    int target = move.Drops[k]; bool last = k == move.Drops.Length - 1;
                    fly(moving[k], target, k * .2f, .3f,
                        () => { shown[pit] = Mathf.Max(0, shown[pit] - 1); refreshTexts(); },
                        () =>
                        {
                            shown[target]++; refreshTexts(); flash(target);
                            bool store = MancalaRefGame.IsStore(target);
                            Play(store ? (last ? Sfx.Good : Sfx.Pop) : Sfx.Place);
                        });
                }
                float time = Mathf.Max(0, move.Drops.Length - 1) * .2f + .3f;

                if (move.Captured)
                {
                    int store = MancalaRefGame.StoreOf(move.Player);
                    float start = time + .15f; int n = 0;
                    VersusAfter(session, start, () =>
                    {
                        Play(Sfx.Merge);
                        captureBurst(centres[move.CapturePit]);
                        captureBurst(centres[move.OppositePit]);
                    });
                    foreach (int hole in new[] { move.CapturePit, move.OppositePit })
                    {
                        var taken = new List<RectTransform>(views[hole]); views[hole].Clear();
                        int from = hole;
                        foreach (var piece in taken)
                        {
                            fly(piece, store, start + n * .06f, .3f,
                                () => { shown[from] = Mathf.Max(0, shown[from] - 1); refreshTexts(); },
                                () => { shown[store]++; refreshTexts(); flash(store); });
                            n++;
                        }
                    }
                    time = start + Mathf.Max(0, n - 1) * .06f + .3f;
                }
                if (move.GameOver)
                {
                    // End sweep: what is left on a side goes to that side's Mancala.
                    float start = time + .3f; int n = 0;
                    for (int hole = 0; hole < MancalaRefGame.HoleCount; hole++)
                    {
                        if (move.Sweep[hole] <= 0) continue;
                        int store = MancalaRefGame.StoreOf(MancalaRefGame.OwnerOf(hole)), from = hole;
                        var left = new List<RectTransform>(views[hole]); views[hole].Clear();
                        foreach (var piece in left)
                        {
                            fly(piece, store, start + n * .05f, .3f,
                                () => { shown[from] = Mathf.Max(0, shown[from] - 1); refreshTexts(); },
                                () => { shown[store]++; refreshTexts(); flash(store); Play(Sfx.Pop); });
                            n++;
                        }
                    }
                    if (n > 0) time = start + (n - 1) * .05f + .3f;
                }
                VersusAfter(session, time + .05f, () =>
                {
                    if (session != _screenSession) return;
                    // Settle the display on the model (safety against any drift).
                    for (int i = 0; i < MancalaRefGame.HoleCount; i++) shown[i] = game.Count(i);
                    refreshTexts();
                    if (move.ExtraTurn) extraTurnPill(move.Player);
                    VersusAfter(session, move.ExtraTurn ? .45f : .3f, beginTurn);
                });
            };

            humanTap = pit =>
            {
                if (session != _screenSession || !inputOpen || game.IsOver) return;
                if (vsBot && game.Current != 0) return;
                if (MancalaRefGame.OwnerOf(pit) != game.Current) return;
                if (!game.IsLegal(pit))
                {
                    // Empty own pit: a small nudge instead of a move.
                    if (!MotionInstant && pitButtons[pit] != null) UiMotion.Pop(borders[pit].rectTransform, 0, .15f);
                    return;
                }
                apply(pit, false);
            };

            finish = () =>
            {
                if (session != _screenSession || !game.IsOver) return;
                if (!save.counted)
                {
                    if (game.Result == 3) save.draws++;
                    else if (vsBot) { if (game.Result == 1) save.youWins++; else save.botWins++; }
                    else { if (game.Result == 1) save.redWins++; else save.blueWins++; }
                    save.counted = true; save.nextStarter = 1 - game.Starter;
                    game.WriteTo(save); SaveStore.Write(key, save);
                }
                if (game.Result == 3) AnalyticsDraw(id, game.Store(0)); else if (game.Result == 1) AnalyticsWin(id, game.Store(0)); else AnalyticsLoss(id, game.Store(0));
                Debug.Log("ReferenceMancala end outcome=" + game.Result + " red=" + game.Store(0) + " blue=" + game.Store(1) + " " + state());
                dropArc(); dropPill();
                VersusRoundEnd("Mancala", game.Result, vsBot, () => { restart(); AnalyticsNextLevel(id); }, () => BackToLobby(id));
            };

            Debug.Log("ReferenceMancala enter " + state());
            // Neutral slate page first, then the opening turn.
            VersusAfter(session, .45f, beginTurn);
        }
    }
}
