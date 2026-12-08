using System;
using UnityEngine;
using UnityEngine.UI;

namespace PocketArcade
{
    // Tic Tac Toe following the user's recording Screen_Recording_20261124_152114
    // (12.25-26.30 s; UIReview/specs-20261124/4_TRIS.md) and the APK sheet
    // (apk-ui-analysis-20261124/4_TRIS.md): flat turn-coloured page (#414A53
    // neutral, #F49778 player, #61ACD4 bot), YOU vs BOT bar, no restart, four
    // black 25 px bars, the original Tris_X / Tris_O sprites popping in, the
    // "Bot thinking" pill and the "Your turn" arc, and the recorded draw shrink.
    // Win line (APK RigaBianca, white) and the round-end screen are inferred.
    // Rules, AI and the duel save are the existing TicTacToeBoard / DuelSave.
    public sealed partial class PocketArcadeApp
    {
        private static readonly Color TrisNeutral = new Color32(42, 22, 96, 255);   // #414A53
        private static readonly Color TrisBlue = new Color32(51, 196, 255, 255);     // #01ADF5

        private void ShowReferenceTicTacToe()
        {
            int session = ++_screenSession;
            const string id = "4_TRIS";
            const string prefix = "TicTacToe";
            const string key = "duel.TicTacToe.v1";
            var board = new TicTacToeBoard();
            var save = VersusLoadDuel(key, id, board, 1);
            bool vsBot = save.vsComputer;
            string tier = SortDifficultyNames[Mathf.Clamp(save.strength, 0, SortDifficultyNames.Length - 1)];
            Func<int, bool> isRed = value => vsBot ? value == save.humanPlayer : value == 1;
            Func<bool> humanTurn = () => !vsBot || board.CurrentPlayer == save.humanPlayer;

            var page = ReviewPage(TrisNeutral, "Reference.TicTacToe");
            _versusBlendTokens.Clear();
            var paint = VersusPagePaint(page, prefix + ".Page", TrisNeutral);

            // Grid: x 128-591, y 574-1037 at 1612 (centred), bars 25 px, pitch 161.
            float top = ReviewHeight * .5f - 231.5f;
            float[] cx = { 198, 359.5f, 520 };
            float[] cy = { top + 70, top + 231.5f, top + 392 };
            Action<float, float, float, float> bar = (x, y, w, h) =>
            {
                var piece = Panel(page, Grape.C(0x9A72E8)); piece.name = prefix + ".GridBar";
                piece.GetComponent<Image>().raycastTarget = false; Place(piece, x, y, w, h);
                ReviewPlate(piece, Grape.C(0x9A72E8), 12); GrapeGem(piece, 12, 6);
            };
            GrapeTray(page, 118, top - 10, 484, 484, Grape.C(0x1B0E40), Grape.C(0x7B52C0), 16, 36);
            bar(267, top, 25, 464); bar(428, top, 25, 464);
            bar(128, top + 139, 464, 25); bar(128, top + 300, 464, 25);

            var markLayer = VersusLayer(page, prefix + ".Marks");
            var marks = new RectTransform[9];
            Func<int, RectTransform> makeMark = cell =>
            {
                bool red = isRed(board.Cell(cell));
                float size = red ? 118 : 119;   // X bbox 114 after the 45 degree turn; O 118-119
                var sprite = Art.ReferenceIcon(red ? "Tris_X" : "Tris_O");
                RectTransform rect;
                if (sprite != null)
                {
                    var image = new GameObject(prefix + ".Mark." + cell, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                    image.transform.SetParent(markLayer, false); image.sprite = sprite; image.preserveAspect = true; image.raycastTarget = false;
                    image.color = red ? VersusRed : TrisBlue;
                    rect = image.rectTransform;
                }
                else
                {
                    var glyph = Glyph(markLayer, red ? "cross" : "ring", red ? VersusRed : TrisBlue, 0, 0, size, size);
                    glyph.Weight = 26; glyph.name = prefix + ".Mark." + cell; rect = glyph.rectTransform;
                }
                PlaceCentered(rect, cx[cell % 3] - size / 2, cy[cell / 3] - size / 2, size, size);
                if (red && sprite != null) rect.localRotation = Quaternion.Euler(0, 0, 45);
                marks[cell] = rect;
                return rect;
            };
            for (int i = 0; i < 9; i++) if (board.Cell(i) != 0) makeMark(i);
            var lineLayer = VersusLayer(page, prefix + ".Lines");

            // Header: Back only (no Restart in the recording) and the score bar.
            // PLAY VS. FRIEND uses the APK PvP layout instead (pvpScorePosition=1,
            // pvpExitPosition=1: score disc mid-left, EXIT disc mid-right).
            _back = () => BackToLobby(id);
            int[] totals = VersusTotals(key, save);
            Text[] scores;
            if (vsBot)
            {
                ReviewCircle(page, prefix + ".Back", "chevron0", null, 18, 112, 96, Color.white, ReviewPink, () => BackToLobby(id));
                scores = VersusScoreBar(page, tier, totals[0], totals[1], "YOU", "BOT");
            }
            else scores = VersusFriendHud(page, prefix, 1, 1, totals[0], totals[1], () => BackToLobby(id));

            bool accept = false, over = false, first = true;
            int lastCell = -1;
            RectTransform pill = null;
            var random = new System.Random();
            Action log = () => Debug.Log("ReferenceTicTacToe tier=" + tier + " mode=" + (vsBot ? "bot" : "friend") + " moves=" + board.MoveCount
                + " turn=" + (board.Result != 0 ? "over" : vsBot ? (humanTurn() ? "you" : "bot") : (board.CurrentPlayer == 1 ? "red" : "blue"))
                + " result=" + board.Result + " score=" + scores[0].text + "-" + scores[1].text);
            Action startTurn = null, finish = null;
            Action<int> place = null;

            startTurn = () =>
            {
                if (session != _screenSession || over) return;
                if (board.Result != 0) { finish(); return; }
                log();
                bool human = humanTurn();
                bool redTurn = vsBot ? human : board.CurrentPlayer == 1;
                // First turn blends over 0.5 s after the neutral pause; later turns 0.3 s.
                VersusBlend(session, paint, redTurn ? VersusPlayerPage : VersusBotPage, first ? .5f : .3f);
                first = false;
                if (human)
                {
                    VersusYourTurn(session, page, redTurn ? VersusArcCoral : VersusArcBlue, .18f, !redTurn);
                    accept = true;
                    return;
                }
                // Pill fades in over the second half of the blend; the bot moves
                // ~0.47 s after it is fully shown (recorded 0.42-0.50 s).
                pill = VersusBotThinking(session, page, VersusPillOnPage, .15f, .13f);
                VersusAfter(session, .13f + .15f + .47f, () =>
                {
                    if (over || board.Result != 0 || humanTurn()) return;
                    // APK ControllerTris botStartAtCenterPercentage=0.7: an opening
                    // bot takes the centre 70 % of the time.
                    int move = board.MoveCount == 0 && random.NextDouble() < .7 ? 4 : board.ChooseMove(save.strength, random);
                    if (move < 0) return;
                    var leaving = pill; pill = null;
                    VersusEndThinking(session, leaving, .08f, .18f);
                    place(move);
                });
            };

            place = move =>
            {
                if (!board.Move(move)) return;
                accept = false; lastCell = move;
                save.moves = board.ExportMoves(); SaveStore.Write(key, save);
                Play(Sfx.Place);
                var mark = makeMark(move);
                // Pop-in, no overshoot: X 58 -> 114 in ~0.16 s, O 60 -> 119 in ~0.115 s.
                float duration = isRed(board.Cell(move)) ? .16f : .115f;
                if (!MotionInstant)
                {
                    mark.localScale = new Vector3(.5f, .5f, 1);
                    VersusAnimate(session, 0, duration, t => { if (mark != null) mark.localScale = new Vector3(Mathf.Lerp(.5f, 1, t), Mathf.Lerp(.5f, 1, t), 1); }, null);
                }
                if (board.Result != 0) { finish(); return; }
                // The page turns about 0.3 s after the mark appears.
                VersusAfter(session, .3f, startTurn);
            };

            Action<int> tap = cell =>
            {
                if (session != _screenSession || !accept || over || board.Result != 0 || board.Cell(cell) != 0 || !humanTurn()) return;
                accept = false;
                VersusDropTurnArc(session, page, .3f);
                place(cell);
            };
            for (int i = 0; i < 9; i++)
            {
                int cell = i;
                var hit = ReviewButton(page, prefix + ".Cell." + i, "", new Color(1, 1, 1, 0), () => tap(cell), cx[i % 3] - 80.5f, cy[i / 3] - 80.5f, 161, 161);
                hit.transition = Selectable.Transition.None;
            }

            finish = () =>
            {
                if (over) return;
                over = true; accept = false;
                VersusDropTurnArc(session, page, .2f);
                if (pill != null) { VersusEndThinking(session, pill, .1f, 0); pill = null; }
                int result = board.Result;
                VersusCountDuel(key, save, board);
                int[] now = VersusTotals(key, save);
                scores[0].text = now[0].ToString(); scores[1].text = now[1].ToString();
                int outcome = result == 3 ? 3 : vsBot ? (result == save.humanPlayer ? 1 : 2) : result;
                if (outcome == 3) AnalyticsDraw(id); else if (outcome == 1) AnalyticsWin(id); else AnalyticsLoss(id);
                log();
                if (result == 3)
                {
                    // Recorded draw (25.30-25.96 s): 0.51 s after the last mark is placed
                    // (0.38 s after its pop-in ends) every
                    // mark shrinks in place, linearly (to ~30 % after 0.66 s), with
                    // no "Draw" text and no score change. APK ControllerTris has
                    // scoreToWin=1, so a draw does not end the match: the marks
                    // shrink away and a new round starts on the same screen
                    // (inferred; the recording was left with Back during the shrink).
                    // The last mark placed drops to half size when the shrink starts
                    // and stays at half the others' size (25.25 -> 25.33 s: 114 -> 56 px
                    // while the rest are still ~114; 18 vs 37 px at 25.92 s).
                    for (int i = 0; i < 9; i++)
                    {
                        var mark = marks[i]; if (mark == null) continue;
                        float factor = i == lastCell ? .5f : 1;
                        VersusAnimate(session, .51f, .95f, t => { if (mark != null) mark.localScale = new Vector3((1 - t) * factor, (1 - t) * factor, 1); }, null);
                    }
                    VersusAfter(session, .51f + .95f + .15f, () => { VersusNextRound(key, save, board); ShowReferenceTicTacToe(); AnalyticsNextLevel(id); });
                    return;
                }
                var cells = board.WinningCells;
                var points = new Vector2[cells.Length];
                for (int i = 0; i < cells.Length; i++) points[i] = new Vector2(cx[cells[i] % 3], cy[cells[i] / 3]);
                Vector2 a, b; VersusLineEnds(points, out a, out b);
                VersusWinLine(session, lineLayer, prefix + ".WinLine", a, b, 24, 62, .3f, .22f);
                float wait = .22f + .3f + .9f;
                VersusAfter(session, wait, () => VersusRoundEnd(prefix, outcome, vsBot,
                    () => { VersusNextRound(key, save, board); ShowReferenceTicTacToe(); AnalyticsNextLevel(id); }, () => BackToLobby(id)));
            };

            log();
            // Neutral page with the empty grid for 0.45 s, then the first turn.
            if (MotionInstant) startTurn();
            else VersusAfter(session, .45f, startTurn);
        }
    }
}
