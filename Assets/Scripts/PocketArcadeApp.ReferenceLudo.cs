using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PocketArcade
{
    // Ludo (70_LUDO) reference screen, 2026-11-27. Gameplay follows the APK data
    // (UIReview/apk-ui-analysis-20261127/70_LUDO.md); the look is Pocket
    // Arcade's own (procedural board, pieces and dice, own wording).
    //   [D] rules in LudoRefModels.cs; 3 bot tiers; settings: all 4 pieces to
    //       win, auto-roll, offer re-rolls, 1-3 bots (default 2 players);
    //       timings: die roll 0.5 s, 0.2 s between die and move, piece hop with
    //       a 0.2 lift (jumpCurve), button after a turn change 1.2 s, after the
    //       third six 2.7 s, end of game 2.0 s.
    //   [D] 2026-11-30 match pass (UIReview/apk-ui-analysis-20261130/70_LUDO-match.md):
    //       board centred and scaled from the decoded prefab (16.4-unit camera,
    //       1 unit per square), corner order red / yellow / blue / green, base
    //       spots 0.72 off centre, unused colours covered dark, a die slot per
    //       colour outside its corner with ROLL beside it, piece hop 0.3 s with
    //       a 0.2-square lift, captured pieces glide home in 0.4 s, stack sizes.
    //   [I] board drawing and pawn shape, that 0.3 s is per square, the
    //       auto-move when only one choice exists, the timed re-roll offer
    //       (3 s) and all texts.
    public sealed partial class PocketArcadeApp
    {
        private LudoRefGame _ludoRef;
        private const string LudoRefKey = "ludo.v1";
        // Game-settings keys (gear popup snippet in the report).
        private const string LudoSettingFourToWin = "pref.ludo.fourToWin";   // 0 = one piece home wins (default)
        private const string LudoSettingAutoRoll = "pref.ludo.autoRoll";     // 0 = tap to roll (default)
        private const string LudoSettingRerolls = "pref.ludo.offerRerolls";  // 1 = offer one re-roll per turn (default)
        private const string LudoSettingBots = "pref.ludo.bots";             // 1..3 bots, default 1 (2 players)

        private static Color LudoPage { get { return PaperPage; } }
        // Paper look: walnut rim, cream squares on a warm face, muted corner colours.
        private static readonly Color LudoRim = new Color32(92, 60, 42, 255);
        private static readonly Color LudoBoard = new Color32(208, 198, 178, 255);
        private static readonly Color LudoIdle = new Color32(176, 168, 156, 255);
        private static readonly Color LudoCream = new Color32(252, 248, 238, 255);
        // Colour index = board corner clockwise from bottom-left: red, yellow, blue, green [D].
        private static readonly Color[] LudoColors =
        {
            new Color32(184, 66, 86, 255), new Color32(214, 168, 72, 255), new Color32(76, 130, 188, 255), new Color32(78, 156, 120, 255)
        };
        private static readonly string[] LudoColorNames = { "RED", "YELLOW", "BLUE", "GREEN" };

        // For the lead: PLAY VS. BOT / PLAY VS. FRIEND.
        private void SetReferenceLudoMode(bool vsBot) { SaveStore.SetInt(LudoRefKey + ".mode", vsBot ? 1 : 0); }

        // 52-square ring from RED's start (col, row on a 15 x 15 grid), clockwise.
        private static readonly int[,] LudoRing = BuildLudoRing();
        private static int[,] BuildLudoRing()
        {
            var cells = new List<int[]>();
            Action<int, int, int, int, int> run = (c, r, dc, dr, n) => { for (int i = 0; i < n; i++) cells.Add(new[] { c + dc * i, r + dr * i }); };
            run(6, 13, 0, -1, 5); run(5, 8, -1, 0, 6); run(0, 7, 0, 0, 1); run(0, 6, 1, 0, 6); run(6, 5, 0, -1, 6); run(7, 0, 0, 0, 1);
            run(8, 0, 0, 1, 6); run(9, 6, 1, 0, 6); run(14, 7, 0, 0, 1); run(14, 8, -1, 0, 6); run(8, 9, 0, 1, 6); run(7, 14, 0, 0, 1); run(6, 14, 0, 0, 1);
            var ring = new int[cells.Count, 2];
            for (int i = 0; i < cells.Count; i++) { ring[i, 0] = cells[i][0]; ring[i, 1] = cells[i][1]; }
            return ring;
        }

        private static Vector2 LudoHomeCell(int color, int step)
        {
            int k = step + 1; // 1..5 from the edge
            switch (color)
            {
                case 0: return new Vector2(7, 14 - k);
                case 1: return new Vector2(k, 7);
                case 2: return new Vector2(7, k);
                default: return new Vector2(14 - k, 7);
            }
        }

        // A base spot (page px) around the base centre: 0.72 squares off it on both axes [D].
        private static Vector2 LudoSpot(Vector2 centre, int k, float cell)
        {
            return centre + new Vector2((k % 2 == 0 ? -.72f : .72f) * cell, (k / 2 == 0 ? -.72f : .72f) * cell);
        }

        private static Vector2 LudoBaseOrigin(int color)
        {
            switch (color) { case 0: return new Vector2(0, 9); case 1: return new Vector2(0, 0); case 2: return new Vector2(9, 0); default: return new Vector2(9, 9); }
        }

        private static Vector2 LudoFinishCell(int color)
        {
            switch (color) { case 0: return new Vector2(7, 7.9f); case 1: return new Vector2(6.1f, 7); case 2: return new Vector2(7, 6.1f); default: return new Vector2(7.9f, 7); }
        }

        private void ShowReferenceLudo()
        {
            int session = ++_screenSession;
            const string id = "70_LUDO";
            int tier = LudoRefGame.ClampTier(ReferenceDifficultyFor(id));
            bool vsBot = SaveStore.GetInt(LudoRefKey + ".mode", 1) != 0;
            int bots = Mathf.Clamp(SaveStore.GetInt(LudoSettingBots, 1), 1, 3);
            int players = vsBot ? bots + 1 : 2;
            bool fourToWin = SaveStore.GetInt(LudoSettingFourToWin, 0) != 0;
            bool autoRoll = SaveStore.GetInt(LudoSettingAutoRoll, 0) != 0 && !MotionInstant;
            bool offerRerolls = SaveStore.GetInt(LudoSettingRerolls, 1) != 0;
            string key = LudoRefKey + "." + tier;
            var random = new System.Random(MotionInstant ? 70 : Environment.TickCount);
            var save = SaveStore.Load<LudoRefSave>(key);
            if (save == null || save.version != 1) save = new LudoRefSave();
            if (_ludoRef == null || _ludoRef.Tier != tier || _ludoRef.VsBot != vsBot)
            {
                _ludoRef = null;
                try { if (save.pieces != null) _ludoRef = LudoRefGame.FromSave(save); }
                catch (ArgumentException) { _ludoRef = null; }
            }
            if (_ludoRef != null && (_ludoRef.VsBot != vsBot || _ludoRef.Players != players || _ludoRef.FourToWin != fourToWin)) _ludoRef = null;
            if (_ludoRef == null || _ludoRef.IsOver)
            {
                _ludoRef = new LudoRefGame(players, vsBot, tier, fourToWin, save.nextStarter % players, random);
                save.counted = false;
            }
            var game = _ludoRef;
            game.WriteTo(save); SaveStore.Write(key, save);

            Action restart = () =>
            {
                _ludoRef = null; save.pieces = null; save.counted = false; SaveStore.Write(key, save);
                ShowReferenceLudo();
            };

            float H = ReviewHeight;
            var page = ReviewPage(LudoPage, "Reference.Ludo");
            var backdrop = BoardPaperBackdrop(page, "Ludo.PageColour");
            _back = () => BackToLobby(id);
            Text[] scores;
            Func<int> otherBest = () => { int b = 0; for (int s = 1; s < game.Players; s++) b = Mathf.Max(b, game.Finished(s)); return b; };
            if (vsBot)
            {
                scores = BoardPaperBar(page, "Ludo", () => BackToLobby(id),
                    () => VersusConfirm("Ludo", "Restart game?", "You will lose all your progress!", () => { restart(); AnalyticsRestart(id); }),
                    Loc.T("YOU"), game.Finished(0).ToString(), Loc.T(StrengthNames[tier].ToUpperInvariant()), "VS", Loc.T(players > 2 ? "BOTS" : "BOT"), otherBest().ToString());
            }
            else { scores = VersusFriendHud(page, "Ludo", 2, 0, game.Finished(0), game.Finished(1), () => BackToLobby(id)); BoardPaperFriendSwatches(page, "Ludo", 2, LudoColors[game.ColorOf(0)], LudoColors[game.ColorOf(1)]); }

            // Board: APK prefab 70_LUDO decoded to world units [D]. The camera is
            // 16.4 units wide and one board square is 1 unit; the 15 x 15 board
            // (dark rim 15.48, face 14.96) is centred on the screen and each
            // colour's die slot sits outside its corner at (+-4.55, +-9.25),
            // with the ROLL button beside it toward the middle. Drawing ours.
            float top = vsBot ? 236 : 110;
            float cell = Mathf.Min(720f / 16.4f, (H - top - 40) / 20.8f);
            float cyBoard = Mathf.Max(H / 2, top + 10.4f * cell);
            float side = 15 * cell, x0 = 360 - side / 2, y0 = cyBoard - side / 2;
            Func<float, float, Vector2> at = (c, r) => new Vector2(x0 + (c + .5f) * cell, y0 + (r + .5f) * cell);
            var boardLayer = VersusLayer(page, "Ludo.Board");
            BoardPaperWood(boardLayer, "Ludo.BoardFrame", x0 - .24f * cell, y0 - .24f * cell, 15.48f * cell, 15.48f * cell, .4f * cell, 0);
            DiceKitPlate(boardLayer, "Ludo.BoardTrim", new Color32(54, 34, 26, 255), x0 - .05f * cell, y0 - .05f * cell, 15.1f * cell, 15.1f * cell, .3f * cell);
            DiceKitPlate(boardLayer, "Ludo.BoardFace", LudoBoard, x0 + .02f * cell, y0 + .02f * cell, 14.96f * cell, 14.96f * cell, .26f * cell);

            Func<int, bool> colorActive = color => { for (int s = 0; s < game.Players; s++) if (game.ColorOf(s) == color) return true; return false; };
            Func<int, Color> paint = color => colorActive(color) ? LudoColors[color] : LudoIdle;
            Func<int, int> seatOfColor = color => { for (int s = 0; s < game.Players; s++) if (game.ColorOf(s) == color) return s; return -1; };

            // Bases: a solid 5.76-square block per colour with a pale centre disc
            // and four pale spots 0.72 off its centre (APK Red/Area/Back) [D].
            // Unused colours are covered in the board's own dark tone [D].
            for (int color = 0; color < 4; color++)
            {
                Vector2 o = LudoBaseOrigin(color);
                float bx = x0 + o.x * cell, by = y0 + o.y * cell;
                GrapeGem(DiceKitPlate(boardLayer, "Ludo.Base." + color, paint(color), bx + .12f * cell, by + .12f * cell, 5.76f * cell, 5.76f * cell, .32f * cell), .5f * cell, 6);
                if (!colorActive(color)) continue;
                Vector2 c0 = new Vector2(bx + 3 * cell, by + 3 * cell);
                DiceKitPlate(boardLayer, "Ludo.BaseArea." + color, new Color(1, 1, 1, .86f), c0.x - 2.1f * cell, c0.y - 2.1f * cell, 4.2f * cell, 4.2f * cell, .8f * cell);
                for (int k = 0; k < 4; k++)
                {
                    Vector2 c = LudoSpot(c0, k, cell);
                    DiceKitDisc(boardLayer, "Ludo.Spot." + color + "." + k, new Color(.55f, .52f, .5f, .22f), c.x, c.y, 1.11f * cell);
                }
            }
            // Track squares: white tiles on the dark face (0.93 of a square).
            Action<Vector2, Color, string> square = (cr, fill, name) =>
            {
                float sx = x0 + cr.x * cell, sy = y0 + cr.y * cell;
                GrapeGloss(DiceKitPlate(boardLayer, name, fill, sx + .035f * cell, sy + .035f * cell, .93f * cell, .93f * cell, .16f * cell), .16f * cell);
            };
            for (int i = 0; i < LudoRefGame.TrackLength; i++)
            {
                var cr = new Vector2(LudoRing[i, 0], LudoRing[i, 1]);
                bool start = i % 13 == 0; int color = i / 13;
                square(cr, start ? paint(color) : LudoCream, "Ludo.Square." + i);
                if (start)
                {
                    Vector2 c = at(cr.x, cr.y);
                    NutsFxStar(boardLayer, new Color(1, 1, 1, .95f), c.x, c.y, cell * .72f).name = "Ludo.Safe." + i;
                }
            }
            for (int color = 0; color < 4; color++)
                for (int k = 0; k < 5; k++)
                    square(LudoHomeCell(color, k), paint(color), "Ludo.HomeLane." + color + "." + k);
            // Centre: four triangles pointing in (red from the bottom, yellow left, blue top, green right).
            float cx0 = x0 + 6 * cell, cy0 = y0 + 6 * cell, cs = 3 * cell;
            DiceKitTri(boardLayer, "Ludo.Finish.0", paint(0), cx0, cy0, cs, cs, new Vector2(0, 0), new Vector2(1, 0), new Vector2(.5f, .5f));
            DiceKitTri(boardLayer, "Ludo.Finish.1", paint(1), cx0, cy0, cs, cs, new Vector2(0, 0), new Vector2(.5f, .5f), new Vector2(0, 1));
            DiceKitTri(boardLayer, "Ludo.Finish.2", paint(2), cx0, cy0, cs, cs, new Vector2(0, 1), new Vector2(.5f, .5f), new Vector2(1, 1));
            DiceKitTri(boardLayer, "Ludo.Finish.3", paint(3), cx0, cy0, cs, cs, new Vector2(1, 0), new Vector2(1, 1), new Vector2(.5f, .5f));
            // Gold orb where the four triangles meet.
            DiceKitDisc(boardLayer, "Grape.OrbShadow", new Color(0, 0, 0, .35f), cx0 + cs / 2, cy0 + cs / 2 + .12f * cell, .9f * cell);
            DiceKitDisc(boardLayer, "Grape.Orb", new Color32(236, 214, 150, 255), cx0 + cs / 2, cy0 + cs / 2, .9f * cell);
            DiceKitDisc(boardLayer, "Grape.OrbShine", new Color(1, 1, 1, .7f), cx0 + cs / 2 - .12f * cell, cy0 + cs / 2 - .16f * cell, .28f * cell);

            // Piece position for a progress value (stack index spreads shared squares).
            Func<int, int, int, Vector2> cellOf = (seat, piece, progress) =>
            {
                int color = game.ColorOf(seat);
                if (progress == LudoRefGame.Base) { Vector2 o = LudoBaseOrigin(color); return new Vector2(o.x + 2.5f + (piece % 2 == 0 ? -.72f : .72f), o.y + 2.5f + (piece / 2 == 0 ? -.72f : .72f)); }
                if (progress == LudoRefGame.Home) return LudoFinishCell(color);
                if (progress > LudoRefGame.LastTrackStep) return LudoHomeCell(color, progress - LudoRefGame.LastTrackStep - 1);
                int ring = game.Square(seat, progress);
                return new Vector2(LudoRing[ring, 0], LudoRing[ring, 1]);
            };

            var fxLayer = VersusLayer(page, "Ludo.Fx");
            var pieceLayer = VersusLayer(page, "Ludo.Pieces");
            var views = new RectTransform[game.Players, 4];
            var rings = new Image[game.Players, 4];
            var shown = new int[game.Players, 4];
            Action<int, int> pieceTap = null;
            float pd = cell * .9f;
            for (int s = 0; s < game.Players; s++)
                for (int k = 0; k < 4; k++)
                {
                    int seat = s, piece = k; Color col = LudoColors[game.ColorOf(s)];
                    var holder = new GameObject("Ludo.PieceView." + s + "." + k, typeof(RectTransform)).GetComponent<RectTransform>();
                    holder.SetParent(pieceLayer, false); PlaceCentered(holder, 0, 0, pd, pd);
                    // APK pieces are pawn figures with a white "active" circle
                    // (interactEffect); our own pawn: foot, body, head [I].
                    var ring = DiceKitDisc(holder, "Ring", Color.white, pd / 2, pd * .55f, pd * 1.3f);
                    ring.color = new Color(1, 1, 1, .85f); ring.enabled = false; ring.gameObject.AddComponent<DiceKitPulse>();
                    rings[s, k] = ring;
                    DiceKitPlate(holder, "Shadow", new Color(0, 0, 0, .3f), pd * .1f, pd * .8f, pd * .84f, pd * .2f, pd * .1f);
                    DiceKitPlate(holder, "Foot", DiceKitDarker(col, .68f), pd * .12f, pd * .66f, pd * .76f, pd * .26f, pd * .13f);
                    DiceKitPlate(holder, "FootTop", col, pd * .14f, pd * .63f, pd * .72f, pd * .2f, pd * .1f);
                    // Tapered body: dark outline behind, then the colour.
                    DiceKitTri(holder, "BodyRim", DiceKitDarker(col, .6f), pd * .14f, pd * .2f, pd * .72f, pd * .56f, new Vector2(0, 0), new Vector2(1, 0), new Vector2(.5f, 1));
                    DiceKitTri(holder, "Body", DiceKitDarker(col, .92f), pd * .2f, pd * .27f, pd * .6f, pd * .46f, new Vector2(0, 0), new Vector2(1, 0), new Vector2(.5f, 1));
                    DiceKitDisc(holder, "HeadRim", DiceKitDarker(col, .68f), pd / 2, pd * .3f, pd * .5f);
                    DiceKitDisc(holder, "Head", Color.Lerp(col, Color.white, .2f), pd / 2, pd * .29f, pd * .42f);
                    DiceKitDisc(holder, "Gloss", new Color(1, 1, 1, .7f), pd * .42f, pd * .22f, pd * .12f);
                    float t = cell * 1.5f;
                    var button = ReviewButton(holder, s == 0 || !vsBot ? "Ludo.Piece." + (vsBot ? "" : s + ".") + k : "Ludo.BotPiece." + s + "." + k, "", new Color(1, 1, 1, 0),
                        () => { if (pieceTap != null) pieceTap(seat, piece); }, pd / 2 - t / 2, pd / 2 - t / 2, t, t);
                    button.transition = Selectable.Transition.None;
                    views[s, k] = holder; shown[s, k] = game.Progress(s, k);
                }
            fxLayer.SetAsLastSibling();
            Func<Vector2, Vector2> px = cr => at(cr.x, cr.y);
            // Lay out every piece on its square; shared squares fan out.
            Action layout = () =>
            {
                var groups = new Dictionary<int, List<int[]>>();
                for (int s = 0; s < game.Players; s++)
                    for (int k = 0; k < 4; k++)
                    {
                        Vector2 cr = cellOf(s, k, shown[s, k]);
                        int code = Mathf.RoundToInt(cr.x * 10) * 1000 + Mathf.RoundToInt(cr.y * 10);
                        if (shown[s, k] == LudoRefGame.Base) code = -1 - (s * 4 + k);
                        List<int[]> list; if (!groups.TryGetValue(code, out list)) { list = new List<int[]>(); groups[code] = list; }
                        list.Add(new[] { s, k });
                    }
                foreach (var pair in groups)
                {
                    var list = pair.Value; int n = list.Count;
                    for (int i = 0; i < n; i++)
                    {
                        int s = list[i][0], k = list[i][1];
                        Vector2 c = px(cellOf(s, k, shown[s, k]));
                        // APK stack sizes: one piece 0.6, two 0.4, three-four 0.35, more 0.3 (of the base size) [D].
                        float scale = n == 1 ? 1 : n == 2 ? .67f : n <= 4 ? .58f : .5f;
                        if (n == 1 && shown[s, k] == LudoRefGame.Base) scale = 1.15f;
                        Vector2 offset = n == 1 ? Vector2.zero : new Vector2(Mathf.Cos(i * Mathf.PI * 2 / n + .8f), Mathf.Sin(i * Mathf.PI * 2 / n + .8f)) * cell * .2f;
                        var v = views[s, k];
                        v.anchoredPosition = new Vector2(c.x + offset.x, -(c.y + offset.y));
                        v.localScale = Vector3.one * scale;
                    }
                }
            };
            layout();

            // Controls: one die slot per colour outside its corner (APK Dice
            // Positions at (+-4.55, +-9.25)); the single die travels to the
            // player whose turn it is, a soft glow marks that slot
            // (ActiveEffect) and ROLL / RE-ROLL sit beside it toward the middle
            // (BottomRollButton x +52 u, TopRollButton x -52 u turned 180) [D].
            Func<int, bool> topColor = color => color == 1 || color == 2;
            Func<int, Vector2> slotOf = color => new Vector2(360 + (color == 0 || color == 1 ? -4.55f : 4.55f) * cell, cyBoard + (topColor(color) ? -9.25f : 9.25f) * cell);
            float slotD = 2.0f * cell, dieSize = 1.45f * cell;
            var glow = DiceKitDisc(page, "Ludo.DieGlow", new Color(.97f, .75f, .23f, .32f), 0, 0, 3.1f * cell);
            glow.gameObject.AddComponent<DiceKitPulse>().Amount = .06f;
            for (int color = 0; color < 4; color++)
            {
                if (!colorActive(color)) continue;
                Vector2 sp = slotOf(color);
                // Raised die tray with a tinted well.
                GrapeGem(DiceKitPlate(page, "Ludo.DieSlotRim." + color, LudoRim, sp.x - slotD / 2, sp.y - slotD / 2, slotD, slotD, .55f * cell), .55f * cell, 8);
                DiceKitPlate(page, "Ludo.DieSlot." + color, Color.Lerp(LudoBoard, LudoColors[color], .45f), sp.x - slotD / 2 + .1f * cell, sp.y - slotD / 2 + .1f * cell, slotD - .2f * cell, slotD - .2f * cell, .45f * cell);
            }
            Vector2 dieHome = slotOf(game.ColorOf(game.Current));
            PlaceCentered(glow.rectTransform, dieHome.x - 1.55f * cell, dieHome.y - 1.55f * cell, 3.1f * cell, 3.1f * cell);
            var die = DiceKitDie(page, "Ludo.Die", dieHome.x, dieHome.y, dieSize, BgDieBody, BgDiePip, game.Die > 0 ? game.Die : 6);
            var dieTap = ReviewButton(page, "Ludo.DieTap", "", new Color(1, 1, 1, 0), null, dieHome.x - slotD / 2 - 10, dieHome.y - slotD / 2 - 10, slotD + 20, slotD + 20);
            dieTap.transition = Selectable.Transition.None;
            float pillU = VersusUnit, rollW = 153 * pillU, reW = 171.3f * pillU, pillH = Mathf.Min(42 * pillU, 1.9f * cell + 24);
            var roll = DiceKitPill(page, "Ludo.Roll", "ROLL", PaperAccent, 0, 0, rollW, pillH, null);
            BoardPaperPrimary(roll, "Roll", "ROLL");
            DiceKitDisc(roll.transform, "SeatRing", Color.white, pillH * .5f, pillH / 2, pillH * .5f);
            var rollSeatDot = DiceKitDisc(roll.transform, "SeatDot", LudoColors[0], pillH * .5f, pillH / 2, pillH * .38f);
            var reRoll = DiceKitPill(page, "Ludo.ReRoll", "RE-ROLL", PaperAccent, 0, 0, reW, pillH, null);
            BoardPaperPrimary(reRoll, "Re-roll", "RE-ROLL");
            var timer = DiceKitPlate(reRoll.transform.parent, "Ludo.ReRollTimer", Color.white, 24, pillH - 16, reW - 48, 9, 4.5f);
            DiceKitEnable(reRoll, false, false); timer.enabled = false;
            // Puts the die, its tap target, the glow and the buttons at a colour's slot.
            Action<int, bool> placeControls = (color, animate) =>
            {
                Vector2 to = slotOf(color); bool flip = topColor(color);
                float dx = flip ? -52 : 52;
                Action<Button, float, float> put = (b, w, offset) =>
                {
                    var holder = (RectTransform)b.transform.parent;
                    PlaceCentered(holder, 360 + offset * pillU - w / 2, to.y - (pillH + 8) / 2, w, pillH + 8);
                    holder.localRotation = Quaternion.Euler(0, 0, flip ? 180 : 0);
                };
                put(roll, rollW, dx); put(reRoll, reW, flip ? -42.9f : 42.9f);
                rollSeatDot.color = LudoColors[color];
                PlaceCentered(dieTap.GetComponent<RectTransform>(), to.x - slotD / 2 - 10, to.y - slotD / 2 - 10, slotD + 20, slotD + 20);
                PlaceCentered(glow.rectTransform, to.x - 1.55f * cell, to.y - 1.55f * cell, 3.1f * cell, 3.1f * cell);
                Vector2 from = dieHome; dieHome = to;
                if (!animate || MotionInstant || (from - to).sqrMagnitude < 1) { die.anchoredPosition = new Vector2(to.x, -to.y); return; }
                VersusAnimate(session, 0, .3f, t =>
                {
                    if (die == null) return;
                    float e = 1 - (1 - t) * (1 - t);
                    Vector2 p = Vector2.Lerp(from, to, e);
                    die.anchoredPosition = new Vector2(p.x, -p.y);
                }, null);
            };
            placeControls(game.ColorOf(game.Current), false);
            float centreToastY = cyBoard - 52;
            Func<int, float> sideToastY = seat => slotOf(game.ColorOf(seat)).y - 52; // APK Three6InfoBottom / Top sit on the dice row
            Action refreshScores = () =>
            {
                if (vsBot) { scores[0].text = game.Finished(0).ToString(); scores[1].text = otherBest().ToString(); }
                else { scores[0].text = game.Finished(0).ToString(); scores[1].text = game.Finished(1).ToString(); }
            };

            Func<string> state = () =>
            {
                var sb = new System.Text.StringBuilder();
                for (int s = 0; s < game.Players; s++) { if (s > 0) sb.Append('|'); for (int k = 0; k < 4; k++) { if (k > 0) sb.Append(','); sb.Append(game.Progress(s, k)); } }
                return "mode=" + (vsBot ? "bot" : "friend") + " tier=" + tier + " players=" + game.Players + " four=" + (game.FourToWin ? 1 : 0)
                    + " turn=" + (game.IsOver ? "over" : game.IsBot(game.Current) ? "bot" + game.Current : vsBot ? "you" : LudoColorNames[game.ColorOf(game.Current)].ToLowerInvariant())
                    + " phase=" + game.Phase + " die=" + game.Die + " sixes=" + game.Sixes + " moves=" + game.Moves + " pieces=" + sb + " winner=" + game.Winner;
            };

            bool inputOpen = false, rollOpen = false;
            int lastSeat = -1, offerToken = 0;
            Action beginTurn = null, finish = null, doRoll = null;
            Action<int> apply = null;
            Action<int> afterRoll = null;
            Action clearHighlights = () =>
            {
                for (int s = 0; s < game.Players; s++) for (int k = 0; k < 4; k++) rings[s, k].enabled = false;
            };
            Action save0 = () => { game.WriteTo(save); SaveStore.Write(key, save); };
            Func<int, string> seatName = seat => game.IsBot(seat) ? (game.Players > 2 ? Loc.T("BOT") + " " + seat : Loc.T("BOT")) : vsBot ? Loc.T("YOU") : Loc.T(LudoColorNames[game.ColorOf(seat)]);

            beginTurn = () =>
            {
                if (session != _screenSession) return;
                if (game.IsOver) { VersusAfter(session, MotionInstant ? 0 : 1.2f, finish); return; }
                int seat = game.Current; bool bot = game.IsBot(seat);
                Color seatColor = LudoColors[game.ColorOf(seat)];
                bool changed = seat != lastSeat; lastSeat = seat;
                VersusBlend(session, backdrop, Color.Lerp(LudoPage, seatColor, .35f), .5f);
                DiceKitTint(die, Color.Lerp(BgDieBody, seatColor, .12f));
                placeControls(game.ColorOf(seat), true);
                Debug.Log("ReferenceLudo turn " + state());
                DiceKitEnable(reRoll, false, false); timer.enabled = false;
                DiceKitEnable(roll, false, false);
                // APK pacing: the button shows 1.2 s after a turn change
                // (delayToShowButtonAtTurnChange) and at once for a repeat roll;
                // a bot's repeat roll waits delayBotTurn 0.1 s [D]. A bot's first
                // roll after a change uses the same 1.2 s as the button [I].
                if (bot)
                {
                    VersusAfter(session, MotionInstant ? 0 : (changed ? 1.2f : .1f), () => { if (session == _screenSession && game.Current == seat && !game.IsOver) doRoll(); });
                    return;
                }
                if (changed && vsBot) DiceKitTurnArc(session, page);
                VersusAfter(session, MotionInstant ? 0 : (changed ? 1.2f : .1f), () =>
                {
                    if (session != _screenSession || game.Current != seat || game.IsOver) return;
                    rollOpen = true; DiceKitEnable(roll, true);
                    if (autoRoll) VersusAfter(session, .55f, () => { if (rollOpen && game.Current == seat) doRoll(); });
                });
            };

            doRoll = () =>
            {
                if (session != _screenSession || game.IsOver || game.Phase != LudoRefGame.PhaseRoll) return;
                rollOpen = false; DiceKitEnable(roll, false, !game.IsBot(game.Current)); VersusDropTurnArc(session, page, .25f);
                int value = game.RollValue(random);
                Play(Sfx.Flip);
                // APK diceRollDuration 0.5 s, then 0.2 s before the move (delayBetweenDiceAndMove).
                DiceKitRoll(session, die, value, dieHome + new Vector2(topColor(game.ColorOf(game.Current)) ? 60 : -60, topColor(game.ColorOf(game.Current)) ? -40 : 40), dieHome, .5f, 0, () =>
                {
                    if (session != _screenSession) return;
                    int outcome = game.Roll(value); save0();
                    Debug.Log("ReferenceLudo roll value=" + value + " outcome=" + outcome + " " + state());
                    if (value == 6 && outcome != 2) Play(Sfx.Good);
                    VersusAfter(session, MotionInstant ? 0 : .2f, () => afterRoll(outcome));
                });
            };

            Action<int> passWithToast = seat =>
            {
                game.Pass(); save0();
                Debug.Log("ReferenceLudo pass " + state());
                VersusAfter(session, MotionInstant ? 0 : 1.1f, beginTurn);
            };

            afterRoll = outcome =>
            {
                if (session != _screenSession) return;
                int seat = game.Current; bool bot = game.IsBot(seat);
                if (outcome == 2)
                {
                    Play(Sfx.Bad);
                    DiceKitToast(page, "Ludo.Toast", "Three 6s in a row - the turn passes.", sideToastY(seat), 1.8f);
                    VersusAfter(session, MotionInstant ? 0 : 2.7f, beginTurn);
                    return;
                }
                if (outcome == 1)
                {
                    if (game.Phase == LudoRefGame.PhaseRoll)
                    {
                        DiceKitToast(page, "Ludo.Toast", "No move, but a 6 rolls again!", centreToastY, 1.1f);
                        VersusAfter(session, MotionInstant ? 0 : 1f, beginTurn);
                        return;
                    }
                    // Human: one timed re-roll offer (settings "Offer re-rolls").
                    if (!bot && offerRerolls && game.CanReRoll && !MotionInstant)
                    {
                        int token = ++offerToken;
                        DiceKitToast(page, "Ludo.Toast", game.AllLockedOrFinished(seat) ? "You need a 6 to bring a piece out." : "No piece can move with that roll.", centreToastY, 1.6f);
                        DiceKitEnable(roll, false, false); DiceKitEnable(reRoll, true); timer.enabled = true;
                        timer.rectTransform.localScale = Vector3.one;
                        Debug.Log("ReferenceLudo reroll-offer " + state());
                        VersusAnimate(session, 0, 3f, t => { if (timer != null && offerToken == token) timer.rectTransform.localScale = new Vector3(1 - t, 1, 1); }, () =>
                        {
                            if (offerToken != token || game.Phase != LudoRefGame.PhaseNoMove) return;
                            DiceKitEnable(reRoll, false, false); timer.enabled = false; DiceKitEnable(roll, false);
                            passWithToast(seat);
                        });
                        return;
                    }
                    DiceKitToast(page, "Ludo.Toast", game.AllLockedOrFinished(seat) ? (bot ? "No 6 - no piece can come out." : "You need a 6 to bring a piece out.") : "No piece can move with that roll.", centreToastY, .9f);
                    passWithToast(seat);
                    return;
                }
                var legal = game.LegalPieces();
                if (bot)
                {
                    for (int i = 0; i < legal.Count; i++) rings[seat, legal[i]].enabled = !MotionInstant;
                    VersusAfter(session, MotionInstant ? 0 : .45f, () =>
                    {
                        if (session != _screenSession || game.Current != seat || game.Phase != LudoRefGame.PhaseMove) return;
                        apply(game.ChooseBotPiece(random));
                    });
                    return;
                }
                // One real choice only (a single legal piece, or all choices still in the base): move it [I].
                bool allBase = true; foreach (int k in legal) if (game.Progress(seat, k) != LudoRefGame.Base) allBase = false;
                if (legal.Count == 1 || allBase)
                {
                    int only = legal[0];
                    rings[seat, only].enabled = !MotionInstant;
                    VersusAfter(session, MotionInstant ? 0 : .35f, () => { if (session == _screenSession && game.Phase == LudoRefGame.PhaseMove && game.Current == seat) apply(only); });
                    return;
                }
                foreach (int k in legal) rings[seat, k].enabled = true;
                inputOpen = true;
                if (game.Moves < 3) DiceKitToast(page, "Ludo.Toast", "Tap a glowing piece to move it.", centreToastY, 1.2f);
            };

            pieceTap = (seat, piece) =>
            {
                if (session != _screenSession || !inputOpen || game.IsOver || game.IsBot(game.Current)) return;
                int mover = game.Current;
                if (seat != mover || !game.CanMove(seat, piece, game.Die))
                {
                    // A shared square: use the mover's movable piece under the tap.
                    Vector2 tapped = views[seat, piece].anchoredPosition;
                    foreach (int k in game.LegalPieces())
                        if ((views[mover, k].anchoredPosition - tapped).magnitude < cell * .8f) { apply(k); return; }
                    if (seat == mover && !MotionInstant) UiMotion.Shake(views[seat, piece]);
                    return;
                }
                apply(piece);
            };

            apply = piece =>
            {
                if (session != _screenSession || piece < 0 || game.Phase != LudoRefGame.PhaseMove) return;
                inputOpen = false; clearHighlights();
                int seat = game.Current;
                var move = game.Play(piece); save0();
                Debug.Log("ReferenceLudo move seat=" + seat + " piece=" + piece + " from=" + move.From + " to=" + move.To
                    + " captured=" + move.CapturedPieces.Count + " finished=" + move.Finished + " extra=" + move.ExtraRoll + " " + state());
                // Path: out of the base onto the start square (0.3 s), or one hop per square.
                var path = new List<Vector2>();
                if (move.LeftBase) path.Add(px(cellOf(seat, piece, 0)));
                else for (int p = move.From + 1; p <= move.To; p++) path.Add(px(cellOf(seat, piece, p)));
                var view = views[seat, piece];
                view.localScale = Vector3.one;
                // APK Piece: moveDuration 0.3 s per square with the ease-out
                // moveCurve and a 0.2-square jumpCurve hop, no scaling [D];
                // that the duration is per square is inferred [I].
                const float leg = .3f;
                DiceKitHop(session, view, path, leg, cell * .2f, i => { if (!MotionInstant) Play(Sfx.Place); }, () =>
                {
                    if (session != _screenSession) return;
                    shown[seat, piece] = move.To;
                    float wait = 0;
                    if (move.CapturedPieces.Count > 0)
                    {
                        Play(Sfx.Merge);
                        Vector2 hit = path[path.Count - 1];
                        DiceKitBurst(fxLayer, hit, LudoColors[game.ColorOf(seat)], 14, cell * .9f);
                        for (int i = 0; i < move.CapturedPieces.Count; i++)
                        {
                            int vs = move.CapturedSeats[i], vk = move.CapturedPieces[i];
                            shown[vs, vk] = LudoRefGame.Base;
                            var back = new List<Vector2> { px(cellOf(vs, vk, LudoRefGame.Base)) };
                            // moveToTableDuration 0.4 s along the ease-out moveToTableCurve [D].
                            DiceKitHop(session, views[vs, vk], back, .4f, 0, null, null, 0);
                        }
                        wait = .45f;
                    }
                    if (move.Finished)
                    {
                        Play(Sfx.Good);
                        DiceKitBurst(fxLayer, px(LudoFinishCell(game.ColorOf(seat))), LudoColors[game.ColorOf(seat)], 18, cell * 1.2f);
                    }
                    if (move.LeftBase && !MotionInstant) Play(Sfx.Pop);
                    VersusAfter(session, MotionInstant ? 0 : wait, () =>
                    {
                        layout(); refreshScores();
                        if (move.GameOver) { VersusAfter(session, MotionInstant ? 0 : 2f, finish); return; }
                        if (move.ExtraRoll && !game.IsBot(seat)) DiceKitToast(page, "Ludo.Toast", "You rolled a 6 - roll again!", centreToastY, .9f);
                        VersusAfter(session, MotionInstant ? 0 : .25f, beginTurn);
                    });
                }, 0);
            };

            Action rollTap = () =>
            {
                if (!rollOpen || game.IsBot(game.Current) || game.Phase != LudoRefGame.PhaseRoll) return;
                doRoll();
            };
            roll.onClick.AddListener(() => rollTap());
            dieTap.onClick.AddListener(() => rollTap());
            reRoll.onClick.AddListener(() =>
            {
                if (session != _screenSession || !game.CanReRoll || game.IsBot(game.Current)) return;
                offerToken++; DiceKitEnable(reRoll, false, false); timer.enabled = false;
                int value = game.RollValue(random);
                Play(Sfx.Flip);
                DiceKitRoll(session, die, value, dieHome + new Vector2(topColor(game.ColorOf(game.Current)) ? 60 : -60, topColor(game.ColorOf(game.Current)) ? -40 : 40), dieHome, .5f, 0, () =>
                {
                    if (session != _screenSession) return;
                    int outcome = game.ReRoll(value); save0();
                    Debug.Log("ReferenceLudo reroll value=" + value + " outcome=" + outcome + " " + state());
                    if (outcome == 1 && game.Phase == LudoRefGame.PhaseNoMove)
                    {
                        DiceKitToast(page, "Ludo.Toast", "Still no move - the turn passes.", centreToastY, .9f);
                        passWithToast(game.Current);
                        return;
                    }
                    VersusAfter(session, MotionInstant ? 0 : .2f, () => afterRoll(outcome));
                });
            });

            finish = () =>
            {
                if (session != _screenSession || !game.IsOver) return;
                int outcome = game.Winner == 0 ? 1 : 2;
                if (outcome == 1) AnalyticsWin(id); else AnalyticsLoss(id);
                if (!save.counted)
                {
                    if (vsBot) { if (outcome == 1) save.youWins++; else save.botWins++; }
                    else { if (outcome == 1) save.redWins++; else save.blueWins++; }
                    save.counted = true; save.nextStarter = (game.Starter + 1) % game.Players;
                    save0();
                }
                Play(outcome == 1 || !vsBot ? Sfx.Win : Sfx.Lose);
                Debug.Log("ReferenceLudo end winner=" + game.Winner + " " + state());
                VersusDropTurnArc(session, page, 0);
                VersusRoundEnd("Ludo", outcome, vsBot, () => { restart(); AnalyticsNextLevel(id); }, () => BackToLobby(id));
            };

            DiceKitEnable(roll, false, false);
            Debug.Log("ReferenceLudo enter " + state());
            // Resume: a saved die waiting for a move or a pass.
            if (game.Phase == LudoRefGame.PhaseMove) VersusAfter(session, MotionInstant ? 0 : .5f, () => afterRoll(0));
            else if (game.Phase == LudoRefGame.PhaseNoMove) VersusAfter(session, MotionInstant ? 0 : .5f, () => passWithToast(game.Current));
            else VersusAfter(session, MotionInstant ? 0 : .3f, beginTurn); // with the 1.2 s turn-change wait: APK delayToShowButtonAtStart 1.5 s
        }
    }
}
