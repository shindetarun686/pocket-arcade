using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PocketArcade
{
    // Yatzy (71_YAZY) reference screen, 2026-11-27. Gameplay follows the APK data
    // (UIReview/apk-ui-analysis-20261127/71_YAZY.md); the look is Pocket
    // Arcade's own (procedural score sheet and dice, own wording).
    //   [D] rules in YatzyRefModels.cs; ROLL / Play buttons (pick a box, then
    //       Play); settings "Show points previews" and "Allow multiple
    //       Yatzies"; solo mode; bot pacing: 0.5 s before the first roll,
    //       0.3 s between rolls, 0.5 s to pick a box, 0.31 s after it; die roll
    //       0.5 s with 0.1 s between dice; bonus banner 2.4 s.
    //   [D] 2026-11-30 match pass (UIReview/apk-ui-analysis-20261130/71_YAZY-match.md):
    //       board, row grid, cells, dice sockets and the ROLL / Play frame are
    //       placed from the decoded prefab (world units, camera 16.4 wide);
    //       ROLL in the player's colour with three roll dots, Play green, grey
    //       when unusable; bonus badge 0.2 s scale-in, held 2.4 s.
    //   [I] cell drawing and colours, icon tags, the KEEP tags, all texts.
    public sealed partial class PocketArcadeApp
    {
        private YatzyRefGame _yatzyRef;
        private const string YatzyRefKey = "yatzy.v1";
        private const string YatzySettingPreviews = "pref.yatzy.previews";   // 1 = show points previews (default)
        private const string YatzySettingMultiple = "pref.yatzy.multiple";   // 1 = extra Yatzies score 100 + joker (default)
        private const string YatzySettingSolo = "pref.yatzy.solo";           // 1 = PLAY starts a solo game (YazySoloMode B)

        // Paper look: cream score sheet with a hairline edge, red-wood dice tray, burgundy pick colour.
        private static Color YatzyPage { get { return PaperPage; } }
        private static readonly Color YatzyRim = new Color32(112, 52, 58, 255);
        private static readonly Color YatzySheet = new Color32(252, 249, 242, 255);
        private static readonly Color YatzyInner = new Color32(246, 240, 230, 255);
        private static readonly Color YatzyBand = new Color32(240, 232, 220, 255);
        private static readonly Color YatzyLine = new Color32(206, 194, 180, 255);
        private static readonly Color YatzySheetEdge = new Color32(226, 216, 204, 255);
        private static readonly Color YatzySocket = new Color32(86, 36, 46, 255);
        private static readonly Color YatzyUsedFace = new Color32(255, 253, 248, 255);
        private static readonly Color YatzyUsedEdge = new Color32(226, 216, 204, 255);
        private static Color YatzyPreviewInk { get { return PaperText2; } }
        private static Color YatzyPick { get { return PaperAccent; } }
        private static readonly Color[] YatzySeat = { new Color32(184, 66, 86, 255), new Color32(76, 130, 188, 255) };
        // Our own short tags for the lower-section icon tiles (upper rows show a die).
        private static readonly string[] YatzyRowTags = { "", "", "", "", "", "", "3x", "4x", "3+2", "1-4", "1-5", "5x", "Sum" };

        // For the lead: PLAY VS. BOT / PLAY VS. FRIEND (the solo setting turns VS. BOT into a solo game).
        private void SetReferenceYatzyMode(bool vsBot) { SaveStore.SetInt(YatzyRefKey + ".mode", vsBot ? 1 : 0); }

        private void ShowReferenceYatzy()
        {
            int session = ++_screenSession;
            const string id = "71_YAZY";
            int tier = YatzyRefGame.ClampTier(ReferenceDifficultyFor(id));
            bool vsBot = SaveStore.GetInt(YatzyRefKey + ".mode", 1) != 0;
            bool solo = vsBot && SaveStore.GetInt(YatzySettingSolo, 0) != 0;
            bool previews = SaveStore.GetInt(YatzySettingPreviews, 1) != 0;
            bool multiple = SaveStore.GetInt(YatzySettingMultiple, 1) != 0;
            string key = solo ? YatzyRefKey + ".solo" : YatzyRefKey + "." + tier;
            var random = new System.Random(MotionInstant ? 71 : Environment.TickCount);
            var save = SaveStore.Load<YatzyRefSave>(key);
            if (save == null || save.version != 1) save = new YatzyRefSave();
            int players = solo ? 1 : 2;
            if (_yatzyRef == null || _yatzyRef.Tier != tier || _yatzyRef.VsBot != (vsBot && !solo) || _yatzyRef.Players != players)
            {
                _yatzyRef = null;
                try { if (save.scores != null) _yatzyRef = YatzyRefGame.FromSave(save); }
                catch (ArgumentException) { _yatzyRef = null; }
                if (_yatzyRef != null && (_yatzyRef.Players != players || _yatzyRef.VsBot != (vsBot && !solo))) _yatzyRef = null;
            }
            if (_yatzyRef != null && _yatzyRef.MultipleYatzies != multiple && _yatzyRef.Round == 0 && _yatzyRef.RollsUsed == 0) _yatzyRef = null;
            if (_yatzyRef == null || _yatzyRef.IsOver)
            {
                _yatzyRef = new YatzyRefGame(players, vsBot && !solo, tier, multiple, players == 2 ? save.nextStarter : 0);
                save.counted = false;
            }
            var game = _yatzyRef;
            Action save0 = () => { game.WriteTo(save); SaveStore.Write(key, save); };
            save0();

            Action restart = () =>
            {
                _yatzyRef = null; save.scores = null; save.counted = false; SaveStore.Write(key, save);
                ShowReferenceYatzy();
            };

            float H = ReviewHeight;
            var page = ReviewPage(PaperPage, "Reference.Yatzy");
            var backdrop = BoardPaperBackdrop(page, "Yatzy.PageColour");
            _back = () => BackToLobby(id);
            Text[] scores = null; Text soloScore = null;
            bool friend = !vsBot;
            if (!friend)
            {
                Action restartAsk = () => VersusConfirm("Yatzy", "Restart game?", "You will lose all your progress!", () => { restart(); AnalyticsRestart(id); });
                if (solo)
                {
                    var figures = BoardPaperBar(page, "Yatzy", () => BackToLobby(id), restartAsk,
                        Loc.T("SCORE"), game.Total(0).ToString(), null, null, Loc.T("BEST"), save.best.ToString());
                    soloScore = figures[0]; soloScore.name = "Yatzy.SoloScore"; figures[1].name = "Yatzy.SoloCaption";
                }
                else scores = BoardPaperBar(page, "Yatzy", () => BackToLobby(id), restartAsk,
                    Loc.T("YOU"), game.Total(0).ToString(), null, null, Loc.T("BOT"), game.Total(1).ToString());
            }
            else { scores = VersusFriendHud(page, "Yatzy", 2, 0, game.Total(0), game.Total(1), () => BackToLobby(id)); BoardPaperFriendSwatches(page, "Yatzy", 2, YatzySeat[0], YatzySeat[1]); }

            // ---- layout: APK prefab 71_YAZY decoded to world units [D] ----
            // Camera 16.4 units wide (GameScaler). Board panel at (0, 3.04),
            // 15.9 x 19.1 dark rim / 15.4 x 18.65 face; two columns of rows at
            // x -3.86 (1s-6s, then the bonus) and +3.86 (3x, 4x, FH, small,
            // large, Yatzy, chance), rows 2.62 apart from y 10.85; a row is an
            // icon tile (x -2.37, 1.94) then one 1.98 cell per player (x 0 red,
            // +2.28 blue). Dice sockets at y -8.3, 3.08 apart; ROLL / Play
            // frame at canvas y -230 of 600 (ROLL 184, Play 80 of a 264 frame
            // fitted to x +-7.14). Colours, glyphs and the cell drawing are our own.
            float top = friend ? 120 : 236;
            float u = Mathf.Min(720f / 16.4f, (H - top - 24) / 27.6f);
            float cy = Mathf.Max(H / 2, top + 12.65f * u);
            Func<float, float> wx = x => 360 + x * u;
            Func<float, float> wy = y => cy - y * u;
            float[] rowYs = { 10.85f, 8.23f, 5.61f, 2.98f, .36f, -2.26f };
            Func<int, Vector2> comboAt = c => c <= 5 ? new Vector2(-3.86f, rowYs[c]) : new Vector2(3.86f, c - 6 < 6 ? rowYs[c - 6] : -4.69f);
            Func<int, int, Vector2> cellAt = (seat, c) => { Vector2 r = comboAt(c); return new Vector2(wx(r.x + (seat == 0 ? -.01f : 2.28f)), wy(r.y)); };
            float cellW = 1.98f * u;
            DiceKitPlate(page, "Yatzy.SheetShadow", new Color(.14f, .1f, .15f, ReferenceDarkMode ? 0f : .16f), wx(-7.95f) + 2, wy(12.59f) + 8, 15.9f * u, 19.1f * u, .9f * u);
            DiceKitPlate(page, "Yatzy.Sheet", YatzySheetEdge, wx(-7.95f), wy(12.59f), 15.9f * u, 19.1f * u, .9f * u);
            DiceKitPlate(page, "Yatzy.SheetFace", YatzySheet, wx(-7.7f), wy(12.36f), 15.4f * u, 18.65f * u, .7f * u);
            DiceKitPlate(page, "Yatzy.SheetInner", YatzyInner, wx(-7.57f), wy(12.28f), 15.14f * u, 18.46f * u, .62f * u);
            for (int r = 1; r < 6; r += 2)
                for (int side = -1; side <= 1; side += 2)
                    DiceKitPlate(page, "Yatzy.Band." + r + "." + side, YatzyBand, wx(side * 3.86f - 3.84f), wy(rowYs[r] + 1.31f), 7.68f * u, 2.63f * u, .35f * u);
            DiceKitPlate(page, "Yatzy.Divider", new Color(YatzyLine.r, YatzyLine.g, YatzyLine.b, .38f), wx(-.08f), wy(12.36f), .16f * u, 18.65f * u, 1);
            for (int s = 0; s < players; s++)
                DiceKitPlate(page, "Yatzy.BonusLine." + s, YatzyLine, wx((s == 0 ? -3.86f : -1.56f) - .14f), wy(10.9f), .28f * u, 15.8f * u, .14f * u);
            // Seat names over the first cells (state not by colour alone) [I].
            for (int s = 0; s < players; s++)
                for (int side = -1; side <= 1; side += 2)
                {
                    int nameSize = Mathf.RoundToInt(Mathf.Max(15, .4f * u));
                    var name = ReviewText(page, solo ? Loc.T("SCORE") : friend ? Loc.T(s == 0 ? "RED" : "BLUE") : Loc.T(s == 0 ? "YOU" : "BOT"),
                        wx(side * 3.86f + (s == 0 ? -.01f : 2.28f)) - cellW * .75f, wy(12.33f) - 2, cellW * 1.5f, .5f * u + 4, nameSize, DiceKitDarker(YatzySeat[s], .8f));
                    name.alignment = TextAnchor.MiddleCenter; name.raycastTarget = false; name.resizeTextForBestFit = true; name.resizeTextMinSize = 12; name.resizeTextMaxSize = nameSize;
                }
            var cellBase = new Image[players, YatzyRefGame.Combos];
            var cellFace = new Image[players, YatzyRefGame.Combos];
            var cellText = new Text[players, YatzyRefGame.Combos];
            int picked = -1;
            Action<int> boxTap = null;
            for (int c = 0; c < YatzyRefGame.Combos; c++)
            {
                int combo = c; Vector2 r = comboAt(c);
                float ix = wx(r.x - 2.37f), iy = wy(r.y);
                if (c <= 5)
                {
                    DiceKitDisc(page, "Yatzy.RowIconRing." + c, YatzyLine, ix, iy, 1.72f * u);
                    var mini = DiceKitDie(page, "Yatzy.RowDie." + c, ix, iy, 1.3f * u, DiceKitIvory, DiceKitInk, c + 1);
                    foreach (var g in mini.GetComponentsInChildren<Graphic>()) g.raycastTarget = false;
                }
                else
                {
                    GrapeGem(DiceKitPlate(page, "Yatzy.RowTile." + c, PaperAccent, ix - .9f * u, iy - .85f * u, 1.8f * u, 1.7f * u, .4f * u), .4f * u, 4);
                    int tagSize = Mathf.RoundToInt(.62f * u);
                    var tag = ReviewText(page, Loc.T(YatzyRowTags[c]), ix - .85f * u, iy - .8f * u, 1.7f * u, 1.6f * u, tagSize, Color.white);
                    tag.alignment = TextAnchor.MiddleCenter; tag.raycastTarget = false; tag.resizeTextForBestFit = true; tag.resizeTextMinSize = 11; tag.resizeTextMaxSize = tagSize;
                    tag.name = "Yatzy.RowTag." + c;
                }
                for (int s = 0; s < players; s++)
                {
                    Vector2 at = cellAt(s, c);
                    cellBase[s, c] = DiceKitPlate(page, "Yatzy.CellBase." + s + "." + c, DiceKitDarker(YatzySeat[s], .86f), at.x - cellW / 2, at.y - cellW / 2, cellW, cellW, .42f * u);
                    cellFace[s, c] = DiceKitPlate(page, "Yatzy.CellFace." + s + "." + c, YatzySeat[s], at.x - cellW / 2, at.y - cellW / 2 - .1f * u, cellW, 1.8f * u, .42f * u);
                    var t = ReviewText(page, "", at.x - cellW / 2, at.y - cellW / 2 - .1f * u, cellW, 1.8f * u, Mathf.RoundToInt(.8f * u), Color.white);
                    t.alignment = TextAnchor.MiddleCenter; t.raycastTarget = false; t.name = "Yatzy.Cell." + s + "." + c;
                    cellText[s, c] = t;
                }
                // Tap target: the whole row (icon + cells), >= 96 px tall at full size.
                var button = ReviewButton(page, "Yatzy.Box." + c, "", new Color(1, 1, 1, 0), () => { if (boxTap != null) boxTap(combo); }, wx(r.x - 3.75f), wy(r.y) - 1.31f * u, 7.5f * u, 2.62f * u);
                button.transition = Selectable.Transition.None;
            }
            // Upper bonus (YazyBonus maxScore 63 -> 35): caption at x -6.22 and a
            // ring under each player's column that fills toward 63 [D]; drawing [I].
            var bonusCap = ReviewText(page, Loc.T("Bonus"), wx(-7.45f), wy(-4.15f), 2.45f * u, .9f * u, Mathf.RoundToInt(.5f * u), YatzyPreviewInk);
            bonusCap.alignment = TextAnchor.MiddleCenter; bonusCap.raycastTarget = false;
            var bonusVal = ReviewText(page, "+" + YatzyRefGame.UpperBonus, wx(-7.45f), wy(-4.85f), 2.45f * u, 1.0f * u, Mathf.RoundToInt(.62f * u), DiceKitSlate);
            bonusVal.alignment = TextAnchor.MiddleCenter; bonusVal.raycastTarget = false;
            var bonusFill = new Image[players]; var bonusText = new Text[players];
            for (int s = 0; s < players; s++)
            {
                float bx = wx(s == 0 ? -3.89f : -1.58f), by = wy(-4.93f);
                DiceKitDisc(page, "Yatzy.BonusRing." + s, new Color(YatzySeat[s].r, YatzySeat[s].g, YatzySeat[s].b, .25f), bx, by, 2.23f * u);
                var fill = DiceKitDisc(page, "Yatzy.BonusFill." + s, YatzySeat[s], bx, by, 2.23f * u);
                fill.type = Image.Type.Filled; fill.fillMethod = Image.FillMethod.Radial360; fill.fillOrigin = (int)Image.Origin360.Top; fill.fillClockwise = true; fill.fillAmount = 0;
                bonusFill[s] = fill;
                DiceKitDisc(page, "Yatzy.BonusCover." + s, YatzyInner, bx, by, 1.75f * u);
                int bonusSize = Mathf.RoundToInt(.6f * u);
                bonusText[s] = ReviewText(page, "", bx - u, by - .55f * u, 2 * u, 1.1f * u, bonusSize, DiceKitSlate);
                bonusText[s].alignment = TextAnchor.MiddleCenter; bonusText[s].raycastTarget = false; bonusText[s].name = "Yatzy.Bonus." + s;
                bonusText[s].resizeTextForBestFit = true; bonusText[s].resizeTextMinSize = 12; bonusText[s].resizeTextMaxSize = bonusSize;
            }

            // ---- dice sockets and buttons ----
            float diceY = wy(-8.3f), dieSize = 1.72f * u, sock = 2.25f * u;
            Func<int, float> dieX = i => wx((i - 2) * 3.08f);
            var diceViews = new RectTransform[5]; var keepTags = new GameObject[5]; var keepRings = new Image[5];
            Func<int, Vector2> dieAt = i => new Vector2(dieX(i), diceY);
            Action<int> dieTap = null;
            // Red-wood tray behind the five sockets (decoration).
            BoardPaperWood(page, "Yatzy.DiceTray", dieX(0) - sock * .85f, diceY - sock * .78f, dieX(4) - dieX(0) + sock * 1.7f, sock * 1.56f, sock * .5f, 2);
            for (int i = 0; i < 5; i++)
            {
                int index = i;
                keepRings[i] = DiceKitDisc(page, "Yatzy.KeepRing." + i, YatzySeat[0], dieX(i), diceY, sock + .36f * u);
                keepRings[i].enabled = false;
                DiceKitDisc(page, "Yatzy.Socket." + i, YatzyRim, dieX(i), diceY, sock);
                DiceKitDisc(page, "Yatzy.SocketIn." + i, YatzySocket, dieX(i), diceY, sock - .2f * u);
                var tag = DiceKitPlate(page, "Yatzy.Keep." + i, Color.white, dieX(i) - 1.0f * u, diceY + 1.05f * u, 2.0f * u, .66f * u, .33f * u);
                var tagText = ReviewText(tag.transform, Loc.T("KEEP"), 0, 0, 2.0f * u, .66f * u, Mathf.RoundToInt(.44f * u), DiceKitSlate);
                tagText.alignment = TextAnchor.MiddleCenter; tagText.raycastTarget = false;
                keepTags[i] = tag.gameObject;
                diceViews[i] = DiceKitDie(page, "Yatzy.Die." + i, dieX(i), diceY, dieSize, DiceKitIvory, DiceKitInk, game.Die(i) > 0 ? game.Die(i) : i + 1);
                foreach (var g in diceViews[i].GetComponentsInChildren<Graphic>()) g.raycastTarget = false;
                var b = ReviewButton(page, "Yatzy.Dice." + i, "", new Color(1, 1, 1, 0), () => { if (dieTap != null) dieTap(index); }, dieX(i) - 1.5f * u, diceY - 1.4f * u, 3.0f * u, 2.8f * u);
                b.transition = Selectable.Transition.None;
            }
            float frame = 14.28f * u / 264f, buttonsH = Mathf.Max(96, 46.5f * frame);
            float buttonsY = Mathf.Min(H - buttonsH - 26, Mathf.Max(diceY + 1.9f * u, H / 2 + .3833f * H - buttonsH / 2));
            float rollX = Mathf.Max(friend ? 100 : 24, 360 - 137 * frame), rollW = 360 + 47 * frame - rollX;
            float playX = 360 + 56 * frame, playW = 80 * frame;
            var rollButton = DiceKitPill(page, "Yatzy.Roll", "ROLL", PaperAccent, rollX, buttonsY, rollW, buttonsH, null);
            var playButton = DiceKitPill(page, "Yatzy.Play", "PLAY", PaperSurface, playX, buttonsY, playW, buttonsH, null);
            BoardPaperPrimary(rollButton, "Roll", "ROLL"); BoardPaperOutline(playButton);
            DiceKitSetLabel(playButton, PaperT("Play", "PLAY"));
            // Three roll "chances" in the ROLL button (APK redChances / blueChances).
            var dots = new Image[3];
            for (int k = 0; k < 3; k++) dots[k] = DiceKitDisc(rollButton.transform, "Dot." + k, Color.white, rollW - 40 - k * 24, buttonsH / 2, 15);
            Image rollSeatDot = null;
            if (friend)
            {
                DiceKitDisc(rollButton.transform, "SeatRing", Color.white, buttonsH * .5f, buttonsH / 2, buttonsH * .46f);
                rollSeatDot = DiceKitDisc(rollButton.transform, "SeatDot", YatzySeat[0], buttonsH * .5f, buttonsH / 2, buttonsH * .34f);
            }
            var fx = VersusLayer(page, "Yatzy.Fx");
            float toastY = wy(3.5f) - 52;

            Func<string> state = () =>
            {
                var sb = new System.Text.StringBuilder();
                for (int s = 0; s < players; s++) { if (s > 0) sb.Append('|'); for (int c = 0; c < YatzyRefGame.Combos; c++) { if (c > 0) sb.Append(','); sb.Append(game.Score(s, c)); } }
                var d = new System.Text.StringBuilder(); for (int i = 0; i < 5; i++) { d.Append(game.Die(i)); if (game.Held(i)) d.Append('*'); }
                return "mode=" + (solo ? "solo" : vsBot ? "bot" : "friend") + " tier=" + tier + " round=" + game.Round + " turn=" + (game.IsOver ? "over" : game.IsBot(game.Current) ? "bot" : solo || vsBot ? "you" : game.Current == 0 ? "red" : "blue")
                    + " rolls=" + game.RollsUsed + " dice=" + d + " totals=" + game.Total(0) + (players > 1 ? "/" + game.Total(1) : "") + " multiple=" + (multiple ? 1 : 0) + " sheet=" + sb;
            };

            bool inputOpen = false;
            Action refresh = () =>
            {
                int cur = game.Current; bool human = !game.IsBot(cur) && !game.IsOver;
                for (int s = 0; s < players; s++)
                {
                    Color seat = YatzySeat[s]; bool mine = s == cur && !game.IsOver;
                    for (int c = 0; c < YatzyRefGame.Combos; c++)
                    {
                        var t = cellText[s, c]; var face = cellFace[s, c]; var under = cellBase[s, c];
                        if (game.Used(s, c))
                        {
                            // Filled box: light cell, number in the seat colour.
                            under.color = YatzyUsedEdge; face.color = YatzyUsedFace;
                            t.text = game.Score(s, c).ToString(); t.color = DiceKitDarker(seat, .85f);
                        }
                        else if (mine && c == picked)
                        {
                            under.color = DiceKitDarker(YatzyPick, .78f); face.color = YatzyPick;
                            t.text = game.ScoreFor(s, c, game.Dice).ToString(); t.color = Color.white;
                        }
                        else if (mine && game.RollsUsed > 0)
                        {
                            bool ok = game.Allowed(s, c, game.Dice);
                            under.color = DiceKitDarker(seat, ok ? .78f : .9f); face.color = ok ? seat : new Color(seat.r, seat.g, seat.b, .45f);
                            t.text = ok && previews ? game.ScoreFor(s, c, game.Dice).ToString() : ""; t.color = Color.white;
                        }
                        else
                        {
                            under.color = new Color(seat.r, seat.g, seat.b, mine ? .55f : .3f); face.color = new Color(seat.r, seat.g, seat.b, mine ? .75f : .38f);
                            t.text = "";
                        }
                    }
                    int upper = game.UpperSum(s);
                    bonusFill[s].fillAmount = Mathf.Clamp01(upper / (float)YatzyRefGame.UpperTarget);
                    bonusText[s].text = game.HasUpperBonus(s) ? "+" + YatzyRefGame.UpperBonus : upper + "/" + YatzyRefGame.UpperTarget;
                    bonusText[s].color = game.HasUpperBonus(s) ? DiceKitDarker(YatzyPick, .8f) : DiceKitSlate;
                }
                Color seatNow = YatzySeat[Mathf.Min(cur, players - 1)];
                if (rollSeatDot != null) rollSeatDot.color = seatNow;
                for (int i = 0; i < 5; i++)
                {
                    bool kept = game.Held(i) && game.RollsUsed > 0;
                    keepTags[i].SetActive(kept);
                    keepRings[i].enabled = kept; keepRings[i].color = seatNow;
                    if (diceViews[i] != null) diceViews[i].anchoredPosition = new Vector2(dieAt(i).x, -dieAt(i).y);
                }
                for (int k = 0; k < 3; k++) dots[k].color = new Color(1, 1, 1, k < game.RollsLeft ? 1 : .3f);
                if (scores != null) { scores[0].text = game.Total(0).ToString(); scores[1].text = game.Total(1).ToString(); }
                if (soloScore != null) soloScore.text = game.Total(0).ToString();
                // APK: ROLL wears the player's colour (GameRed / GameBlue), Play is
                // green; either turns grey while it cannot be used.
                bool rollOn = human && inputOpen && game.CanRoll;
                DiceKitState(rollButton, rollOn, PaperAccent, !game.IsOver);
                if (!rollOn) DiceKitRecolor(rollButton, new Color32(128, 120, 114, 255));   // darker grey: white caption stays readable
                DiceKitEnable(playButton, human && inputOpen && picked >= 0, !game.IsOver);
            };

            Action beginTurn = null, finish = null, botStep = null;
            Action<Action> rollAnimated = null;
            rollAnimated = done =>
            {
                var before = game.Dice; var held = new bool[5]; for (int i = 0; i < 5; i++) held[i] = game.Held(i);
                if (game.RollsUsed == 0) for (int i = 0; i < 5; i++) held[i] = false;
                game.Roll(random); save0();
                Play(Sfx.Flip);
                Debug.Log("ReferenceYatzy roll " + state());
                int pending = 0, finished = 0, order = 0;
                for (int i = 0; i < 5; i++) if (!held[i]) pending++;
                Action one = () => { if (++finished == pending && session == _screenSession) { refresh(); if (done != null) done(); } };
                for (int i = 0; i < 5; i++)
                {
                    if (held[i]) continue;
                    Vector2 to = dieAt(i);
                    // DiceAnimation: 0.1 s between dice; die roll 0.5 s.
                    DiceKitRoll(session, diceViews[i], game.Die(i), new Vector2(to.x + (i - 2) * 30, to.y + 170), to, .5f, order++ * .1f, one);
                }
                if (pending == 0) { refresh(); if (done != null) done(); }
            };

            Action<int> choose = combo =>
            {
                bool bonus; int seat = game.Current; bool wasUpperBonus = game.HasUpperBonus(seat);
                bool yatzy = YatzyRefGame.IsYatzy(game.Dice) && combo == YatzyRefGame.Yatzy;
                int points = game.Choose(combo, out bonus); save0();
                picked = -1;
                Debug.Log("ReferenceYatzy score seat=" + seat + " combo=" + combo + " points=" + points + " bonus=" + bonus + " " + state());
                Play(points > 0 ? Sfx.Good : Sfx.Place);
                Vector2 cellCentre = cellAt(seat, combo);
                if (points > 0) DiceKitBurst(fx, cellCentre, YatzySeat[Mathf.Min(seat, 1)], 8, cellW * .6f);
                if (!MotionInstant) UiMotion.Pop(cellFace[seat, combo].rectTransform, 0, .2f);
                if ((yatzy && points == 50) || bonus)
                {
                    Play(Sfx.Win);
                    for (int i = 0; i < 5; i++) DiceKitBurst(fx, dieAt(i), ReviewGold, 10, dieSize * .6f);
                    DiceKitToast(page, "Yatzy.Toast", bonus ? "Another Yatzy! +100 bonus" : "YATZY! Five of a kind", toastY, 1.6f);
                }
                else if (!wasUpperBonus && game.HasUpperBonus(seat))
                {
                    // APK BonusAchieved: a badge over the board centre (0, 2) that
                    // scales in over 0.2 s with a burst, shown 2.4 s
                    // (bonusObjectScreenDuration). Badge art and words are ours.
                    Play(Sfx.Win);
                    var badge = new GameObject("Yatzy.BonusBadge", typeof(RectTransform), typeof(CanvasGroup)).GetComponent<RectTransform>();
                    badge.SetParent(fx, false); float bd = 6.2f * u; PlaceCentered(badge, 360 - bd / 2, wy(2) - bd / 2, bd, bd);
                    DiceKitDisc(badge, "Glow", new Color(1, .82f, .3f, .35f), bd / 2, bd / 2, bd);
                    DiceKitDisc(badge, "Disc", ReviewGold, bd / 2, bd / 2, bd * .78f);
                    DiceKitDisc(badge, "Inner", new Color32(255, 214, 102, 255), bd / 2, bd / 2, bd * .64f);
                    var line1 = ReviewText(badge, "+" + YatzyRefGame.UpperBonus, 0, bd * .26f, bd, bd * .3f, Mathf.RoundToInt(bd * .2f), Color.white);
                    line1.alignment = TextAnchor.MiddleCenter; line1.raycastTarget = false;
                    var line2 = ReviewText(badge, Loc.T("Upper bonus!"), bd * .12f, bd * .54f, bd * .76f, bd * .16f, Mathf.RoundToInt(bd * .09f), DiceKitSlate);
                    line2.alignment = TextAnchor.MiddleCenter; line2.raycastTarget = false; line2.resizeTextForBestFit = true; line2.resizeTextMinSize = 12; line2.resizeTextMaxSize = Mathf.RoundToInt(bd * .09f);
                    badge.GetComponent<CanvasGroup>().blocksRaycasts = false;
                    Debug.Log("ReferenceYatzy bonus seat=" + seat);
                    if (MotionInstant) Destroy(badge.gameObject, .1f);
                    else
                    {
                        badge.localScale = Vector3.zero;
                        VersusAnimate(session, 0, .2f, t => { if (badge != null) badge.localScale = Vector3.one * (1 - (1 - t) * (1 - t)); }, null);
                        DiceKitBurst(fx, new Vector2(360, wy(2)), ReviewGold, 16, 2.2f * u);
                        VersusFade(session, badge.GetComponent<CanvasGroup>(), 0, .3f, 2.1f, true);
                    }
                }
            };

            botStep = () =>
            {
                if (session != _screenSession || game.IsOver || !game.IsBot(game.Current)) return;
                if (game.RollsUsed == 0) { rollAnimated(() => VersusAfter(session, MotionInstant ? 0 : .3f, botStep)); return; }
                bool[] keep; int combo;
                if (game.BotPlan(random, out keep, out combo))
                {
                    game.SetHolds(keep); save0(); refresh();
                    VersusAfter(session, MotionInstant ? 0 : .3f, () => rollAnimated(() => VersusAfter(session, MotionInstant ? 0 : .3f, botStep)));
                    return;
                }
                picked = combo; refresh();
                VersusAfter(session, MotionInstant ? 0 : .5f, () =>
                {
                    if (session != _screenSession) return;
                    choose(combo); refresh();
                    VersusAfter(session, MotionInstant ? 0 : .31f + .4f, beginTurn);
                });
            };

            beginTurn = () =>
            {
                if (session != _screenSession) return;
                picked = -1; inputOpen = false;
                if (game.IsOver) { refresh(); VersusAfter(session, MotionInstant ? 0 : 1f, finish); return; }
                int seat = game.Current;
                if (!solo) VersusBlend(session, backdrop, Color.Lerp(PaperPage, YatzySeat[seat], .25f), .5f);
                Debug.Log("ReferenceYatzy turn " + state());
                if (game.IsBot(seat))
                {
                    refresh();
                    VersusAfter(session, MotionInstant ? 0 : .5f, botStep);
                    return;
                }
                if (vsBot && !solo && game.RollsUsed == 0) DiceKitTurnArc(session, page);
                inputOpen = true; refresh();
                if (game.Round == 0 && game.RollsUsed == 0 && seat == 0)
                    DiceKitToast(page, "Yatzy.Toast", "Roll, tap dice to keep them, then pick a box and press PLAY.", toastY, 2.2f);
            };

            dieTap = i =>
            {
                if (session != _screenSession || !inputOpen || game.IsBot(game.Current) || game.RollsUsed == 0 || game.RollsUsed >= YatzyRefGame.RollsPerTurn) return;
                game.ToggleHold(i); save0();
                Play(game.Held(i) ? Sfx.Tap : Sfx.Place);
                if (!MotionInstant) UiMotion.Pop(diceViews[i], 0, .15f);
                Debug.Log("ReferenceYatzy keep die=" + i + " held=" + game.Held(i));
                refresh();
            };
            boxTap = c =>
            {
                if (session != _screenSession || !inputOpen || game.IsBot(game.Current)) return;
                if (game.RollsUsed == 0) { DiceKitToast(page, "Yatzy.Toast", "Roll the dice first.", toastY, 1f); return; }
                if (!game.Allowed(game.Current, c, game.Dice))
                {
                    if (!game.Used(game.Current, c) && game.JokerActive(game.Current, game.Dice))
                        DiceKitToast(page, "Yatzy.Toast", "Extra Yatzy: use its number box first, then a lower box.", toastY, 1.6f);
                    else Play(Sfx.Bad);
                    return;
                }
                picked = picked == c ? -1 : c;
                Play(Sfx.Tap);
                refresh();
            };
            rollButton.onClick.AddListener(() =>
            {
                if (session != _screenSession || !inputOpen || game.IsBot(game.Current) || !game.CanRoll) return;
                inputOpen = false; picked = -1; VersusDropTurnArc(session, page, .2f); refresh();
                rollAnimated(() => { inputOpen = true; refresh(); });
            });
            playButton.onClick.AddListener(() =>
            {
                if (session != _screenSession || !inputOpen || picked < 0 || game.IsBot(game.Current)) return;
                inputOpen = false;
                choose(picked); refresh();
                VersusAfter(session, MotionInstant ? 0 : .5f, beginTurn);
            });

            finish = () =>
            {
                if (session != _screenSession || !game.IsOver) return;
                int total = game.Total(0);
                if (solo || game.Result == 1) AnalyticsWin(id, total); else if (game.Result == 3) AnalyticsDraw(id, total); else AnalyticsLoss(id, total);
                bool newBest = false;
                if (!save.counted)
                {
                    if (solo) { newBest = total > save.best; if (newBest) save.best = total; }
                    else if (game.Result == 3) save.draws++;
                    else if (vsBot) { if (game.Result == 1) save.youWins++; else save.botWins++; }
                    else { if (game.Result == 1) save.redWins++; else save.blueWins++; }
                    save.counted = true; save.nextStarter = players == 2 ? 1 - game.Starter : 0;
                    save0();
                }
                Debug.Log("ReferenceYatzy end result=" + game.Result + " " + state());
                VersusDropTurnArc(session, page, 0);
                if (solo) NumbersGameOver("Yatzy", tier, total, save.best, newBest, () => { restart(); AnalyticsNextLevel(id); }, () => BackToLobby(id));
                else VersusRoundEnd("Yatzy", game.Result, vsBot, () => { restart(); AnalyticsNextLevel(id); }, () => BackToLobby(id));
            };

            fx.SetAsLastSibling();
            refresh();
            Debug.Log("ReferenceYatzy enter " + state());
            VersusAfter(session, MotionInstant ? 0 : .4f, beginTurn);
        }
    }
}
