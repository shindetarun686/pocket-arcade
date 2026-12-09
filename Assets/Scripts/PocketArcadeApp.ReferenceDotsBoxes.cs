using System;
using UnityEngine;
using UnityEngine.UI;

namespace PocketArcade
{
    // Dots and Boxes presentation following the user's recording
    // Screen_Recording_20261124_152114 (81.9-100 s, MEDIUM vs Bot;
    // UIReview/specs-20261124/57_DOTSBOXES.md) and the APK sheet
    // (UIReview/apk-ui-analysis-20261124/57_DOTSBOXES.md).
    // Observed: player first; lavender neutral page then coral (player) /
    // blue (bot) pages blended over 0.5 s; full-width translucent white band
    // with black 41 px dots and flat white 21 px slots; the latest line in the
    // mover's colour, older lines grey; lines grow from the middle in 0.12 s;
    // a completed box fills from its centre in 0.17 s and keeps the turn;
    // Back with progress opens "Are you sure?" (NO / YES).
    // Inferred / independently designed: bot box colour, the game end (APK
    // texts), friend-mode colours/labels, layouts for sizes other than 5 x 5.
    // Rules, board sizes per tier, save and AI are the existing
    // DotsAndBoxesBoard ("dotsboxes.v1").
    public sealed partial class PocketArcadeApp
    {
        private static readonly Color DotsNeutralPage = new Color32(237, 230, 255, 255);
        private static readonly Color DotsTurnPlayer = new Color32(244, 151, 120, 255);
        private static readonly Color DotsTurnBot = new Color32(97, 172, 212, 255);
        // APK DotsBoxesController colours (recording within a few units):
        // _redLineColor #FF746D, _blueLineColor #0DD1FF, _lineStaticColor
        // #434343, _redBoxColor #FF5F57, _blueBoxColor #00C2F0.
        // Paper look: pen lines in the owner's colour (crimson / blue), tinted boxes.
        private static readonly Color DotsLinePlayer = new Color32(182, 64, 90, 255);
        private static readonly Color DotsLineBot = new Color32(72, 132, 190, 255);
        private static readonly Color DotsLineOld = new Color32(74, 44, 134, 255);
        private static readonly Color DotsBoxPlayer = new Color32(190, 62, 90, 70);
        private static readonly Color DotsBoxBot = new Color32(72, 132, 190, 70);
        // The APK prefab holds one static 5 x 5 board (25 BoardBox, 60 BoardLine,
        // _numberOfBoxesToEndgame=25; recorded MEDIUM 5 x 5). Difficulty only
        // changes the bot (DotsBoxesCPU): Easy / Normal / Hard.
        private const int DotsBoardSize = 5;
        private static readonly float[] DotsFindThreeLiner = { .5f, .75f, 1, 1, 1 };   // _findThreeLinerPercentageOn*
        private static readonly float[] DotsAvoidTwoLiner = { .2f, .75f, 1, 1, 1 };   // _avoidTwoLinerPercentageOn*
        private static readonly float[] DotsBotDelay = { 1.2f, 1.1f, 1, 1, 1 };        // _delayToStartTurnOn*

        private DotsAndBoxesBoard LoadReferenceDotsBoard(int profileSize)
        {
            if (_dotsBoxesBoard == null)
            {
                var saved = SaveStore.Load<DotsAndBoxesSave>("dotsboxes.v1");
                try { _dotsBoxesBoard = saved == null ? new DotsAndBoxesBoard(profileSize, true) : DotsAndBoxesBoard.FromSave(saved); }
                catch (ArgumentException) { _dotsBoxesBoard = new DotsAndBoxesBoard(profileSize, true); }
            }
            return _dotsBoxesBoard;
        }

        // For the lead: PLAY VS. BOT / PLAY VS. FRIEND on the setup screen.
        private void SetReferenceDotsBoxesMode(bool vsBot)
        {
            var board = LoadReferenceDotsBoard(DotsBoardSize);
            if (board.AgainstComputer == vsBot) return;
            _dotsBoxesBoard = new DotsAndBoxesBoard(DotsBoardSize, vsBot);
            SaveStore.Write("dotsboxes.v1", _dotsBoxesBoard.ExportSave());
        }

