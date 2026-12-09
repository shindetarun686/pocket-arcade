using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PocketArcade
{
    // Backgammon (87_BACKGAMMON) reference screen, 2026-11-27. Gameplay follows
    // the APK data (UIReview/apk-ui-analysis-20261127/87_BACKGAMMON.md); the look
    // is Pocket Arcade's own (procedural board, checkers and dice, own wording).
    //   [D] rules in BackgammonRefModels.cs; ROLL, undo and
    //       COMPLETE controls per player (BLUE's at the top in friend mode); die
    //       roll 0.5-0.7 s along the APK throw curve; selectable points glow,
    //       then the reachable points with the die that reaches them; a
    //       message when a centre piece cannot re-enter; 3 bot tiers.
    //   [D] 2026-11-30 match pass (UIReview/apk-ui-analysis-20261130/87_BACKGAMMON-match.md):
    //       landscape board from the decoded prefab (12.8-unit camera): 12
    //       points top / bottom, vertical centre bar, RED home bottom-right,
    //       trays above / below the right half, dice thrown from below
    //       (BLUE: above) into the roller's half, die tags just outside the
    //       board edge, used-dice slots, ROLL / DONE centred at the bottom
    //       with undo 5.09 units to the side.
    //   [I] colours and drawing, the one-tap move when a piece has a single
    //       destination, checker flight 0.28 s, bot pacing 0.27 s per step,
    //       where the used-dice slots and centre pieces sit.
    public sealed partial class PocketArcadeApp
    {
        private BackgammonRefGame _backgammonRef;
        private const string BackgammonRefKey = "backgammon.v1";

        private static Color BgPage { get { return PaperPage; } }
        // Paper look: walnut frame, green felt, crimson and sand points, cream and charcoal checkers.
        private static readonly Color BgFrame = new Color32(92, 60, 42, 255);
        private static readonly Color BgFace = new Color32(48, 100, 78, 255);
        private static readonly Color BgPointDark = new Color32(168, 72, 90, 255);
        private static readonly Color BgPointLight = new Color32(224, 192, 122, 255);
        private static readonly Color BgBarFill = new Color32(94, 58, 40, 255);
        private static readonly Color BgSelect = new Color32(247, 190, 58, 255);
        private static readonly Color[] BgChecker = {
            new Color32(242, 234, 210, 255), new Color32(62, 50, 56, 255) };
        private static readonly Color BgDieBody = new Color32(250, 244, 230, 255);
        private static readonly Color BgDiePip = new Color32(38, 28, 40, 255);

        // For the lead: PLAY VS. BOT / PLAY VS. FRIEND.
        private void SetReferenceBackgammonMode(bool vsBot) { SaveStore.SetInt(BackgammonRefKey + ".mode", vsBot ? 1 : 0); }

        private void ShowReferenceBackgammon()
        {
            int session = ++_screenSession;
            const string id = "87_BACKGAMMON";
            int tier = BackgammonRefGame.ClampTier(ReferenceDifficultyFor(id));
            bool vsBot = SaveStore.GetInt(BackgammonRefKey + ".mode", 1) != 0;
            string key = BackgammonRefKey + "." + tier;
            var random = new System.Random(MotionInstant ? 87 : Environment.TickCount);
            var save = SaveStore.Load<BackgammonRefSave>(key);
            if (save == null || save.version != 1) save = new BackgammonRefSave();
            if (_backgammonRef == null || _backgammonRef.Tier != tier || _backgammonRef.VsBot != vsBot)
            {
                _backgammonRef = null;
                try { if (save.red != null) _backgammonRef = BackgammonRefGame.FromSave(save); }
                catch (ArgumentException) { _backgammonRef = null; }
                if (_backgammonRef != null && _backgammonRef.VsBot != vsBot) _backgammonRef = null;
            }
            if (_backgammonRef == null || _backgammonRef.IsOver)
            {
                _backgammonRef = new BackgammonRefGame(vsBot, tier, save.nextStarter == 1 ? 1 : 0, random);
                save.counted = false;
            }
            var game = _backgammonRef;
            Action save0 = () => { game.WriteTo(save); SaveStore.Write(key, save); };
            save0();

            Action restart = () =>
            {
                _backgammonRef = null; save.red = null; save.counted = false; SaveStore.Write(key, save);
                ShowReferenceBackgammon();
            };

            float H = ReviewHeight;
            var page = ReviewPage(BgPage, "Reference.Backgammon");
            var backdrop = BoardPaperBackdrop(page, "Backgammon.PageColour");
            _back = () => BackToLobby(id);
            Text[] scores;
            if (vsBot)
            {
                scores = BoardPaperBar(page, "Backgammon", () => BackToLobby(id),
                    () => VersusConfirm("Backgammon", "Restart game?", "You will lose all your progress!", () => { restart(); AnalyticsRestart(id); }),
                    Loc.T("YOU"), game.BorneOff(0).ToString(), Loc.T(StrengthNames[tier].ToUpperInvariant()), "VS", Loc.T("BOT"), game.BorneOff(1).ToString());
            }
            else { scores = VersusFriendHud(page, "Backgammon", 2, 0, game.BorneOff(0), game.BorneOff(1), () => BackToLobby(id)); BoardPaperFriendSwatches(page, "Backgammon", 2, BgChecker[0], BgChecker[1]); }

            // ---- geometry: APK prefab 87_BACKGAMMON decoded to world units [D] ----
            // Camera 12.8 units wide. The board lies across the screen: 12
            // points along the top edge and 12 along the bottom (1 unit apart,
            // x +-0.7 .. +-5.7, stacks from y +-5.21 toward +-1.53), a thin
            // vertical centre bar at x 0, frame 13.13 x 11.93. RED's home is
            // bottom-right (its point 1 at x 5.7) and BLUE's top-right; the
            // bear-off trays sit above / below the right half (x 1.9-5.4, y
            // +-7), each player's dice land in their own half (RED left, BLUE
            // right), ROLL / COMPLETE at y -9.06 (BLUE +9.06, turned) with undo
            // 5.09 to the side. Our own wood colours and drawing.
            float top = vsBot ? 236 : 24;
            float span = vsBot ? 7.95f + 10.1f : 20.2f;
            float u = Mathf.Min(720f / 13.4f, (H - top - 24) / span);
            float cy = vsBot ? Mathf.Max(H / 2, top + 7.95f * u) : Mathf.Max(H / 2, top + 10.1f * u);
            Func<float, float> wx = x => 360 + x * u;
            Func<float, float> wy = y => cy - y * u;
            float cr = .45f * u;
            Func<int, bool> topRow = a => a >= 13;
            Func<int, float> pointX = a => a <= 6 ? 6.7f - a : a <= 12 ? 6.3f - a : a <= 18 ? a - 18.7f : a - 18.3f;
            Func<int, float> sideSign = a => topRow(a) ? 1 : -1;
            float barX = 360;

            var boardLayer = VersusLayer(page, "Backgammon.Board");
            BoardPaperWood(boardLayer, "Backgammon.Frame", wx(-6.6f), wy(5.96f), 13.2f * u, 11.93f * u, .5f * u, 0);
            DiceKitPlate(boardLayer, "Backgammon.Trim", new Color32(54, 34, 26, 255), wx(-6.39f), wy(5.725f), 12.78f * u, 11.45f * u, .34f * u);
            DiceKitPlate(boardLayer, "Backgammon.Face", BgFace, wx(-6.33f), wy(5.665f), 12.66f * u, 11.33f * u, .3f * u);
            var highlights = new Image[26];
            for (int a = 1; a <= 24; a++)
            {
                float x = pointX(a), sgn = sideSign(a);
                Color c = a % 2 == 0 ? BgPointDark : BgPointLight;
                float tipY = sgn * 1.05f, baseY = sgn * 5.6f;
                var tri = topRow(a)
                    ? DiceKitTri(boardLayer, "Backgammon.Spike." + a, c, wx(x - .48f), wy(baseY), .96f * u, (5.6f - 1.05f) * u, new Vector2(0, 1), new Vector2(1, 1), new Vector2(.5f, 0))
                    : DiceKitTri(boardLayer, "Backgammon.Spike." + a, c, wx(x - .48f), wy(tipY), .96f * u, (5.6f - 1.05f) * u, new Vector2(0, 0), new Vector2(.5f, 1), new Vector2(1, 0));
                var glow = DiceKitPlate(boardLayer, "Backgammon.Glow." + a, new Color(BgSelect.r, BgSelect.g, BgSelect.b, .42f), wx(x - .47f), topRow(a) ? wy(5.62f) : wy(-1.0f), .94f * u, 4.62f * u, .3f * u);
                glow.enabled = false; highlights[a] = glow;
            }
            DiceKitPlate(boardLayer, "Backgammon.Bar", BgBarFill, wx(-.18f), wy(5.68f), .36f * u, 11.36f * u, .18f * u);
            var barGlow = DiceKitPlate(boardLayer, "Backgammon.BarGlow", new Color(BgSelect.r, BgSelect.g, BgSelect.b, .5f), wx(-.6f), wy(4.2f), 1.2f * u, 8.4f * u, .5f * u);
            barGlow.enabled = false;
            // Bear-off trays above / below the right half [D]; used-dice slots
            // on the left of each tray [I placement] (BackgammonDiceSlots).
            var trays = new Image[2];
            Func<int, float> trayY = seat => wy(seat == 0 ? -7f : 7f);
            for (int s = 0; s < 2; s++)
            {
                DiceKitPlate(boardLayer, "Backgammon.Tray." + s, new Color(0, 0, 0, .22f), wx(1.45f), trayY(s) - .9f * u, 4.4f * u, 1.8f * u, .9f * u);
                DiceKitPlate(boardLayer, "Backgammon.TrayTint." + s, new Color(BgChecker[s].r, BgChecker[s].g, BgChecker[s].b, .24f), wx(1.45f), trayY(s) - .9f * u, 4.4f * u, 1.8f * u, .9f * u);
                trays[s] = DiceKitPlate(boardLayer, "Backgammon.TrayGlow." + s, new Color(BgSelect.r, BgSelect.g, BgSelect.b, .55f), wx(1.45f), trayY(s) - .9f * u, 4.4f * u, 1.8f * u, .9f * u);
                trays[s].enabled = false;
            }

            var pieceLayer = VersusLayer(page, "Backgammon.Pieces");
            var fxLayer = VersusLayer(page, "Backgammon.Fx");
            // Positions (page px) of checker j of n on absolute point a: from the
            // edge (5.21) toward the middle, 0.92 apart, squeezed above five [D].
            Func<int, int, int, Vector2> slot = (a, j, n) =>
            {
                float step = n <= 5 ? .92f : 3.68f / (n - 1);
                return new Vector2(wx(pointX(a)), wy(sideSign(a) * (5.21f - j * step)));
            };
            // Centre pieces sit on the bar (BoardCenter): RED below the middle, BLUE above [I].
            Func<int, int, Vector2> barSlot = (seat, j) => new Vector2(barX, wy((seat == 0 ? -1 : 1) * (.62f + j * .7f)));
            Func<int, int, Vector2> traySlot = (seat, j) => new Vector2(wx(1.9f + j * .25f), trayY(seat));
            Func<Transform, int, Vector2, float, RectTransform> checker = (parent, seat, p, d) =>
            {
                var holder = new GameObject("Backgammon.Checker", typeof(RectTransform)).GetComponent<RectTransform>();
                holder.SetParent(parent, false); PlaceCentered(holder, p.x - d / 2, p.y - d / 2, d, d);
                Color c = BgChecker[seat];
                DiceKitDisc(holder, "Shadow", new Color(0, 0, 0, .3f), d / 2 + d * .04f, d / 2 + d * .08f, d);
                DiceKitDisc(holder, "Rim", DiceKitDarker(c, .68f), d / 2, d / 2, d);
                DiceKitDisc(holder, "Face", c, d / 2, d / 2 - d * .03f, d * .84f);
                DiceKitDisc(holder, "Inner", DiceKitDarker(c, .9f), d / 2, d / 2 - d * .03f, d * .56f);
                DiceKitDisc(holder, "Gloss", new Color(1, 1, 1, .55f), d * .35f, d * .3f, d * .16f);
                return holder;
            };
            const int BarCode = 26, OffCode = 27;
            // Draws every checker from the model; hideSeat/hideCode leaves out one (in flight).
            Action<int, int> render = (hideSeat, hideCode) =>
            {
                for (int i = pieceLayer.childCount - 1; i >= 0; i--) Destroy(pieceLayer.GetChild(i).gameObject);
                for (int s = 0; s < 2; s++)
                {
                    for (int a = 1; a <= 24; a++)
                    {
                        int n = game.CountAt(s, a); if (s == hideSeat && a == hideCode) n--;
                        for (int j = 0; j < n; j++) checker(pieceLayer, s, slot(a, j, n), 2 * cr).name = "Backgammon.Checker." + s + "." + a + "." + j;
                    }
                    int bar = game.OnBar(s); if (s == hideSeat && hideCode == BarCode) bar--;
                    for (int j = 0; j < bar; j++) checker(pieceLayer, s, barSlot(s, j), 2 * cr * .92f).name = "Backgammon.BarChecker." + s + "." + j;
                    int off = game.BorneOff(s); if (s == hideSeat && hideCode == OffCode) off--;
                    for (int j = 0; j < off; j++)
                    {
                        // Borne-off checkers stand on edge in the tray (thin slices) [D].
                        Vector2 p = traySlot(s, j);
                        DiceKitPlate(pieceLayer, "Backgammon.Off." + s + "." + j, DiceKitDarker(BgChecker[s], .68f), p.x - .11f * u, p.y - .62f * u, .22f * u, 1.24f * u, .08f * u);
                        DiceKitPlate(pieceLayer, "Backgammon.OffFace." + s + "." + j, BgChecker[s], p.x - .08f * u, p.y - .58f * u, .16f * u, 1.12f * u, .06f * u);
                    }
                }
                if (vsBot) { scores[0].text = game.BorneOff(0).ToString(); scores[1].text = game.BorneOff(1).ToString(); }
                else { scores[0].text = game.BorneOff(0).ToString(); scores[1].text = game.BorneOff(1).ToString(); }
            };
            render(-1, -1);

            // Dice land in the roller's half (RED targets x -5 / -2.99, BLUE
            // 3.38 / 1.38, y 0), thrown from below / above the board (+-2.9, -+9) [D].
            var diceViews = new RectTransform[2];
            Func<int, int, Vector2> diceTarget = (seat, i) => seat == 0 ? new Vector2(wx(i == 0 ? -4.9f : -2.95f), wy(0)) : new Vector2(wx(i == 0 ? 3.38f : 1.38f), wy(0));
            Func<int, int, Vector2> diceSpawn = (seat, i) => seat == 0 ? new Vector2(wx(i == 0 ? -2.9f : 2.9f), wy(-9f)) : new Vector2(wx(i == 0 ? 2.9f : -2.9f), wy(9f));
            Vector2[] diceAt = { diceTarget(game.Current, 0), diceTarget(game.Current, 1) };
            float dieSize = 1.15f * u;
            for (int i = 0; i < 2; i++)
            {
                diceViews[i] = DiceKitDie(page, "Backgammon.Die." + i, diceAt[i].x, diceAt[i].y, dieSize, BgDieBody, BgDiePip, i == 0 ? Mathf.Max(1, game.Die1) : Mathf.Max(1, game.Die2));
                UiMotion.Ensure<CanvasGroup>(diceViews[i].gameObject).alpha = game.Phase == BackgammonRefGame.PhaseMove ? 1 : 0;
            }
            var doubleBadge = ReviewText(page, "", 0, 0, 120, 34, 24, Color.white);
            doubleBadge.alignment = TextAnchor.MiddleCenter; doubleBadge.raycastTarget = false; doubleBadge.name = "Backgammon.DoubleLeft";
            Action<int> placeDice = seat =>
            {
                for (int i = 0; i < 2; i++) { diceAt[i] = diceTarget(seat, i); diceViews[i].anchoredPosition = new Vector2(diceAt[i].x, -diceAt[i].y); }
                Place(doubleBadge.rectTransform, (diceAt[0].x + diceAt[1].x) / 2 - 60, diceAt[0].y + dieSize / 2 + 4, 120, 34);
            };
            placeDice(game.Current);
            // Used-dice slots: up to four per player beside the tray (APK
            // RedDiceSlot1-4 / BlueDiceSlot1-4 with a "used" cover) [D]; placement [I].
            var usedSlots = new RectTransform[2, 4]; var usedCover = new Image[2, 4];
            for (int s = 0; s < 2; s++)
                for (int k = 0; k < 4; k++)
                {
                    float sx = wx(-5.6f + k * 1.15f), sy = trayY(s);
                    DiceKitDisc(boardLayer, "Backgammon.DiceSlot." + s + "." + k, new Color(0, 0, 0, .25f), sx, sy, .95f * u);
                    usedSlots[s, k] = DiceKitDie(boardLayer, "Backgammon.DiceSlotDie." + s + "." + k, sx, sy, .78f * u, BgDieBody, BgDiePip, 1);
                    foreach (var g in usedSlots[s, k].GetComponentsInChildren<Graphic>()) g.raycastTarget = false;
                    usedCover[s, k] = DiceKitDisc(boardLayer, "Backgammon.DiceSlotUsed." + s + "." + k, new Color(.26f, .29f, .32f, .84f), sx, sy, .74f * u);
                    usedSlots[s, k].gameObject.SetActive(false); usedCover[s, k].enabled = false;
                }

            // Controls: per seat (BLUE's turned to face the far side in friend mode).
            var rollButtons = new Button[2]; var completeButtons = new Button[2]; var undoButtons = new Button[2];
            Action rollTap = null, completeTap = null, undoTap = null;
            float pillW = 7.52f * u, pillH = Mathf.Max(96, 1.82f * u), undoD = Mathf.Max(96, 1.82f * u);
            for (int s = 0; s < (vsBot ? 1 : 2); s++)
            {
                var holder = new GameObject("Backgammon.Controls." + s, typeof(RectTransform)).GetComponent<RectTransform>();
                holder.SetParent(page, false);
                float rowY = wy(s == 0 ? -9.057f : 9.057f);
                PlaceCentered(holder, 0, rowY - 65, 720, 130);
                if (s == 1) holder.localRotation = Quaternion.Euler(0, 0, 180);
                string suffix = vsBot ? "" : (s == 0 ? ".Red" : ".Blue");
                rollButtons[s] = DiceKitPill(holder, "Backgammon.Roll" + suffix, "ROLL", BgChecker[s], 360 - pillW / 2, 65 - pillH / 2 - 4, pillW, pillH, () => { if (rollTap != null) rollTap(); });
                completeButtons[s] = DiceKitPill(holder, "Backgammon.Complete" + suffix, "DONE", DiceKitGreen, 360 - pillW / 2, 65 - pillH / 2 - 4, pillW, pillH, () => { if (completeTap != null) completeTap(); });
                BoardPaperPrimary(rollButtons[s], "Roll", "ROLL"); BoardPaperPrimary(completeButtons[s], "Done", "DONE");
                undoButtons[s] = BoardPaperTool(holder, "Backgammon.Undo" + suffix, "undo", null, 360 + 5.09f * u, 65, undoD, () => { if (undoTap != null) undoTap(); });
                DiceKitEnable(rollButtons[s], false, false); DiceKitEnable(completeButtons[s], false, false); DiceKitEnable(undoButtons[s], false, false);
            }
            Func<int, int> ctl = seat => vsBot ? 0 : seat;
            Action hideControls = () =>
            {
                for (int s = 0; s < 2; s++) if (rollButtons[s] != null) { DiceKitEnable(rollButtons[s], false, false); DiceKitEnable(completeButtons[s], false, false); DiceKitEnable(undoButtons[s], false, false); }
            };

            Func<string> state = () =>
            {
                var sb = new System.Text.StringBuilder();
                for (int a = 1; a <= 24; a++) { int r = game.CountAt(0, a), b = game.CountAt(1, a); if (a > 1) sb.Append(','); sb.Append(r > 0 ? "r" + r : b > 0 ? "b" + b : "0"); }
                var dice = game.RemainingDice; var ds = new System.Text.StringBuilder(); foreach (int d in dice) ds.Append(d);
                return "mode=" + (vsBot ? "bot" : "friend") + " tier=" + tier + " turn=" + (game.IsOver ? "over" : game.Current == 0 ? (vsBot ? "you" : "red") : (vsBot ? "bot" : "blue"))
                    + " phase=" + game.Phase + " dice=" + game.Die1 + "-" + game.Die2 + " left=" + ds + " bar=" + game.OnBar(0) + "/" + game.OnBar(1)
                    + " off=" + game.BorneOff(0) + "/" + game.BorneOff(1) + " pips=" + game.Pips(0) + "/" + game.Pips(1) + " moves=" + game.Moves + " points=" + sb;
            };

            int selected = -1; // player-relative source (25 = bar)
            bool inputOpen = false;
            var targets = new Dictionary<int, BackgammonStep>(); // destination code -> step
            Func<int, int, int> codeOf = (seat, rel) => rel == BackgammonRefGame.Bar ? BarCode : rel == BackgammonRefGame.Off ? OffCode : BackgammonRefGame.Absolute(seat, rel);
            Func<int, int, int, Vector2> posOf = (seat, code, j) =>
            {
                if (code == BarCode) return barSlot(seat, j);
                if (code == OffCode) return traySlot(seat, j);
                return slot(code, j, j + 1);
            };
            Action clearHighlights = () =>
            {
                for (int a = 1; a <= 24; a++) highlights[a].enabled = false;
                barGlow.enabled = false; trays[0].enabled = false; trays[1].enabled = false;
                for (int i = fxLayer.childCount - 1; i >= 0; i--) if (fxLayer.GetChild(i).name.StartsWith("Backgammon.Tag", StringComparison.Ordinal)) Destroy(fxLayer.GetChild(i).gameObject);
            };
            Action refreshDice = () =>
            {
                var left = game.RemainingDice;
                // Used-dice slots of the player to move: one die per move, covered once used.
                for (int s = 0; s < 2; s++)
                    for (int k = 0; k < 4; k++) { usedSlots[s, k].gameObject.SetActive(false); usedCover[s, k].enabled = false; }
                if (game.Phase == BackgammonRefGame.PhaseMove)
                {
                    int seat = game.Current, total = game.IsDouble ? 4 : 2;
                    var rest0 = new List<int>(left);
                    for (int k = 0; k < total; k++)
                    {
                        int value = game.IsDouble ? game.Die1 : k == 0 ? game.Die1 : game.Die2;
                        usedSlots[seat, k].gameObject.SetActive(true); DiceKitShow(usedSlots[seat, k], value);
                        bool unused = rest0.Remove(value);
                        usedCover[seat, k].enabled = !unused;
                    }
                }
                if (game.Phase != BackgammonRefGame.PhaseMove) { doubleBadge.text = ""; return; }
                if (game.IsDouble) { doubleBadge.text = left.Count > 0 ? Loc.T("x") + left.Count : ""; for (int i = 0; i < 2; i++) diceViews[i].GetComponent<CanvasGroup>().alpha = left.Count > i ? 1 : .35f; }
                else
                {
                    doubleBadge.text = "";
                    diceViews[0].GetComponent<CanvasGroup>().alpha = left.Contains(game.Die1) ? 1 : .35f;
                    var rest = new List<int>(left); rest.Remove(game.Die1);
                    diceViews[1].GetComponent<CanvasGroup>().alpha = rest.Contains(game.Die2) || (game.Die1 != game.Die2 && left.Contains(game.Die2)) ? 1 : .35f;
                }
            };
            Action showSelectable = null, updateControls = null;
            showSelectable = () =>
            {
                clearHighlights(); targets.Clear(); selected = -1;
                int seat = game.Current;
                foreach (int rel in game.SelectableFrom())
                {
                    if (rel == BackgammonRefGame.Bar) { barGlow.enabled = true; PlaceCentered(barGlow.rectTransform, barX - .6f * u, seat == 0 ? wy(-.1f) : wy(4.3f), 1.2f * u, 4.2f * u); }
                    else highlights[BackgammonRefGame.Absolute(seat, rel)].enabled = true;
                }
            };
            Action<int> select = rel =>
            {
                clearHighlights(); targets.Clear(); selected = rel;
                int seat = game.Current;
                foreach (var st in game.StepsFrom(rel))
                {
                    int code = codeOf(seat, st.To);
                    if (targets.ContainsKey(code)) continue;
                    targets[code] = st;
                    if (code == OffCode) trays[seat].enabled = true;
                    else
                    {
                        highlights[code].enabled = true;
                        Vector2 p = slot(code, 0, 1);
                        // A die tag at the point's DiceIndicatorPosition, just outside the board edge (y +-5.93) [D].
                        var tag = DiceKitDie(fxLayer, "Backgammon.Tag." + code, wx(pointX(code)), wy(sideSign(code) * 5.93f), .62f * u, BgDieBody, BgDiePip, st.Die);
                        tag.name = "Backgammon.Tag." + code;
                    }
                }
                if (rel == BackgammonRefGame.Bar) { barGlow.enabled = true; PlaceCentered(barGlow.rectTransform, barX - .6f * u, seat == 0 ? wy(-.1f) : wy(4.3f), 1.2f * u, 4.2f * u); }
                else highlights[BackgammonRefGame.Absolute(seat, rel)].enabled = true;
                Debug.Log("ReferenceBackgammon select from=" + rel + " targets=" + targets.Count);
            };

            Action beginTurn = null, finish = null, botPlay = null;
            Action<BackgammonStep, Action> animateStep = null;

            updateControls = () =>
            {
                hideControls();
                if (game.IsOver || game.Phase != BackgammonRefGame.PhaseMove || (vsBot && game.Current == 1)) return;
                int c = ctl(game.Current);
                bool canComplete = game.CanComplete;
                DiceKitEnable(completeButtons[c], canComplete, canComplete);
                DiceKitEnable(undoButtons[c], game.CanUndo, true);
            };

            animateStep = (st, done) =>
            {
                int seat = game.Current, opp = 1 - seat;
                int fromCode = codeOf(seat, st.From), toCode = codeOf(seat, st.To);
                int fromCount = fromCode == BarCode ? game.OnBar(seat) : fromCode == OffCode ? game.BorneOff(seat) : game.CountAt(seat, fromCode);
                Vector2 from = posOf(seat, fromCode, Mathf.Max(0, fromCount - 1));
                if (fromCode != BarCode && fromCode != OffCode) from = slot(fromCode, fromCount - 1, fromCount);
                game.Apply(st.From, st.Die); save0();
                int toCount = toCode == BarCode ? game.OnBar(seat) : toCode == OffCode ? game.BorneOff(seat) : game.CountAt(seat, toCode);
                Vector2 to = toCode == OffCode ? traySlot(seat, toCount - 1) : slot(toCode, toCount - 1, toCount);
                Debug.Log("ReferenceBackgammon step " + st + " by " + st.Die + " " + state());
                Play(st.Hit ? Sfx.Merge : toCode == OffCode ? Sfx.Good : Sfx.Place);
                if (MotionInstant) { render(-1, -1); refreshDice(); if (done != null) done(); return; }
                render(seat, toCode);
                var flyer = checker(fxLayer, seat, from, 2 * cr);
                DiceKitHop(session, flyer, new List<Vector2> { to }, .28f, cr * 1.2f, null, () =>
                {
                    if (flyer != null) Destroy(flyer.gameObject);
                    if (session != _screenSession) return;
                    if (st.Hit)
                    {
                        DiceKitBurst(fxLayer, to, BgChecker[seat], 12, cr * 1.4f);
                        // The hit checker flies to the centre bar.
                        render(opp, BarCode);
                        var victim = checker(fxLayer, opp, to, 2 * cr);
                        DiceKitHop(session, victim, new List<Vector2> { barSlot(opp, game.OnBar(opp) - 1) }, .32f, cr * 2, null, () =>
                        {
                            if (victim != null) Destroy(victim.gameObject);
                            if (session != _screenSession) return;
                            render(-1, -1); refreshDice(); if (done != null) done();
                        });
                        return;
                    }
                    if (toCode == OffCode) DiceKitBurst(fxLayer, to, BgChecker[seat], 10, cr * 1.2f);
                    render(-1, -1); refreshDice(); if (done != null) done();
                });
            };

            Action afterHumanStep = () =>
            {
                if (session != _screenSession) return;
                if (game.IsOver) { clearHighlights(); hideControls(); VersusAfter(session, MotionInstant ? 0 : .9f, finish); return; }
                updateControls();
                if (game.LegalSteps().Count > 0) { showSelectable(); inputOpen = true; }
                else { clearHighlights(); inputOpen = false; }
            };

            Action<int> pointTap = code =>
            {
                if (session != _screenSession || !inputOpen || game.IsOver || game.Phase != BackgammonRefGame.PhaseMove) return;
                if (vsBot && game.Current != 0) return;
                int seat = game.Current;
                BackgammonStep target;
                if (selected >= 0 && targets.TryGetValue(code, out target))
                {
                    inputOpen = false; clearHighlights(); targets.Clear(); selected = -1;
                    animateStep(target, afterHumanStep);
                    return;
                }
                int rel = code == BarCode ? BackgammonRefGame.Bar : code == OffCode ? -1 : BackgammonRefGame.Relative(seat, code);
                if (rel < 0) return;
                if (rel == selected) { showSelectable(); return; }
                if (!game.SelectableFrom().Contains(rel))
                {
                    if (game.OnBar(seat) > 0 && rel != BackgammonRefGame.Bar) DiceKitToast(page, "Backgammon.Toast", "Bring your piece in from the centre first.", wy(0) - 52, 1.2f);
                    return;
                }
                var steps = game.StepsFrom(rel);
                var distinct = new HashSet<int>(); foreach (var st in steps) distinct.Add(st.To);
                if (distinct.Count == 1)
                {
                    inputOpen = false; clearHighlights(); targets.Clear(); selected = -1;
                    // Prefer the larger die when both reach the same point (keeps the rule check simple).
                    BackgammonStep pick = steps[0]; foreach (var st in steps) if (st.Die > pick.Die) pick = st;
                    animateStep(pick, afterHumanStep);
                    return;
                }
                Play(Sfx.Tap);
                select(rel);
            };

            // Tap targets: whole rows of points, the bar, the trays.
            for (int a = 1; a <= 24; a++)
            {
                int code = a;
                // The whole point column from the board edge to the middle (1 unit wide).
                var b = ReviewButton(page, "Backgammon.Point." + a, "", new Color(1, 1, 1, 0), () => pointTap(code), wx(pointX(a) - .5f), topRow(a) ? wy(5.66f) : wy(0), u, 5.66f * u);
                b.transition = Selectable.Transition.None;
            }
            var barButton = ReviewButton(page, "Backgammon.Bar", "", new Color(1, 1, 1, 0), () => pointTap(BarCode), wx(-.35f), wy(5.66f), .7f * u, 11.32f * u);
            barButton.transition = Selectable.Transition.None;
            for (int s = 0; s < 2; s++)
            {
                var b = ReviewButton(page, "Backgammon.Off" + (s == 0 ? "" : ".Blue"), "", new Color(1, 1, 1, 0), () => pointTap(OffCode), wx(1.3f), trayY(s) - 1.0f * u, 4.7f * u, 2.0f * u);
                b.transition = Selectable.Transition.None;
            }
            // Dice sit above the bar's tap target but must not swallow taps.
            foreach (var d in diceViews) { d.SetAsLastSibling(); foreach (var g in d.GetComponentsInChildren<Graphic>()) g.raycastTarget = false; }
            doubleBadge.transform.SetAsLastSibling(); fxLayer.SetAsLastSibling();
            foreach (var g in fxLayer.GetComponentsInChildren<Graphic>()) g.raycastTarget = false;

            Action doRoll = () =>
            {
                if (session != _screenSession || game.IsOver || game.Phase != BackgammonRefGame.PhaseRoll) return;
                hideControls(); VersusDropTurnArc(session, page, .25f);
                int seat = game.Current;
                int d1 = 1 + random.Next(6), d2 = 1 + random.Next(6);
                Play(Sfx.Flip);
                placeDice(seat);
                int landed = 0;
                Action both = () =>
                {
                    if (++landed < 2 || session != _screenSession) return;
                    game.Roll(d1, d2); save0(); refreshDice();
                    Debug.Log("ReferenceBackgammon roll " + d1 + "-" + d2 + " " + state());
                    if (!game.HasAnyMove)
                    {
                        DiceKitToast(page, "Backgammon.Toast", game.OnBar(seat) > 0 ? "No free point to bring the centre piece in - turn lost." : "No move possible - turn lost.", wy(0) - 52, 1.5f);
                        VersusAfter(session, MotionInstant ? 0 : 1.8f, () =>
                        {
                            if (session != _screenSession) return;
                            game.Complete(); save0();
                            for (int i = 0; i < 2; i++) diceViews[i].GetComponent<CanvasGroup>().alpha = 0;
                            beginTurn();
                        });
                        return;
                    }
                    if (vsBot && seat == 1) { VersusAfter(session, MotionInstant ? 0 : .5f, botPlay); return; }
                    updateControls(); showSelectable(); inputOpen = true;
                };
                for (int i = 0; i < 2; i++)
                {
                    diceViews[i].GetComponent<CanvasGroup>().alpha = 1;
                    // APK _rollDuration 0.5-0.7 s.
                    float duration = .5f + (float)random.NextDouble() * .2f;
                    DiceKitRoll(session, diceViews[i], i == 0 ? d1 : d2, diceSpawn(seat, i), diceAt[i], duration, i * .05f, both);
                }
            };

            botPlay = () =>
            {
                if (session != _screenSession || game.IsOver || game.Current != 1) return;
                var plan = game.ChooseBotSequence(random);
                Debug.Log("ReferenceBackgammon bot plan=" + string.Join(" ", plan.ConvertAll(x => x.ToString()).ToArray()));
                int index = 0;
                Action next = null;
                next = () =>
                {
                    if (session != _screenSession) return;
                    if (game.IsOver) { VersusAfter(session, MotionInstant ? 0 : .9f, finish); return; }
                    if (index >= plan.Count)
                    {
                        VersusAfter(session, MotionInstant ? 0 : .45f, () =>
                        {
                            if (session != _screenSession || game.IsOver) return;
                            game.Complete(); save0();
                            for (int i = 0; i < 2; i++) diceViews[i].GetComponent<CanvasGroup>().alpha = 0;
                            beginTurn();
                        });
                        return;
                    }
                    var st = plan[index++];
                    VersusAfter(session, MotionInstant ? 0 : .27f, () => animateStep(st, next));
                };
                next();
            };

            beginTurn = () =>
            {
                if (session != _screenSession) return;
                clearHighlights(); inputOpen = false; selected = -1;
                if (game.IsOver) { VersusAfter(session, MotionInstant ? 0 : .6f, finish); return; }
                int seat = game.Current;
                VersusBlend(session, backdrop, seat == 0 ? VersusPlayerPage : VersusBotPage, .5f);
                Debug.Log("ReferenceBackgammon turn " + state());
                if (game.Phase == BackgammonRefGame.PhaseMove)
                {
                    // Resumed mid-turn (the saved dice, steps restarted).
                    placeDice(seat);
                    for (int i = 0; i < 2; i++) { diceViews[i].GetComponent<CanvasGroup>().alpha = 1; DiceKitShow(diceViews[i], i == 0 ? game.Die1 : game.Die2); }
                    refreshDice();
                    if (vsBot && seat == 1) { VersusAfter(session, MotionInstant ? 0 : .6f, botPlay); return; }
                    updateControls(); showSelectable(); inputOpen = true; return;
                }
                if (vsBot && seat == 1)
                {
                    var pill = VersusBotThinking(session, page, VersusPillOnPage, .12f, 0);
                    VersusAfter(session, MotionInstant ? 0 : .8f, () => { VersusEndThinking(session, pill, .2f, 0); doRoll(); });
                    return;
                }
                if (vsBot) DiceKitTurnArc(session, page);
                int c = ctl(seat);
                VersusAfter(session, MotionInstant ? 0 : .2f, () =>
                {
                    if (session != _screenSession || game.Current != seat || game.Phase != BackgammonRefGame.PhaseRoll) return;
                    DiceKitEnable(rollButtons[c], true);
                });
            };

            rollTap = () =>
            {
                if (game.Phase != BackgammonRefGame.PhaseRoll || (vsBot && game.Current != 0)) return;
                doRoll();
            };
            completeTap = () =>
            {
                if (session != _screenSession || !game.CanComplete || (vsBot && game.Current != 0)) return;
                game.Complete(); save0(); hideControls();
                for (int i = 0; i < 2; i++) diceViews[i].GetComponent<CanvasGroup>().alpha = 0;
                Debug.Log("ReferenceBackgammon complete " + state());
                VersusAfter(session, MotionInstant ? 0 : .3f, beginTurn);
            };
            undoTap = () =>
            {
                if (session != _screenSession || !game.CanUndo || (vsBot && game.Current != 0)) return;
                var st = game.Undo(); save0();
                Debug.Log("ReferenceBackgammon undo " + st + " " + state());
                Play(Sfx.Tap);
                render(-1, -1); refreshDice(); updateControls(); showSelectable(); inputOpen = true;
            };

            finish = () =>
            {
                if (session != _screenSession || !game.IsOver) return;
                int outcome = game.Winner == 0 ? 1 : 2;
                if (outcome == 1) AnalyticsWin(id); else AnalyticsLoss(id);
                if (!save.counted)
                {
                    if (vsBot) { if (outcome == 1) save.youWins++; else save.botWins++; }
                    else { if (outcome == 1) save.redWins++; else save.blueWins++; }
                    save.counted = true; save.nextStarter = 1 - game.Starter;
                    save0();
                }
                Debug.Log("ReferenceBackgammon end winner=" + game.Winner + " " + state());
                hideControls(); VersusDropTurnArc(session, page, 0);
                VersusRoundEnd("Backgammon", outcome, vsBot, () => { restart(); AnalyticsNextLevel(id); }, () => BackToLobby(id));
            };

            Debug.Log("ReferenceBackgammon enter " + state());
            VersusAfter(session, MotionInstant ? 0 : .45f, beginTurn);
        }
    }
}