        private void ShowReferenceDotsBoxes()
        {
            int session = ++_screenSession;
            const string id = "57_DOTSBOXES";
            int difficulty = ReferenceDifficultyFor(id), botTier = Mathf.Clamp(difficulty, 0, DotsBotDelay.Length - 1);
            // A board saved at an older per-tier size (3 x 3 / 4 x 4) is finished
            // at that size; every new board is the original 5 x 5.
            var board = LoadReferenceDotsBoard(DotsBoardSize);
            if (board.IsComplete) board = _dotsBoxesBoard = new DotsAndBoxesBoard(DotsBoardSize, board.AgainstComputer);
            bool vsBot = board.AgainstComputer;
            SaveStore.Write("dotsboxes.v1", board.ExportSave());
            var random = new System.Random();
            int n = board.Size, horizontal = board.HorizontalCount;

            var page = ReviewPage(PaperPage, "Reference.DotsBoxes.Paper");
            var backdrop = Panel(page, PaperPage); backdrop.name = "DotsBoxes.PageColour";
            Place(backdrop, 0, 0, 720, ReviewHeight);
            GrapeOverPaint(page, backdrop);
            var backdropImage = backdrop.GetComponent<Image>(); backdropImage.raycastTarget = false;

            Action requestBack = () =>
            {
                if (board.Moves > 0 && !board.IsComplete)
                    DotsBoxesConfirmQuit(() =>
                    {
                        // "next time you play you will start a new game"
                        _dotsBoxesBoard = new DotsAndBoxesBoard(DotsBoardSize, board.AgainstComputer);
                        SaveStore.Write("dotsboxes.v1", _dotsBoxesBoard.ExportSave());
                        BackToLobby(id);
                    });
                else BackToLobby(id);
            };
            _back = requestBack;
            string tier = difficulty >= 0 && difficulty < SortDifficultyNames.Length ? SortDifficultyNames[difficulty] : "";
            // vs Bot: Back (no restart) and the score bar with its centre tab.
            // PLAY VS. FRIEND: APK PvP layout (pvpScorePosition=2, pvpExitPosition=0);
            // EXIT keeps the quit confirmation (closeNeedsConfirmation=1).
            Text[] scores;
            PaperVersusStatus status = null;
            if (vsBot)
            {
                scores = PaperVersusHeader(page, "DotsBoxes", tier, board.Score(1), board.Score(2), "YOU", "BOT", () => requestBack(), null);
                status = PaperVersusStatusCard(page, "DotsBoxes",
                    (parent, cx, cy) => PaperVersusSquare(parent, cx, cy, 44, new Color32(232, 196, 204, 255), DotsLinePlayer),
                    (parent, cx, cy) => PaperVersusSquare(parent, cx, cy, 44, new Color32(200, 216, 232, 255), DotsLineBot));
            }
            else scores = VersusFriendHud(page, "DotsBoxes", 2, 0, board.Score(1), board.Score(2), () => requestBack());

            // Band x 0-720, y 389-1223 on the 1612 page (centred); dots span
            // x 37-682 / y 483-1128 (pitch 129 for 5 x 5).
            float bandTop = ReviewHeight / 2 - 417;
            // Squared-paper sheet (decoration; the dot and line geometry below is unchanged).
            var band = PaperCard(page, 12, bandTop, 696, 834, 30); band.name = "DotsBoxes.Board";
            band.GetComponent<Image>().raycastTarget = false;
            var sheetGrid = new GameObject("DotsBoxes.Grid", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            sheetGrid.transform.SetParent(band, false); sheetGrid.sprite = PaperVersusGridSprite(); sheetGrid.type = Image.Type.Tiled; sheetGrid.raycastTarget = false;
            Place(sheetGrid.rectTransform, 10, 10, 676, 814);
            const float span = 645f, left = 37.5f;
            float pitch = span / n, top = bandTop + 94;
            float dot = Mathf.Min(41, pitch * .34f), slot = Mathf.Min(21, pitch * .17f), thick = Mathf.Min(20, slot - 1);
            Func<string, RectTransform> layer = name =>
            {
                var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
                rect.SetParent(page, false); Place(rect, 0, 0, 720, ReviewHeight); return rect;
            };
            var boxLayer = layer("DotsBoxes.Boxes");
            var slotLayer = layer("DotsBoxes.Slots");
            var lineLayer = layer("DotsBoxes.Lines");
            var dotLayer = layer("DotsBoxes.Dots");
            var hitLayer = layer("DotsBoxes.Targets");

            // Start dot (column, row) of an edge and whether it is horizontal.
            Func<int, Vector2> edgeStart = e =>
            {
                if (e < horizontal) return new Vector2(left + (e % n) * pitch, top + (e / n) * pitch);
                int v = e - horizontal;
                return new Vector2(left + (v % (n + 1)) * pitch, top + (v / (n + 1)) * pitch);
            };
            for (int e = 0; e < board.EdgeCount; e++)
            {
                var a = edgeStart(e);
                var bar = Panel(slotLayer, new Color32(222, 214, 202, 190)); bar.name = "DotsBoxes.Slot." + e; bar.GetComponent<Image>().raycastTarget = false;
                if (e < horizontal) Place(bar, a.x, a.y - slot / 2, pitch, slot); else Place(bar, a.x - slot / 2, a.y, slot, pitch);
            }
            for (int row = 0; row <= n; row++)
            for (int col = 0; col <= n; col++)
            {
                var d = Panel(dotLayer, PvInk); d.GetComponent<Image>().sprite = ReviewDisc(); d.GetComponent<Image>().raycastTarget = false;
                PlaceCentered(d, left + col * pitch - dot / 2, top + row * pitch - dot / 2, dot, dot);
            }

            var lines = new Image[board.EdgeCount];
            Image lastColoured = null;
            Func<int, Color, Image> makeLine = (e, colour) =>
            {
                var a = edgeStart(e);
                float length = pitch - dot + 8;
                var line = Panel(lineLayer, colour); line.name = "DotsBoxes.Line." + e; line.GetComponent<Image>().raycastTarget = false;
                if (e < horizontal) PlaceCentered(line, a.x + pitch / 2 - length / 2, a.y - thick / 2, length, thick);
                else PlaceCentered(line, a.x - thick / 2, a.y + pitch / 2 - length / 2, thick, length);
                lines[e] = line.GetComponent<Image>();
                return lines[e];
            };
            Func<int, int, RectTransform> makeBox = (index, owner) =>
            {
                var box = Panel(boxLayer, owner == 1 ? DotsBoxPlayer : DotsBoxBot); box.name = "DotsBoxes.Box." + index;
                box.GetComponent<Image>().raycastTarget = false;
                PlaceCentered(box, left + (index % n) * pitch, top + (index / n) * pitch, pitch, pitch);
                return box;
            };
            // Saved state: every line grey except the latest in its owner's colour.
            for (int e = 0; e < board.EdgeCount; e++)
            {
                int owner = board.EdgeOwner(e);
                if (owner == 0) continue;
                var image = makeLine(e, owner == 1 ? DotsLinePlayer : DotsLineBot);
                if (e == board.LastEdge) lastColoured = image;
            }
            for (int i = 0; i < n * n; i++)
            {
                int owner = board.BoxOwner(i / n, i % n);
                if (owner != 0) makeBox(i, owner);
            }

            bool inputOpen = false;
            RectTransform pill = null;
            Action<int> tap = null;
            var targets = new Button[board.EdgeCount];
            float hitAcross = Mathf.Min(64, pitch - dot - 4), hitAlong = pitch - dot;
            for (int e = 0; e < board.EdgeCount; e++)
            {
                if (board.EdgeOwner(e) != 0) continue;
                int at = e; var a = edgeStart(e);
                Button target = e < horizontal
                    ? ReviewButton(hitLayer, "DotsBoxes.Edge." + e, "", new Color(1, 1, 1, 0), () => { if (tap != null) tap(at); }, a.x + dot / 2, a.y - hitAcross / 2, hitAlong, hitAcross)
                    : ReviewButton(hitLayer, "DotsBoxes.Edge." + e, "", new Color(1, 1, 1, 0), () => { if (tap != null) tap(at); }, a.x - hitAcross / 2, a.y + dot / 2, hitAcross, hitAlong);
                target.transition = Selectable.Transition.None;
                targets[e] = target;
            }

            Color pageColor = DotsNeutralPage; int blendTicket = 0;
            Func<Color, bool> blendTo = colour =>
            {
                if (pageColor == colour) return false;
                Color from = backdropImage.color; pageColor = colour; int ticket = ++blendTicket;
                ReversiDotsTween(session, 0, .5f, t => { if (ticket == blendTicket && backdropImage != null) backdropImage.color = PaperPage; }, null);
                return true;
            };
            Action dropArc = () => VersusDropTurnArc(session, page, .3f);
            Action dropPill = () => { var p = pill; pill = null; VersusEndThinking(session, p, .25f, 0); };
            Func<string> state = () => "mode=" + (vsBot ? "bot" : "friend") + " size=" + n + " moves=" + board.Moves + "/" + board.EdgeCount
                + " turn=" + (board.IsComplete ? "over" : board.CurrentPlayer == 1 ? "you" : "bot")
                + " you=" + board.Score(1) + " bot=" + board.Score(2) + " winner=" + board.Winner;

            Action beginTurn = null, finish = null;
            Action<int, bool> apply = null;
            bool firstTurn = true;

            beginTurn = () =>
            {
                if (session != _screenSession) return;
                // _victoryScreenDelay=1.5 s after the last line (0.4 s in apply + 1.1 s).
                if (board.IsComplete) { dropArc(); dropPill(); ReversiDotsAfter(session, 1.1f, finish); return; }
                int mover = board.CurrentPlayer;
                bool botTurn = vsBot && mover == 2;
                bool first = firstTurn; firstTurn = false;
                bool changed = blendTo(mover == 1 ? DotsTurnPlayer : DotsTurnBot);
                Debug.Log("ReferenceDotsBoxes " + state());
                if (botTurn)
                {
                    // Pill fades in over 0.16 s, 0.05 s into the blend (84.64-84.80 s).
                    PaperVersusSetTurn(status, 2, Loc.T("Bot thinking"));
                    // Bot line DotsBoxesCPU _delayToStartTurn after the turn starts
                    // (Easy 1.2, Normal 1.1, Hard 1.0 s; recorded MEDIUM 1.13 s from the
                    // blend start); the pill starts fading 0.08 s before it.
                    float wait = DotsBotDelay[botTier] + (changed ? .03f : 0);
                    ReversiDotsAfter(session, wait - .08f, dropPill);
                    ReversiDotsAfter(session, wait, () =>
                    {
                        if (session != _screenSession || board.IsComplete || board.CurrentPlayer != 2) return;
                        int edge = DotsBotMove(board, botTier, random);
                        if (edge >= 0) apply(edge, true);
                    });
                }
                else
                {
                    // First turn: the arc starts 0.2 s into the blend (grows 0.27 s);
                    // later at once (0.17 s). Between friends BLUE's arc is at the top.
                    if (vsBot) PaperVersusSetTurn(status, 1, Loc.T("Your turn"));
                    if (changed && !vsBot) ReversiDotsAfter(session, first ? .2f : 0, () =>
                    {
                        if (session == _screenSession && !board.IsComplete && board.CurrentPlayer == mover)
                            VersusYourTurn(session, page, mover == 1 ? VersusArcCoral : VersusArcBlue, first ? .27f : .17f, !vsBot && mover == 2);
                    });
                    // DotsBoxesController _turnEnableInputDelay=0.6 s.
                    ReversiDotsAfter(session, .6f, () => { if (session == _screenSession && !board.IsComplete && board.CurrentPlayer == mover) inputOpen = true; });
                }
            };

            apply = (edge, byBot) =>
            {
                if (session != _screenSession) return;
                int mover = board.CurrentPlayer;
                int[] before = Boxes(board);
                if (!board.Play(edge)) return;
                inputOpen = false; dropArc();
                SaveStore.Write("dotsboxes.v1", board.ExportSave());
                // The score changes on the tap frame (recording 90.585 s).
                scores[0].text = board.Score(1).ToString(); scores[1].text = board.Score(2).ToString();
                // Paper look: every line keeps its owner's colour.
                var line = makeLine(edge, mover == 1 ? DotsLinePlayer : DotsLineBot); lastColoured = line;
                bool horizontalLine = edge < horizontal;
                var lineRect = line.rectTransform;
                if (!MotionInstant) lineRect.localScale = horizontalLine ? new Vector3(.43f, 1, 1) : new Vector3(1, .43f, 1);
                ReversiDotsTween(session, 0, .12f, t =>
                {
                    if (lineRect == null) return;
                    float s = Mathf.Lerp(.43f, 1, 1 - (1 - t) * (1 - t));
                    lineRect.localScale = horizontalLine ? new Vector3(s, 1, 1) : new Vector3(1, s, 1);
                }, null);
                if (targets[edge] != null) { Destroy(targets[edge].gameObject); targets[edge] = null; }
                int[] after = Boxes(board); int claimed = 0;
                for (int i = 0; i < after.Length; i++)
                {
                    if (before[i] != 0 || after[i] == 0) continue;
                    claimed++;
                    var box = makeBox(i, after[i]);
                    float startScale = Mathf.Clamp01(12f / pitch);
                    if (!MotionInstant) box.localScale = Vector3.one * startScale;
                    // Fill grows from the centre 0.09 s after the line, 0.17 s.
                    ReversiDotsTween(session, .21f, .17f, t => { if (box != null) box.localScale = Vector3.one * Mathf.Lerp(startScale, 1, 1 - (1 - t) * (1 - t)); }, null);
                }
                Play(claimed > 0 ? Sfx.Good : Sfx.Place);
                Debug.Log("ReferenceDotsBoxes line=" + edge + " by=" + (byBot ? "bot" : mover == 1 ? "you" : "p2") + " boxes=" + claimed + " " + state());
                if (board.IsComplete) ReversiDotsAfter(session, .4f, beginTurn);
                else if (board.CurrentPlayer == mover) beginTurn();   // extra turn: page stays, no arc / pill
                else ReversiDotsAfter(session, byBot ? .42f : .37f, beginTurn);
            };

            tap = edge =>
            {
                if (session != _screenSession || !inputOpen || board.IsComplete) return;
                if (vsBot && board.CurrentPlayer != 1) return;
                if (!board.CanPlay(edge)) return;
                apply(edge, false);
            };

            finish = () =>
            {
                if (session != _screenSession || !board.IsComplete) return;
                PaperVersusSetTurn(status, 0, "");
                Streak(id, board.Winner == 1);
                int outcome = board.Winner == 0 ? 3 : board.Winner;
                if (outcome == 3) AnalyticsDraw(id, board.Score(1)); else if (outcome == 1) AnalyticsWin(id, board.Score(1)); else AnalyticsLoss(id, board.Score(1));
                Debug.Log("ReferenceDotsBoxes end outcome=" + outcome + " " + state());
                bool cpu = board.AgainstComputer;
                VersusRoundEnd("DotsBoxes", outcome, vsBot,
                    () =>
                    {
                        _dotsBoxesBoard = new DotsAndBoxesBoard(DotsBoardSize, cpu);
                        SaveStore.Write("dotsboxes.v1", _dotsBoxesBoard.ExportSave());
                        ShowReferenceDotsBoxes();
                        AnalyticsNextLevel(id);
                    },
                    () => BackToLobby(id));
            };

            Debug.Log("ReferenceDotsBoxes enter " + state());
            // Lavender neutral page for 0.5 s, then the first turn.
            ReversiDotsAfter(session, .5f, beginTurn);
        }

        // Bot line with the APK DotsBoxesCPU percentages: take a box when one is
        // open (find-three-liner chance) and otherwise avoid handing a box over
        // (avoid-two-liner chance); misses fall back to any free line.
        // Independent code; only the percentages come from the APK.
        private static int DotsBotMove(DotsAndBoxesBoard board, int tier, System.Random random)
        {
            if (!board.AgainstComputer || board.CurrentPlayer != 2 || board.IsComplete) return -1;
            int n = board.Size, h = board.HorizontalCount;
            Func<int, int, int> sides = (r, c) =>
                (board.EdgeOwner(r * n + c) != 0 ? 1 : 0) + (board.EdgeOwner((r + 1) * n + c) != 0 ? 1 : 0)
                + (board.EdgeOwner(h + r * (n + 1) + c) != 0 ? 1 : 0) + (board.EdgeOwner(h + r * (n + 1) + c + 1) != 0 ? 1 : 0);
            var captures = new System.Collections.Generic.List<int>();
            var safe = new System.Collections.Generic.List<int>();
            var all = new System.Collections.Generic.List<int>();
            for (int e = 0; e < board.EdgeCount; e++)
            {
                if (!board.CanPlay(e)) continue;
                all.Add(e);
                int r1, c1, r2, c2;
                if (e < h) { r1 = e / n - 1; c1 = e % n; r2 = e / n; c2 = c1; }
                else { int v = e - h; r1 = v / (n + 1); c1 = v % (n + 1) - 1; r2 = r1; c2 = v % (n + 1); }
                bool capture = false, risky = false;
                if (r1 >= 0 && r1 < n && c1 >= 0 && c1 < n) { int s = sides(r1, c1); capture |= s == 3; risky |= s == 2; }
                if (r2 >= 0 && r2 < n && c2 >= 0 && c2 < n) { int s = sides(r2, c2); capture |= s == 3; risky |= s == 2; }
                if (capture) captures.Add(e);
                else if (!risky) safe.Add(e);
            }
            if (all.Count == 0) return -1;
            tier = Mathf.Clamp(tier, 0, DotsFindThreeLiner.Length - 1);
            if (captures.Count > 0 && random.NextDouble() < DotsFindThreeLiner[tier]) return captures[random.Next(captures.Count)];
            if (random.NextDouble() < DotsAvoidTwoLiner[tier])
            {
                if (safe.Count > 0) return safe[random.Next(safe.Count)];
                // No safe line left: give away as little as possible.
                if (captures.Count == 0) return board.ChooseComputerMove(random);
            }
            return all[random.Next(all.Count)];
        }

        // Recorded quit confirmation (Back with a game in progress): dark plum
        // cover, gold "Are you sure?", white body, coral NO / purple YES.
        private void DotsBoxesConfirmQuit(Action yes)
        {
            var existing = _root.Find("DotsBoxes.ConfirmQuit"); if (existing != null) Destroy(existing.gameObject);
            var overlay = Panel(_root, GrapeDim(228)); overlay.name = "DotsBoxes.ConfirmQuit";
            Stretch(overlay); overlay.GetComponent<Image>().raycastTarget = true;
            var layer = new GameObject("DotsBoxes.ConfirmQuit.Layer", typeof(RectTransform)).GetComponent<RectTransform>();
            layer.SetParent(overlay, false); Place(layer, 0, 0, 720, ReviewHeight); layer.localScale = Vector3.one * (ScreenW / 720f);
            float shift = (ReviewHeight - 1612) * .35f;
            var title = ReviewText(layer, "Are you sure?", 20, 386 + shift, 680, 112, 84, Grape.NightReward);
            title.alignment = TextAnchor.MiddleCenter;
            var body = ReviewText(layer, "If you quit this game now, then next time you play you will start a new game.", 36, 760 + shift, 648, 176, 44, Color.white);
            body.alignment = TextAnchor.MiddleCenter;
            var previousBack = _back;
            Action close = () => { if (overlay != null) { overlay.gameObject.SetActive(false); Destroy(overlay.gameObject); } _back = previousBack; };
            ShellLipButton(layer, "DotsBoxes.QuitNo", "NO", GrapeNo, GrapeNoLip, 84, 1068 + shift, 259, 121, close, 46);
            ShellLipButton(layer, "DotsBoxes.QuitYes", "YES", GrapeYes, GrapeYesLip, 377, 1068 + shift, 259, 121, () => { close(); yes(); }, 46);
            _back = close;
            Debug.Log("ReferenceDotsBoxes quit-confirm shown");
            if (!MotionInstant) UiMotion.Fade(overlay, .13f);
        }
    }
}
